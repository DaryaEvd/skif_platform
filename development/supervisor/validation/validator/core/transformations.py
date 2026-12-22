import math
from validator.core.evidence import ROOT, load

FUNCTIONS = {
    'identity': lambda x: x,
    'meters_to_millimeters': lambda x: x*1000,
    'degrees_to_radians': math.radians,
    'beam_sides_to_horizontal_range': lambda x: [-x['left']*1000, x['right']*1000],
    'beam_sides_to_vertical_range': lambda x: [-x['lower']*1000, x['upper']*1000],
    'relative_phi_to_zxz_nutation_demo': math.radians,
}


def definition(spec):
    name = spec['name']
    if name not in FUNCTIONS:
        raise AssertionError('Неизвестное преобразование '+name)
    path = ROOT/'transformations'/f'{name}-{spec["version"]}.json'
    data = load(path if path.exists() else ROOT/'transformations'/f'{name}.json')
    if data['version'] != spec['version']:
        raise AssertionError('Незарегистрированная версия преобразования '+spec['version'])
    return data


def transform(spec, value):
    definition(spec)
    return FUNCTIONS[spec['name']](value)
