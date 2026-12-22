"""Patch only two known ID/path conflicts in the given Unity project."""
from pathlib import Path
import sys
root=Path(sys.argv[1])
if root.name!='model_05':sys.exit('Expected project path ending in models/model_05')
todo=[]
for p,ref in [(root/'Assets/Object/Script/UnityModelApi.cs','UnityModelApi.cs'),(root/'Dockerfile.api','Dockerfile.api')]:
    orig=(Path(__file__).parent/'reference'/ref).read_bytes()
    target=orig.replace(b'model_03',b'model_05')
    if p.read_bytes()==target: continue
    if p.read_bytes()!=orig: sys.exit('Different version, inspect manually: '+str(p))
    todo.append((p,target))
for p,b in todo:
    p.write_bytes(b)
    print(p)
