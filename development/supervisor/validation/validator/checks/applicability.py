"""Scope is explicit; a single sample never establishes a whole range."""
from validator.core.decision import check


def applicability(value, source_range, target_range, factor=1, scope='value', reachable=True):
    if target_range is None or (scope == 'range' and source_range is None):
        return check('range', 'UNKNOWN', 'Границы диапазона неизвестны', scope=scope)
    values = [value] if scope in ('value', 'configuration') else source_range
    converted = sorted(x * factor for x in values)
    fits = all(target_range[0] <= x <= target_range[1] for x in converted)
    status = 'PASS' if fits else ('FAIL' if scope != 'range' or reachable else 'UNKNOWN')
    return check('range', status, 'Сопоставление преобразованных значений с диапазоном получателя',
                 converted, expected=target_range, scope=scope)
