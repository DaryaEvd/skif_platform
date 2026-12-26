# Интеграция model_05 с Java Supervisor

Дата проверки: 26 декабря 2026. Исходный commit: `5e9d949d9fa6d04a4c694aec18fbae813c1e6aa1`.

## Результат

Настоящая Unity model_05 запускается через POST Supervisor, работает в Docker и
возвращает через Supervisor фактические состояния Phi **до окончания движения**.
После завершения и удаления контейнера доступны последние состояние, публикации,
результат и логи. Исходники, физические алгоритмы и готовая Unity-сборка не изменены.
Kafka, WebSocket, БД, визуализация, общий ΔT и интеграция валидатора не добавлялись.

## Исходное состояние и причина ошибки

[Предыдущий аудит](model_observability_audit.md) прочитан полностью. До изменений
сохранены [git status](../test-results/supervisor-model-05/git-before.txt),
[commit](../test-results/supervisor-model-05/commit-before.txt),
[образы](../test-results/supervisor-model-05/image-before.json) и
[контейнеры](../test-results/supervisor-model-05/containers-before.txt).
Отслеживаемых пользовательских изменений не было; внешние `.idea/` и tar.xz сохранены.
Commit/push не выполнялись.

Прежние каталоги поменяли смысл, а Java продолжала считать номер каталога
идентификатором технологии и артефакта. Обнаруженные места:

| Место | Прежняя привязка | Изменение |
|---|---|---|
| ExperimentService.validate | PYTHON=model_01, C=model_02, UNITY=model_03 | разрешение modelId через каталог, проверка необязательных assertions |
| UnityModelExecutor.validatePackage | models/model_03/Builds/ModelApi | sourceRoot/buildDirectory из серверного определения |
| AbstractDockerModelExecutor | models/{клиентский modelPath}/Dockerfile.api | подготовка серверного image, проверка, использование неизменяемого image ID |
| unity-phi.json, README и Unity-тест | старое размещение и параметры | актуальные model_05, 90°/4.5°/с; тест берёт ожидаемые параметры из запроса |

ModelExecutorRegistry выбирает технологический executor, не каталог; StartJsonFactory
формирует параметры, ModelRunContext задаёт отдельный каталог и lifecycle запуска.
Их механизм сохранён. Старые Python/C defaults и передача E_start/E_end также сохранены.

## Минимальный каталог

Добавлен класс `ModelCatalog` с record `Definition` и ресурс
[src/main/resources/model-catalog.json](../src/main/resources/model-catalog.json).
Администратор может заменить весь каталог параметром
`--supervisor.models.catalog=file:/absolute/path/catalog.json` при старте Java.
Это серверная конфигурация, не поле пользовательского REST-запроса.

- modelId — идентичность вычислительной модели: `model_05`, `python`, `c`.
- technology — выбор существующего executor: UNITY/PYTHON/C.
- sourceRoot/buildDirectory — расположение проверяемого пакета.
- dockerfile/image — доверенные средства упаковки/развёртывания.
- launch — поддерживаемый контракт `docker-http-v1`; неизвестный способ отклоняется.
- version/scenario — версия контракта; buildId, manifestSha256 и фактический imageId
  фиксируются отдельно в `artifact.json` каждого запуска.

Клиенту достаточно modelId, name, order и parameters. Необязательные language,
version, modelPath допускаются только при совпадении с каталогом. modelPath больше
не используется для выбора файлов. Неизвестный modelId отклоняется HTTP 400 до регистрации.
Поле Docker image не входит в ModelRequest и не управляет запуском.

`python` и `c` закреплены на конкретные SHA-256 IDs ранее проверенных образов.
Исторические modelPath=model_01/model_02 сохранены только как совместимые assertions;
нынешние Unity-проекты этих каталогов не запускаются как Python/C. Если закреплённого
образа нет на другом хосте, следует загрузить именно его либо администратору явно
проверить и зарегистрировать новый артефакт. Автоматического восстановления старых
исходников или подмены моделью с похожим номером нет.

## Паспорта и согласование

Изучены validation/passports и все три адаптера validation/validator/adapters.
model_05.json содержит правильные modelId, HTTP Docker и локальную ось X/градусы,
но modelVersion/artifactDigest равны null, implementation — текст, artifact.path —
изменяемый tag. Нет путей server build/Dockerfile, версии Editor и политики проверки
manifest. Паспорта Python/CLI описывают иные контракты исполнения и не являются
плагинами Java. Поэтому паспорт не используется как исполняемый deployment catalog.

