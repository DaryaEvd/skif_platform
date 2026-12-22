#!/usr/bin/env python3
"""Real Docker/HTTP acceptance tests; no mocks, Python standard library only."""
import argparse
import contextlib
import datetime
import hashlib
import itertools
import json
import math
from pathlib import Path
import shutil
import subprocess
import time
import urllib.error
import urllib.request
import uuid

ROOT = Path(__file__).resolve().parents[2]
NAMES = ['Readiness', '45 degree run', 'Intermediate state', 'Early result',
         'Idempotent request', 'Conflicting request', 'Busy instance',
         'Invalid angle', 'Invalid speed', 'Cancellation', 'Result and metadata', 'Repeatability']

def save(path, value):
    path.write_text(json.dumps(value, indent=2, ensure_ascii=False) + '\n')

def docker(*args):
    return subprocess.check_output(['docker', *args], stderr=subprocess.STDOUT, timeout=180).decode().strip()

def require(value, message):
    if not value:
        raise AssertionError(message)

def quat(q):
    v = [q[k] for k in ('x', 'y', 'z', 'w')]
    require(all(math.isfinite(x) for x in v), 'finite quaternion')
    n = math.sqrt(sum(x*x for x in v))
    require(abs(n-1) < 1e-5, 'unit quaternion')
    return [x/n for x in v]

def mul(a,b):
    x,y,z,w=a; X,Y,Z,W=b
    return [w*X+x*W+y*Z-z*Y,w*Y-x*Z+y*W+z*X,w*Z+x*Y-y*X+z*W,w*W-x*X-y*Y-z*Z]

def qerror(a,b):
    # chord distance is stable near equality, and identifies q with -q.
    d = min(math.sqrt(sum((x-y)**2 for x,y in zip(a,b))), math.sqrt(sum((x+y)**2 for x,y in zip(a,b))))
    return math.degrees(4*math.asin(min(1,d/2)))

