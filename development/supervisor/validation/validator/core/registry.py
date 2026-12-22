"""Append-only, content-addressed local registrations and validation records."""
import copy
import subprocess
from pathlib import Path
from validator.core.evidence import ROOT, PROJECT, load, save, digest, file_digest, tree_manifest, environment, METHOD
from validator.core.decision import require
from validator.checks.schema import validate


class Registry:
    def __init__(self, root=None):
        self.root=Path(root or ROOT/'registry')

    def immutable(self, kind, value):
        key=digest(value)
        path=self.root/kind/(key+'.json')
        path.parent.mkdir(parents=True,exist_ok=True)
        if path.exists():
            require(load(path)==value,'Повреждён неизменяемый снимок')
        else:
            with path.open('x') as f:
                import json
                json.dump(value,f,ensure_ascii=False,indent=2)
        return key

    def get(self, kind, key):
        require(len(key)==64 and all(c in '0123456789abcdef' for c in key),'Неверный идентификатор реестра')
        value=load(self.root/kind/(key+'.json'))
        require(digest(value)==key,'Нарушена целостность записи реестра')
        return value

    def current(self, model):
        p=self.root/'current'/f'{model}.json'
        return load(p)['registrationId'] if p.exists() else None

    def register(self, model, template=None):
        p=copy.deepcopy(template or load(ROOT/'passports'/f'{model}.json'))
        if p['artifact']['kind']=='cpp' and (ROOT/'artifacts.json').exists():
            p['artifact']['path']=load(ROOT/'artifacts.json')[model]
        identity=actual_identity(p)
        p['artifactDigest']=identity['digest']
        p['modelVersion']='content-'+identity['digest'][:16]
        validate(p,'urn:skif:passport')
        data=dict(passport=p,identity=identity)
        rid=self.immutable('registrations',data)
        save(self.root/'current'/f'{model}.json',dict(registrationId=rid))
        return rid

    def latest(self, rid, profile):
        matches=[]
        for path in (self.root/'general').glob('*.json'):
            r=self.get('general',path.stem)
            if r['registrationId']==rid and r['profile']==profile:
                matches.append(r)
        return sorted(matches,key=lambda r:r['created'])[-1] if matches else None


def actual_identity(passport):
    a=passport['artifact']
    if a['kind']=='docker':
        value=subprocess.check_output(['docker','image','inspect','--format','{{.Id}}',a['path']],stderr=subprocess.STDOUT,timeout=30).decode().strip()
        return dict(digest=value.removeprefix('sha256:'), image=value)
    path=PROJECT/a['path']
    data=dict(digest=file_digest(path),path=a['path'])
    if a['kind']=='cpp' and (path.parent/'build-manifest.json').exists():
        data['buildManifest']=load(path.parent/'build-manifest.json')
        require(data['buildManifest']['binaryDigest']==data['digest'],'Бинарник отличается от сборочного manifest')
    return data


def binding(registration, profile):
    p=registration['passport']
    return dict(registration=registration, profile=load(ROOT/'profiles'/f'{profile}.json'),method=METHOD,
                schemas=tree_manifest(ROOT/'schemas'),schemaContents={p.name:load(p) for p in (ROOT/'schemas').glob('*.json')},fixtures=tree_manifest(ROOT/'fixtures'),
                checks=p['requiredChecks'],repeatability=p['repeatability'],environment=environment(),
                validator=tree_manifest(ROOT/'validator',('*.py',)),testSuite=tree_manifest(ROOT/'tests',('*.py',)),buildProcedure=file_digest(ROOT/'build.py'),
                unityTests=file_digest(PROJECT/'scripts/model_05/validate.py'))


def admission(registry, rid, profile):
    reg=registry.get('registrations',rid)
    current=actual_identity(reg['passport'])
    if current['digest'] != reg['passport']['artifactDigest']:
        return 'REJECTED','Артефакт изменён при сохранённой зарегистрированной идентичности',None
    protocol=registry.latest(rid,profile)
    if not protocol:
        return 'INSUFFICIENT_DATA','Для этой регистрации нет общего протокола',None
    if protocol['bindingHash']!=digest(binding(reg,profile)):
        return 'INSUFFICIENT_DATA','Общий протокол устарел: контракт, правила, зависимости или среда изменились',protocol
    for name,expected in protocol.get('primaryEvidence',{}).items():
        path=Path(protocol['folder'])/name
        if not path.is_file() or file_digest(path)!=expected:
            return 'INSUFFICIENT_DATA','Первичное доказательство отсутствует или изменено: '+name,protocol
    return protocol['decision'],'Действующий общий протокол',protocol
