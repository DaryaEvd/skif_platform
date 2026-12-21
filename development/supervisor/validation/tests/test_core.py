import copy
import itertools
import json
import pytest
from validator.core.decision import aggregate,check,Checks
from validator.core.evidence import ROOT,load,digest,save
from validator.core.graph import analyze,descendants
from validator.core.registry import Registry,binding,admission
from validator.core.scenario import validate_scenario,check_envelope,configuration
from validator.core.transformations import transform,definition
from validator.checks.schema import validate,verify_refs
from validator.checks.applicability import applicability
from validator.checks.numerical import image_csr
from validator.adapters.python_model import execute


@pytest.mark.parametrize('states',list(itertools.product(['PASS','FAIL','UNKNOWN','NOT_APPLICABLE'],repeat=4)))
def test_aggregation_priority(states):
    rows=[check(str(i),s,'test') for i,s in enumerate(states)]
    expected='REJECTED' if 'FAIL' in states else 'ADMITTED' if all(s=='PASS' for s in states) else 'INSUFFICIENT_DATA'
    assert aggregate(rows)==expected


def test_empty_optional_exclusions():
    assert aggregate([])=='INSUFFICIENT_DATA'
    assert aggregate([check('x','FAIL','optional',required=False)])=='INSUFFICIENT_DATA'
    rows=[check('p','PASS','ok'),check('na','NOT_APPLICABLE','no edges',exclusion='no_edges')]
    assert aggregate(rows)=='ADMITTED'
    assert aggregate(rows[1:])=='INSUFFICIENT_DATA'
    rows[1]['exclusionRule']='invented'
    assert aggregate(rows)=='INSUFFICIENT_DATA'
    rows.append(check('f','FAIL','violation'))
    assert aggregate(rows)=='REJECTED'


def test_internal_failure_not_rejection():
    c=Checks('test')
    c.test('bug',lambda:1/0,'Internal bug')
    assert c.rows[0]['category']=='validator_error'
    assert aggregate(c.rows)=='INSUFFICIENT_DATA'


def test_contracts_and_refs():
    passports=list((ROOT/'passports').glob('*.json'))
    assert len(passports)==3
    for p in passports:validate(load(p),'urn:skif:passport')
    schemas=list((ROOT/'schemas').glob('*.json'))
    assert len(schemas)>=10
    for p in schemas:verify_refs(load(p)['$id'])
    scenarios=list((ROOT/'scenarios').glob('*.json'));assert len(scenarios)==27
    for p in scenarios:validate(load(p),'urn:skif:scenario')
    bad=load(passports[0]);del next(iter(bad['ports'].values()))['unit']
    with pytest.raises(AssertionError):validate(bad,'urn:skif:passport')
    bad=load(scenarios[0]);bad['surpriseMandatoryExtension']=True
    with pytest.raises(AssertionError):validate(bad,'urn:skif:scenario')


def test_schema_does_not_insert_defaults():
    x=load(ROOT/'scenarios/E01.json');before=copy.deepcopy(x)
    validate(x,'urn:skif:scenario');assert x==before


def test_beam_matches_explicit_control_examples():
    assert execute(dict(lower=1,upper=3,left=2,right=6))==dict(lower=.001,upper=.003,left=.002,right=.006,width=.008,height=.004,centerOffsetX=.002,centerOffsetZ=.001)
    assert execute(dict(lower=-5,upper=-1,left=0,right=0))['width']==0
    assert execute(dict(lower=-5,upper=-1,left=0,right=0))['height']==0


def test_csr():
    zero=dict(width=981,height=1043,max_val=1048575,rows=[],cols=[],vals=[])
    assert image_csr(zero)['total']==0
    for bad in [dict(zero,rows=[0],cols=[],vals=[1]),dict(zero,rows=[1043],cols=[0],vals=[1]),dict(zero,rows=[0,0],cols=[1,1],vals=[1,2]),dict(zero,rows=[0],cols=[0],vals=[float('nan')]),dict(zero,width=0),dict(zero,rows=[0],cols=[0],vals=[-1])]:
        with pytest.raises(AssertionError):image_csr(bad)


def test_appendix_B3():
    assert applicability(.002,None,[0,5],1000,'value')['status']=='PASS'
    assert applicability(.002,[0,.007],[0,5],1000,'range')['status']=='FAIL'
    assert applicability(.002,None,[0,5],1000,'range')['status']=='UNKNOWN'
    assert applicability(.002,[0,.007],[0,5],1000,'range',False)['status']=='UNKNOWN'


def passports():return {p.stem:load(p) for p in (ROOT/'passports').glob('*.json')}


