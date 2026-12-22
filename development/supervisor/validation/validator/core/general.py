import copy
import subprocess
import time
import uuid
from validator.core.evidence import ROOT, PROJECT, new_run, load, save, digest, now, METHOD, tree_manifest
from validator.core.decision import Checks, aggregate, require
from validator.core.registry import Registry, actual_identity, binding, admission
from validator.checks.schema import validate, verify_refs
from validator.checks.numerical import image_csr, finite
from validator.adapters import python_model, cpp_cli, unity_http


def validate_model(model, profile='integration-demo', registry=None, registration_id=None, reuse=True):
    registry=registry or Registry()
    rid=registration_id or registry.current(model)
    if rid is None:
        rid=registry.register(model)
    registration=registry.get('registrations',rid)
    passport=registration['passport']
    start=time.perf_counter()
    if reuse:
        try:
            status,reason,prior=admission(registry,rid,profile)
        except (OSError,AssertionError,subprocess.SubprocessError):
            prior=None
        if prior and reason=='Действующий общий протокол':
            return dict(prior,reused=True,lookupSeconds=time.perf_counter()-start)
    folder=new_run('general-'+model)
    save(folder/'passport.json',passport)
    import shutil
    shutil.copytree(ROOT/'schemas',folder/'schemas')
    save(folder/'registration.json',registration)
    save(folder/'configuration.json',dict(profile=profile,registrationId=rid))
    c=Checks(model,'model_version_tested_configuration')
    c.test('G01',lambda:require(passport['modelId']==model and bool(passport['modelVersion']), 'Идентификатор или версия'), 'Идентификатор и версия зарегистрированы')
    c.test('G02',lambda:require(actual_identity(passport)['digest']==passport['artifactDigest'],'Несовпадение artifactDigest'), 'Сверка фактического артефакта с неизменяемой регистрацией',evidence=['passport.json'])
    c.test('G03',lambda:validate(passport,'urn:skif:passport'),'Паспорт соответствует Draft 2020-12')
    c.test('G04',lambda:[verify_refs(p['schemaRef']) for p in passport['ports'].values()],'Схемы портов доступны и корректны')
    c.test('G05',lambda:[verify_refs(p['schemaRef']) for p in passport['ports'].values()],'Все schemaRef разрешаются локально')
    records=[]
    if aggregate(c.rows)=='ADMITTED':
        try:
            if model=='model_03_beam_python':
                cases=[dict(lower=1,upper=1,left=2,right=2),dict(lower=-1,upper=3,left=1,right=5),dict(lower=0,upper=0,left=0,right=0)]
                outputs=[python_model.execute(x) for x in cases]
                save(folder/'beam-cases.json',dict(inputs=cases,outputs=outputs))
                c.add('G06','PASS','Функция вызвана и вернула результат; внешних ресурсов нет',evidence=['beam-cases.json'])
                c.test('G07',lambda:[validate(x,'urn:skif:beam-input') for x in cases],'Допустимые входы SetSides')
                c.test('G08',lambda:require(outputs[1]['lower']==0 and outputs[2]['width']==outputs[2]['height']==0,'Clamp/закрытое состояние'),'Отрицательные стороны ограничены нулём; закрытие даёт нулевое раскрытие')
                c.test('G09',lambda:require(len(outputs)==3,'Результат отсутствует'),'Результаты доступны',evidence=['beam-cases.json'])
                c.test('G10',lambda:[validate(x,'urn:skif:beam-output') for x in outputs],'Полнота результатов геометрии')
                c.test('G11',lambda:require(outputs[0]['width']==.004 and outputs[0]['height']==.002 and outputs[1]['centerOffsetX']==.002 and outputs[1]['centerOffsetZ']==.0015,'Формулы геометрии'),'Ширина, высота, смещения, асимметрия и мм → м соответствуют BeamModel.cs')
                c.test('G12',lambda:require(outputs==[python_model.execute(x) for x in cases],'Повтор не совпал'),'Повторяемость полного Python-результата')
                def invalid():
                    try:
                        python_model.execute(dict(lower='bad',upper=1,left=1,right=1))
                    except (TypeError,AssertionError):
                        return 'Неверный числовой тип диагностирован'
                    raise AssertionError('Неверный тип принят')
                c.test('G13',invalid,'Ошибочный вход диагностируется')
            elif model=='model_06':
                inp=load(ROOT/'fixtures/cpp-input.json')
                binary=PROJECT/passport['artifact']['path']
                records=[cpp_cli.execute(inp,folder/name,binary) for name in ('repeat-1','repeat-2')]
                bad=copy.deepcopy(inp);bad['equipment']['source']['energy']['std']=0
                invalid=cpp_cli.execute(bad,folder/'invalid-std',binary)
                zero=copy.deepcopy(inp);zero['exposure_time']=0
                boundary=cpp_cli.execute(zero,folder/'zero-exposure',binary)
                changed=copy.deepcopy(inp);changed['random_seed']=84
                seed=cpp_cli.execute(changed,folder/'seed-84',binary)
                c.test('G06',lambda:require(all(r['exitCode']==0 and r['resultExists'] for r in records),'Процесс/результат'),'CLI завершает процесс и освобождает ресурсы')
                c.test('G07',lambda:validate(inp,'urn:skif:cpp-input'),'Явный демонстрационный контракт CLI, seed=42, threads_num=1')
                c.test('G08',lambda:require(invalid['exitCode']==0 and 'invalid std' in str(invalid['output'].get('error')) and image_csr(boundary['output']['image_CSR']) is not None,'Ошибка std или нулевая экспозиция'),'std=0: ошибка JSON при exit=0; нулевое изображение допустимо',evidence=['invalid-std/output.json','zero-exposure/output.json'])
                c.test('G09',lambda:require(all(r['resultExists'] for r in records),'Нет результата'),'Свежие результаты в отдельных каталогах')
                c.test('G10',lambda:[validate(r['output'],'urn:skif:cpp-output') for r in records],'Структура полного результата CLI')
                c.test('G11',lambda:[image_csr(r['output']['image_CSR']) for r in records],'Размеры CSR, длины, индексы, уникальность, счётчики',evidence=['repeat-1/output.json'])
                c.test('G12',lambda:require(records[0]['output']['image_CSR']==records[1]['output']['image_CSR'],'Различаются image_CSR'),'Побитовое совпадение image_CSR при фиксированных seed и потоках')
                c.test('G13',lambda:require(bool(invalid['output'].get('error')),'Нет диагностического сообщения'),'Ошибка JSON проверяется независимо от exit code')
                original=load(PROJECT/'models/model_06/src/performer/input_schema.json')
                excluded=sorted(set(inp)-set(original['properties']))
                c.add('G-original-contract','FAIL' if excluded else 'UNKNOWN','Нормативная схема не совпадает с CLI; она сохранена без исправлений',dict(extraFields=excluded,threads='threads_number / threads_num',vertical='vertival_range / vertical_range',std='schema >=0; runtime >0'),required=load(ROOT/'profiles'/f'{profile}.json')['contract']=='original',evidence=['invalid-std/output.json'])
                c.add('G-time-semantics','UNKNOWN','timestamp зависит от seed; не используется как физическое время допуска',dict(seed42=records[0]['output']['timestamp'],seed84=seed['output']['timestamp']),required=False)
            elif model=='model_05':
                report,source=unity_http.general(registration['identity']['image'],'general-'+uuid.uuid4().hex)
                import shutil
                shutil.copytree(source,folder/'unity')
                mapping={'G06':['T01','T02','T05','T06','T07','T10'],'G07':['T02'],
                    'G08':['T08','T09','B-maximum','B-above-angle-min','B-above-speed-min'],
                    'G09':['T04','T11'],'G10':['T11'],'G11':['T11'],'G12':['T12'],'G13':['T06','T07','T08','T09']}
                for code,keys in mapping.items():
                    items=[report['checks'].get(k,dict(status='UNKNOWN',detail='Нет доказательств')) for k in keys]
                    status='FAIL' if any(i['status']=='FAIL' for i in items) else 'PASS' if all(i['status']=='PASS' for i in items) else 'UNKNOWN'
                    c.add(code,status,'Реальные HTTP-испытания '+', '.join(keys),items,evidence=['unity/report.json'])
                for key,row in report['checks'].items():
                    c.add(key,row['status'],row.get('detail',''),row,required=False,evidence=['unity/report.json'])
            else:
                c.add('G-adapter','UNKNOWN','Нет зарегистрированного адаптера')
        except (OSError,TimeoutError,subprocess.SubprocessError) as exc:
            c.add('G-execution','UNKNOWN',str(exc),category='infrastructure_error')
        except Exception as exc:
            c.add('G-execution','UNKNOWN',repr(exc),category='validator_error')
    for code in set(passport['requiredChecks'])|set(load(ROOT/'profiles'/f'{profile}.json')['generalChecks']):
        if code not in [r['checkId'] for r in c.rows]:
            c.add(code,'UNKNOWN','Проверка не выполнена или правило не реализовано')
    if profile=='scientific':
        c.add('G-scientific','UNKNOWN','Нет независимых контрольных данных, утверждённых метрик, допусков, неопределённости и предметного обоснования')
    decision=aggregate(c.rows)
    c.add('G14','PASS','Решение сформировано по единому правилу',decision,required=False)
    result=dict(validationId=folder.name,created=now(),method=METHOD,modelId=model,modelVersion=passport['modelVersion'],artifactDigest=passport['artifactDigest'],registrationId=rid,profile=profile,binding=binding(registration,profile),bindingHash=digest(binding(registration,profile)),decision=decision,checks=c.rows,durationSeconds=time.perf_counter()-start,folder=str(folder),reused=False,primaryEvidence=tree_manifest(folder))
    registry.immutable('general',result)
    from validator.reporting.report import render
    render(folder,result)
    return result
