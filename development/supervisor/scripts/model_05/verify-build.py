#!/usr/bin/env python3
"""Reject stale, incomplete or modified model_05 artifacts (stdlib only)."""
import hashlib, json, pathlib, sys
ROOT = pathlib.Path(__file__).resolve().parents[2]
PROJECT = ROOT / 'models/model_05'
BUILD = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else PROJECT / 'Builds/ModelApi'
def require(condition, message):
    if not condition:
        raise ValueError(message)
def sha(p):
    with p.open('rb') as f: return hashlib.file_digest(f, 'sha256').hexdigest()
def verify():
    m = json.loads((BUILD / 'model-api-build.json').read_text())
    version = (PROJECT / 'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split(': ')[1]
    require(m['modelId'] == 'model_05' and m['unityVersion'] == version, 'Model or Unity version mismatch')
    require(m['subtarget'] == 'DedicatedServer' and m['buildId'], 'Dedicated Server build ID required')
    for name in ('model.x86_64', 'UnityPlayer.so', 'model_Data/Managed/Assembly-CSharp.dll', 'model_Data/Managed/Newtonsoft.Json.dll'):
        require((BUILD / name).is_file(), 'Missing artifact: ' + name)
    actual = {str(p.relative_to(PROJECT)) for base in ('Assets', 'ProjectSettings') for p in (PROJECT / base).rglob('*') if p.is_file()}
    actual |= {str(p.relative_to(PROJECT)) for p in (PROJECT / 'Packages').glob('*.json')}
    require(actual == set(m['sources']), 'Source file set changed')
    for name, digest in m['sources'].items():
        require(sha(PROJECT / name) == digest, 'Stale source: ' + name)
    actual_files = {str(p.relative_to(BUILD)) for p in BUILD.rglob('*') if p.is_file() and p.name != 'model-api-build.json'}
    require(actual_files == set(m['files']), 'Artifact file set changed')
    for name, digest in m['files'].items():
        require(sha(BUILD / name) == digest, 'Artifact changed: ' + name)
    print(json.dumps({'buildId': m['buildId'], 'manifestSha256': sha(BUILD / 'model-api-build.json'), 'unityVersion': version}))
if __name__ == '__main__':
    try: verify()
    except Exception as e:
        print('Build verification failed: ' + str(e), file=sys.stderr)
        sys.exit(1)
