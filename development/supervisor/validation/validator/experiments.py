"""Independent A/B/C mechanisms on a documented set of controlled cases."""
import copy
import shutil
import time
from pathlib import Path
from validator.core.evidence import ROOT, PROJECT, new_run, save, load, digest, now, environment
from validator.core.registry import Registry, admission, binding
from validator.core.general import validate_model
from validator.core.scenario import validate_scenario, execute_graph, configuration
from validator.core.graph import analyze, descendants
from validator.core.decision import Checks, aggregate, require
from validator.checks.schema import validate
from validator.checks.numerical import image_csr
from validator.checks.applicability import applicability
from validator.reporting.report import render

MODELS=['model_03_beam_python','model_05','model_06']


def approach_a(executions):
    start=time.perf_counter()
    if not executions:
        return dict(decision='NOT_APPLICABLE',reason='Нет корректно интерпретируемого контрольного выполнения; небезопасная структура или идентичность',durationSeconds=time.perf_counter()-start)
    # Does not inspect C's status, scenario label, units, model schemas or JSON error.
    success=all(x['record']['exitCode']==0 and x['record']['resultExists'] for x in executions)
    return dict(decision='ADMITTED' if success else 'REJECTED',durationSeconds=time.perf_counter()-start,
                evidence=[dict(node=x['nodeId'],exitCode=x['record']['exitCode'],resultExists=x['record']['resultExists']) for x in executions])


def approach_b(executions, scenario, registry):
    start=time.perf_counter();c=Checks('approach-B')
    for node in scenario['nodes']:
        model=node['modelId'];rid=node.get('registrationId') or registry.current(model)
        try:
            status,reason,protocol=admission(registry,rid,scenario['profile'])
            c.add('general',{'ADMITTED':'PASS','REJECTED':'FAIL','INSUFFICIENT_DATA':'UNKNOWN'}[status],reason,model)
        except Exception as exc:c.add('general','UNKNOWN',repr(exc))
    for row in executions:
        ref={'model_03_beam_python':'beam','model_05':'phi','model_06':'cpp'}[row['modelId']]
        c.test('input',lambda row=row,ref=ref:validate(row['input'],'urn:skif:'+ref+'-input'),'Индивидуальный входной контракт')
        output=row['record'].get('output')
        if output is not None:
            c.test('output',lambda output=output,ref=ref:validate(output,'urn:skif:'+ref+'-output'),'Индивидуальный выходной контракт')
            c.test('error',lambda output=output:require(not output.get('error'),'error в JSON'),'Диагностика ошибки модели')
            if row['modelId']=='model_06':c.test('CSR',lambda output=output:image_csr(output.get('image_CSR')),'Структура изображения')
    return dict(decision=aggregate(c.rows),durationSeconds=time.perf_counter()-start,checks=c.rows)


def metric(rows, approach):
    # Denominators distinguish known violations, insufficient evidence and positive controls.
    applicable=[r for r in rows if r[approach]['decision']!='NOT_APPLICABLE']
    violations=[r for r in applicable if r['expected']=='REJECTED']
    positive=[r for r in applicable if r['expected']=='ADMITTED']
    unknown=[r for r in applicable if r['expected']=='INSUFFICIENT_DATA']
    nonadmissible=[r for r in applicable if r['expected']!='ADMITTED']
    def ratio(n,d):return dict(numerator=n,denominator=d,fraction=n/d if d else None)
    detected=sum(r[approach]['decision']=='REJECTED' for r in violations)
    return dict(applicable=len(applicable),excluded=len(rows)-len(applicable),
        detected=ratio(detected,len(violations)),
        falseAdmissions=ratio(sum(r[approach]['decision']=='ADMITTED' for r in violations),len(violations)),
        unsupportedAdmissionsInsufficientData=ratio(sum(r[approach]['decision']=='ADMITTED' for r in unknown),len(unknown)),
        falseAdmissionsKnownViolations=ratio(sum(r[approach]['decision']=='ADMITTED' for r in violations),len(violations)),
        falseRejections=ratio(sum(r[approach]['decision']=='REJECTED' for r in positive),len(positive)),
        correctlyInsufficient=ratio(sum(r[approach]['decision']=='INSUFFICIENT_DATA' for r in unknown),len(unknown)),
        seconds=sum(r[approach]['durationSeconds'] for r in rows))


def clone_registry(source, target, omit_model=None):
    clone=Registry(target)
    for kind in ('registrations','general'):
        for path in (source.root/kind).glob('*.json'):
            value=source.get(kind,path.stem)
            if kind=='general' and value['modelId']==omit_model:continue
            clone.immutable(kind,value)
    shutil.copytree(source.root/'current',clone.root/'current')
    return clone


def independent_execution(s,registry,folder):
    passports={n['modelId']:registry.get('registrations',n.get('registrationId') or registry.current(n['modelId']))['passport'] for n in s['nodes']}
    order=analyze(s,passports)
    folder.mkdir()
    return execute_graph(s,passports,{},order,folder,Checks('approach-A'))[0]