class Bench:
    def __init__(self,args):
        self.args=args
        self.folder=(ROOT/'validation-results/model_05'/args.validation_id).resolve()
        self.folder.mkdir(parents=True,exist_ok=False)
        self.report=dict(validatorSha256=hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),validationId=args.validation_id,created=datetime.datetime.now(datetime.timezone.utc).isoformat(),
                         checks={f'T{i:02}':dict(name=n,status='UNKNOWN',category='missing_evidence',detail='Not executed') for i,n in enumerate(NAMES,1)},runs=[])
        self.results=[]
    def check(self,key,fn):
        row=self.report['checks'][key]
        try:
            detail=fn()
            row.update(status='PASS',category='verified',detail=detail or {
                'T01':'HTTP 200: modelId=model_05, ready=true',
                'T02':'Запрошено 45° при 15°/с: HTTP 202, затем SUCCEEDED',
                'T03':'HTTP 200: RUNNING, промежуточный угол строго между 0° и 45°',
                'T04':'До завершения результата нет: HTTP 409 RESULT_NOT_READY',
                'T06':'Повтор runId с углом 46°: HTTP 409 RUN_ID_CONFLICT',
                'T07':'Другой runId в занятом экземпляре: HTTP 409 CONTAINER_ALREADY_USED',
                'T08':'Углы -1, 0, 0.01, 361, строка и null: HTTP 422 INVALID_PARAMETERS; экземпляр остаётся готовым. Диапазон (0.01; 360]',
                'T09':'Скорости -1, 0, 37, строка и null: HTTP 422 INVALID_PARAMETERS; диапазон (0; 36]',
                'T10':'Движение реально началось, затем CANCELLED; ориентация остановлена, результат недоступен'
            }.get(key,'См. первичные HTTP-ответы и критерий проверки'))
        except AssertionError as e:
            row.update(status='FAIL',category='contract_violation',detail=str(e))
        except Exception as e:
            row.update(status='UNKNOWN',category='infrastructure_error',detail=repr(e))
    @contextlib.contextmanager
    def instance(self,label):
        folder=self.folder/label; folder.mkdir()
        runs=folder/'runs'; runs.mkdir()
        name='skif-model-05-test-'+uuid.uuid4().hex[:12]
        started=time.monotonic(); cid=None
        info=dict(label=label,containerName=name,modelVersion='content-'+self.image.removeprefix('sha256:')[:16],unityVersion=self.manifest['unityVersion'],buildId=self.manifest['buildId'],imageId=self.image)
        self.report['runs'].append(info)
        try:
            cid=docker('run','-d','--name',name,'--label','skif.model=model_05','-p','127.0.0.1::8080',
                       '-e','MODEL_SERVER_MODE=1','-e','PORT=8080','-e','RUNS_ROOT=/runs',
                       '--mount',f'type=bind,src={runs},dst=/runs',self.image)
            info['containerId']=cid
            docker('cp',cid+':/app/model-api-build.json',str(folder/'model-api-build.json'))
            if (folder/'model-api-build.json').read_bytes()!=(self.folder/'model-api-build.json').read_bytes():
                raise RuntimeError('Image does not contain verified current build')
            inspect=json.loads(docker('inspect',cid))[0]; save(folder/'container.json',inspect)
            port=inspect['NetworkSettings']['Ports']['8080/tcp'][0]['HostPort']
            base=f'http://127.0.0.1:{port}/api/v1/'
            seq=itertools.count(1)
            def call(path,body=None):
                index=next(seq); t=time.monotonic()
                req=urllib.request.Request(base+path,data=None if body is None else json.dumps(body).encode(),headers={'Content-Type':'application/json'})
                try: response=urllib.request.urlopen(req,timeout=8)
                except urllib.error.HTTPError as e: response=e
                raw=response.read(); code=response.code
                (folder/f'{index:04}-response.bin').write_bytes(raw)
                save(folder/f'{index:04}-http.json',dict(url=base+path,method=req.get_method(),request=body,status=code,headers=dict(response.headers),durationSeconds=time.monotonic()-t))
                parsed=json.loads(raw)
                if isinstance(parsed,dict) and 'status' in parsed and 'runId' in parsed:
                    with (folder/'status-history.jsonl').open('a') as history:
                        history.write(json.dumps(dict(httpSequence=index,state=parsed))+'\n')
                return code,parsed,raw
            deadline=time.monotonic()+60
            while True:
                try:
                    ready=call('readiness')
                    if ready[0]==200: break
                except (OSError,ValueError): pass
                if time.monotonic()>deadline: raise TimeoutError('Container readiness timeout')
                time.sleep(.25)
            yield call,folder,info,ready
        finally:
            info['durationSeconds']=time.monotonic()-started
            if cid:
                try:
                    docker('stop','--time','5',cid)
                    (folder/'container.log').write_text(docker('logs',cid))
                    save(folder/'container-final.json',json.loads(docker('inspect',cid))[0])
                finally: docker('rm',cid)
            save(folder/'run-info.json',info)
    def request(self,rid,angle=45,speed=15):
        return dict(runId=rid,experimentId=self.args.validation_id,parameters=dict(angleDeg=angle,speedDegPerSec=speed))
    def wait(self,call,path,folder):
        history=[]; end=time.monotonic()+60
        while time.monotonic()<end:
            code,state,_=call(path); history.append(state); save(folder/'status-history.json',history)
            require(code==200 and state['runId']==path.split('/')[1], 'status identity/HTTP')
            if state['status'] in ('SUCCEEDED','FAILED','CANCELLED'): return state
            time.sleep(.1)
        raise TimeoutError('No terminal state within 60 seconds')
    def validate_result(self,call,path,folder,req,state):
        require(state['status']=='SUCCEEDED' and state['resultAvailable'], 'terminal success/resultAvailable')
        mc,meta,_=call(path+'/result/metadata'); rc,result,raw=call(path+'/result')
        save(folder/'metadata.json',meta); (folder/'result.json').write_bytes(raw)
        require(mc==rc==200,'result HTTP status')
        require(meta['runId']==state['runId']==req['runId'],'runId correlation')
        require(meta['downloadUrl']=='/api/v1/'+path+'/result','download URL correlation')
        require(meta['sizeBytes']==len(raw) and meta['sha256']==hashlib.sha256(raw).hexdigest(),'raw result size/SHA256')
        require(meta['schema']=='unity-phi-result/v1','schema')
        require(meta['units']==dict(angles='degree',speed='degree per model second',time='second',orientation='local quaternion x,y,z,w'),'units')
        keys=['angleDeg','speedDegPerSec','accumulatedRotationDeg','remainingAngleDeg','toleranceDeg','orientationErrorDeg','modelElapsedSeconds','realElapsedSeconds']
        require(all(type(result[k]) in (int,float) and math.isfinite(result[k]) for k in keys),'finite numerical fields')
        require(all(result[k]==v for k,v in req['parameters'].items()),'input echo')
        tol=result['toleranceDeg']; require(tol==.01,'tolerance')
        a=result['accumulatedRotationDeg']; require(a>0 and abs(a-result['angleDeg'])<=tol,'measured angle')
        require(abs(result['remainingAngleDeg']-(result['angleDeg']-a))<1e-7,'remaining angle')
        qi=quat(result['initialLocalOrientation']); qf=quat(result['finalLocalOrientation'])
        d=mul([-qi[0],-qi[1],-qi[2],qi[3]],qf)
        if d[3]<0: d=[-x for x in d]
        measured=math.degrees(2*math.atan2(d[0],d[3]))
        require(abs(measured-a)<tol and abs(d[1])+abs(d[2])<1e-5,'independent quaternion delta measurement')
        expected=mul(qi,[math.sin(math.radians(result['angleDeg'])/2),0,0,math.cos(math.radians(result['angleDeg'])/2)])
        require(qerror(expected,qf)<=tol and 0<=result['orientationErrorDeg']<=tol,'final orientation')
        require(result['modelElapsedSeconds']>0 and result['realElapsedSeconds']>0,'elapsed times')
        for suffix in ('publications','logs'):
            items=[]; after=0
            while True:
                code,page,_=call(path+'/'+suffix+f'?after={after}&limit=1000')
                require(code==200 and page['runId']==req['runId'] and page['closed'],'publication/log identity and completion')
                items.extend(page['items'])
                if not page['hasMore']: break
                require(page['nextAfter']>after,'pagination progress'); after=page['nextAfter']
            require(bool(items),'nonempty '+suffix); save(folder/(suffix+'.json'),items)
            require([v['seq'] for v in items]==list(range(1,len(items)+1)),'sequence continuity')
        return result
    def nominal(self,index):
        with self.instance('nominal-'+str(index)) as (call,folder,info,ready):
            rid='phi-validation-'+f'{index:03}'; req=self.request(rid); info['runId']=rid; save(folder/'request.json',req)
            if index==1:
                self.check('T01',lambda:require(ready[0]==200 and ready[1]['ready'] is True and ready[1]['modelId']=='model_05','readiness identity'))
            code,state,_=call('runs',req); path='runs/'+rid
            require(code==202 and state['runId']==rid,'acceptance')
            if index==1:
                self.check('T02',lambda: require(code==202,'POST returns 202'))
                time.sleep(.3)
                def intermediate():
                    c,s,_=call(path)
                    require(c==200 and s['status']=='RUNNING' and 0<s['snapshot']['accumulatedRotationDeg']<45,'observable movement')
                self.check('T03',intermediate)
                def early():
                    c,s,_=call(path+'/result'); require(c==409 and s['error']['code']=='RESULT_NOT_READY','early result unavailable')
                self.check('T04',early)
                def idempotent():
                    before=call(path)[1]
                    c,after,_=call('runs',req)
                    require(c==200 and before['runId']==after['runId']==rid,'idempotent runId')
                    require(before['acceptedAt']==after['acceptedAt'] and before['startedAt']==after['startedAt'],'no second acceptance/start')
                    require(after['snapshot']['modelElapsedSeconds']>=before['snapshot']['modelElapsedSeconds'],'no clock reset')
                    require(after['snapshot']['accumulatedRotationDeg']>=before['snapshot']['accumulatedRotationDeg'],'no movement reset')
                    save(folder/'idempotence.json',dict(before=before,after=after))
                    return 'Сохранены runId и времена принятия/старта; угол и модельные часы не сброшены'
                self.check('T05',idempotent)
                def conflict():
                    c,s,_=call('runs',self.request(rid,46)); require(c==409 and s['error']['code']=='RUN_ID_CONFLICT','conflict 409')
                self.check('T06',conflict)
                def busy():
                    c,s,_=call('runs',self.request(rid+'-other')); require(c==409 and s['error']['code']=='CONTAINER_ALREADY_USED','busy 409')
                self.check('T07',busy)
            state=self.wait(call,path,folder)
            if index==1: self.check('T02',lambda:require(state['status']=='SUCCEEDED','45 degree run reaches SUCCEEDED'))
            require(state['status']=='SUCCEEDED', '45 degree run did not succeed: '+str(state))
            result=self.validate_result(call,path,folder,req,state)
            if index==1 and self.report['checks']['T05']['status']=='PASS':
                def final_idempotence():
                    logs=json.loads((folder/'logs.json').read_text())
                    publications=json.loads((folder/'publications.json').read_text())
                    require(sum('Calculation accepted' in x['message'] for x in logs)==1,'exactly one acceptance event')
                    require(sum('Relative Phi started' in x['message'] for x in logs)==1,'exactly one start event')
                    values=[x['values'] for x in publications]
                    require(all(b['modelElapsedSeconds']>=a['modelElapsedSeconds'] and b['accumulatedRotationDeg']>=a['accumulatedRotationDeg'] for a,b in zip(values,values[1:])),'continuous publication history')
                    c,repeated,_=call('runs',req)
                    require(c==200 and repeated['status']=='SUCCEEDED' and repeated['startedAt']==state['startedAt'],'no restart after completion')
                    return 'В логах одно принятие и один старт; публикации монотонны; повтор после завершения не запускает движение'
                self.check('T05',final_idempotence)
            require(qerror(quat(result['initialLocalOrientation']),quat(ready[1]['sceneInitialLocalOrientation']))<1e-5, 'initial scene orientation preserved')
            used=call('readiness')
            require(used[0]==503 and used[1]['reason']=='CONTAINER_ALREADY_USED', 'one run per instance even after completion')
            self.results.append(result)
            if index==1: self.check('T11',lambda:'Проверены runId, SHA-256 исходных байтов, кватернионы, полнота результата, публикации и логи')
    def invalid(self):
        with self.instance('invalid') as (call,folder,info,ready):
            def cases(field,values):
                for i,value in enumerate(values):
                    req=self.request('invalid-'+field+'-'+str(i)); req['parameters'][field]=value
                    c,s,_=call('runs',req)
                    require(c==422 and s['error']['code']=='INVALID_PARAMETERS',f'{field}={value!r} rejected')
                require(call('readiness')[0]==200,'invalid request must not consume instance')
            self.check('T08',lambda:cases('angleDeg',[-1,0,.01,361,'45',None]))
            self.check('T09',lambda:cases('speedDegPerSec',[-1,0,37,'15',None]))
    def cancel(self):
        with self.instance('cancel') as (call,folder,info,ready):
            rid='phi-cancel'; req=self.request(rid,180,3); info['runId']=rid; save(folder/'request.json',req)
            require(call('runs',req)[0]==202,'cancel scenario acceptance'); path='runs/'+rid
            time.sleep(.5); before=call(path)[1]
            require(before['status']=='RUNNING' and before['snapshot']['accumulatedRotationDeg']>0,'cancelling real motion')
            c,state,_=call(path+'/cancel',{}); time.sleep(.3); after=call(path)[1]
            require(c==200 and state['status']==after['status']=='CANCELLED','cancel terminal')
            require(state['snapshot']['localOrientation']==after['snapshot']['localOrientation'],'motion stopped')
            current=call('readiness')[1]['currentLocalOrientation']
            require(qerror(quat(current),quat(state['snapshot']['localOrientation']))<1e-5,'actual scene remains stopped')
            require(call(path+'/result')[0]==409 and not after['resultAvailable'],'cancelled result unavailable')
            for suffix in ('logs','publications'): save(folder/(suffix+'.json'),call(path+'/'+suffix)[1])
            save(folder/'status-history.json',[before,state,after])
    def repeat(self):
        require(len(self.results)>=3,'three independent successes required')
        angles=[r['accumulatedRotationDeg'] for r in self.results]
        model=[r['modelElapsedSeconds'] for r in self.results]
        real=[r['realElapsedSeconds'] for r in self.results]
        maxq=max(qerror(quat(a['finalLocalOrientation']),quat(b['finalLocalOrientation'])) for a,b in itertools.combinations(self.results,2))
        stats=dict(accumulatedRotationDeg=angles,angleSpreadDeg=max(angles)-min(angles),maxQuaternionDistanceDeg=maxq,
                   modelElapsedSeconds=model,modelTimeSpreadSeconds=max(model)-min(model),realElapsedSeconds=real,
                   expectedMotionSeconds=3,modelTimeNote='Variable Time.deltaTime and final completion frame; deterministic model time is not promised')
        self.report['repeatability']=stats
        require(stats['angleSpreadDeg']<=.01 and maxq<=.01,'repeat angle/orientation within model tolerance')
        return stats
    def main(self):
        started=time.monotonic()
        try:
            subprocess.run(['python3',str(ROOT/'scripts/model_05/verify-build.py')],check=True,capture_output=True)
            manifest=ROOT/'models/model_05/Builds/ModelApi/model-api-build.json'
            self.manifest=json.loads(manifest.read_text()); shutil.copy2(manifest,self.folder/manifest.name)
            self.report['manifestSha256']=hashlib.sha256(manifest.read_bytes()).hexdigest()
            self.image=docker('image','inspect','--format','{{.Id}}',self.args.image)
            self.report['imageId']=self.image; save(self.folder/'image.json',json.loads(docker('image','inspect',self.image)))
            for i in range(1,4):
                try: self.nominal(i)
                except AssertionError as e:
                    if i==1:
                        if self.report['checks']['T02']['status']=='UNKNOWN':
                            self.report['checks']['T02'].update(status='FAIL',category='contract_violation',detail=str(e))
                        self.report['checks']['T11'].update(status='FAIL',category='contract_violation',detail=str(e))
                    self.report.setdefault('errors',[]).append(dict(stage=f'nominal-{i}',category='contract_violation',detail=str(e)))
                except Exception as e: self.report.setdefault('errors',[]).append(dict(stage=f'nominal-{i}',category='infrastructure_error',detail=repr(e)))
            try: self.invalid()
            except Exception as e: self.report.setdefault('errors',[]).append(dict(stage='invalid',category='infrastructure_error',detail=repr(e)))
            self.check('T10',self.cancel)
            if len(self.results)==3: self.check('T12',self.repeat)
        except Exception as e: self.report['infrastructureError']=repr(e)
        finally:
            self.report['durationSeconds']=time.monotonic()-started
            save(self.folder/'report.json',self.report)
            rows=['# model_05 integration validation', '', '| Test | Status | Evidence / reason |', '|---|---|---|']
            for key,row in self.report['checks'].items(): rows.append(f"| {key}: {row['name']} | {row['status']} | {row['detail']} |")
            rows+=['','```json',json.dumps({k:v for k,v in self.report.items() if k!='checks'},indent=2,ensure_ascii=False),'```']
            (self.folder/'report.md').write_text('\n'.join(rows)+'\n')
            print(self.folder)
            for key,row in self.report['checks'].items(): print(key,row['status'],row['detail'])
        return 0 if all(r['status']=='PASS' for r in self.report['checks'].values()) else 1

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--image',default='skif-model-05:local')
    parser.add_argument('--validation-id',default=datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%SZ')+'-'+uuid.uuid4().hex[:8])
    raise SystemExit(Bench(parser.parse_args()).main())
