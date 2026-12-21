"""Reuse the real HTTP/Docker bench. Each instance owns a fresh container and one runId."""
import importlib.util
import time
import uuid
from types import SimpleNamespace
from validator.core.evidence import PROJECT, load, save

spec = importlib.util.spec_from_file_location('skif_unity_bench', PROJECT/'scripts/model_05/validate.py')
legacy = importlib.util.module_from_spec(spec)
spec.loader.exec_module(legacy)


def bench(image, validation_id):
    return legacy.Bench(SimpleNamespace(image=image, validation_id=validation_id))


def general(image, validation_id):
    b = bench(image, validation_id)
    b.main()
    if not hasattr(b, 'image'):
        return b.report, b.folder
    bounds = []
    for label, angle, speed, complete in [('maximum',360,36,True),('above-angle-min',0.010000000707805157,36,True),('above-speed-min',45,1.401298464324817e-45,False)]:
        def test():
            with b.instance('boundary-'+label) as (call, folder, info, ready):
                req = b.request('boundary-'+label,angle,speed)
                save(folder/'request.json',req)
                code, state, _ = call('runs',req)
                legacy.require(code==202,'Допустимая граница должна приниматься')
                path='runs/'+req['runId']
                if complete:
                    state=b.wait(call,path,folder)
                    legacy.require(state['status']=='SUCCEEDED',str(state))
                    c,result,raw=call(path+'/result')
                    mc,meta,_=call(path+'/result/metadata')
                    (folder/'result.json').write_bytes(raw)
                    save(folder/'metadata.json',meta)
                    import hashlib
                    legacy.require(c==mc==200 and meta['sha256']==hashlib.sha256(raw).hexdigest(),'Целостность граничного результата')
                    legacy.require(abs(result['accumulatedRotationDeg']-angle)<=.01 and result['orientationErrorDeg']<=.01,'Допуск границы')
                else:
                    time.sleep(.1)
                    state=call(path+'/cancel',{})[1]
                    legacy.require(state['status']=='CANCELLED','Контролируемая отмена медленного расчёта')
                return dict(angleDeg=angle,speedDegPerSec=speed,status=state['status'],scope='completion' if complete else 'acceptance_and_cancel')
        key='B-'+label
        b.report['checks'][key]=dict(name=label)
        b.check(key,test)
    save(b.folder/'report.json',b.report)
    return b.report,b.folder


def execute(image, parameters, folder, experiment_id):
    # Instance helper retains every response, status history, logs, manifest and container identity.
    b=bench(image,'scenario-'+uuid.uuid4().hex)
    b.manifest=load(PROJECT/'models/model_05/Builds/ModelApi/model-api-build.json')
    import shutil
    shutil.copy2(PROJECT/'models/model_05/Builds/ModelApi/model-api-build.json',b.folder/'model-api-build.json')
    b.image=image
    with b.instance('unity') as (call, work, info, ready):
        rid=uuid.uuid4().hex
        req=dict(runId=rid,experimentId=experiment_id,parameters=parameters)
        save(work/'request.json',req)
        code,state,_=call('runs',req)
        legacy.require(code==202,'Unity не приняла запуск')
        state=b.wait(call,'runs/'+rid,work)
        result=b.validate_result(call,'runs/'+rid,work,req,state)
        record=dict(runId=rid,experimentId=experiment_id,state=state['status'],request=req,
                    output=result,metadata=load(work/'metadata.json'),evidence=str(work),artifactDigest=image)
    # Copy all primary evidence into the scenario report, retaining the original too.
    import shutil
    shutil.copytree(b.folder,folder)
    record['evidence']=str(folder/'unity')
    return record
