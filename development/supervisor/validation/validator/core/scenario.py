import copy
import subprocess
import time
import uuid
from pathlib import Path
from validator.core.evidence import ROOT, PROJECT, load, save, digest, now, new_run, METHOD, tree_manifest
from validator.core.decision import Checks, aggregate, require
from validator.core.registry import Registry, admission, actual_identity
from validator.core.graph import analyze
from validator.core.transformations import definition, transform
from validator.checks.schema import validate
from validator.checks.numerical import image_csr, finite
from validator.checks.applicability import applicability
from validator.adapters import python_model, cpp_cli, unity_http


def configuration(scenario, registrations):
    normalized=copy.deepcopy(scenario)
    # Explicit defaults are applied before the configuration hash.
    normalized.setdefault('evidenceOverrides',{})
    normalized.setdefault('applicability',[])
    normalized.setdefault('scientificEvidence',None)
    return dict(scenario=normalized,registrations=registrations,
                transformations={p.name:load(p) for p in (ROOT/'transformations').glob('*.json')},schemas={p.name:load(p) for p in (ROOT/'schemas').glob('*.json')},
                profile=load(ROOT/'profiles'/f'{scenario["profile"]}.json'),method=METHOD)


def ports(edge, scenario, passports):
    nodes={n['nodeId']:n for n in scenario['nodes']}
    return (passports[nodes[edge['source']]['modelId']]['ports'][edge['sourcePort']],
            passports[nodes[edge['target']]['modelId']]['ports'][edge['targetPort']])


def check_envelope(envelope, run_id, experiment_id, artifact_digest):
    require(envelope['state']=='SUCCEEDED','Источник ещё не готов')
    require(envelope['runId']==run_id,'Устаревший runId')
    require(envelope['experimentId']==experiment_id,'Данные другого эксперимента')
    require(envelope['artifactDigest']==artifact_digest,'Неверное происхождение артефакта')
    return 'Готовность, запуск, эксперимент и артефакт согласованы'


def set_path(value, pointer, replacement):
    keys=pointer.strip('/').split('/')
    for key in keys[:-1]:value=value[key]
    value[keys[-1]]=replacement


def get_path(value,pointer):
    if pointer=='/':return value
    for key in pointer.strip('/').split('/'):value=value[key]
    return value


def execute_graph(s, passports, registrations, order, folder, c):
    envelopes={};run_id=uuid.uuid4().hex;experiment_id=folder.name
    nodes={n['nodeId']:n for n in s['nodes']}
    execution=[]
    for node_id in order:
        node=nodes[node_id];model=node['modelId'];passport=passports[model]
        require(actual_identity(passport)['digest']==passport['artifactDigest'],'Артефакт изменён непосредственно перед исполнением')
        inputs=copy.deepcopy(node['inputs'])
        for edge in [e for e in s['edges'] if e['target']==node_id]:
            env=envelopes[edge['source']]
            source_model=nodes[edge['source']]['modelId']
            check_envelope(env,run_id,experiment_id,passports[source_model]['artifactDigest'])
            out_port,in_port=ports(edge,s,passports)
            v=get_path(env['output'],out_port['jsonPath'])
            converted=transform(edge['transformation'],v)
            if 'scale' in edge['constraints']:
                scale=edge['constraints']['scale']
                converted=[x*scale for x in converted] if isinstance(converted,list) else converted*scale
            if edge['constraints'].get('representationType')=='string':
                converted=str(converted)
            if in_port['range'] is not None:
                values=converted if isinstance(converted,list) else [converted]
                fits=all(type(v) in (int,float) and in_port['range'][0]<=v<=in_port['range'][1] for v in values)
                c.add('S09','PASS' if fits else 'FAIL','Фактическое значение перед передачей получателю',converted,expected=in_port['range'])
                require(fits,'Передаваемое значение выходит за диапазон порта '+edge['targetPort'])
            inputs[edge['targetPort']]=converted
        parameters=copy.deepcopy(inputs['request'])
        parameters.update(node['parameters'])
        for name,value in inputs.items():
            if name!='request':set_path(parameters,passport['ports'][name]['jsonPath'],value)
        work=folder/'execution'/node_id
        work.parent.mkdir(exist_ok=True)
        save(folder/'inputs'/f'{node_id}.json',parameters)
        if model=='model_03_beam_python':
            out=python_model.execute(parameters);raw=dict(exitCode=0,resultExists=True,output=out)
        elif model=='model_05':
            raw=unity_http.execute('sha256:'+passport['artifactDigest'],parameters,work,experiment_id)
            out=raw['output']
            raw.update(exitCode=0,resultExists=True)
        elif model=='model_06':
            # Diagnostic axis substitution is explicit in the scenario.
            incoming=[e for e in s['edges'] if e['target']==node_id and e['targetPort']=='nutation']
            if incoming and incoming[0]['axis']=='Z':
                orient=parameters['equipment']['sample']['orientation']
                orient['rotation']=orient['nutation'];orient['nutation']=0
                save(folder/'inputs'/f'{node_id}.json',parameters)
            raw=cpp_cli.execute(parameters,work,PROJECT/passport['artifact']['path']);out=raw['output']
        else:raise RuntimeError('Нет адаптера '+model)
        env=dict(runId=run_id,experimentId=experiment_id,state='SUCCEEDED' if raw['exitCode']==0 and raw['resultExists'] and not (isinstance(out,dict) and out.get('error')) else 'FAILED',artifactDigest=passport['artifactDigest'],output=out,adapterRunId=raw.get('runId'),recordedAt=now())
        env.update(s['evidenceOverrides'].get(node_id,{}))
        envelopes[node_id]=env
        save(folder/'outputs'/f'{node_id}.json',env)
        execution.append(dict(nodeId=node_id,modelId=model,input=parameters,record=raw))
    return execution,envelopes


