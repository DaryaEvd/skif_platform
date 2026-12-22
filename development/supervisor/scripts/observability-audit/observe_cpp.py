#!/usr/bin/env python3
"""Record live stdout bytes, process status and file availability for existing XRD."""
import gzip
import hashlib
import json
from pathlib import Path
import re
import selectors
import subprocess
import sys
import time

root = Path(__file__).resolve().parents[2]
out = root / 'test-results/observability-audit' / (sys.argv[1] if len(sys.argv)>1 else 'cpp')
out.mkdir(exist_ok=False)
binary = root / json.loads((root/'validation/artifacts.json').read_text())['model_06']
manifest = json.loads((binary.parent/'build-manifest.json').read_text())
assert hashlib.sha256(binary.read_bytes()).hexdigest() == manifest['binaryDigest']
assert all(hashlib.sha256((root/'models/model_06/src'/p).read_bytes()).hexdigest() == h
           for p,h in manifest['source'].items())
(out/'build-manifest.json').write_bytes((binary.parent/'build-manifest.json').read_bytes())
request = json.loads((root/'validation_demo/input.json').read_text())
request['exposure_time'] = float(sys.argv[2]) if len(sys.argv)>2 else 2e-7
(out/'input.json').write_text(json.dumps(request, indent=2))
start = time.monotonic()
observations, tail, total = [], b'', 0
with (out/'stderr.log').open('wb') as err, gzip.open(out/'stdout.raw.gz','wb') as raw:
    p = subprocess.Popen([str(binary), 'input.json', 'output.json'], cwd=out,
                         stdout=subprocess.PIPE, stderr=err)
    selector = selectors.DefaultSelector()
    selector.register(p.stdout, selectors.EVENT_READ)
    last = -1
    try:
        while selector.get_map():
            if time.monotonic()-start > 30:
                raise TimeoutError('XRD diagnostic exceeded 30 seconds')
            for key, _ in selector.select(.1):
                chunk = key.fileobj.read1(65536)
                if not chunk:
                    selector.unregister(key.fileobj)
                    continue
                raw.write(chunk)
                total += len(chunk)
                tail = (tail+chunk)[-4096:]
            now = time.monotonic()-start
            if now-last >= .15:
                matches = re.findall(rb'\] ([0-9.]+)%',tail)
                observations.append(dict(clientElapsedSeconds=now, processAlive=p.poll() is None,
                    stdoutBytes=total, percent=float(matches[-1]) if matches else None,
                    outputExists=(out/'output.json').exists(), files=sorted(x.name for x in out.iterdir())))
                last = now
        code = p.wait(timeout=5)
    finally:
        if p.poll() is None:
            p.terminate()
            p.wait(timeout=5)
summary = dict(binary=str(binary.relative_to(root)), binaryDigest=manifest['binaryDigest'],
    sourceManifestMatches=True, exitCode=code, durationSeconds=time.monotonic()-start,
    stdoutBytes=total, observations=observations, outputExists=(out/'output.json').exists())
(out/'summary.json').write_text(json.dumps(summary, indent=2))
print(json.dumps(summary, indent=2))
