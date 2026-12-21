# Воспроизведение демонстрации из чистого терминала

## Подготовка

Необходимы Linux x86_64, Python 3.11+ с venv, g++ с C++20, Docker Engine и доступ пользователя к Docker. Для первоначальной сборки Unity нужны Unity Editor версии из `models/model_05/ProjectSettings/ProjectVersion.txt`, лицензия, Linux Dedicated Server Build Support и доступ к Unity Package Manager. Для запуска уже собранного Docker-образа Editor не требуется.

Все команды ниже выполняются из корня проекта:

```bash
cd /home/onegigaflops/diploma_dev/skif_platform/development/supervisor
python3 -m venv validation/.venv
validation/.venv/bin/pip install -r validation/requirements.lock
validation/.venv/bin/pip install --no-build-isolation --no-deps -e validation
python3 validation/build.py
```

Это отдельное окружение; глобальные Python-пакеты не устанавливаются. Каждый вызов `validation/build.py` создаёт новую сборочную копию C++. Не запускайте сборку во время экспериментов: смена артефакта требует новой регистрации.

Если Unity-сборки/образа ещё нет:

```bash
bash scripts/model_05/build.sh
bash scripts/model_05/build-image.sh
```

Если они уже есть, достаточно проверки:

```bash
python3 scripts/model_05/verify-build.py
docker image inspect skif-model-05:local --format '{{.Id}}'
docker ps
```

Отсутствие Docker или образа не включает синтетическую замену. При смене бинарника или Docker image выполните новую регистрацию:

```bash
validation/.venv/bin/python -m validator register --model model_03_beam_python
validation/.venv/bin/python -m validator register --model model_05
validation/.venv/bin/python -m validator register --model model_06
```

При первой демонстрации регистрации создаются автоматически. После этого `register` требуется явно, чтобы отличать новую версию от изменения артефакта под старой идентичностью.

## Одна команда

```bash
validation/.venv/bin/python -m validator demo
```

Команда печатает новый каталог `validation-results/<дата>-demo-<id>/` и путь `report.html`. Откройте его в локальном браузере. Интернет и CDN для просмотра не нужны. Каталог содержит JSON, HTML, CSV, summary, конфигурации, общие и сценарные протоколы и первичные доказательства. Предыдущие результаты не перезаписываются.

Проходящие сценарии получают допуск только в условном интеграционном профиле. Общий результат демонстрации означает соответствие фактических решений ожидаемым диагностическим случаям, а не допуск всех ошибочных сценариев.

## Отдельные команды

```bash
validation/.venv/bin/python -m validator validate-all
validation/.venv/bin/python -m validator validate-model --model model_06 --profile integration
validation/.venv/bin/python -m validator validate-model --model model_06 --profile scientific
validation/.venv/bin/python -m validator validate-scenario --scenario validation/scenarios/E01.json
validation/.venv/bin/python -m validator validate-scenario --scenario validation/scenarios/E05.json --static-only
validation/.venv/bin/python -m validator validate-scenario --scenario validation/scenarios/E05.json --diagnostic
validation/.venv/bin/python -m validator experiments --experiment E17
```

Код выхода 0 означает ADMITTED; отказ или недостаточность доказательств возвращают 1. Для ожидаемо отрицательных сценариев это нормальный результат валидатора. Команда `experiments --experiment E17` оценивает успешность самого опыта, поэтому при корректно обнаруженной ошибке демонстрация может завершиться с кодом 0.

`--diagnostic` разрешает изолированное исполнение некоторых несовместимых связей; итоговый отказ сохраняется. При нарушении идентичности, отсутствии входа, цикле, неверном порядке или недостаточном общем допуске сценарное исполнение блокируется. `--static-only` не является подтверждением контрольного расчёта.

## Наблюдение за контейнерами

Во втором терминале во время демонстрации:

```bash
docker ps --filter label=skif.model=model_05
```

Выберите контейнер с именем `skif-model-05-test-...`, созданный текущей командой:

```bash
docker logs -f <имя-контейнера>
docker port <имя-контейнера> 8080/tcp
curl http://127.0.0.1:<порт>/api/v1/readiness
curl http://127.0.0.1:<порт>/api/v1/runs/<runId>
curl http://127.0.0.1:<порт>/api/v1/runs/<runId>/result/metadata
curl http://127.0.0.1:<порт>/api/v1/runs/<runId>/logs
```

Порт случаен, runId записан в `execution/phi/unity/request.json` сценарного протокола. После выполнения контейнер удаляется автоматически, но `container.log`, `status-history.jsonl`, запросы и исходные HTTP-ответы остаются. Readiness после уже использованного экземпляра возвращает 503 — это штатное ограничение одного runId.

Переданные параметры находятся в `inputs/beam.json`, `inputs/phi.json`, `inputs/detector.json`. Фактический ввод C++ также находится в `execution/detector/input.json`. Выход и metadata Unity — в `execution/phi/unity/`. Сопоставляйте request, runId и metadata, а не только видимый угол.

## Внести ошибку без изменения эталона

```bash
cp validation/scenarios/E01.json /tmp/skif-wrong-axis.json
python3 - <<'PY'
import json
p='/tmp/skif-wrong-axis.json'
s=json.load(open(p))
s['scenarioId']='my-wrong-axis'
s['edges'][2]['axis']='Z'
with open(p,'w') as f: json.dump(s,f,ensure_ascii=False,indent=2)
PY
validation/.venv/bin/python -m validator validate-scenario --scenario /tmp/skif-wrong-axis.json
```

Ожидается REJECTED по S08 и отсутствие контрольного исполнения. Для демонстрации последствий можно повторить с `--diagnostic`: будут сохранены реальные данные, но решение останется REJECTED. Имя нового сценария не требует изменения Python-кода.

## Повторить и остановить

Повторите `demo` или `experiments --experiment E01`: при неизменных артефактах и правилах общие результаты переиспользуются, сценарный расчёт выполняется заново. `--no-reuse` заставляет выполнить общие проверки повторно.

Обычное завершение и обрабатываемые ошибки очищают только собственные временные контейнеры. При принудительном завершении процесса ОС проверьте `run-info.json`/`container.json` и останавливайте только конкретный созданный этим запуском контейнер:

```bash
docker stop --time 5 <точное-имя-skif-model-05-test-...>
docker rm <точное-имя-skif-model-05-test-...>
```

Не используйте `docker system prune`, массовое удаление контейнеров или остановку пользовательского `skif-model-05` ради демонстрации.

## Тесты

```bash
cd validation
.venv/bin/python -m pytest -q
cd ..
python3 -m unittest discover -s validation_demo -p 'test_*.py' -v
```

Pytest включает реальный C++-тест, если есть подготовленная сборка; отсутствие сборки обозначается skip. Реальные Unity T01–T12 и граничные случаи выполняет `validate-model --model model_05 --no-reuse`. Существующая `validation_demo` сохранена как контрольный пример.

## Архив для аудита

После выполнения используйте скрипт `validation/audit_zip.py` с путём к главному каталогу демонстрации (команда ниже приведена относительно корня supervisor):

```bash
validation/.venv/bin/python validation/audit_zip.py validation-results/<дата>-demo-<id> /tmp/skif-validation-audit.zip
```

В архив входят исходники подсистемы, контрактные данные, документация, исходники участвующих алгоритмов и первичные материалы выбранной демонстрации. Unity-сборки, виртуальные окружения, объектные файлы, бинарники и секреты не включаются. Для повторного исполнения бинарники нужно собрать; их фактические идентификаторы и сборочный manifest сохранены для сверки.
