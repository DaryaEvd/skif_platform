# Ручная демонстрация model_05 через Supervisor

Все команды выполняются из корня `development/supervisor`. Открывайте в IntelliJ
именно этот Gradle-проект. Пример занимает около 20 секунд движения плюс подготовку
контейнера. Для наблюдения во время движения сначала подготовьте вкладки Postman.

## 1. Компоненты

- Ubuntu x86_64 и Docker Engine с запущенным daemon; пользователь, запускающий Java,
  должен успешно выполнять `docker ps` без интерактивного sudo.
- JDK **21** для сборки (Gradle toolchain), IntelliJ IDEA с Gradle JVM 21.
  Gradle устанавливать отдельно не нужно: используется `./gradlew` 8.13.
- Postman либо curl; Python 3 нужен для проверки build и автоматической демонстрации.
  jq необязателен, используется ниже для удобного чтения JSON.
- Полный исходный проект model_05 и его проверенный Linux DedicatedServer-пакет.
- Для **пересборки Unity**: Editor **6000.5.5f1** и Linux Dedicated Server Build Support
  (x86_64/Mono). Если готовый пакет прошёл проверку, запуск Editor не нужен.

```bash
java -version
./gradlew --version
docker version
docker ps
python3 --version
```

Тестирование Java исходников использует toolchain 21. В доказательном запуске
jar исполнялся установленной JVM 25.0.5.1; для повторения достаточно JDK 21.

## 2. Проверить Unity-сборку и образы

```bash
ls models/model_05/Builds/ModelApi/model.x86_64
ls models/model_05/Builds/ModelApi/UnityPlayer.so
ls models/model_05/Builds/ModelApi/model_Data/Managed/Assembly-CSharp.dll
python3 scripts/model_05/verify-build.py
```

Проверка должна завершиться кодом 0 и вывести buildId, manifestSha256, unityVersion.
Подтверждённый buildId: `314a08311b9340f1848ef65ad71c4d4d`. Проверяется весь набор файлов
и хэши, не только наличие executable. Не редактируйте исходники/manifest во время
демонстрации и не исправляйте хэши вручную. При необходимости новой сборки:

```bash
scripts/model_05/build.sh
```

Этот штатный скрипт использует установленный Editor, сохраняет прошлый каталог сборки
и проверяет новый. При другом расположении Editor задайте `UNITY_EDITOR`.

Подготовленный образ для модели:

```bash
docker image inspect skif-model-05:local --format '{{.Id}}'
```

Подтверждённый исходный ID:
`sha256:0082275238b82eaf2ccfdc56258be632d0ae20d8351f992a381b7643b3fc11fe`.
При другом корректном build ID/содержимом manifest image ID закономерно изменится.
Supervisor проверит соответствие образа пакету и сохранит фактический ID в evidence.

Образ можно подготовить штатным скриптом:

```bash
scripts/model_05/build-image.sh
```

Либо разрешить Supervisor собрать его при первом запуске: это происходит автоматически,
если настроенный image отсутствует/несовместим и есть проверенный build/Dockerfile.
Нужны доступ Docker к base `ubuntu:22.04` и, при отсутствии кэша слоя, сеть для apt.
Автоматическая сборка использует новый `skif-supervisor-build:model_05-<digest>`;
исходный tag не перезаписывается. Для демонстрации Python/C-образы **не нужны**.
Они нужны только для отдельного старого `/example` и закреплены digest в каталоге.
Не запускайте `scripts/model_05/run.sh`: контейнер создаёт сам Supervisor.

## 3. Собрать Java

```bash
./gradlew test bootJar
```

Ожидается BUILD SUCCESSFUL. Jar:
`build/libs/supervisor-0.0.1-SNAPSHOT.jar`.

## 4. Запустить из IntelliJ IDEA

1. File → Open → каталог `development/supervisor` (build.gradle); дождаться Gradle sync.
2. Project SDK и Gradle JVM → JDK 21.
3. Создать Application configuration для
   `ru.nsu.fit.evdokimova.supervisor.SupervisorApplication`.
