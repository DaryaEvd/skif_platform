#!/usr/bin/env python3
"""Exercise current Supervisor routing in an isolated experiment root."""
import json
from pathlib import Path
import time
import sys
import urllib.request
import urllib.error

out = Path('test-results/observability-audit') / (sys.argv[1] if len(sys.argv)>1 else 'supervisor-http')
out.mkdir(exist_ok=False)
index = 0
def call(path, body=None):
    global index
    index += 1
    req = urllib.request.Request('http://127.0.0.1:18090/api/experiments'+path,
        data=None if body is None else json.dumps(body).encode(),
        headers={'Content-Type':'application/json'})
    try:
        response=urllib.request.urlopen(req,timeout=10)
    except urllib.error.HTTPError as e:
        response=e
    raw=response.read()
    (out/f'{index:03}-response.json').write_bytes(raw)
    (out/f'{index:03}-request.json').write_text(json.dumps(dict(url=req.full_url,
        method=req.get_method(),body=body,httpStatus=response.code),indent=2))
    return response.code,json.loads(raw) if raw else None

code,example=call('/example/unity')
assert code==200
code,accepted=call('/start',example)
assert code==202
eid=accepted['experimentId']
for _ in range(100):
    _,status=call(f'/{eid}/status')
    if status['status'] in ('COMPLETED','FAILED','CANCELLED'):
        break
    time.sleep(.1)
call(f'/{eid}/models/1/publications')
example['models'][0]['modelPath']='model_05'
code,rejected=call('/start',example)
assert code==400
summary=dict(legacyPathStatus=status,correctedPathHttpStatus=code,correctedPathResponse=rejected)
(out/'summary.json').write_text(json.dumps(summary,indent=2))
print(json.dumps(summary,indent=2))