def test_graph_multiple_inputs_and_reachability():
    s=load(ROOT/'scenarios/E01.json')
    assert analyze(s,passports())==['beam','phi','detector']
    assert descendants(s,'beam')==['beam','detector']
    for case in ('E09','E16'):
        with pytest.raises(AssertionError):analyze(load(ROOT/'scenarios'/f'{case}.json'),passports())
    s['nodes'].append(copy.deepcopy(s['nodes'][0]))
    with pytest.raises(AssertionError):analyze(s,passports())
    s=load(ROOT/'scenarios/E01.json');s['edges'].append(copy.deepcopy(s['edges'][0]))
    with pytest.raises(AssertionError):analyze(s,passports())
    s=load(ROOT/'scenarios/E01.json');s['finalCriteria']['nodes']=['beam']
    with pytest.raises(AssertionError):analyze(s,passports())


def test_envelope():
    env=dict(state='SUCCEEDED',runId='r',experimentId='e',artifactDigest='actual-fixture-digest')
    check_envelope(env,'r','e','actual-fixture-digest')
    for key,value in [('state','RUNNING'),('runId','old'),('experimentId','foreign'),('artifactDigest','modified')]:
        with pytest.raises(AssertionError):check_envelope(dict(env,**{key:value}),'r','e','actual-fixture-digest')


@pytest.fixture
def fake_registry(tmp_path,monkeypatch):
    # Explicit unit-test adapters; these are never used by the demo CLI.
    import validator.core.registry as module
    artifact=tmp_path/'fixture.py';artifact.write_text('fixture')
    monkeypatch.setattr(module,'actual_identity',lambda p:dict(digest=digest(artifact.read_bytes())))
    reg=Registry(tmp_path/'registry')
    for model,p in passports().items():reg.register(model,p)
    return reg,artifact


def test_identity_registration_and_stale_cache(fake_registry):
    reg,artifact=fake_registry;rid=reg.current('model_03_beam_python');r=reg.get('registrations',rid)
    assert admission(reg,rid,'integration-demo')[0]=='INSUFFICIENT_DATA'
    value=dict(registrationId=rid,profile='integration-demo',bindingHash=digest(binding(r,'integration-demo')),decision='ADMITTED',created='2026-01-01')
    reg.immutable('general',value)
    assert admission(reg,rid,'integration-demo')[0]=='ADMITTED'
    artifact.write_text('changed')
    assert admission(reg,rid,'integration-demo')[0]=='REJECTED'
    new=reg.register('model_03_beam_python')
    assert new!=rid
    assert admission(reg,new,'integration-demo')[0]=='INSUFFICIENT_DATA'
    p=copy.deepcopy(r['passport']);p['passportVersion']='2'
    newer=reg.register('model_03_beam_python',p)
    assert newer!=new


def test_registry_tamper(fake_registry):
    reg,_=fake_registry;rid=reg.current('model_06')
    path=reg.root/'registrations'/(rid+'.json');data=load(path);data['passport']['purpose']='tampered';save(path,data)
    with pytest.raises(AssertionError):reg.get('registrations',rid)


@pytest.fixture
def static_engine(fake_registry,monkeypatch,tmp_path):
    reg,_=fake_registry
    import validator.core.scenario as module
    monkeypatch.setattr(module,'admission',lambda *args:('ADMITTED','unit test general fixture',dict(validationId='fixture')))
    def folder(label):
        import uuid
        p=tmp_path/uuid.uuid4().hex;p.mkdir();return p
    monkeypatch.setattr(module,'new_run',folder)
    return reg


@pytest.mark.parametrize('case,rule,status',[('E03','S06','FAIL'),('E04','S06','FAIL'),('E05','S08','FAIL'),('E06','S06','UNKNOWN'),('E07','S08','UNKNOWN'),('E08','S09','FAIL'),('E09','S04','FAIL'),('E10','S05','FAIL'),('E13','S11','FAIL'),('E14','S12','FAIL'),('E15','S04','FAIL'),('E16','S04','FAIL')])
def test_static_cases(static_engine,case,rule,status):
    r=validate_scenario(ROOT/'scenarios'/f'{case}.json',registry=static_engine,static_only=True)
    assert any(c['checkId']==rule and c['status']==status for c in r['checks'])
    assert not r['execution']


def test_blocked_execution(static_engine,monkeypatch):
    import validator.core.scenario as module
    monkeypatch.setattr(module,'execute_graph',lambda *a:pytest.fail('Blocked model was executed'))
    assert validate_scenario(ROOT/'scenarios/E05.json',registry=static_engine)['decision']=='REJECTED'
    monkeypatch.setattr(module,'admission',lambda *a:('INSUFFICIENT_DATA','missing',None))
    assert validate_scenario(ROOT/'scenarios/E01.json',registry=static_engine)['decision']=='INSUFFICIENT_DATA'


def test_new_scenario_data_only_and_hash(static_engine):
    s=load(ROOT/'scenarios/E01.json');s['scenarioId']='brand-new-name';s['nodes'][0]['inputs']['request']['right']=3
    r=validate_scenario(s,registry=static_engine,static_only=True)
    assert next(c for c in r['checks'] if c['checkId']=='S02')['status']=='PASS'
    assert r['decision']=='INSUFFICIENT_DATA' # static-only cannot establish execution
    a=configuration(s,{});s['nodes'][0]['inputs']['request']['right']=4
    assert digest(a)!=digest(configuration(s,{}))
    s2=load(ROOT/'scenarios/E20.json')
    assert digest(configuration(s2,{}))!=digest(configuration(load(ROOT/'scenarios/E01.json'),{}))


