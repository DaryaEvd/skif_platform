"""Real C++ integration; skips only when the explicitly prepared build is absent."""
import copy
import pytest
from validator.core.evidence import ROOT,PROJECT,load
from validator.adapters.cpp_cli import execute
from validator.checks.numerical import image_csr


def test_real_cpp_repeat_and_error(tmp_path):
    if not (ROOT/'artifacts.json').exists():pytest.skip('Run python validation/build.py first')
    binary=PROJECT/load(ROOT/'artifacts.json')['model_06']
    inp=load(ROOT/'fixtures/cpp-input.json')
    a=execute(inp,tmp_path/'a',binary);b=execute(inp,tmp_path/'b',binary)
    assert a['exitCode']==b['exitCode']==0
    assert a['output']['image_CSR']==b['output']['image_CSR']
    image_csr(a['output']['image_CSR'])
    bad=copy.deepcopy(inp);bad['equipment']['source']['energy']['std']=0
    result=execute(bad,tmp_path/'invalid',binary)
    assert result['exitCode']==0
    assert 'invalid std' in result['output']['error']