4. Working directory → абсолютный путь к `development/supervisor`.
5. Program arguments:

   ```text
   --server.port=18090 --server.address=127.0.0.1
   ```

6. При другом working directory дополнительно задать
   `--supervisor.paths.project-root=/absolute/path/development/supervisor`.
7. Для отдельного каталога данных добавить
   `--supervisor.paths.experiments-root=/absolute/path/demo-experiments`.
8. Run; дождаться `Tomcat started on port 18090` и `Started SupervisorApplication`.

Если IntelliJ запущена до настройки прав Docker, перезапустите её после входа в
новую пользовательскую сессию. Не запускайте одновременно второй Java на том же порту
или с тем же experiments-root.

## 5. Альтернатива: терминал

```bash
java -jar build/libs/supervisor-0.0.1-SNAPSHOT.jar \
  --server.port=18090 --server.address=127.0.0.1 \
  --supervisor.paths.project-root="$PWD" \
  --supervisor.paths.experiments-root="$PWD/demo-experiments"
```

Оставьте этот терминал открытым. Для остальных команд используйте второй терминал.

## 6. Проверить готовность Supervisor

```bash
curl -fsS http://127.0.0.1:18090/api/experiments/example/unity
```

Ожидается HTTP 200 с modelId=model_05 и параметрами 90/4.5. Это проверка REST Java,
не готовности будущего контейнера: readiness Unity Supervisor проверит после создания.
Swagger: `http://127.0.0.1:18090/swagger-ui/index.html`.

## 7. Postman и точный запрос

Импортируйте [Supervisor_model_05.postman_collection.json](Supervisor_model_05.postman_collection.json).
В collection variables уже заданы baseUrl=`http://127.0.0.1:18090`, order=1,
experimentId (пустой до запуска), after=0. Выберите папку **Live demonstration**.

Запрос **02 Start experiment**:

```http
POST http://127.0.0.1:18090/api/experiments/start
Content-Type: application/json
```

Body → raw → JSON:

```json
{
  "experimentName": "model_05 live Phi 90 degrees",
  "models": [
    {
      "modelId": "model_05",
      "name": "Unity diffractometer Phi",
      "order": 1,
      "parameters": {
        "angleDeg": 90,
        "speedDegPerSec": 4.5
      }
    }
  ]
}
```

Язык, путь и версия определяются серверным каталогом. Полный совместимый пример с
этими необязательными assertions доступен в `/example/unity`. Произвольный путь или
Docker image клиент не выбирает.

Ответ HTTP **202** содержит `experimentId`, modelsCount и startTime. Post-response
скрипт коллекции автоматически сохраняет experimentId, очищает after и старые статусы.
Не вписывайте experimentId в запрос запуска — сервер создаёт новый идентификатор.

Через curl:

```bash
curl -fsS -H 'Content-Type: application/json' \
  --data-binary @src/main/resources/examples/unity-phi.json \
  http://127.0.0.1:18090/api/experiments/start
# Скопируйте число experimentId из ответа:
ID=1798300081219
```

Последнее число — пример из отчёта; для своего опыта подставьте **новый** ID.

## 8. Увидеть работающий Docker-контейнер

Сразу после POST, пока модель движется:

```bash
docker ps --no-trunc --filter "label=skif.supervisor.experiment=$ID"
```

При сборке/проверке образа контейнер ещё может не появиться. Повторите через секунду;
сначала может кратко появиться контейнер с суффиксом `-verify` (проверка хэшей).
Расчётный контейнер имеет имя `skif-exp-<ID>-1-<суффикс>` и опубликованный localhost-порт.
Этот порт для пользовательской демонстрации не требуется: все запросы идут через Java.
Проверяйте stage в `/status`: BUILDING → STARTING_CONTAINER → WAITING_API → MODEL_RUNNING.

## 9. Получать фактическое состояние Phi во время движения

Postman **03 Current Phi**:

```http
GET {{baseUrl}}/api/experiments/{{experimentId}}/models/{{order}}/state
```

Через curl:

```bash
curl -fsS "http://127.0.0.1:18090/api/experiments/$ID/models/1/state"
```