def experiments(selected=None,reuse=True):
    started=time.perf_counter();folder=new_run('demo');registry=Registry()
    save(folder/'configuration.json',dict(command='demo',experiment=selected,mode='isolated_diagnostics'))
    print('Демонстрация:',folder,flush=True)
    import subprocess,sys
    preflight=Checks('environment')
    def builds():
        require((ROOT/'artifacts.json').is_file(),'Сначала python3 validation/build.py')
        artifact=PROJECT/load(ROOT/'artifacts.json')['model_06']
        require(artifact.is_file(),'Исполняемый артефакт C++ отсутствует')
        unity=subprocess.run([sys.executable,str(PROJECT/'scripts/model_05/verify-build.py')],capture_output=True,text=True,timeout=60)
        require(unity.returncode==0,unity.stderr)
        image=subprocess.check_output(['docker','image','inspect','--format','{{.Id}}','skif-model-05:local'],stderr=subprocess.STDOUT,timeout=30).decode().strip()
        docker_version=subprocess.check_output(['docker','version','--format','{{.Server.Version}}'],stderr=subprocess.STDOUT,timeout=30).decode().strip()
        return dict(unity=json.loads(unity.stdout),image=image,cpp=str(artifact),dockerVersion=docker_version)
    import json
    preflight.test('environment',builds,'Python, подготовленные сборки, целостность Unity manifest и доступность Docker')
    save(folder/'preflight.json',preflight.rows)
    if aggregate(preflight.rows)!='ADMITTED':
        result=dict(validationId=folder.name,decision='INSUFFICIENT_DATA',decisionScope='Окружение не готово; модели не подменены',checks=preflight.rows,folder=str(folder))
        render(folder,result)
        return result
    general={} 
    for model in MODELS:
        print('Общая проверка:',model,flush=True)
        general[model]=validate_model(model,registry=registry,reuse=reuse)
    save(folder/'general.json',general)
    expectations=load(ROOT/'fixtures/experiment-expectations.json')
    save(folder/'expectations-before-execution.json',expectations)
    rows=[];baseline_execution=None;extra_protocols=set()
    for expectation in expectations:
        case=expectation['id']
        if selected and case!=selected:continue
        print('Эксперимент:',case,flush=True)
        s=load(ROOT/'scenarios'/f'{case}.json');reg=registry
        casefolder=folder/'cases'/case;casefolder.mkdir(parents=True)
        kind='real_integration_with_configuration_injection'
        # Experiment setup may depend on the case name. Validators A/B/C never do.
        if case=='E11':
            reg=clone_registry(registry,casefolder/'registry',omit_model='model_06')
        if case=='E12':
            reg=clone_registry(registry,casefolder/'registry')
            template=copy.deepcopy(reg.get('registrations',reg.current('model_03_beam_python'))['passport'])
            artifact=casefolder/'isolated-beam.py';shutil.copy2(PROJECT/template['artifact']['path'],artifact)
            template['artifact']['path']=str(artifact.relative_to(PROJECT))
            reg.register('model_03_beam_python',template)
            with artifact.open('a') as f:f.write('\n# isolated identity violation\n')
            kind='isolated_artifact_identity_test_no_execution'
        if case=='E19':
            for model in MODELS:
                scientific=validate_model(model,'scientific',registry=reg,reuse=reuse)
                extra_protocols.add(scientific['folder'])
        save(casefolder/'scenario.json',s)
        C=validate_scenario(s,registry=reg,diagnostic=True)
        executions=C['execution']
        if case in ('E11','E19') and not executions:
            # A tests execution alone; it has no general-admission requirement.
            executions=independent_execution(s,reg,casefolder/'independent-A')
        if case in ('E13','E14','E15'):
            kind='contract_fault_injection_on_real_execution_evidence'
            if baseline_execution is None:
                baseline_execution=independent_execution(load(ROOT/'scenarios/E01.json'),registry,casefolder/'real-reference')
            executions=copy.deepcopy(baseline_execution)
            save(casefolder/'replayed-primary-execution.json',executions)
            save(casefolder/'injected-contract.json',dict(overrides=s['evidenceOverrides'],order=s['synchronization']['order']))
        if case=='E01':baseline_execution=executions
        A=approach_a(executions);B=approach_b(executions,s,reg)
        # Expected values enter only here, after all three independent decisions.
        row=dict(expectation,A=A,B=B,C=C,evidenceKind=kind,success=C['decision']==expectation['expected'],evidence=str(casefolder))
        if case=='E18' and executions:
            reference=load(ROOT/'scenarios/SX.json')
            sphere=validate_scenario(reference,registry=registry)
            extra_protocols.add(sphere['folder'])
            def image(r):return next(x['record']['output']['image_CSR'] for x in r['execution'] if x['modelId']=='model_06')
            row['sphereComparison']=dict(referenceProtocol=sphere['folder'],sameImage=image(C)==image(sphere),wrongAxisRejected=C['decision']=='REJECTED')
        rows.append(row);save(casefolder/'comparison.json',row)
        print(case,A['decision'],B['decision'],C['decision'],flush=True)
    # Appendix B.3: deliberately synthetic, explicitly scope-limited examples.
    ranges=[applicability(.002,None,[0,5],1000,'value'),applicability(.002,[0,.007],[0,5],1000,'range'),applicability(.002,None,[0,5],1000,'range')]
    save(folder/'appendix-B3.json',dict(kind='synthetic_contract_examples',checks=ranges))
    revalidation=[]
    if not selected:
        baseline=load(ROOT/'scenarios/E01.json')
        for name in ('R01','R02','R03'):
            before=time.perf_counter();s=copy.deepcopy(baseline);reg=registry
            if name=='R02':s['nodes'][0]['inputs']['request']['right']=3
            if name=='R03':
                reg=clone_registry(registry,folder/'R03-registry')
                p=copy.deepcopy(reg.get('registrations',reg.current('model_03_beam_python'))['passport'])
                p['passportVersion']='1.0.1';p['limitations'].append('Контракт уточнён: охвачена асимметрия 1/5 мм')
                reg.register('model_03_beam_python',p)
            results={m:validate_model(m,registry=reg,reuse=True) for m in MODELS}
            extra_protocols.update(r['folder'] for r in results.values())
            result=validate_scenario(s,registry=reg)
            revalidation.append(dict(id=name,reused=[m for m,r in results.items() if r['reused']],rechecked=[m for m,r in results.items() if not r['reused']],scenarioChecks='S01–S15 повторены полностью',affected=descendants(s,'beam') if name!='R01' else [],reason='Неизменные модели используют прежний общий протокол; изменения конфигурации всегда требуют сценарной проверки',configurationHash=result['configurationHash'],decision=result['decision'],folder=result['folder'],durationSeconds=time.perf_counter()-before,generalCheckSeconds=sum(r.get('lookupSeconds',0) if r['reused'] else r['durationSeconds'] for r in results.values()),estimatedAvoidedGeneralSeconds=sum(r['durationSeconds'] for r in results.values() if r['reused'])))
    metrics={a:metric(rows,a) for a in ('A','B','C')}
    decisions_ok=bool(rows) and all(r['success'] for r in rows) and all(g['decision']=='ADMITTED' for g in general.values())
    report=dict(validationId=folder.name,created=now(),profile='integration-demo',decision='ADMITTED' if decisions_ok else 'INSUFFICIENT_DATA',
        decisionScope='Корректность демонстрации и ожидаемых диагностик, не допуск всех сценариев',
        general=general,experiments=rows,metrics=metrics,revalidation=revalidation,
        timing=dict(generalSeconds=sum(r['durationSeconds'] for r in general.values() if not r['reused']),
                    cacheLookupSeconds=sum(r.get('lookupSeconds',0) for r in general.values()),
                    scenarioSeconds=sum(r['C']['durationSeconds'] for r in rows),
                    executionSeconds=sum(r['C']['executionSeconds'] for r in rows),
                    scenarioValidationOverheadSeconds=sum(r['C']['validationOverheadSeconds'] for r in rows),
                    note='A/B используют те же первичные результаты без повторного вычисления. A/B seconds — стоимость проверки; C seconds включает управление и контрольный запуск. Эти величины не являются сопоставимыми полными временами расчёта.'),
        durationSeconds=time.perf_counter()-started,folder=str(folder))
    # Portable report: copy protocols and evidence, then rewrite local links to copied locations.
    references=extra_protocols|{r['folder'] for r in general.values()}|{r['C']['folder'] for r in rows}|{r['folder'] for r in revalidation}
    for ref in references:
        dst=folder/'protocols'/Path(ref).name
        shutil.copytree(ref,dst)
    for r in report['general'].values():r['folder']=str(folder/'protocols'/Path(r['folder']).name)
    for r in report['experiments']:r['C']['folder']=str(folder/'protocols'/Path(r['C']['folder']).name)
    for r in revalidation:r['folder']=str(folder/'protocols'/Path(r['folder']).name)
    for r in rows:
        if 'sphereComparison' in r:r['sphereComparison']['referenceProtocol']=str(folder/'protocols'/Path(r['sphereComparison']['referenceProtocol']).name)
    # Repetition is measured on the full image, independently from model contract admission.
    paired=[r for r in rows if r['id'] in ('E01','E02') and r['C']['execution']]
    if len(paired)==2:
        images=[next(x['record']['output']['image_CSR'] for x in r['C']['execution'] if x['modelId']=='model_06') for r in paired]
        report['chainRepeatability']=dict(metric='full_image_CSR_exact',identical=images[0]==images[1],hashes=[digest(x) for x in images],limitation='Два наблюдения в одной среде; не статистическая гарантия')
    save(folder/'revalidation.json',revalidation)
    if any(r['decision']!='ADMITTED' for r in revalidation) or any(not r.get('sphereComparison',{}).get('sameImage',True) for r in rows) or not report.get('chainRepeatability',{}).get('identical',True):
        report['decision']='INSUFFICIENT_DATA'
    render(folder,report)
    print('Главный отчёт:',folder/'report.html',flush=True)
    return report
