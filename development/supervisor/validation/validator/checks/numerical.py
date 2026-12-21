import math
from validator.core.decision import require


def finite(value):
    if isinstance(value, dict):
        return all(finite(v) for v in value.values())
    if isinstance(value, list):
        return all(finite(v) for v in value)
    return not isinstance(value, float) or math.isfinite(value)


def image_csr(image):
    require(isinstance(image, dict), 'image_CSR отсутствует')
    require((image.get('width'), image.get('height'), image.get('max_val')) == (981, 1043, 1048575), 'Размер или max_val Pilatus3R1M')
    rows, cols, vals = [image.get(k) for k in ('rows', 'cols', 'vals')]
    require(all(isinstance(x, list) for x in (rows, cols, vals)), 'Массивы CSR')
    require(len(rows) == len(cols) == len(vals), 'Длины CSR не совпадают')
    require(all(type(x) is int and 0 <= x < 1043 for x in rows), 'Индекс строки')
    require(all(type(x) is int and 0 <= x < 981 for x in cols), 'Индекс столбца')
    require(all(type(x) is int and 0 < x <= 1048575 for x in vals), 'Неверный счётчик CSR')
    require(len(set(zip(rows, cols))) == len(vals), 'Повтор координат')
    require(finite(image), 'NaN или infinity')
    return dict(nonzero=len(vals), total=sum(vals), zeroImageAllowed=True)