Повторяйте несколько раз до окончания 20 секунд. Ищите status=RUNNING,
stateAvailable=true и меняющиеся accumulatedRotationDeg, remainingAngleDeg,
localOrientation, modelElapsedSeconds, realElapsedSeconds. runId должен быть одним
и тем же. receivedAt — время получения Supervisor. lastPublicationSeq не обязан
меняться при каждом изменении quaternion: кадры обновляются чаще публикаций.
Накопленный угол отсчитывается от исходного положения, quaternion — локальная
ориентация относительно родителя, исходный quaternion не равен identity.

До первого snapshot возвращается HTTP 200, stateAvailable=false и null вместо
физических полей. Это ожидаемо во время подготовки. При ошибке status=FAILED,
error объясняет причину; последнее ранее наблюдавшееся состояние сохраняется.

## 10. Промежуточные публикации

Postman **04 New publications**:

```http
GET {{baseUrl}}/api/experiments/{{experimentId}}/models/{{order}}/publications/page?after={{after}}&limit=100
```

Скрипт автоматически сохраняет nextAfter в after. Повторный Send получает только
новые seq. Для чтения всей истории сбросьте after=0 в variables. Пустой items означает,
что новых публикаций пока нет; это не сбой. При hasMore=true сразу продолжайте чтение.

```bash
curl -fsS "http://127.0.0.1:18090/api/experiments/$ID/models/1/publications/page?after=0&limit=10"
# Возьмите nextAfter из ответа, например 10:
curl -fsS "http://127.0.0.1:18090/api/experiments/$ID/models/1/publications/page?after=10&limit=10"
```

Старая полная NDJSON-выдача сохранена:

```bash
curl -fsS "http://127.0.0.1:18090/api/experiments/$ID/models/1/publications"
```

## 11. Автоматический live-опрос в Postman

Collection Runner → выбрать **только папку Live demonstration**, iterations=1,
delay=250 ms. После запуска коллекция читает Current Phi → New publications →
Experiment status и повторяет эти три запроса, пока status эксперимента RUNNING.
При COMPLETED переходит к результатам/логам. Не выбирайте диагностическую папку с
Cancel вместе с основной. Кнопка Send отдельного запроса не запускает Runner-loop.

Для воспроизводимого доказательства с сохранением **всех raw HTTP-ответов** используйте
также скрипт (результатный каталог должен быть новым):

```bash
python3 scripts/test-supervisor-model-05.py \
  http://127.0.0.1:18090 test-results/my-model05-demo
```

Скрипт выполняет два реальных запуска, проверяет минимум пять различных промежуточных
углов и публикаций, последовательность seq, сохранность результатов и удаление
контейнеров. После неудачного теста проверьте статус и при необходимости отмените
именно свой ID через REST, прежде чем повторять.

## 12. Статус и итоговый результат

```bash
curl -fsS "http://127.0.0.1:18090/api/experiments/$ID/status"
```

Успех всего эксперимента — `status: COMPLETED`, у модели — `SUCCEEDED`.
Терминальный снимок модели может появиться чуть раньше окончания сохранения/cleanup;
для результата дождитесь COMPLETED. Иначе `/result` может вернуть HTTP 409.

```bash
curl -fsS "http://127.0.0.1:18090/api/experiments/$ID/results"
curl -fsS "http://127.0.0.1:18090/api/experiments/$ID/models/1/result"
curl -fsS "http://127.0.0.1:18090/api/experiments/$ID/models/1/logs"
curl -fsS "http://127.0.0.1:18090/api/experiments/$ID/logs?after=0&limit=100"
```

Ожидаются angleDeg=90, speedDegPerSec=4.5, накопленный угол близок к 90 с допуском
0.01°, модуль остатка ≤0.01°, исходный/конечный quaternion, оба времени около 20 с.
Это ожидаемый диапазон проверки, реальные числа приходят из Unity и отличаются между
запусками из-за кадрового шага. Физический алгоритм не заменён формулой на стороне Java.

## 13. Файлы на диске

По умолчанию: `<project-root>/experiment-data/<ID>/`. С терминальной командой выше:
`<project-root>/demo-experiments/<ID>/`.

