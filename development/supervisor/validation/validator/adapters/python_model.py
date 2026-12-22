"""Adapter to the existing double-precision SetSides port; not Unity model_03."""
import ast
from validator.core.evidence import PROJECT

# Extract only the existing pure function. Avoid legacy chain.py's ambiguous `validate` import.
path = PROJECT/'validation_demo/chain.py'
tree = ast.parse(path.read_text())
function = next(n for n in tree.body if isinstance(n, ast.FunctionDef) and n.name == 'beam')
namespace = {}
exec(compile(ast.Module(body=[function], type_ignores=[]), str(path), 'exec'), namespace)
beam = namespace['beam']


def execute(parameters):
    return beam(**parameters)
