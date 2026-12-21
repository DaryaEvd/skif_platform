import csv
import html
import json
import os
from pathlib import Path
from validator.core.evidence import save, file_digest

LABELS={'PASS':'Пройдена','FAIL':'Нарушение','UNKNOWN':'Недостаточно данных','NOT_APPLICABLE':'Неприменима',
        'ADMITTED':'Допущено','REJECTED':'Отклонено','INSUFFICIENT_DATA':'Недостаточно данных'}


def render(folder, report):
    folder=Path(folder)
    save(folder/'report.json',report)
    def e(x):return html.escape(str(x))
    def badge(x):return f'<b class="{e(x)}">{e(LABELS.get(x,x))}</b>'
    def table(headers,rows):
        return '<div class="scroll"><table><thead><tr>'+''.join('<th>'+e(h)+'</th>' for h in headers)+'</tr></thead><tbody>'+''.join('<tr>'+''.join('<td>'+str(v)+'</td>' for v in r)+'</tr>' for r in rows)+'</tbody></table></div>'
    content=f'<h1>Двухуровневая валидация моделей СКИФ</h1><p>Протокол {e(report["validationId"])} · {badge(report.get("decision","INSUFFICIENT_DATA"))}</p>'
    content+='<aside>Допуск ограничен указанным профилем и испытанной конфигурацией. model_03_beam_python — перенос двух геометрических функций в Python, не Unity. model_05 — настоящий Unity Dedicated Server в Docker. model_06 — C++ CLI с отдельным демонстрационным контрактом. Физическая калибровка и научная адекватность не подтверждены.</aside>'
    content+='<p class="graph">model_03_beam_python ── раскрытие, м → мм ──┐<br>model_05 (Unity Docker) ── Φ, ° → рад ───────┴── model_06 (C++ CLI) → image_CSR</p>'
    checks=report.get('checks',[])
    if checks:
        content+='<h2>Проверки и основания решения</h2>'+table(['Правило','Статус','Область','Обязательность','Критерий / объяснение','Фактическое значение','Доказательства'],[[e(c['checkId']),badge(c['status']),e(c['scope']),e(c['required']),e(c['explanation']),'<pre>'+e(json.dumps(c['actual'],ensure_ascii=False,indent=2))+'</pre>','<br>'.join(f'<a href="{e(x)}">{e(x)}</a>' for x in c['evidence'])] for c in checks])
    if report.get('general'):
        content+='<h2>Общая валидация</h2>'+table(['Модель','Решение','Повторное использование','Протокол'],[[e(k),badge(v['decision']),e(v.get('reused')),f'<a href="{e(os.path.relpath(Path(v["folder"])/"report.html",folder))}">Открыть</a>'] for k,v in report['general'].items()])
    if report.get('experiments'):
        content+='<h2>Сравнение подходов A / B / C</h2><p>A: exit code и наличие результата; B: общие допуски и индивидуальные контракты; C: два уровня. Решения вычислены независимо от ожидаемых результатов. Искусственно внесённые нарушения не являются статистикой отказов станции.</p>'
        content+=table(['Опыт','Изменение','Ожидается','A','B','C','Секунды C','Доказательства'],[[e(r['id']),e(r['description']),badge(r['expected']),badge(r['A']['decision']),badge(r['B']['decision']),badge(r['C']['decision']),e(round(r['C']['durationSeconds'],4)),f'<a href="{e(os.path.relpath(Path(r["C"]["folder"])/"report.html",folder))}">Протокол</a>'] for r in report['experiments']])
        metric_names={'applicable':'Применимые случаи','excluded':'Исключённые случаи','detected':'Обнаруженные известные нарушения','falseAdmissions':'Ошибочный допуск при известном нарушении','falseAdmissionsKnownViolations':'Ошибочный допуск: известные нарушения','unsupportedAdmissionsInsufficientData':'Необоснованный допуск при нехватке сведений','falseRejections':'Ошибочное отклонение положительных случаев','correctlyInsufficient':'Верно определённая недостаточность данных','seconds':'Время проверки, с'}
        def metric_value(v):
            if isinstance(v,dict) and 'numerator' in v:
                percent=f"{v['fraction']*100:.2f}%" if v['fraction'] is not None else 'не определено'
                return f"{v['numerator']} / {v['denominator']} ({percent})"
            return f'{v:.6f}' if isinstance(v,float) else str(v)
        content+='<h2>Метрики с числителями и знаменателями</h2>'+table(['Подход','Метрика','Значение'],[[e(a),e(metric_names.get(k,k)),e(metric_value(v))] for a,m in report.get('metrics',{}).items() for k,v in m.items() if k!='falseAdmissionsKnownViolations'])
        content+='<h2>Обнаруженные нарушения (только REJECTED)</h2><svg viewBox="0 0 700 150" role="img" aria-label="Количество обнаруженных нарушений">'
        for i,(a,m) in enumerate(report.get('metrics',{}).items()):
            n=m.get('detected',{}).get('numerator',0)
            content+=f'<text x="5" y="{i*45+25}">{a}</text><rect x="40" y="{i*45+7}" width="{n*32}" height="25" fill="#198b86"/><text x="{n*32+48}" y="{i*45+25}">{n}</text>'
        content+='</svg>'
    if report.get('timing'):
        names={'generalSeconds':'Общие проверки без кэша, с','cacheLookupSeconds':'Поиск в кэше, с','scenarioSeconds':'Сценарные проверки с исполнением, с','executionSeconds':'Контрольное исполнение, с','scenarioValidationOverheadSeconds':'Сценарные проверки без исполнения, с','note':'Ограничение сравнения'}
        content+='<h2>Длительности и накладные расходы</h2>'+table(['Показатель','Значение'],[[e(names.get(k,k)),e(round(v,6) if isinstance(v,float) else v)] for k,v in report['timing'].items()])
    if report.get('chainRepeatability'):
        content+='<h2>Повтор цепочки E01 / E02</h2><pre>'+e(json.dumps(report['chainRepeatability'],ensure_ascii=False,indent=2))+'</pre>'
    if report.get('revalidation'):
        content+='<h2>Повторная валидация</h2>'+table(['Опыт','Переиспользовано','Повторная общая проверка','Затронутые узлы','Время, с','Основание'],[[e(r['id']),e(', '.join(r['reused'])),e(', '.join(r['rechecked']) or 'нет'),e(', '.join(r['affected']) or 'нет изменений'),e(round(r['durationSeconds'],4)),e(r['reason'])] for r in report['revalidation']])
    content+='<h2>Первичные материалы</h2><details><summary>Развернуть ссылки на протоколы, входы, выходы и HTTP-ответы</summary><ul>'
    for p in sorted(folder.rglob('*')):
        if p.is_file() and p.name not in ('report.html',):
            rel=str(p.relative_to(folder));content+=f'<li><a href="{e(rel)}">{e(rel)}</a></li>'
    content+='</ul></details><p>Неизвестные физические диапазоны не заменены предположениями. В демонстрации условно совмещены локальная X, знак и начальные базисы; используются относительный поворот и ZXZ с нулевыми остальными углами. Ненулевая начальная ориентация Unity и преобразования родителей не являются доказательством калибровки.</p>'
    (folder/'report.html').write_text('<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>СКИФ — валидация</title><style>body{max-width:1500px;margin:30px auto;padding:0 24px;font:16px/1.5 system-ui;color:#23364b;background:#fff}h1,h2{color:#183d59}aside,.graph{padding:18px;background:#eef6fa;border-radius:8px}.graph{font-family:monospace;white-space:nowrap}.scroll{overflow:auto}table{border-collapse:collapse;width:100%;font-size:14px}td,th{padding:10px;text-align:left;border-bottom:1px solid #dbe3e9;vertical-align:top}th{background:#edf3f7}pre{white-space:pre-wrap;overflow-wrap:anywhere;max-width:600px;max-height:300px;overflow:auto}.PASS,.ADMITTED{color:#087751}.FAIL,.REJECTED{color:#b13232}.UNKNOWN,.INSUFFICIENT_DATA{color:#946000}a{color:#1864a0}svg{max-width:700px}</style>'+content+'</html>')
    (folder/'summary.md').write_text('# '+report['validationId']+'\n\nРешение: **'+report.get('decision','INSUFFICIENT_DATA')+'**\n\nФизическая адекватность не подтверждена. Полный протокол: [report.html](report.html), [report.json](report.json).\n')
    with (folder/'metrics.csv').open('w') as f:
        w=csv.writer(f);w.writerow(['approach','metric','value'])
        for a,metrics in report.get('metrics',{}).items():
            for k,v in metrics.items():w.writerow([a,k,json.dumps(v,ensure_ascii=False)])
    save(folder/'evidence-manifest.json',{str(p.relative_to(folder)):file_digest(p) for p in folder.rglob('*') if p.is_file() and p.name!='evidence-manifest.json'})
