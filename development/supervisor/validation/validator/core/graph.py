from collections import deque
from validator.core.decision import require


def analyze(scenario, passports):
    nodes = scenario['nodes']
    ids = [n['nodeId'] for n in nodes]
    require(len(ids) == len(set(ids)), 'Повтор nodeId')
    by_id = {n['nodeId']: n for n in nodes}
    adjacency = {n: [] for n in ids}
    indegree = dict.fromkeys(ids, 0)
    assigned = set()
    for edge in scenario['edges']:
        a, b = edge['source'], edge['target']
        require(a in by_id and b in by_id, 'Неизвестный узел связи')
        pa = passports[by_id[a]['modelId']]['ports']
        pb = passports[by_id[b]['modelId']]['ports']
        require(edge['sourcePort'] in pa and edge['targetPort'] in pb, 'Порт не существует')
        require(pa[edge['sourcePort']]['direction'] == 'output' and pb[edge['targetPort']]['direction'] == 'input', 'Неверное направление порта')
        key = (b, edge['targetPort'])
        require(key not in assigned and edge['targetPort'] not in by_id[b].get('inputs', {}), 'Неоднозначное заполнение входа')
        assigned.add(key)
        adjacency[a].append(b)
        indegree[b] += 1
    for node in nodes:
        p = passports[node['modelId']]
        for name in node.get('inputs', {}):
            require(name in p['ports'] and p['ports'][name]['direction']=='input','Неизвестный или выходной локальный порт '+name)
        for name, port in p['ports'].items():
            if port['direction'] == 'input' and port['required']:
                require((node['nodeId'], name) in assigned or name in node.get('inputs', {}), 'Отсутствует обязательный вход '+node['nodeId']+'.'+name)
    queue = deque(n for n in ids if indegree[n] == 0)
    order = []
    while queue:
        n = queue.popleft()
        order.append(n)
        for target in adjacency[n]:
            indegree[target] -= 1
            if indegree[target] == 0:
                queue.append(target)
    require(len(order) == len(ids), 'Цикл: поддерживается только DAG, семантика задержек не реализована')
    finals = scenario['finalCriteria']['nodes']
    require(finals and all(n in by_id for n in finals), 'Конечный узел отсутствует')
    def reaches(n, target):
        return n == target or any(reaches(x, target) for x in adjacency[n])
    require(all(any(reaches(n, f) for f in finals) for n in ids), 'Узел не достигает конечного результата')
    return order


def descendants(scenario, node):
    found = {node}
    while True:
        more = {e['target'] for e in scenario['edges'] if e['source'] in found}
        if more <= found:
            return sorted(found)
        found |= more
