#!/usr/bin/env python3
"""Two real Supervisor-only runs. Save raw REST evidence before asserting live observations."""
import datetime as dt
import json
import pathlib
import subprocess
import sys
import time
import urllib.request
import urllib.error

base=sys.argv[1].rstrip('/')
out=pathlib.Path(sys.argv[2]).resolve()
out.mkdir(parents=True,exist_ok=False)
sequence=0

def now(): return dt.datetime.now(dt.timezone.utc).isoformat()
def call(method,path,data=None,expected=200):
    global sequence
    sequence+=1
    sent=now()
    request=urllib.request.Request(base+path,method=method,headers={'Content-Type':'application/json'},data=None if data is None else json.dumps(data).encode())
    try:
        with urllib.request.urlopen(request,timeout=30) as r: code,raw=r.status,r.read()
    except urllib.error.HTTPError as e:
        code,raw=e.code,e.read()
    received=now()
    filename=f'{sequence:05d}.json'
    (out/filename).write_bytes(raw)
    with (out/'requests.jsonl').open('a') as f:
        f.write(json.dumps(dict(number=sequence,sentAt=sent,receivedAt=received,method=method,url=base+path,request=data,httpStatus=code,responseFile=filename))+'\n')
    assert code==expected,(path,code,raw[:1000])
    try: return json.loads(raw),received
    except ValueError: return raw,received

def docker(*args): return subprocess.check_output(['docker',*args],text=True).strip()

example,_=call('GET','/api/experiments/example/unity')
example['models'][0]['parameters']={'angleDeg':90,'speedDegPerSec':4.5}
# Prove selection by ID: no caller-selected technology or artifact required.
for key in ('modelPath','language','version'): example['models'][0].pop(key,None)
unknown=json.loads(json.dumps(example));unknown['models'][0]['modelId']='unknown-model'
call('POST','/api/experiments/start',unknown,400)
rows=[];summaries=[]
for repeat in (1,2):
    response,_=call('POST','/api/experiments/start',example,202)
    eid=response['experimentId'];prefix=f'/api/experiments/{eid}';run_id=f'exp-{eid}-model-1'
    cursor=0;publications=[];live_states=[];live_pubs=[];container=None
    deadline=time.monotonic()+180
    while time.monotonic()<deadline:
        status,_=call('GET',prefix+'/status')
        state,received=call('GET',prefix+'/models/1/state')
        assert state['runId']==run_id and state['experimentId']==eid and state['modelId']=='model_05'
        page,_=call('GET',prefix+f'/models/1/publications/page?after={cursor}&limit=7')
        assert page['runId']==run_id
        for item in page['items']:
            assert item['seq']==cursor+1,(cursor,item)
            cursor=item['seq'];publications.append(item)
        assert page['nextAfter']==cursor
        # Subsequent live status proves these responses were available before completion.
        following,_=call('GET',prefix+'/models/1/state')
        if state['status']==following['status']=='RUNNING' and state['stateAvailable']:
            live_states.append(state)
            live_pubs.extend(page['items'])
            rows.append(dict(experimentId=eid,receivedAt=received,status=state['status'],modelTime=state['modelElapsedSeconds'],realTime=state['realElapsedSeconds'],phi=state['accumulatedRotationDeg'],remaining=state['remainingAngleDeg'],lastPublication=state['lastPublicationSeq']))
            if container is None:
                ids=docker('ps','-q','--filter',f'label=skif.supervisor.experiment={eid}').splitlines()
                assert len(ids)==1,ids
                container=json.loads(docker('inspect',ids[0]))[0]
                (out/f'container-{eid}.json').write_text(json.dumps(container,indent=2))
        if status['status'] in ('COMPLETED','FAILED','CANCELLED'):
            assert status['status']=='COMPLETED',status
            if not page['hasMore']:break
        time.sleep(.15)
    else: raise AssertionError('Experiment observation timeout')
    assert container and container['State']['Running']
    angles={s['accumulatedRotationDeg'] for s in live_states if .01<s['accumulatedRotationDeg']<89.99}
    pub_angles={p['values']['accumulatedRotationDeg'] for p in live_pubs if .01<p['values']['accumulatedRotationDeg']<89.99}
    assert len(angles)>=5 and len(pub_angles)>=5,(len(angles),len(pub_angles))
    assert not docker('ps','-aq','--filter',f'label=skif.supervisor.experiment={eid}')
    final,_=call('GET',prefix+'/models/1/state')
    assert final['status']=='SUCCEEDED' and final['lastPublicationSeq']==cursor
    result,_=call('GET',prefix+'/models/1/result')
    assert abs(result['accumulatedRotationDeg']-90)<=.01
    assert final['accumulatedRotationDeg']==result['accumulatedRotationDeg']
    call('GET',prefix+'/results');call('GET',prefix+'/models/1/logs');call('GET',prefix+'/configuration')
    raw,_=call('GET',prefix+'/models/1/publications')
    saved=[json.loads(line) for line in raw.splitlines()]
    assert saved==publications
    summaries.append(dict(experimentId=eid,runId=run_id,containerId=container['Id'],imageId=container['Image'],liveStates=len(live_states),distinctLiveAngles=len(angles),distinctLivePublicationAngles=len(pub_angles),publications=len(publications),final=final,result=result))
    print(json.dumps(summaries[-1]),flush=True)
assert summaries[0]['experimentId']!=summaries[1]['experimentId']
first,_=call('GET',f"/api/experiments/{summaries[0]['experimentId']}/models/1/state")
assert first==summaries[0]['final'],'Second run changed first run state'
(out/'summary.json').write_text(json.dumps(summaries,indent=2))
(out/'timeline.json').write_text(json.dumps(rows,indent=2))
(out/'PASS').write_text('Two real model_05 runs through Supervisor: live state, publications, results, cleanup, isolation PASS\n')