Согласование: modelId должен совпадать в паспорте, серверном каталоге, manifest и
readiness; версия контракта — в каталоге/scenario; конкретный buildId и imageId —
в evidence запуска, которые можно позже передавать валидатору как artifactDigest.
Паспорт остаётся описанием научного смысла/единиц/применимости. Перенос deployment
полей в паспорт возможен позднее с явной схемой; второй источник физической истины
здесь не создаётся. Визуализация должна использовать phi-local X и исходную ориентацию,
а не считать стартовый quaternion единичным.

## Образ, сборка и lifecycle

1. Проверяются modelId, buildId, scenario, Editor, DedicatedServer, обязательные файлы,
   полный набор sources/files и SHA-256 каждого исходника/бинарника. Проверка усилена
   до обнаружения добавленных/удалённых файлов; Editor автоматически не вызывается.
2. `docker image inspect` разрешает `skif-model-05:local` в неизменяемый image ID.
3. Отдельный краткоживущий проверочный контейнер запускает sha256sum для manifest и
   всех объявленных файлов `/app`. Manifest должен совпадать с локальным побайтно,
   хэши бинарников — с manifest. Проверочный контейнер удаляется в finally.
4. При отсутствии/несовместимости образа ищется ранее собранный tag с digest manifest.
   Если его нет, собирается образ с минимальным контекстом: только выбранный build и
   серверный Dockerfile. Старые images/tags не удаляются. Новому образу присваивается
   `skif-supervisor-build:model_05-<24 символа SHA-256 manifest>`; он проходит ту же проверку.
5. Сохраняются `image.id`, `artifact.json`, копия manifest; расчётный контейнер создаётся
   именно из image ID с уникальным именем, label владельца и localhost ephemeral port.
6. Readiness проверяет ready и modelId. Затем POST /api/v1/runs, опрос GET run,
   logs/publications, получение result/metadata, проверка размера/hash, допусков и
   параметров результата. Финальные публикации собираются до cleanup.
7. Сохраняются inspect, Docker logs, `/runs`; удаляется только собственный контейнер.
   Неподтверждённая очистка удерживает активный слот. Для каждого нового запуска новая
   инстанция Unity — её API рассчитан на один runId.

Оригинальный Dockerfile и scripts/model_05 не изменены. Ветка автоматической сборки
проверена отдельным серверным каталогом с отсутствующим tag, без удаления исходного
образа: [fallback evidence](../test-results/supervisor-model-05/fallback-http/summary.json).
Второй запуск использует уже собранный и проверенный образ. Контекст сохранён в
каталоге этого эксперимента; автоматической ротации файлов/образов пока нет.

## Контракт состояния

`GET /api/experiments/{id}/models/{order}/state` → HTTP 200 для существующей модели.
Неизвестные experimentId/order → 404.

| Поле | Значение |
|---|---|
| experimentId, runId, modelId | корреляция эксперимента, запуска, модели |
| status, stage, error | lifecycle Supervisor с модельным статусом при доступности; терминальная ошибка Supervisor имеет приоритет |
| modelStatus | последний статус, фактически полученный от модели; null до первого ответа |
| stateAvailable | получен ли snapshot |
| modelElapsedSeconds | модельное время из Unity, секунды |
| realElapsedSeconds | Stopwatch модели, секунды, не сетевое время |
| localOrientation | фактический локальный quaternion Phi x,y,z,w |
| accumulatedRotationDeg, remainingAngleDeg | фактический накопленный угол и остаток из Unity |
| receivedAt | UTC получения снимка Supervisor; не время GET клиента |
| lastPublicationSeq | номер публикации из того же GET run; не номер кадрового состояния |

До первого snapshot — stateAvailable=false, физические поля/receivedAt/seq=null,
status отражает подготовку. Во время движения — RUNNING и сохранённый снимок. Unity
обновляет snapshot каждый кадр, Supervisor опрашивает каждые 200 ms **плюс I/O**,
поэтому это последнее наблюдение, не гарантия чтения каждого кадра или real-time.
Между двумя состояниями lastPublicationSeq может не измениться. Страница публикаций
может уже содержать более свежий номер, чем предыдущий снимок: запросы независимы.

`model-status.json` заменяется атомарно вместе с receivedAt; читатель видит целый JSON.
Текущие физические поля берутся только из одного model snapshot, не склеиваются из
разных публикаций и не вычисляются по заданным скорости/углу. Файл сохраняется после
cleanup и читается после рестарта Java. При ошибке сохраняется последнее наблюдение,
status=FAILED, причина в error; если наблюдений не было, физические поля остаются null.
`modelStatus` позволяет отличить устаревший RUNNING от текущего FAILED Supervisor.

