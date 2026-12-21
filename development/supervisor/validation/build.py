#!/usr/bin/env python3
"""Build an isolated, identified copy; never rewrite original physics sources."""
import concurrent.futures
import hashlib
import json
import pathlib
import shutil
import subprocess
import uuid

root = pathlib.Path(__file__).resolve().parent
project = root.parent
out = root/'build'/uuid.uuid4().hex
out.mkdir(parents=True)
shutil.copytree(project/'models/model_06/src', out/'src')
manifest = dict(sourceTree='models/model_06/src', source={}, prepared={}, patches=[], commands=[])
for path in sorted((out/'src').rglob('*')):
    if not path.is_file():
        continue
    rel = str(path.relative_to(out/'src'))
    manifest['source'][rel] = hashlib.sha256(path.read_bytes()).hexdigest()
    if path.suffix in ('.cpp', '.h'):
        before = path.read_text()
        after = before.replace('math/math.h','XRDmath.h').replace('phys/phys.h','XRDphys.h')
        if rel in ('detector/Pilatus3R1M/pilatus.cpp','tracer/tracer.cpp'):
            import re
            for a,b in [('pos','pos_'),('dir','dir_'),('energy','en_')]:
                after = re.sub(r'photon\.'+a+r'\b','photon.'+b,after)
        if rel == 'detector/Pilatus3R1M/pilatus.h':
            after = after.replace('phys::Rate MAXIMUM_FRAME_RATE = 5_Hz','double MAXIMUM_FRAME_RATE = 5.0')
        path.write_text(after)
        if before != after:
            manifest['patches'].append(rel)
    manifest['prepared'][rel] = hashlib.sha256(path.read_bytes()).hexdigest()
include = project/'models/model_06/include'
manifest['includes'] = {str(p.relative_to(include)):hashlib.sha256(p.read_bytes()).hexdigest() for p in include.rglob('*') if p.is_file()}
def compile_one(path):
    obj = out/(str(path.relative_to(out)).replace('/','_')+'.o')
    cmd = ['g++','-std=c++20','-pthread','-O0','-include','bits/stdc++.h','-I'+str(include)]
    cmd += ['-I'+str(out/'src'/d) for d in ['', 'math','phys','sample','sample/geometry/CSG/primitives','sample/geometry','sample/material']]
    cmd += ['-c',str(path),'-o',str(obj)]
    subprocess.run(cmd,check=True,capture_output=True)
    return cmd
with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
    manifest['commands'] = list(pool.map(compile_one,sorted((out/'src').rglob('*.cpp'))))
cmd = ['g++','-pthread',*[str(p) for p in sorted(out.glob('*.o'))],'-o',str(out/'xrd')]
subprocess.run(cmd,check=True)
manifest['commands'].append(cmd)
manifest['compiler'] = subprocess.check_output(['g++','--version']).decode()
manifest['binaryDigest'] = hashlib.sha256((out/'xrd').read_bytes()).hexdigest()
(out/'build-manifest.json').write_text(json.dumps(manifest,indent=2))
(root/'artifacts.json').write_text(json.dumps({'model_06':str((out/'xrd').relative_to(project))},indent=2))
print(out)