```text
<ID>/
  configuration.json, status.json, events.log
  models/1/
    parameters.json, request.json, model-status.json
    artifact.json, image.id, model-api-build.json
    readiness.json, container.json, container-inspect.json
    result.json, metadata.json
    publications.jsonl, logs.jsonl, docker-commands.log, cleanup.json
    wrapper-files/                 # копия /runs контейнера
    build.log, build-context/       # только если Supervisor собирал образ
```

Docker stdout/stderr включены в docker-commands.log. receivedAt хранится в
model-status.json. artifact.json фиксирует конкретные buildId/imageId и digest manifest.
Ничего не требуется копировать из контейнера вручную.

## 14. Убедиться в cleanup и читать архив

После COMPLETED:

```bash
docker ps -a --filter "label=skif.supervisor.experiment=$ID"
cat "demo-experiments/$ID/models/1/cleanup.json"
curl -fsS "http://127.0.0.1:18090/api/experiments/$ID/models/1/state"
```

В docker ps -a нет контейнеров этого эксперимента; cleanup.json содержит removed=true.
Последний снимок и result всё ещё доступны. Они доступны и после обычного перезапуска
Java с **тем же experiments-root**. История после аварии не возобновляет вычисление:
прерванный эксперимент помечается FAILED/INTERRUPTED.

## 15. Повтор и отмена

Снова отправьте Start experiment. Коллекция сохранит **другой experimentId** и сбросит
after=0. Старый ID можно запросить отдельно — состояние не изменится, файлы находятся
в другом каталоге. Одновременно допускается один активный эксперимент на Java instance;
при слишком раннем повторе вернётся 409.

Для контролируемой остановки — отдельная папка **Diagnostics**, запрос Cancel:

```bash
curl -fsS -X POST "http://127.0.0.1:18090/api/experiments/$ID/cancel"
```

Дождитесь CANCELLED и удаления контейнера. Для отменённого запуска итогового result
может не быть, но последние наблюдения/публикации сохраняются. Останавливайте Java
Ctrl+C после завершения/отмены опыта; не используйте глобальные docker prune/rm.

## 16. Диагностика

| Симптом | Действие |
|---|---|
| Connection refused :18090 | Проверить Java console, порт, process и baseUrl Postman |
| Unknown modelId / HTTP 400 | Использовать model_05; проверить серверный catalog; не unity-phi/model_03 |
| technology/version/modelPath mismatch | Удалить необязательные assertions либо согласовать с записью каталога |
| UNITY_BUILD_MISSING | Полный ModelApi-пакет отсутствует: выполнить штатную Unity-сборку |
| UNITY_BUILD_INVALID / STALE | verify-build.py; восстановить согласованный пакет или пересобрать; не править digest вручную |
| IMAGE_INCOMPATIBLE в events | Проверить build.log: Supervisor пытается безопасно собрать корректный образ; старый не запускается |
| BUILD_FAILED | build.log, доступ Docker к ubuntu:22.04/apt, свободный диск, Dockerfile |
| DOCKER_ERROR / permission denied | docker ps от того же пользователя, что запускает IntelliJ/Java |
| API_NOT_READY / CONTAINER_EXITED | readiness-error.json, docker-commands.log, container-inspect.json; DedicatedServer, а не старый GUI build |
| stateAvailable=false | Подготовка ещё идёт либо сбой до первого снимка: прочитать status/error |
| Повторяются углы / seq | Повторный GET может опередить опрос Java; publication seq не счётчик кадров |
| Нет новых публикаций | Проверить after/nextAfter, RUNNING, дождаться следующего интервала (~0.25 с) |
| HTTP 409 на result | Дождаться COMPLETED либо проверить FAILED/CANCELLED |
| HTTP 409 на Start | Есть активный опыт или не подтверждён cleanup; проверить свой контейнер и журналы |
| После рестарта 404 старого ID | Проверить experiments-root и сохранённый каталог ID |
| FAILED/INTERRUPTED | Процесс Java прерван; проверить контейнеры по label, автоматического resume нет |

Подробные фактические результаты и границы реализации:
[supervisor_model_05_integration.md](supervisor_model_05_integration.md).