def test_transformations_control_examples():
    for p in (ROOT/'transformations').glob('*.json'):
        d=load(p);spec=dict(name=d['name'],version=d['version'])
        for ex in d['examples']:assert transform(spec,ex['input'])==ex['output']
    with pytest.raises(AssertionError):transform(dict(name='__import__',version='1'),0)


def test_cache_invalidates_rules_and_preserves_history(fake_registry,monkeypatch):
    import validator.core.registry as module
    reg,_=fake_registry;rid=reg.current('model_06');r=reg.get('registrations',rid)
    record=dict(registrationId=rid,profile='integration-demo',bindingHash=digest(binding(r,'integration-demo')),decision='ADMITTED',created='2026-01-01')
    key=reg.immutable('general',record)
    monkeypatch.setattr(module,'binding',lambda *args:dict(changed='schema-content'))
    status,reason,prior=admission(reg,rid,'integration-demo')
    assert status=='INSUFFICIENT_DATA' and 'устарел' in reason
    assert reg.get('general',key)==record


def test_A_B_do_not_consume_C_decision():
    from validator.experiments import approach_a,metric
    raw=[dict(nodeId='detector',record=dict(exitCode=0,resultExists=True,output={'error':'invalid std'}))]
    assert approach_a(raw)['decision']=='ADMITTED'
    assert approach_a([])['decision']=='NOT_APPLICABLE'
    rows=[dict(expected='REJECTED',A=dict(decision='INSUFFICIENT_DATA',durationSeconds=0))]
    assert metric(rows,'A')['detected']['numerator']==0


def test_reuse_validates_primary_evidence(fake_registry,tmp_path):
    reg,_=fake_registry;rid=reg.current('model_06');r=reg.get('registrations',rid)
    evidence=tmp_path/'output.json';evidence.write_text('{"image": []}')
    from validator.core.evidence import file_digest
    record=dict(registrationId=rid,profile='integration-demo',bindingHash=digest(binding(r,'integration-demo')),decision='ADMITTED',created='2026-01-01',folder=str(tmp_path),primaryEvidence={'output.json':file_digest(evidence)})
    reg.immutable('general',record)
    assert admission(reg,rid,'integration-demo')[0]=='ADMITTED'
    evidence.write_text('changed')
    assert admission(reg,rid,'integration-demo')[0]=='INSUFFICIENT_DATA'


def test_general_reuse_and_scenario_independence(fake_registry,monkeypatch,tmp_path):
    import validator.core.general as general
    import validator.core.registry as registry_module
    reg,_=fake_registry
    monkeypatch.setattr(general,'actual_identity',registry_module.actual_identity)
    def new_run(label):
        import uuid
        path=tmp_path/uuid.uuid4().hex;path.mkdir();return path
    monkeypatch.setattr(general,'new_run',new_run)
    first=general.validate_model('model_03_beam_python',registry=reg)
    second=general.validate_model('model_03_beam_python',registry=reg)
    assert first['decision']=='ADMITTED' and not first['reused']
    assert second['reused'] and first['validationId']==second['validationId']
    s=load(ROOT/'scenarios/E01.json');s['nodes'][0]['inputs']['request']['right']=99
    assert general.validate_model('model_03_beam_python',registry=reg)['reused']


def test_scientific_is_explicit_cli_contract():
    p=load(ROOT/'profiles/scientific.json')
    assert p['contract']=='cli-demo' and p['requiresScientificEvidence']


def test_subprocess_failures_are_infrastructure():
    import subprocess
    c=Checks('infrastructure')
    def fail():raise subprocess.TimeoutExpired('fixture-process',1)
    c.test('timeout',fail,'Timeout is not a physics violation')
    assert c.rows[0]['category']=='infrastructure_error'
    assert aggregate(c.rows)=='INSUFFICIENT_DATA'


def test_unknown_local_input_rejected():
    s=load(ROOT/'scenarios/E01.json');s['nodes'][0]['inputs']['nonexistent']=1
    with pytest.raises(AssertionError):analyze(s,passports())


def test_edge_range_propagation(static_engine):
    reg=static_engine
    p=copy.deepcopy(reg.get('registrations',reg.current('model_06'))['passport'])
    p['ports']['nutation']['range']=[0,1]
    reg.register('model_06',p)
    s=load(ROOT/'scenarios/E01.json');s['edges'][2]['scope']='range'
    result=validate_scenario(s,registry=reg,static_only=True)
    assert any(r['checkId']=='S09' and r['status']=='FAIL' and r['scope']=='range' for r in result['checks'])
