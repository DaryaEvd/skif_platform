#!/usr/bin/env python3
"""Derive readable tables and a CSV from immutable observation responses."""
import csv
import json
from pathlib import Path

root=Path(__file__).resolve().parents[2]
base=root/'test-results/observability-audit'
folder=base/'phi-polled-1'
records=[json.loads(s) for s in (folder/'requests.jsonl').read_text().splitlines()]
summary=json.loads((folder/'summary.json').read_text())
baseline=json.loads((base/'phi-baseline/summary.json').read_text())
running=[r for r in records if r['calculationStatus']=='RUNNING']
cpp=json.loads((base/'cpp-long/summary.json').read_text())
rows=[]
for r in records:
    body=json.loads((folder/r['responseFile']).read_bytes())
    values=body.get('snapshot') or {}
    items=body.get('items',[])
    samples=[(i.get('seq'),i['values']) for i in items if 'values' in i]
    if not samples:
        samples=[(body.get('lastPublicationSeq'),values)]
    for seq,v in samples:
        rows.append(dict(httpIndex=r['index'],runId=r['runId'],sentAt=r['sentAt'],receivedAt=r['receivedAt'],
            httpStatus=r['httpStatus'],calculationStatus=r['calculationStatus'],
            publicationSeq=seq,closed=body.get('closed'),modelElapsedSeconds=v.get('modelElapsedSeconds'),
            realElapsedSeconds=v.get('realElapsedSeconds'),angleDeg=v.get('accumulatedRotationDeg'),
            remainingAngleDeg=v.get('remainingAngleDeg'),orientation=json.dumps(v.get('localOrientation')),
            latencySeconds=r['durationSeconds'],responseFile=r['responseFile']))
with (base/'phi-timeline.csv').open('w') as f:
    writer=csv.DictWriter(f,fieldnames=rows[0].keys());writer.writeheader();writer.writerows(rows)

text=['### Изменение состояния Phi в одном runId `phi-polled-1`','',
      '| HTTP № | Получен UTC | Статус | model s | real s | Угол ° | Остаток ° | lastPublicationSeq |',
      '|---|---|---|---:|---:|---:|---:|---:|']
selected=[running[i] for i in [0,10,30,55,80,len(running)-1]]
selected.append(next(r for r in records if r['calculationStatus']=='SUCCEEDED'))
for r in selected:
    v=r['snapshot']
    text.append(f"| {r['index']} | {r['receivedAt']} | {r['calculationStatus']} | {v['modelElapsedSeconds']:.6f} | {v['realElapsedSeconds']:.6f} | {v['accumulatedRotationDeg']:.6f} | {v['remainingAngleDeg']:.6f} | {r['lastPublicationSeq']} |")
text+=['',f"`startedAt={summary['startedAt']}`, `finishedAt={summary['finishedAt']}`. Все выбранные RUNNING-ответы получены до finishedAt. Полный ряд: [phi-timeline.csv](../test-results/observability-audit/phi-timeline.csv).",'',
       '### Исходный ответ на GET состояния во время RUNNING','']
r=running[30]
text += [f"HTTP {r['httpStatus']}, GET `{r['endpoint']}`, отправлен {r['sentAt']}, получен {r['receivedAt']}. Исходные байты: [ответ {r['index']}](../test-results/observability-audit/phi-polled-1/{r['responseFile']}).",'','```json',
         (folder/r['responseFile']).read_text(),'```','', '### Исходная публикационная страница до завершения','']
p=next(r for r in records if '/publications?' in r['endpoint'] and
       any(10<i['values']['accumulatedRotationDeg']<30 for i in json.loads((folder/r['responseFile']).read_bytes()).get('items',[])))
following=next(r for r in records if r['index']>p['index'] and r['calculationStatus']=='RUNNING')
text += [f"HTTP {p['httpStatus']}, GET `{p['endpoint']}`, отправлен {p['sentAt']}, получен {p['receivedAt']}. Следующий GET состояния №{following['index']} ещё RUNNING ({following['receivedAt']}). Страница закрыта=false; это дополнительное доказательство онлайн-доступности, независимое от одного сравнения часов.",
         '', '```json',(folder/p['responseFile']).read_text(),'```','',
         '### Исходное состояние и окончание','']
text += ['До POST readiness вернул:', '', '```json',(folder/'0001.json').read_text(),'```','',
         'Итоговый GET result вернул:','','```json',next((folder/r['responseFile']).read_text() for r in records if r['endpoint'].endswith('/result') and r['httpStatus']==200),'```','']
text += ['### Сравнение запуска с опросом и без опроса','',
         '| Метрика | Опрос | Без промежуточных HTTP |','|---|---:|---:|']
for key in ['realElapsedSeconds','modelElapsedSeconds','accumulatedRotationDeg','orientationErrorDeg']:
    text.append(f"| {key} | {summary['result'][key]:.9f} | {baseline['result'][key]:.9f} |")
text += ['',f"Разница realElapsedSeconds: {summary['result']['realElapsedSeconds']-baseline['result']['realElapsedSeconds']:.6f} s. Медиана GET задержки с опросом {1000*summary['latencyMedianSeconds']:.3f} ms, p95 {1000*summary['latencyP95Seconds']:.3f} ms, максимум {1000*summary['latencyMaxSeconds']:.3f} ms. Между циклами sleep=150 ms; цикл включает два последовательных GET, поэтому фактический интервал около 183 ms. Пара опытов не является статистическим доказательством нулевого влияния опроса. Оба результата в допуске 0.01°, но не побитово одинаковы из-за Time.deltaTime и критерия окончания.",
         '', '### Живой прогресс model_06','',
         '| Клиентское время s | stdout % | Процесс жив | output.json существует |','|---:|---:|---|---|']
observations=cpp['observations']
for i in sorted(set([0,len(observations)//4,len(observations)//2,3*len(observations)//4,len(observations)-1])):
    r=observations[i]
    text.append(f"| {r['clientElapsedSeconds']:.6f} | {r['percent']} | {r['processAlive']} | {r['outputExists']} |")
text += ['',f"Всего наблюдений: {len(observations)}. Exit={cpp['exitCode']}; длительность {cpp['durationSeconds']:.6f} s; финальный output.json существует. Исходный stdout: [stdout.raw.gz](../test-results/observability-audit/cpp-long/stdout.raw.gz), [stderr](../test-results/observability-audit/cpp-long/stderr.log), [input](../test-results/observability-audit/cpp-long/input.json), [output](../test-results/observability-audit/cpp-long/output.json), [наблюдения и digest](../test-results/observability-audit/cpp-long/summary.json).",'']
fragment='\n'.join(text)
(base/'evidence-summary.md').write_text(fragment)
doc=root/'docs/model_observability_audit.md'
original=doc.read_text()
content=original.split('\n### Изменение состояния Phi в одном runId')[0]
suffix='\n## 15.'+original.split('\n## 15.',1)[1] if '\n## 15.' in original else ''
doc.write_text(content.rstrip()+'\n\n'+fragment+suffix)
print(json.dumps(dict(requests=len(records),running=len(running),csvRows=len(rows),cppObservations=len(observations))))
