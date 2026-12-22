#!/usr/bin/env python3
"""Observe the original Unity HTTP API; keep exact response bytes and client timing.

Usage: poll_phi.py BASE_URL OUTPUT_DIRECTORY [--no-poll]
Start a fresh model_05 container for each invocation. No model code is modified.
"""
import datetime as dt
import json
from pathlib import Path
import statistics
import sys
import time
import urllib.request
import urllib.error

base, destination = sys.argv[1:3]
out = Path(destination)
out.mkdir(parents=True, exist_ok=False)
records = []
rid = out.name
path = '/api/v1/runs/' + rid

def utc():
    return dt.datetime.now(dt.timezone.utc).isoformat()

def call(endpoint, body=None):
    index = len(records) + 1
    request = urllib.request.Request(base + endpoint,
        data=None if body is None else json.dumps(body).encode(),
        headers={'Content-Type': 'application/json'})
    sent, start = utc(), time.monotonic()
    try:
        response = urllib.request.urlopen(request, timeout=8)
    except urllib.error.HTTPError as error:
        response = error
    raw = response.read()
    received, elapsed = utc(), time.monotonic() - start
    (out / f'{index:04d}.json').write_bytes(raw)
    parsed = json.loads(raw)
    record = dict(index=index, runId=rid, sentAt=sent, receivedAt=received,
        durationSeconds=elapsed, method=request.get_method(), endpoint=endpoint,
        httpStatus=response.code, request=body, responseFile=f'{index:04d}.json',
        calculationStatus=parsed.get('status'), snapshot=parsed.get('snapshot'),
        lastPublicationSeq=parsed.get('lastPublicationSeq'))
    records.append(record)
    with (out / 'requests.jsonl').open('a') as stream:
        stream.write(json.dumps(record) + '\n')
    return parsed

ready = call('/api/v1/readiness')
assert ready['ready'] and ready['modelId'] == 'model_05'
request = dict(runId=rid, experimentId='observability-audit',
               parameters=dict(angleDeg=90, speedDegPerSec=4.5))
accepted = call('/api/v1/runs', request)
assert accepted['status'] == 'ACCEPTED'
poll = '--no-poll' not in sys.argv
states, publications, cursor = [], [], 0
if not poll:
    time.sleep(23)
deadline = time.monotonic() + 60
while time.monotonic() < deadline:
    state = call(path)
    states.append(state)
    if state['status'] in ('SUCCEEDED', 'FAILED', 'CANCELLED'):
        break
    page = call(path + f'/publications?after={cursor}&limit=1000')
    publications.extend((records[-1]['index'], item) for item in page['items'])
    cursor = page['nextAfter']
    if len(states) == 10:
        repeated = call('/api/v1/runs', request)
        assert repeated['startedAt'] == state['startedAt']
        assert repeated['snapshot']['modelElapsedSeconds'] >= state['snapshot']['modelElapsedSeconds']
    if len(states) == 2:
        call(path + '/result')
        call(path + '/state')  # Explicitly record that this proposed endpoint is absent.
    time.sleep(.15)
assert state['status'] == 'SUCCEEDED', state
result = call(path + '/result')
call(path + '/result/metadata')
page = call(path + f'/publications?after={cursor}&limit=1000')
publications.extend((records[-1]['index'], item) for item in page['items'])
logs = call(path + '/logs?after=0&limit=1000')
time.sleep(.3)
after = call(path)
repeat = call('/api/v1/runs', request)
assert after == state == repeat
assert sum('Relative Phi started' in i['message'] for i in logs['items']) == 1
assert sum('Calculation accepted' in i['message'] for i in logs['items']) == 1
running = [r for r in records if r['calculationStatus'] == 'RUNNING' and r['snapshot']]
finish = dt.datetime.fromisoformat(state['finishedAt'])
live = [(i, p) for i, p in publications
        if dt.datetime.fromisoformat(records[i-1]['receivedAt']) < finish
        and 0 < p['values']['accumulatedRotationDeg'] < 90]
if poll:
    assert len({r['snapshot']['accumulatedRotationDeg'] for r in running}) >= 5
    assert len({p['values']['accumulatedRotationDeg'] for _, p in live}) >= 5
    assert all(dt.datetime.fromisoformat(r['receivedAt']) < finish for r in running)
    assert len({r['runId'] for r in running}) == 1
    assert all(b['snapshot']['modelElapsedSeconds'] >= a['snapshot']['modelElapsedSeconds']
               and b['snapshot']['accumulatedRotationDeg'] >= a['snapshot']['accumulatedRotationDeg']
               for a, b in zip(running, running[1:]))
latency = sorted(r['durationSeconds'] for r in records if r['method'] == 'GET')
summary = dict(runId=rid, polled=poll, runningResponses=len(running),
    distinctLivePublicationAngles=len({p['values']['accumulatedRotationDeg'] for _, p in live}),
    finishedAt=state['finishedAt'], startedAt=state['startedAt'], result=result,
    latencyMedianSeconds=statistics.median(latency), latencyP95Seconds=latency[int(.95*(len(latency)-1))],
    latencyMaxSeconds=max(latency), stableAfterCompletion=True, oneStart=True)
(out / 'summary.json').write_text(json.dumps(summary, indent=2) + '\n')
print(json.dumps(summary, indent=2))