SUCCEEDED модели может наблюдаться во время сохранения результата/cleanup. Для
подтверждения завершения всего эксперимента дождитесь `/status`: COMPLETED и
modelStatuses["1"].status=SUCCEEDED. До готовности `/result` возвращает 409.

## Публикации и конкурентный доступ

Старый `/publications` возвращает NDJSON, совместимость сохранена. Фиксируется длина
полного префикса под тем же monitor, что используется для append; затем префикс
передаётся потоком, без недописанной последней строки и без загрузки истории в RAM.
Так же обработаны model logs.

Новый `/publications/page?after=0&limit=100` возвращает experimentId, runId, modelId,
items, nextAfter, hasMore, closed. after — исключающий cursor (seq > after), limit
1..1000. Следующий запрос использует nextAfter; повтор запроса с прежним after
намеренно повторяет страницу. after<0/некорректный limit → 400. До создания журнала —
пустая страница, closed=false. Для терминального запуска closed=true; hasMore при
этом может быть true, поэтому следует дочитать все страницы.

Сборщик проверяет runId каждой страницы и непрерывность seq, не принимает дубликаты,
пропуски или hasMore=true с пустой страницей. Cursor продвигается только после append.
Чтение ограничено limit+1 записей в памяти; сканирование с начала файла O(history),
индекса по byte offset пока нет. Page/append синхронизированы; большого журнала
в RAM нет. Для огромных историй нужна индексация и более узкие блокировки.
Файлы и cursors изолированы по experimentId/order, runId включает оба значения.

## Доказательные запуски финальной сборки

Параметры в обоих опытах: **90° и 4.5°/с**. Все пользовательские HTTP-запросы шли
только на Supervisor:18090. Docker CLI использован для независимого inspect/проверки
удаления, прямых HTTP-запросов к Unity в этом тесте нет. Скрипт регистрирует запросы,
UTC sentAt/receivedAt, HTTP code и исходные bytes каждого ответа. Публикации считаются
live только если после их получения Supervisor ещё вернул состояние RUNNING.

| experimentId | Разных live-углов | Разных live-углов публикаций | Всего публикаций | Итоговый угол, ° |
|---|---:|---:|---:|---:|
| 1798300081219 | 80 | 75 | 78 | 90.000157305 |
| 1798300081220 | 79 | 76 | 79 | 89.999979791 |

Image ID обоих запусков: `sha256:0082275238b82eaf2ccfdc56258be632d0ae20d8351f992a381b7643b3fc11fe`.
Build ID: `314a08311b9340f1848ef65ad71c4d4d`, Unity 6000.5.5f1.

- Первый контейнер: `ef90fdf61a93d66044ecbec5c2f3aed4660eb21f93b897a4e057883b6f733ce6`.
- Второй контейнер: `a274bf603d1277553367fbcaad7fc4cb6e30907908077e91b86eb9aa979a2070`.
- runId: `exp-<experimentId>-model-1` для каждого соответствующего эксперимента.

| Получено клиентом UTC | Статус | Модельное время, с | Реальное время модели, с | Угол Phi (накопленный), ° | Остаток, ° | Последняя публикация |
|---|---|---:|---:|---:|---:|---:|
| 2026-12-26T15:48:02.993068+00:00 | RUNNING | 0.028670 | 0.001746 | 0.129017 | 89.870983 | 1 |
| 2026-12-26T15:48:07.016103+00:00 | RUNNING | 4.032780 | 4.005429 | 18.147554 | 71.852446 | 16 |
| 2026-12-26T15:48:11.011261+00:00 | RUNNING | 8.039085 | 8.011542 | 36.176093 | 53.823907 | 31 |
| 2026-12-26T15:48:14.957023+00:00 | RUNNING | 12.042431 | 12.015038 | 54.191146 | 35.808854 | 47 |
| 2026-12-26T15:48:18.906365+00:00 | RUNNING | 16.044353 | 16.016948 | 72.199725 | 17.800275 | 62 |
| 2026-12-26T15:48:22.860318+00:00 | RUNNING | 19.796003 | 19.768517 | 89.082127 | 0.917873 | 76 |
| 2026-12-26T15:48:22.905024413Z (получено Supervisor) | SUCCEEDED | 20.029493 | 20.002968 | 90.000157 | -0.000157 | 78 |

Источники: [summary](../test-results/supervisor-model-05/final-live-http/summary.json),
[вся временная таблица](../test-results/supervisor-model-05/final-live-http/timeline.json),
[HTTP-запросы и ссылки на raw ответы](../test-results/supervisor-model-05/final-live-http/requests.jsonl).
Файлы экспериментов: [experiments](../test-results/supervisor-model-05/experiments).
[Финальная проверка файлов, hash результата, cleanup, build/reuse и исходного образа](../test-results/supervisor-model-05/verification.json).
Тест проверил непрерывные seq от 1 до lastPublicationSeq, равенство страниц финальному
NDJSON, совпадение состояния с result, отсутствие контейнеров и неизменность первого
архивного состояния после второго запуска. Чтение итоговых файлов не используется
вместо доказательства live-доступа.