def validate_scenario(scenario, registry=None, static_only=False, diagnostic=False):
    registry=registry or Registry()
    s=load(scenario) if isinstance(scenario,(str,Path)) else copy.deepcopy(scenario)
    start=time.perf_counter();folder=new_run('scenario-'+s.get('scenarioId','invalid'))
    c=Checks(s.get('scenarioId'))
    passports={};registrations={};general={};order=[]
    c.test('S02',lambda:validate(s,'urn:skif:scenario'),'Схема сценария Draft 2020-12')
    structural_ok=aggregate(c.rows)=='ADMITTED'
    if structural_ok:
        for node in s['nodes']:
            model=node['modelId'];rid=node.get('registrationId') or registry.current(model)
            if not rid:
                c.add('S03','UNKNOWN','Отсутствует регистрация '+model)
                continue
            try:
                reg=registry.get('registrations',rid)
                require(reg['passport']['modelId']==model,'Регистрация относится к другой модели')
                passports[model]=reg['passport'];registrations[model]=dict(registrationId=rid,registration=reg)
                status,reason,protocol=admission(registry,rid,s['profile'])
                general[model]=dict(decision=status,reason=reason,protocolId=protocol['validationId'] if protocol else None)
                c.add('S03',{'ADMITTED':'PASS','REJECTED':'FAIL','INSUFFICIENT_DATA':'UNKNOWN'}[status],model+': '+reason,general[model])
            except AssertionError as exc:c.add('S03','FAIL',str(exc))
            except Exception as exc:c.add('S03','UNKNOWN',repr(exc),category='infrastructure_error')
        config=configuration(s,registrations);s=config['scenario'];chash=digest(config)
        c.add('S01','PASS','Нормализованный снимок и configurationHash',chash)
        save(folder/'configuration.json',config)
        save(folder/'passports.json',passports)
        save(folder/'general-decisions.json',general)
        def graph():
            nonlocal order
            order=analyze(s,passports)
            require(s['synchronization']['order']==order or (set(s['synchronization']['order'])==set(order) and all(s['synchronization']['order'].index(e['source'])<s['synchronization']['order'].index(e['target']) for e in s['edges'])),'Порядок запуска нарушает зависимости')
            return order
        c.test('S04',graph,'Узлы, порты, обязательные входы, DAG, достижимость и порядок вычислений')
        if all(n['modelId'] in passports for n in s['nodes']) and order:
            for node in s['nodes']:
                if 'request' in node['inputs']:
                    parameters=copy.deepcopy(node['inputs']['request']);parameters.update(node['parameters'])
                    ref=passports[node['modelId']]['ports']['request']['schemaRef']
                    c.test('S05',lambda parameters=parameters,ref=ref:validate(parameters,ref),'Входной контракт узла '+node['nodeId'])
            if not s['edges']:
                for code in ('S06','S07','S08','S09','S10'):
                    c.add(code,'NOT_APPLICABLE','Нет межмодельных связей',exclusion='no_edges')
            for edge in s['edges']:
                try:
                    source,target=ports(edge,s,passports);t=definition(edge['transformation'])
                except (AssertionError,KeyError) as exc:
                    c.add('S10','FAIL',str(exc));continue
                output_type='array' if t['name'].startswith('beam_') else source['dataType']
                output_type=edge['constraints'].get('representationType',output_type)
                c.add('S05','PASS' if output_type==target['dataType'] else 'FAIL',edge['edgeId']+': совместимость типов',dict(source=source['dataType'],transformed=output_type,target=target['dataType']))
                unit=t['outputUnit'] or source['unit'];declared=edge['unit']
                unknown=any(u is None for u in (source['unit'],target['unit'],declared)) or any(u not in ('m','mm','deg','rad') for u in (source['unit'],target['unit'],declared))
                unit_ok=declared==target['unit'] and (t['inputUnit'] is None or t['inputUnit']==source['unit']) and unit==declared
                c.add('S06','UNKNOWN' if unknown else 'PASS' if unit_ok else 'FAIL',edge['edgeId']+': единицы источника, операции и получателя',dict(source=source['unit'],operation=t,declared=declared,target=target['unit']))
                dims=[source['dimension'],target['dimension'],edge['dimension']]
                c.add('S07','UNKNOWN' if None in dims else 'PASS' if len(set(dims))==1 else 'FAIL',edge['edgeId']+': размерности',dims)
                if target['axis'] and edge['axis']!=target['axis']:
                    c.add('S08','UNKNOWN' if edge['axis'] is None else 'FAIL','Ось передаваемого поворота не соответствует входной оси',dict(sent=edge['axis'],required=target['axis']))
                elif t['conditions']:
                    ok=s['profile']=='integration-demo' and set(t['conditions'])<=set(s['assumptions']) and edge['coordinates']==target['coordinates']
                    c.add('S08','PASS' if ok else 'UNKNOWN','Совмещение координат допустимо только при полном наборе явных demo-предположений',dict(profile=s['profile'],assumptions=s['assumptions']))
                else:
                    coords=[source['coordinates'],edge['coordinates'],target['coordinates']]
                    c.add('S08','UNKNOWN' if None in coords else 'PASS' if len(set(coords))==1 else 'FAIL','Системы координат связи',coords)
                if edge['scope']=='range':
                    if source['range'] is None or target['range'] is None or source['dataType']!='number':
                        c.add('S09','UNKNOWN','Диапазон неизвестен либо для составного порта не определено распространение границ',edge['edgeId'])
                    else:
                        values=[transform(edge['transformation'],v)*edge['constraints'].get('scale',1) for v in source['range']]
                        status='PASS' if all(target['range'][0]<=v<=target['range'][1] for v in values) else 'FAIL'
                        c.add('S09',status,'Весь объявленный скалярный диапазон после монотонного преобразования',values,expected=target['range'])
                        c.rows[-1]['scope']='range'
                else:c.add('S09','PASS','Область вывода ограничена конфигурацией; известные границы дополнительно проверяются на фактических данных перед передачей',edge['edgeId'])
                def examples():
                    for ex in t['examples']:require(transform(edge['transformation'],ex['input'])==ex['output'],'Контрольный пример преобразования')
                    return t
                c.test('S10',examples,'Версионируемое преобразование и контрольные примеры')
            for case in s['applicability']:
                r=applicability(case['value'],case['sourceRange'],case['targetRange'],case['factor'],case['scope'],case['reachable'])
                r['checkId']='S09';r['object']=s['scenarioId'];c.rows.append(r)
            for node_id,overrides in s['evidenceOverrides'].items():
                if overrides.get('state','SUCCEEDED')!='SUCCEEDED':c.add('S11','FAIL','Изолированная имитация: источник ещё не готов',overrides)
                if 'runId' in overrides:c.add('S11','FAIL','Изолированная имитация: устаревший runId',overrides)
                if 'experimentId' in overrides or 'artifactDigest' in overrides:c.add('S12','FAIL','Изолированная имитация: чужой эксперимент или артефакт',overrides)
        if s['profile']=='scientific':c.add('S-scientific','UNKNOWN','Независимые данные, утверждённые допуски и неопределённость отсутствуют; научный допуск невозможен')
    else:
        config=s;chash=digest(s);save(folder/'configuration.json',s)
    # Unknown or rejected general admission always blocks control execution.
    general_ok=bool(general) and len(general)==len(set(n['modelId'] for n in s.get('nodes',[]))) and all(g['decision']=='ADMITTED' for g in general.values())
    pre=aggregate(c.rows)
    unsafe={'S02','S03','S04','S10','S11','S12'}
    safe_diagnostic=general_ok and order and not any(r['status']!='PASS' and r['checkId'] in unsafe for r in c.rows)
    execution=[];envelopes={};execution_seconds=0.0
    static_seconds=time.perf_counter()-start
    if not static_only and general_ok and (pre=='ADMITTED' or diagnostic and safe_diagnostic):
        try:
            execution_start=time.perf_counter()
            execution,envelopes=execute_graph(s,passports,registrations,order,folder,c)
            execution_seconds=time.perf_counter()-execution_start
            c.add('S13','PASS','Реальный контрольный расчёт; диагностическое выполнение не отменяет отказ',dict(diagnostic=pre!='ADMITTED',nodes=order))
            c.add('S11','PASS','Каждый вход использован только после SUCCEEDED в том же запуске',evidence=['outputs/'])
            c.add('S12','PASS','Происхождение связано с experimentId, runId и зарегистрированным artifactDigest',evidence=['outputs/'])
            def final():
                stats=[]
                for row in execution:
                    out=row['record'].get('output',envelopes[row['nodeId']]['output'])
                    require(row['record']['exitCode']==0 and row['record']['resultExists'],'Процесс завершился ошибкой или результат отсутствует')
                    require(isinstance(out,dict),'Результат должен быть JSON-объектом')
                    require(finite(out),'NaN/Infinity')
                    require(not isinstance(out,dict) or not out.get('error'),'Расчёт вернул error: '+str(out.get('error')))
                    if row['modelId']=='model_06':
                        validate(out,'urn:skif:cpp-output');m=image_csr(out['image_CSR']);stats.append(m)
                        require(s['finalCriteria']['allowZero'] or m['total']>0,'Нулевое изображение запрещено этим сценарием')
                return stats
            c.test('S14',final,'Конечный результат: структура, error JSON, CSR и критерий сценария',evidence=['outputs/'])
        except AssertionError as exc:c.add('S13','FAIL',str(exc))
        except (OSError,TimeoutError,subprocess.SubprocessError) as exc:c.add('S13','UNKNOWN',repr(exc),category='infrastructure_error')
        except Exception as exc:c.add('S13','UNKNOWN',repr(exc),category='validator_error')
    required=set(s.get('requiredChecks',[]))|set(load(ROOT/'profiles'/f'{s.get("profile","integration-demo")}.json')['scenarioChecks'])
    for code in sorted(required):
        if code not in [r['checkId'] for r in c.rows]:
            c.add(code,'UNKNOWN','Нет доказательства: расчёт заблокирован, запрошен static-only или правило не реализовано')
    decision=aggregate(c.rows)
    c.add('S15','PASS','Протокол сформирован; приоритет FAIL > UNKNOWN > PASS',decision,required=False)
    result=dict(validationId=folder.name,created=now(),method=METHOD,configurationHash=chash,profile=s.get('profile'),scenarioId=s.get('scenarioId'),decision=decision,staticOnly=static_only,diagnostic=diagnostic,checks=c.rows,generalDecisions=general,execution=execution,durationSeconds=time.perf_counter()-start,executionSeconds=execution_seconds,staticValidationSeconds=static_seconds,validationOverheadSeconds=time.perf_counter()-start-execution_seconds,folder=str(folder))
    from validator.reporting.report import render
    render(folder,result)
    return result
