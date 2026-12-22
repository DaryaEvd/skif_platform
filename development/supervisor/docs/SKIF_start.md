# СКИФ • Как увидеть работу моделей

Команды рассчитаны на рабочий репозиторий Ubuntu из отчёта live-20261221-01. Начните в каталоге development/supervisor. В новых терминалах тоже перейдите туда. ZIP с моделями не содержат обновлённых скриптов. Не распаковывайте их поверх проекта.

## 1. Проверьте, что осталось от прошлого запуска

```bash
pwd
ls scripts/model_05/{build.sh,build-image.sh,run.sh,stop.sh,validate.py}
ls validation_demo/{chain.py,build.sh}
docker ps -a --filter name=skif-model-05
docker image inspect skif-model-05:local --format '{{.Id}}'
curl -i --max-time 4 http://127.0.0.1:8080/api/v1/readiness
```

Если ответ 200, ready=true и modelId=model_05, можно сразу выбрать раздел 3 или 5. Если соединения нет, проверьте docker ps и порт. Если видите model_03, запущена старая или другая сборка. Если 503 и CONTAINER_ALREADY_USED, сначала проверьте activeRunId. Для активного расчёта используйте статус и дождитесь завершения. Для нового опыта после завершения выполните команды раздела 4.

## 2. Сборка с нуля

Нужны Editor 6000.5.5f1 с Linux Dedicated Server Build Support, лицензия и доступ к Unity Registry, Docker, Python 3.11+, g++ с C++20. Закройте открытый в Editor проект model_05. Выполняйте по одной строке, проверяйте успешное завершение. Команды соответствуют документации проекта. Сами скрипты сборки в присланных ZIP отсутствуют.

```bash
export UNITY_EDITOR="$HOME/Unity/Hub/Editor/6000.5.5f1/Editor/Unity"
bash scripts/model_05/build.sh
bash scripts/model_05/build-image.sh
bash validation_demo/build.sh
```

Если образ уже есть, а исходники не менялись, пересобирать Unity для каждого опыта не нужно. При отсутствии контейнера выполните

```bash
bash scripts/model_05/run.sh
curl -i http://127.0.0.1:8080/api/v1/readiness
```

Дождитесь HTTP 200. При запуске может понадобиться несколько секунд. Если ресурс занят, не останавливайте чужие контейнеры.

## 3. Ручной опыт с Unity

В отдельном терминале можно открыть docker logs -f skif-model-05 либо docker stats skif-model-05. Для выхода из наблюдения нажмите Ctrl+C. Состояние Docker Running говорит о процессе, угол смотрите через HTTP.

В основном терминале выполните команды ниже. В этом примере запуск занимает около 30 секунд. Для Postman импортируйте коллекцию и отправляйте 01–07 вручную вместо команд curl. Не запускайте всю коллекцию автоматически.

```bash
API=http://127.0.0.1:8080/api/v1
RUN=manual-01
curl -i -H 'Content-Type: application/json' -d '{"runId":"manual-01","experimentId":"manual-phi","parameters":{"angleDeg":90,"speedDegPerSec":3}}' "$API/runs"
watch -n 0.5 "curl -sS --max-time 3 '$API/runs/$RUN' | python3 -m json.tool"
```

После ACCEPTED ожидайте RUNNING, затем SUCCEEDED. FINALIZING может пройти между опросами. Поле snapshot может быть пустым до начала движения. Ctrl+C останавливает watch. Для отмены самого движения во время RUNNING отправьте curl -i -X POST "$API/runs/$RUN/cancel". После отмены итогового расчёта нет.

После успешного завершения в том же терминале

```bash
curl -sS "$API/runs/$RUN/result" | python3 -m json.tool
curl -sS "$API/runs/$RUN/result/metadata" | python3 -m json.tool
curl -sS "$API/runs/$RUN/publications?after=0&limit=5" | python3 -m json.tool
curl -sS "$API/runs/$RUN/logs?after=0&limit=100" | python3 -m json.tool
```

Для следующих публикаций замените after=0 на after со значением nextAfter. В metadata найдёте runId и контрольную сумму. В самом result поля runId нет. Не сравнивайте хеш форматированного JSON с хешем исходных байтов. После остановки контейнера остаются файлы в validation-results/model_05/runs при стандартных настройках.

## 4. Новый экземпляр после завершённого опыта

Один процесс принимает один runId. Перед остановкой сохраните нужные ответы. Убедитесь, что текущий запуск закончен.

```bash
bash scripts/model_05/stop.sh
bash scripts/model_05/run.sh
curl -i http://127.0.0.1:8080/api/v1/readiness
```

## 5. Цепочка Unity → Python → C++

На свежем контейнере с ready=true пропустите ручной POST. Его отправит chain.py. Для наблюдения запустите в соседнем терминале перед расчётом

```bash
python3 - <<'PY'
import json,time,urllib.request,urllib.error
api='http://127.0.0.1:8080/api/v1/'
def read(path):
    try:
        with urllib.request.urlopen(api+path,timeout=3) as resp: return json.load(resp)
    except urllib.error.HTTPError as e:
        if e.code==503 and path=='readiness': return json.load(e)
        raise
end=time.monotonic()+90
rid=None
while time.monotonic()<end:
    if not rid: rid=read('readiness').get('activeRunId')
    if rid:
        d=read('runs/'+rid)
        print(rid,d['status'],(d.get('snapshot') or {}).get('accumulatedRotationDeg'),flush=True)
        if d['status'] in ['SUCCEEDED','FAILED','CANCELLED']:break
    time.sleep(.25)
PY
```

Затем в основном терминале

```bash
(cd validation_demo && python3 chain.py --url http://127.0.0.1:8080 --diagnostic)
```

Важен --url, иначе предыдущий стенд использует синтетические 45°. Не вызывайте ручной POST в этом же экземпляре. --diagnostic намеренно выполняет ошибочные варианты. Без флага ошибки блокируют C++. Скрипт печатает путь к новому протоколу. В предыдущем стенде это validation_demo/results/<id>/chain.html и chain.json. Найти доказательства можно так

```bash
find validation_demo/results -type f \( -name chain.json -o -name chain.html -o -name result.json -o -path '*/X1/input.json' -o -path '*/X1/output.json' \)
```

Проверяем одну папку опыта. В result.json Unity найдите accumulatedRotationDeg. Умножьте на π/180 и сравните с equipment.sample.orientation.nutation в X1/input.json. В X1/output.json ищите image_CSR. Угол относительный, начальные базисы совмещены условно. X1/X2 повторяют только C++. Статус Unity SUCCEEDED ничего не говорит о результате C++.

## 6. Автоматические тесты T01–T12

Из корня development/supervisor откройте scripts/model_05/validate.py. По документации он сам создаёт пять временных контейнеров. Запускать ручной контейнер для этих тестов не требуется. В соседнем терминале заранее откройте

```bash
watch -n 0.3 'docker ps --filter name=skif-model-05'
```

В основном терминале

```bash
python3 scripts/model_05/validate.py
```

Для изучения прошлого запуска

```bash
R=validation-results/model_05/live-20261221-01
ls "$R"
cat "$R/report.md"
python3 -m json.tool "$R/chain/report.json"
find "$R" -type d -name invalid
grep -nE 'T0[89]|INVALID_PARAMETERS|angleDeg|speedDegPerSec' scripts/model_05/validate.py
```

Точные неверные значения ищите в теле POST в каталоге invalid. Проверяйте runId, buildId и validationId. Новые прогоны получат собственные идентификаторы. Если validate.py отсутствует, проверьте корень репозитория, рабочую копию и ветку.