## Тесты

- Исходные Java-тесты прошли до изменений: baseline-tests-authorized.log. Первый
  sandbox-запуск не получил доступ к Gradle lock вне workspace; это ограничение среды,
  а не падающий тест. Прежних падающих Java-тестов не обнаружено.
- `./gradlew test bootJar`: **27 тестов, 0 failures/errors/skipped**;
  [лог](../test-results/supervisor-model-05/final-verification-tests.log).
- Добавлены проверки каталога, неизвестного ID, несовместимых technology/version/path,
  отсутствующего/неподходящего manifest, live/terminal/failed state, cursor/limit,
  разделения запусков, конкурентных append/page и неизменяемого NDJSON-префикса.
- `test-supervisor-model-05.py`: два реальных запуска финальной сборки — PASS.
- Прежний `test-supervisor-integration.py`: реальная Python→C цепочка, ошибка Python
  с пропуском C, отмена работающего C, ранняя отмена — PASS. Закреплённые образы
  используются как исторические модели, а не новые model_01/model_02.
- `test-unity-supervisor.py`: успешная настоящая Unity и отмена — PASS; ожидания
  параметров актуализированы по штатному примеру.
- Ветка build/reuse дополнительно проверена двумя реальными запусками на :18091.
- Существующие тесты HTTP wrapper: **11 тестов, OK**; итог в wrapper-tests.log.
  Их изолированные тестовые subprocesses не использовались как доказательство model_05.

Результаты в test-results исключены существующим .gitignore: при передаче проекта
их следует приложить отдельно. Повторный тест требует нового каталога evidence.

## Изменённые файлы и границы расширения

Добавлены `ModelCatalog.java`, `model-catalog.json`, `ModelCatalogTest.java`,
`scripts/test-supervisor-model-05.py`, этот отчёт, ручная инструкция и коллекция Postman.
Изменены SupervisorController, ExperimentService, AbstractDockerModelExecutor,
UnityModelExecutor, PythonModelExecutor, CModelExecutor, ExperimentFiles,
ExperimentServiceTest, UnityModelExecutorTest, examples/unity-phi.json,
scripts/test-unity-supervisor.py и README. Внутренние record: ModelCatalog.Definition,
ExperimentFiles.JournalPage. StartJsonFactory, ModelRunContext, ModelExecutorRegistry
не потребовали изменения. Файлы моделей/Dockerfile/паспортов сохранены.

Вторую Unity-модель с тем же phi-relative-v1/API/manifest-контрактом можно подключить
записью каталога, проверенным DedicatedServer-пакетом и своим Dockerfile/image; modelId
должен совпадать с manifest/readiness. Одной записи недостаточно для произвольной
Unity-сцены: нынешний Unity executor проверяет Phi-параметры/результат и обязательные
Phi-исходники. Для другой физики потребуется отдельный профиль параметров/результата
и проверки артефакта, а в самой модели — совместимый lifecycle/наблюдаемость. Транспорт,
хранение, cursors и cleanup уже переиспользуемы. Другие Unity-модели не перерабатывались.

Сохраняются ограничения: один активный эксперимент на сервер, отдельный запуск Unity
без общей цепочки/ΔT; нет возобновления после аварии; нет гарантии каждого кадра;
без ротации диска/образов, без авторизации публичного сервера. Для демонстрации
используется localhost. На SIGKILL возможны осиротевшие контейнеры — штатный API cancel
и завершение Java предпочтительны. Контракт подтверждён для кинематического Phi,
не для всей станции и не как доказательство научной адекватности.

Будущей визуализации уже доступны quaternion Phi, накопленный/оставшийся угол,
модельные/реальные часы, lifecycle, время получения, publication seq/publishedAt и
run identity. Результат содержит исходную/конечную ориентации и ошибку допуска.
Нужно согласовать локальные оси и нулевую позу; вычисленные клиентом интерполяции
нельзя представлять как новые фактические состояния модели.

Тестовые Supervisor на :18090/:18091 штатно остановлены после проверок.
Список контейнеров совпадает с исходным; исходный image model_05 сохранён.
Коллекция Postman проверена как JSON; запуск её GUI/Runner в этой среде не выполнялся.
REST-сценарий проверен сохранёнными реальными HTTP-запросами Python-клиента.
