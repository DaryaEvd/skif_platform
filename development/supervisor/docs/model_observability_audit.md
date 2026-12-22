# Аудит наблюдаемости вычислительных моделей СКИФ

Дата: 23 декабря 2026, Asia/Novosibirsk (первичные UTC-метки экспериментов — 22 декабря). Репозиторий: `development/supervisor`, commit **036c9dcdb20f9352bf6764c199bf73f20ca25168**. Исследованы текущие исходники, локальные артефакты и настоящие процессы. Алгоритмы и производственный код не изменялись. Kafka, WebSocket, Schema Registry и визуальный клиент не реализовывались.

## 1. Ответ на основной вопрос

**Сейчас доказан прямой доступ к промежуточному фактическому состоянию model_05, только для серверного сценария относительного вращения Phi.** Запрос `GET /api/v1/runs/{runId}` возвращает последний согласованный снимок: фактический локальный кватернион, накопленный угол, оставшийся угол, модельное и реальное время. `GET /api/v1/runs/{runId}/publications?after=0&limit=1000` возвращает последовательность снимков. Реальный 20-секундный запуск дал 110 ответов RUNNING и 76 различных промежуточных углов публикаций, полученных клиентом до окончания расчёта. Это **подтверждено реальным запуском**, а не чтением файла после завершения.

Вычисление можно наблюдать без остановки и повторной инициализации. Однако «в произвольный момент» означает последний законченный шаг Unity, а не прерывание шага точно в момент сетевого запроса. Снимок обновляется каждый кадр; HTTP обрабатывается между кадрами/шагами в главном потоке. Задержка ограничена только практически наблюдавшейся нагрузкой, жёсткой гарантии real-time нет. Опрос использует CPU и время кадра; доказано отсутствие сброса, но не побитовая независимость траектории от нагрузки.

**model_01–04:** состояния есть внутри Unity; сетевого интерфейса к ним в текущем коде нет. **model_06:** доступны финальный JSON и живой текстовый прогресс числа порождённых фотонов, но нет API согласованного состояния оборудования/детектора. **Supervisor:** сбор страниц публикаций уже написан, однако запуск нынешних моделей блокирует устаревшее соответствие путей. Прямой запуск model_05 работоспособен, сквозной запуск через текущий Java Supervisor — нет.

Для первого подключения визуализации рекомендуется **model_05/Phi**. Данных достаточно для воспроизведения её наблюдаемых ориентаций при согласованных локальных осях, родителях и нулевых положениях. Они не описывают все оси гониометра, линейное положение детектора и полное состояние станции.

## 2. Доказательства и границы аудита

Исходное рабочее дерево не содержало отслеживаемых изменений; вне каталога Supervisor были неотслеживаемые `../../.idea/` и `../supervisor_upd_2112.tar.xz`. Они сохранены. Первичный статус и commit: [git-status-before.txt](../test-results/observability-audit/git-status-before.txt), [commit.txt](../test-results/observability-audit/commit.txt). Новые материалы: эта документация, `scripts/observability-audit/`, `test-results/observability-audit/`; сборка Java в игнорируемом `build/`. Каталог результатов исключён из Git существующим `.gitignore`: для передачи аудита его надо приложить отдельно. Commit/push не выполнялись.

Обозначения ниже:

- **Р — подтверждено реальным запуском** в этом аудите; ограничения указаны рядом.
- **К — подтверждено исходным кодом**, без подтверждения текущей сборкой.
- **Д — заявлено в документации**, недостаточно для признания работоспособным.
- **О — отсутствует** в исследованном коде/интерфейсе.
- **Н — не удалось проверить** или нет идентифицированной подходящей сборки.

Наличие `public` C#-метода, DTO, Docker-образа с похожим названием или HTTP nginx не является внешним API расчёта. Для старых бинарников без source manifest соответствие новым C#-исходникам не установлено. Поиск транспортов проводился по исходникам `Assets`, включая HttpListener/TcpListener/WebSocket/экспорт JS; для model_01–04 сервер расчёта не найден. Камеры, UI, TextMeshPro и анимации разборки не классифицированы как физическое состояние.

### Реестр ссылок на код

Сокращения в таблицах означают следующие **полные пути**; после имени файла приводятся строки текущего commit, класс и метод. Номера строк относятся к исходникам, а не к старым бинарникам.

| Код | Каталог / файл |
|---|---|
| U1 | [models/model_01/WhiteBeamSlitBlock/SlitBlock/Assets/Scripts](../models/model_01/WhiteBeamSlitBlock/SlitBlock/Assets/Scripts) |
| U2 | [models/model_02/Kozubenko/Затвор монохроматического пучка/Assets/_Project/Scripts](<../models/model_02/Kozubenko/Затвор монохроматического пучка/Assets/_Project/Scripts>) |
| U3 | [models/model_03/monochromatic-beam-slit-block/Assets/Scripts](../models/model_03/monochromatic-beam-slit-block/Assets/Scripts) |
| U4 | [models/model_04/IonizationChamber/Assets/Scripts/Runtime/Exp_Scripts/BeamScenarioController.cs](../models/model_04/IonizationChamber/Assets/Scripts/Runtime/Exp_Scripts/BeamScenarioController.cs) |
| U5 | [models/model_05/Assets/Object/Script](../models/model_05/Assets/Object/Script) |
| C6 | [models/model_06/src](../models/model_06/src) |
| J | [src/main/java/ru/nsu/fit/evdokimova/supervisor](../src/main/java/ru/nsu/fit/evdokimova/supervisor) |
| W | [models/http_wrapper](../models/http_wrapper) |
| V | [validation/validator/adapters](../validation/validator/adapters) |

## 3. Сводная готовность

| Объект | Реализация и запуск | Docker / артефакт | Без GUI | Максимальная внешняя наблюдаемость |
|---|---|---|---|---|
| model_01, щели белого пучка | C#/Unity; UI-команды StepPos/StepNeg | К: nginx Dockerfile и WebGL wasm; идентифицированного headless API-образа нет | Н: нет Linux server build | **L0 К**; Transform и апертура внутри сцены |
| model_02, затвор | C#/Unity; BladeController/FSM, UI/StubShutterSignalSource | К: Dockerfile Xvfb/noVNC, `0729/builds.x86_64`, `build-my/builds.x86_64`; старый `monochr_puchok` не подтверждён как текущая сборка | Р: 0729 с `-batchmode -nographics` падает, exit 139 | **L0 К**; внутренние положения/FSM есть, HTTP расчёта нет |
| model_03, монохроматические щели | C#/Unity; команды и корутина фаз приводов | О: Dockerfile и runnable native build в текущем каталоге не найдены | Н: требуется сборка | **L0 К** с развитыми внутрипроцессными DTO/событиями; это ещё не L3 |
| model_04, ионизационная камера | C#/Unity; синхронный RefreshModel | К: nginx/WebGL Dockerfile и `build/b.x86_64` | Р: native build с `-batchmode -nographics` падает, exit 139 | **L0 К**; внутренние расчётные токи и потоки |
| model_05, дифрактометр | C#/Unity DedicatedServer 6000.5.5f1; HTTP → Update → StepServerPhi | Р: `Dockerfile.api`, `skif-model-05:local` | Р: Linux `-batchmode -nographics -modelApi` | **L4 Р для Phi**, не для всего гониометра |
| model_06, XRD | C++20, CLI `xrd input.json output.json`; worker threads | Р: готовый `validation/build/f1d12a22a5db4dc0953a7bc190ae52dc/xrd`; О: собственного Dockerfile/API-образа нет | Р: обычный CLI | **L1 Р + живой текстовый прогресс**; в расширенном смысле L2 через наблюдение процесса, без API статуса |
| Старый Python расчёт энергии | Python `test.py` в образе; W.Adapter | Р: `skif-model-python-api:test` | Р | **L2 Р**; только статус/логи, нет состояния механики |
| Старый C `difract` | native executable в образе; W.Adapter | Р: `skif-model-c-api:test` | Р | **L2 Р**; итоговая матрица 988×988, нет живых снимков |
| model_03_beam_python | Python-перенос SetSides, V/python_model.py:1–19 | К: функция из `validation_demo/chain.py`, без контейнера | К | L1 как вызов функции; **не оригинальная Unity model_03**, не использован вместо неё |

Образы `model1_new` / `model_1-model1` имеют entrypoint `/model1.o`, `model_2-model2` — `/model2.o`: похожие имена не подтверждают связь с нынешними model_01–02. `skif-model-unity-api:test` — исторический Phi-образ с ID `509d7216...`, а не runnable-пакет новых монохроматических щелей. Полные IDs/configs: [image-inventory.json](../test-results/observability-audit/image-inventory.json). Файлы и hashes: [artifact-inventory.json](../test-results/observability-audit/artifact-inventory.json).

### Проверка 17 требуемых свойств

Для U1–U4 внешним считается доступ из другого процесса; внутрипроцессные методы отдельно описаны ниже. «После завершения» для интерактивных сцен без понятия run не имеет штатной семантики.

| Свойство | model_01 | model_02 | model_03 | model_04 | model_05 | model_06 |
|---|---|---|---|---|---|---|
| 1. Язык | К C# | К C# | К C# | К C# | Р C# | Р C++20 |
| 2. Запуск | К Unity/WebGL | Р native, сбой | К Unity project | Р native, сбой | Р Docker/HTTP | Р CLI |
| 3. Dockerfile/готовый образ | К nginx / Н соответствие | К VNC / Н соответствие | О / О идентифицированный | К nginx / Н соответствие | Р / Р | О / О идентифицированный |
| 4. Headless | Н | Р сбой 139 | Н | Р сбой 139 | Р да | Р да |
| 5. Внешний API расчёта | О | О | О | О | Р HTTP | Р CLI, О HTTP |
| 6. Старт расчёта извне | О | О | О | О | Р POST runs | Р запуск процесса |
| 7. Статус во время работы | О | О | О | О | Р GET run | Р процесс/stdout, О structured API |
| 8. Текущее оборудование | О | О | О | О | Р Phi snapshot | О |
| 9. Промежуточный результат | О | О | О | О | Р orientation/угол | О image; Р progress |
| 10. Итоговый результат | О экспорт | О экспорт | О экспорт | О экспорт | Р result JSON | Р output JSON |
| 11. Ошибки/логи | К Unity Debug | Р crash log; К FSM | К Debug/command result | Р crash log | Р HTTP logs/error + Docker logs | Р stdout/stderr/exit; К output.error |
| 12. Повторное чтение без reset | О внешний | О внешний | О внешний | О внешний | Р GET и повтор того же POST | Р чтение файла; О запрос снимка |
| 13. Состояние во время RUNNING | О run | О run | О run | О run | Р да | О equipment snapshot |
| 14. Состояние после окончания | О контракт | О контракт | О контракт | О контракт | Р до удаления контейнера | Р итоговый файл |
| 15. runId | О | О | О | О | Р | О в самой модели; К добавляет валидатор |
| 16. Модельное/реальное время | О контракт | К deltaTime/t локально | К WaitForSeconds, без часов снимка | О часы снимка | Р оба + UTC lifecycle | К начальный timestamp/финальное время; Р duration |
| 17. seq состояния | О | О | О | О | Р публикации; О отдельный seq кадрового snapshot | О |

Доказательства строк 5–17: U5/UnityModelApi.cs `DispatchCore` 185–250, `State` 56–60, `Snapshot/Publish` 68–80; C6/main.cpp 6–18, performer/performer.cpp `run/get_output` 35–101; U1 `ShutterMoverController` 23–68, U2 `StubShutterSignalSource` 12–60, U3 `ExternalTelemetryDataSourceAdapter` 3–25, U4 `State/RefreshModel` 255,317–324. Готовность бинарников дополнительно проверена в разделе экспериментов.

## 4. model_01 — щели белого пучка

Источник фактического положения — **Transform.localPosition**, а не DTO, мотор, Rigidbody или Animator. `ShutterMoverController.Move` (U1/ShutterMoverController.cs:33–50) мгновенно изменяет одну координату с Clamp. `StepPos/StepNeg` (23–30) — команды шага, непрерывного движения с измеряемой скоростью здесь нет. `GetAxisValue` (53–64) только читает Transform. `AxisStatusView.Update/Refresh` (U1/AxisStatusView.cs:26–43) выводит координату и достижение предела.

`BeamController.Update/UpdateBeam` (U1/BeamController.cs:79–137) читает четыре положения, вычисляет доли перекрытия, размеры и центр апертуры, перестраивает mesh. Некоторые промежуточные величины — локальные переменные метода, готового persistent snapshot этого компонента нет. `DigitalTwinRuntime.cs` объявляет структуры, но текущие `ShutterMoverController` и `BeamController` их не используют. Нельзя считать наличие `ShutterMovementSnapshot` доказательством живого экспортируемого снимка.

| Параметр и смысл | Тип | Единица | Класс/поле и строки U1 | Обновление | Доступность извне | Визуализация |
|---|---|---|---|---|---|---|
| Фактическая координата шторки | float/Vector3 | локальная единица сцены; SI не подтверждена | ShutterMoverController.transform.localPosition, 33–64 | Move → Clamp | О HTTP; К GetAxisValue внутри Unity | Да, с калибровкой масштаба и оси |
| Вход шага/ось | float/Axis | единица сцены/enum | step, moveAxis, 16–17 | StepPos/StepNeg | Только UI/C# | Команда, не положение |
| Пределы | float | единица сцены | minLimit/maxLimit, 20–21,67–68 | Inspector | Только C# getters | Ограничения |
| Достижение предела | bool | — | AxisStatusView.Refresh.atLimit, 39 | сравнение координаты | Только UI | Индикация |
| Доли перекрытия L/R/T/B | float | 0..1 | BeamController.UpdateBeam.left01…bottom01,107–110 | GetBlock01 | О; локальные значения | Да |
| Ширина/высота апертуры | float | единица геометрии сцены | BeamController.UpdateBeam.width/height,119–120 | из четырёх перекрытий | Только Debug.Log,134–136 | Да, после явного сохранения снимка |
| Центр апертуры | float ×2 | единица сцены | shiftX/shiftY,125–126 | из cut | О | Да |
| Геометрия луча | Mesh, Vector3 | единица сцены | dynamicBeamMesh; beamOut,31,61,128–132,165+ | BuildBeamMesh | О | Это визуальное представление |
| Типизированное положение/нормализация/лимиты | readonly struct, float,bool,enum | сцена, 0..1 | DigitalTwinRuntime.ShutterMovementSnapshot,73–109 | ShutterMovementCalculator.CreateSnapshot,28–61 | О; в текущем mover не подключено | Потенциальный формат, не готовая телеметрия |
| Типизированная апертура/состояния | readonly struct | сцена, enum | DigitalTwinRuntime.BeamApertureSnapshot,111–159 | BeamApertureCalculator.Calculate | О; runtime-подключение не подтверждено | Потенциально |
| Время события | DateTime | UTC | EquipmentEventRecord.TimestampUtc,55,64 | конструктор record | О; журнал не подключён | Не часы расчёта |

WebGL размещается nginx (Dockerfile `models/model_01/WhiteBeamSlitBlock/SlitBlock/docker/Dockerfile`:1–14); сервер отдаёт ресурсы браузеру, сам расчёт Unity в nginx не выполняется. Подходящего native/server артефакта для опыта нет. Согласованное чтение четырёх шторок и производной апертуры потребует снимка после их обновления в главном потоке; отдельные getters не гарантируют общую границу шага.

## 5. model_02 — затвор

В U2/Shutter/Control/BladeController.cs:87–121 `Update` накапливает `t`, делает `Vector3.Lerp(fromPos,toPos,k)` и записывает **blade.position**. По окончании переключает FSM. `UpdateOpenness` (199–220) вычисляет открытие проекцией фактического положения на отрезок closedPoint→openPoint. Координатор принимает одноразовые команды из `StubShutterSignalSource`, затем публикует флаги в тот же внутрипроцессный `ShutterSignals` (U2/Shutter/Control/ShutterCoordinator.cs:80–174). Это не внешний транспорт.

| Параметр и смысл | Тип | Единица | Класс/поле (от U2) | Обновление | Доступность извне | Визуализация |
|---|---|---|---|---|---|---|
| Фактическая позиция заслонки | Vector3 | world units, метрический масштаб не доказан | Shutter/Control/BladeController.cs:19,99 blade.position | Update/Lerp | О HTTP | Да, согласовать basis |
| Фактическая открытость | float | 0..1 | BladeController.Openness01,57,199–220 | проекция позиции | К C# getter, О HTTP | Да |
| Движется | bool | — | BladeController.IsMoving/moving,62–64 | StartMove/Update/StopMotion | К C# | Да |
| Цель движения | Vector3,bool | world units, — | fromPos/toPos/targetIsOpen,66–68,185–196 | Open/Close → StartMove | О | Цель, не фактическое состояние |
| Прогресс интерполяции | float | нормированный | BladeController.t,65,96–99 | deltaTime × multiplier / moveTime | О | Не глобальные модельные часы |
| Длительность/ускорение | float | s, безразмерный множитель | moveTime/speedMultiplier,46,51 | настройка | О | Входные настройки, не измеренная скорость |
| Состояние, блокировка, авария | enum,bool | — | Shutter/Domain/ShutterStateMachine.cs:18,35,40; ShutterCoordinator.PublishSignals,166–170 | команды, завершение движения | К FSM/Signals, О HTTP | Да |
| Команды открыть/закрыть/reset/block/fault | bool | — | Shutter/Domain/ShutterSignals.cs:19–39 | StubShutterSignalSource; ClearCommands,86+ | Только C#/UI | Нельзя выдавать за состояние |
| Температура, давление, vacuumOk | float,float,bool | подписи °C/давления требуют контракта | ShutterSignals:69–79; ShutterCoordinator:172–174 | выбираются из normal/fault/blocked констант | О HTTP | Только как демонстрационные значения, не физический расчёт |
| Перекрытие луча, длина | float | 0..1, scene units | Shutter/Control/BeamOccluder.cs:92–107 | ComputeOpenFractionFromBounds | О | Расчёт по Renderer.bounds, визуальная геометрия |
| Ориентация/масштаб луча | Quaternion,Vector3 | —/scene units | BeamOccluder:103–109 | FromToRotation, scale | О | Визуальная трансформация |

Во время blocked/fault `BladeController.Update` останавливает движение (89–92), поэтому такие флаги нужны будущему снимку. Декомпозиция отдельно двигает Transform деталей; будущий экспорт должен различать физическое положение и разборку. Rigidbody/Animator не являются источником движения данного контроллера. Отдельных model time, runId, seq и финального экспортируемого результата нет.

Dockerfile в корне Unity-проекта запускает Xvfb, x11vnc и noVNC (`start.sh`:3–13), а не headless HTTP-модель. Для проверки без GUI оригинальная сборка `0729` смонтирована read-only в образ с Unity Linux dependencies; процесс упал с SIGSEGV/139. Это доказывает сбой именно проверенной комбинации бинарника и среды, а не невозможность исправной DedicatedServer-сборки. `build-my` отдельно не проверялся; соответствие обоих старых бинарников нынешней FSM не доказано.

## 6. model_03 — монохроматические щели

Здесь уже есть разделение логики и визуализации и богатая внутренняя телеметрия. `ShutterController.OnCommandRequested` (U3/logic/ShutterController.cs:134–181) принимает цель; `SendPhases` (184–224) выдаёт фазы через SubD15Port и `yield return new WaitForSeconds(stepInterval)`. Главный поток не блокируется ожиданием всего движения. Но это не частота реального аппаратного таймера: период корутины зависит от кадров.

Фактическая цепочка: фазы → `StepperMotorModel.TryApplyPhase` → угол мотора → `RotatingMechanismModel.UpdateAngle` (сглаженный visual angle) → `CarriageModel.TryCompute` → `CarriageFollower.OnCarriageMoved` → `ShutterStateModel.ApplyPositionDelta`. Таким образом поле `actualPositionMm` **не независимый энкодер**: оно накапливает дельты механизма, в цепочке которого участвует визуальное сглаживание. Не следует обещать физическую точность по одному названию поля.

| Параметр и смысл | Тип | Единица | Класс/поле и файл U3 | Обновление | Доступность извне | Визуализация |
|---|---|---|---|---|---|---|
| Фактические положения 4 осей | float ×4 | mm | model/ShutterAxisState.cs:12 actualPositionMm; logic/ShutterController.cs:262–265 m1…m4ActualPositionMm | model/ShutterStateModel.ApplyPositionDelta,124–130 | К DTO внутри процесса; О сеть | Да, после проверки связи с кинематикой |
| Цели 4 осей | float | mm | ShutterAxisState.targetPositionMm,11 | TryCreateMoveCommand,44–86 | К domain, отсутствуют в текущем snapshot DTO | Командная цель |
| Пределы 4 осей | float | mm | ShutterAxisState.minPositionMm/maxPositionMm,9–10 | InitializeAxis | К domain | Да |
| Движение/состояния | bool,enum | — | ShutterAxisState.isMoving; ShutterStateModel.equipmentState/positionState,19–20 | MarkMovementStarted/Completed; range checks | К ShutterStateSnapshotDto | Да |
| Фаза и число шагов | int | индекс, шаг | model/StepperMotorModel.cs:21–23 currentPhase/stepCounter | TryApplyPhase,32–78 | О сеть, private | Диагностика |
| Угол мотора | float | deg, нормирован 0..360 | logic/StepperMotor.cs:26 currentAngle; dto/StepperMotorStateDto.cs:9 | события фазы | К GetStateSnapshot,130–139 | Да, не использовать для числа полных оборотов |
| Номинальная скорость мотора | float | rpm | StepperMotor.currentRPM,27; StepperMotorModel.ComputeNominalRpm,92–101 | stepFrequency/4/stepsPerRevolution | К DTO | Расчётная номинальная, не измеренная |
| Визуально сглаженный угол | float | deg | model/RotatingMechanismModel.cs:8 currentVisualAngle | UpdateAngle,15–20 | К RotatingMechanismStateDto | Да как visual state; не encoder |
| Каретка, позиция и дельта | Vector3 | scene units, формула mm/1000 | model/CarriageModel.cs:40–60; dto/CarriageStateDto.cs:9–10 | TryCompute | К DTO/events | Да, явно local frame |
| Дельта шторки | Vector3,float | сцена→mm | logic/CarriageFollower.cs:52–73 | axis sign и followerUnitToMm | К ApplyDelta | Нужны ось/знак/масштаб |
| Нижняя/верхняя/левая/правая апертура | float | SetSides принимает mm; state делится на 1000 | model/BeamModel.cs:48–55; dto/BeamStateDto.cs:10–13 | SetFromMotorStatesMm,88–96 | К DTO, О HTTP | Да; проверить базовую апертуру и единицы |
| Ширина/высота, смещение центра | float | внутренние единицы BeamModel | BeamModel.RecalculateDerivedValues,146–152 | суммы/полуразности | К BeamStateDto.width/height/centerOffsetX/Z | Да |
| hasBeam / intensity / length | bool,float | — / относительная / сцена | dto/BeamStateDto.cs:8–14 | BeamModel.SetHasBeam/SetIntensity/SetLength | К DTO | Да; физическая единица интенсивности не объявлена |
| Концевик | bool | — | logic/LimitSwitch.cs:23–26 IsActivated | Update/CheckIntersection,43–84 | К getter/пин SubD15Port | Да, геометрический bounds-тест |
| Команда/время/ошибка команды | DTO,string | UTC | model/ShutterStateModel.cs:75–83,54–69 | TryCreateMoveCommand | К событие | Не номер/время состояния |

`ExternalTelemetryDataSourceAdapter.PublishState/GetLastSnapshot` (U3/integration/ExternalTelemetryDataSourceAdapter.cs:7–25) сохраняет/возвращает ссылку на последний объект, без сериализации и сети. Аналогично `ProductionEquipmentDataSource` (11–35) содержит TODO транспорта. `EquipmentStateAggregator` (U3/core/EquipmentStateAggregator.cs:26–79) публикует событие при обновлении каждого компонента: комплексный снимок может содержать компоненты разных шагов. `ShutterController.OnSystemSnapshotChanged` (421) пуст. Экспорт полного агрегата отсутствует; гарантии неизменяемости и единой границы шага не реализованы.

Практический запуск оригинальной Unity model_03 не выполнен: в каталоге есть исходники, но нет runnable-сборки и Dockerfile. Python-перенос из валидатора не использован как замена. Для интеграции можно опереться на текущие DTO, но потребуется снимок после завершения обновлений, deep copy и серверный транспорт.

## 7. model_04 — ионизационные камеры

Это дополнительная вычислительная модель. В U4 `RefreshModel` (317–324) синхронно рассчитывает `RuntimeState`, применяет визуальное состояние и вызывает `ModelUpdated`. `State` (255) возвращает сохранённую структуру. `Update` (302–306) делает пересчёт только при `autoRecalculateEveryFrame`, поле по умолчанию false (228). Длительного отдельного run, асинхронного worker, промежуточного HTTP или экспорта результата нет. Включённый noise означает, что `RefreshModel` не должен вызываться для обслуживания GET: это новое вычисление, а не чтение.

| Параметр и смысл | Тип | Единица | Класс/поле U4 | Обновление | Доступность извне | Визуализация |
|---|---|---|---|---|---|---|
| Вход энергии/потока | float | keV, photon/s | SourceSettings.energyKeV/nominalFluxPhPerSec,111–112 | UI/настройка | К public C#, О HTTP | Вход, не результат |
| Щели и выравнивание | float | mm | SourceSettings.slitWidthMm/slitHeightMm/alignXmm/alignYmm,113–116 | UI | О HTTP | Вход геометрии |
| Открытые затворы | bool | — | SourceSettings.frontendShutterOpen/stationShutterOpen,119–120 | UI | О HTTP | Входные флаги, не моделирование движения заслонки |
| Эффективное наличие пучка | bool | — | RuntimeState.effectiveBeamOn,194 | EvaluateRuntimeState,541 | К State | Да |
| Потоки источника/трёх участков | float | photon/s | RuntimeState.sourceFlux/fluxSegment1–3,195,198–200 | EvaluateRuntimeState,538–587 | К State/event | Да для интенсивности/подписей |
| Мощность | float | W | sourcePowerW/whiteBeamPowerW,196–197 | 554–555 | К State | Да |
| Пропускание/поглощение образцов | float | доля | sample1/2Transmission,absorptionSample1/2,201–206 | 557–562 | К State | Да |
| Коэффициенты образцов | float | 1/mm | sample1Mu/sample2Mu,203–204 | EvaluateSampleMu | К State | Подписи |
| Поток на камеру/после окна | float | photon/s | ChamberState.fluxIn/fluxAfterWindow,183–184 | EvaluateChamber,591–623 | К State.chamber1–3 | Да |
| Поглощение/пропускание/сбор заряда | float | доля | ChamberState.absorbedFraction/transmittedFraction/collectionEfficiency,185–187 | EvaluateChamber | К State | Да |
| Ток камеры | float | A | ChamberState.currentA,188 | 615–621 | К State/event | Да |
| Газ, давление, напряжение, размеры, температура | enum,float | bar,V,mm,°C | ChamberSettings,159–177 | UI/ClampParameters | К public fields | Входы |
| Материал/видимость луча и образца | Material,bool | — | ApplyVisualState,821+ | от RuntimeState | О API | Визуализация, не отдельное физическое состояние |

Linux-бинарник `build/b.x86_64` существует, но headless-проба в Docker завершилась SIGSEGV/139 и сообщением об отсутствующем `all_objects_descriptions_by_id.json`. Нельзя утверждать, что именно отсутствие JSON вызвало native crash. WebGL Dockerfile отдаёт статику nginx и не заменяет headless-расчёт. Соответствие старого бинарника текущему U4 не подтверждено.

## 8. model_05 — публикации, состояние и API

### Источник истины и потоки

Источник ориентации — **MoveObj.phiObj.localRotation**. `BeginServerPhi` (U5/MoveObj.cs:1768–1773) устанавливает входные angle/speed. `StepServerPhi` (1776–1791) изменяет Transform через `Rotate(..., Space.Self)` и уменьшает остаток. `UnityModelApi.Update` (101–155) вызывает этот шаг, измеряет относительный кватернион до/после и накапливает реально пройденный угол. Это не подстановка `speed*time` в HTTP-ответ.

Обычный `MoveObj.Update` в server mode сразу возвращается (1022–1024), двойного шага нет. `UnityServerMode.PrepareScene` (U5/UnityServerMode.cs:10–28) устанавливает timeScale=1, блокирует UI, останавливает движения и делает Rigidbody kinematic. Поэтому подтверждённый сценарий — кинематическое Phi, не динамика твёрдого тела и не все интерактивные сценарии. `FixedUpdate`/Animator для серверного шага не используются.

`UnityHttpServer.ListenForRequests` (U5/UnityHttpServer.cs:74–95) принимает запрос в отдельном потоке, ставит `Dispatch` в очередь; `Update` (443–459) выполняет её на главном потоке. `State()` выдаёт deep clone snapshot (UnityModelApi:56–60). Запрос не читает движущийся Transform конкурентно с шагом. Сетевые записи и файловый I/O выполняются синхронно: перегрузка очереди/медленный клиент/большие страницы могут задерживать кадр. Во время проверенного движения очередь обслуживалась.

### Поля и назначение

| Параметр | Тип | Единица | Класс и поле/метод | Обновление | Доступность извне | Визуализация |
|---|---|---|---|---|---|---|
| angleDeg | double→float32 | deg | UnityModelApi.angle; DispatchCore:212–218 | POST; (0.01;360] | request, final result | Вход относительного движения, не текущий угол |
| speedDegPerSec | double→float32 | deg / модельную s | UnityModelApi.speed; MoveObj.speedPhi | POST; (0;36] | request, final result | Заданная скорость, не отдельное измерение |
| accumulatedRotationDeg | double | deg | UnityModelApi.accumulated,118–120; SignedXDelta,88–94 | сумма фактических приращений Transform | snapshot, publications, result | Да, относительный угол от начальной ориентации |
| remainingAngleDeg | double | deg | Snapshot:69; result:125,134 | angle−accumulated | snapshot, publications, result | Да, допускает небольшой отрицательный остаток |
| localOrientation | Quaternion→JSON x,y,z,w | безразмерный | Snapshot:71, motion.phiObj.localRotation | каждый Publish | snapshot/publications | Основной фактический pose Phi |
| initialLocalOrientation | Quaternion | — | initial, Initialize:51; result:133 | исходная сцена | readiness: sceneInitialLocalOrientation; result | Нулевой baseline; не равен identity |
| currentLocalOrientation | Quaternion | — | DispatchCore/readiness:193 | чтение Transform на главном потоке | readiness, даже при 503 used | Текущее физическое для данного кинематического сценария |
| finalLocalOrientation | Quaternion | — | result:133 | при завершении | result | Итоговый pose |
| orientationErrorDeg | double | deg | OrientationError:95–100; Update:127 | только завершение | result; при нарушении FAILED/error | Ошибка верификации, **не поле промежуточного snapshot** |
| modelElapsedSeconds | double (сумма float dt) | s | modelElapsed,110,115–120 | Time.deltaTime на шагах | snapshot/publications/result | Временная шкала модели |
| realElapsedSeconds | double | s | Stopwatch clock; Snapshot:70 | elapsed на создании snapshot | snapshot/publications/result | Время расчёта; после конца заморожено |
| runId/lifecycle | string/UTC/status | UTC ISO 8601 | State:56–60; Transition:81–86 | acceptance/start/finish | GET run, pages | Корреляция и статус |
| seq/publishedAt | int/string | порядок/UTC | Publish:77 | публикация | publications; lastPublicationSeq в GET run | Порядок и время дискретных кадров |
| Положение других осей | Transform | local rotation; detector localPosition | MoveObj.Phi/Omega/Kappa/Theta/Detector,20–103 | интерактивный Update | **О в server snapshot** | Нужен отдельный контракт/калибровка |
| Цели/скорости/флаги других осей | float,int,bool | углы/сцена, legacy units | MoveObj.Pres* / relativeMove* / absoluteMove* / chek*,24–108 | NewMoveComponent и interactive Update | О server API | Не принимать Pres* за фактические позиции |
| Коллизия | bool | — | RayTarget.IsColliding,9; OnCollisionEnter/Exit,33–57 | physics callback | О snapshot | Не подтверждённая блокировка серверного Phi |

В legacy-UI имена Omega/Kappa имеют исторические перестановки (`RayTarget.cs`:43–44, `NewMoveComponent.ResetAxis`:2081–2088). Detector отображается как `localPosition.z * 100` (RayTarget:45), поэтому единицу нельзя без калибровки объявить миллиметрами. Эти ограничения не относятся к измеренному локальному X-вращению Phi.

### Где и когда появляются публикации

1. `UnityModelApi.Publish` (73–80) создаёт snapshot; первая принудительная публикация — в `Update`, сразу после `BeginServerPhi`, перехода в RUNNING и запуска часов (106–112), до первого шага движения.
2. `Snapshot()` выполняется **каждый вызов Publish**, то есть каждый шаг. Запись новой публикации происходит не чаще одного раза в 0.25 реальной секунды (76), с квантованием кадрами. Это около 4 Hz, не гарантированная частота.
3. Элемент: `{seq, publishedAt, values:{accumulatedRotationDeg,remainingAngleDeg,modelElapsedSeconds,realElapsedSeconds,localOrientation}}`. runId находится в оболочке HTTP-страницы; сам элемент runId не содержит.
4. Каждая публикация немедленно дописывается в `publications.jsonl`, затем в список в памяти (78–79). HTTP читает список, а не файл. Доступна во время RUNNING — **Р**.
5. Финальная публикация принудительна (130); аналогично отмена (231) и ошибка (153). Последняя публикация может быть ближе 250 ms к предыдущей.
6. `GET .../publications?after=N&limit=M` возвращает `seq>N`, `nextAfter`, `hasMore`, `closed` (237–246). Предел M:1..1000. Это существующий endpoint, отдельного streaming-транспорта нет.
7. Последнее состояние получается **одним GET run**, без `/state`. `lastPublicationSeq` — номер последней записанной публикации, **не номер snapshot**. Между публикациями snapshot новее её values; нельзя склеивать их как одну запись sequence.
8. `status.json` обновляется при переходах, а не каждый кадр (61,81–86). Чтение этого файла вместо HTTP может вернуть устаревший снимок; для живого наблюдения нужен API или publications.jsonl.
9. `publications.json` создаёт Python-валидатор **после** результата, собирая страницы API (`scripts/model_05/validate.py`:161–169). Это экспорт истории, а не источник публикаций Unity.
10. T05 — идемпотентность: повтор POST, равенство acceptedAt/startedAt и отсутствие сброса (189–198), затем единичные acceptance/start в логах и монотонность истории (209–220). T03 проверяет один промежуточный RUNNING (181–185). Сам T05 не доказывает получения нескольких публикаций до конца; новый диагностический тест проверяет именно это.
11. Публикации не ограничены Python-валидатором: Java `AbstractDockerModelExecutor.collect/journals` уже читает их, но текущая маршрутизация до запуска model_05 не доходит (раздел 11).
12. После рестарта контейнера HTTP-история не восстанавливается из файлов; одна инстанция принимает один runId. Новый запуск требует новой инстанции. Сохранённые файлы доступны отдельно, но готового API их повторного открытия нет.

### Реальные маршруты

| Метод / путь | Назначение и условия | Код |
|---|---|---|
| GET `/api/v1/readiness` | Начальная/текущая ориентация, ready; после принятия run — 503 CONTAINER_ALREADY_USED | UnityModelApi.DispatchCore:188–194 |
| POST `/api/v1/runs` | Только runId,experimentId,parameters; Content-Type application/json; 202; тот же запрос повторно 200; конфликт 409 | 195–220 |
| GET `/api/v1/runs/{runId}` | lifecycle + последний snapshot | 222–236 |
| GET `/api/v1/runs/{runId}/publications?after=0&limit=1000` | страницы существующих публикаций | 237–246 |
| GET `/api/v1/runs/{runId}/logs?after=0&limit=1000` | журнал модели с seq/timestamp/stream/message | 237–246 |
| GET `/api/v1/runs/{runId}/result` | только SUCCEEDED; до конца 409 RESULT_NOT_READY | 248–250 |
| GET `/api/v1/runs/{runId}/result/metadata` | schema/units/size/hash/downloadUrl | 141–144,248–249 |
| POST `/api/v1/runs/{runId}/cancel` | остановить движение, CANCELLED; не запрос наблюдения | 226–233 |
| GET `/api/scanner/state` | только строка `state`, без углов/pose | UnityHttpServer:135–149,422–429; NewMoveComponent.GetState:2100–2104 |
| GET `/api/scanner/health` | legacy health; не готовность к новому run | UnityHttpServer:141–143 |

`GET /api/v1/runs/{runId}/state` **отсутствует** (проверено HTTP 404). Legacy POST `/api/scanner/...` выключены в server mode, 409 (UnityHttpServer:96–99). Они не являются способом управлять дополнительными осями в проверенном headless-сценарии.

Для нового контейнера:

```bash
PORT=18085 CONTAINER=skif-phi-observation scripts/model_05/run.sh
curl http://127.0.0.1:18085/api/v1/readiness
curl -H 'Content-Type: application/json' -d '{"runId":"phi-observation","experimentId":"observation","parameters":{"angleDeg":90,"speedDegPerSec":4.5}}' http://127.0.0.1:18085/api/v1/runs
curl http://127.0.0.1:18085/api/v1/runs/phi-observation
curl 'http://127.0.0.1:18085/api/v1/runs/phi-observation/publications?after=0&limit=1000'
curl http://127.0.0.1:18085/api/v1/runs/phi-observation/result
```

Пример предназначен для новой инстанции, а не для повторного использования уже выполненного audit run.

## 9. model_06 — состояние и прогресс C++

`main` (C6/main.cpp:6–18) читает argv[1], создаёт Performer, вызывает `run(&std::cout)`, **после его возврата** `get_output()` и только затем открывает argv[2]. HTTP, stdin-команд запроса состояния и промежуточного output.json нет. Ошибки парсинга верхним main не перехватываются; доступны stderr и exit code. Ошибки trace workers могут попасть в поле output.error (`performer.cpp`:53–56,94–96).

| Параметр | Тип | Единица/семантика | Класс/поле и строки C6 | Обновление | Доступность извне / визуализация |
|---|---|---|---|---|---|
| spawned/not_spawned | atomic uint64 | фотоны, начатые / пропущенные | performer/performer.h:32–34; .cpp:49–55 | worker | Через вычисленный stdout %, не raw API; прогресс |
| target_num_photons | uint64 | фотоны | Performer, .cpp:32 | exposure_to_count | Только вывод процента |
| progress | double | % | Performer.run:62–73 | busy loop с flush | Р живой stdout; не готовность результата |
| Начальное/конечное model time | phys::Time (double) | s | Performer.start_model/end_model, .h:28–30 | constructor / после join | Финальный timestamp, не живые часы |
| Реальное время | chrono TimePoint / duration | s | start_real/end_real; get_output:97–98 | start/end run | Финальный calculation_duration |
| Геометрия оборудования | JSON, CoordinateSystem | mm, rad во входе | source/slit/slit.cpp:41–67; sample/sample.cpp; detector/Pilatus3R1M/pilatus.cpp:101–112 | создание объектов | Статический вход, итог echo; не движение гониометра |
| Положение/направление/энергия фотона | Photon/Vector3/Energy | внутренние единицы phys | tracer/tracer.cpp `trace_one`:42+ | по шагам трассировки | О live export |
| Треки | vector + mutex | события фотонов | tracer/tracer.cpp:45+, `keep_track` | только если включён флаг | Performer не передаёт true; to_json:23–27 не сериализует track |
| Счётчики пикселей/overflow | atomic uint32/bool | counts | detector/Pilatus3R1M/pilatus.cpp:36–49 | activate_pixel | Только финальный image_CSR; не согласованный live image |
| Изображение | JSON rows/cols/vals | counts | Pilatus3R1M.to_json:80–98 | после workers.join | Р финальный результат |

`spawned++` происходит **до** `trace_one`, поэтому 100% stdout может появиться до окончания последнего фотона, join и сериализации. Нельзя использовать его как SUCCEEDED. Чтение отдельных atomic пикселей безопасно от разрыва одного счётчика, но не обеспечивает согласованный снимок всей матрицы. `error` — общая string без показанной синхронизации между workers; многопоточная ошибка и корректность физики этим аудитом не сертифицированы.

Формула текущего `end_model` — `start_model + spawned * exposure_time / initial_random_seed` (performer.cpp:82–84). Это факт исходника; не следует трактовать полученный timestamp как проверенную физическую временную шкалу. Формула не изменялась.

Готовый проверенный бинарник создан существующим `validation/build.py`: копирование исходников, технические замены include/имён полей и типа константы, компиляция C++20. Исходники `models/model_06` не изменены. Для запуска выбран бинарник из `validation/artifacts.json`, проверены digest бинарника и **все hashes исходного дерева по manifest**. Это сборочная копия C++ модели, а не Python-аналог. Root CMakeLists собирает библиотеки/tests, не содержит готовой цели main/xrd; непосредственно «cmake build» нельзя считать доказательством готовности CLI.

Для наблюдения целесообразно сначала адаптировать CLI: читать stdout по `\r`, а не только `readline`, ограничивать частоту записи, хранить последний progress и phase (starting/tracing/finalizing/finished). Это даст L2 без вмешательства в математику. Для промежуточной матрицы нужен отдельно согласованный механизм снимков между вычислительными пакетами; простая выдача `get_output` конкурентно с workers не даёт L4.

## 10. HTTP wrapper, валидатор и исторические результаты

`W/adapters.py` обслуживает только kind `python` и `c` (24–35), команды `/opt/model/test.py` и `/opt/model/difract` (67–80). Схемы — старые `E_input,h_*` и `E_start,E_end,sU,...` (38–65), результаты — энергия или img 988×988 + error_rate (82–106). Это не адаптер новых C# щелей/затвора и не адаптер `XRD input.json output.json` model_06.

`W/server.py Runtime.accept/execute` (68–95,127–187) запускает subprocess в worker thread; отдельные потоки читают stdout/stderr, ThreadingHTTPServer обслуживает запросы. GET читает состояние под RLock; нет блокировки на всё время расчёта. `publications=[]` создан (54), но **нигде не наполняется**; lastPublicationSeq остаётся 0 (90). Наличие `/publications` (285–315) не означает наличие промежуточного результата. В реальных Python/C smoke-прогонах вернулись пустые items, closed=true после конца.

Результаты старых образов: Python `E_start=E_end=31.515151515151487`; C — `max_dA=8.918649198225745`, `min_dA=3.3706340296869177`, `img` 988×988 и error_rate. Сохранены [legacy-python](../test-results/observability-audit/legacy-python) и [legacy-c](../test-results/observability-audit/legacy-c). Штатный smoke наблюдал RUNNING (и FINALIZING у C), но сохраняет исходные ответы лишь итоговых запросов; это ограничение явно отмечено в execution-summary.json. Непрерывная история сырых ответов до конца полностью сохранена для главного эксперимента model_05.

`V/unity_http.py:8–20,53–74` использует Bench из scripts/model_05/validate.py, создаёт отдельный контейнер, сохраняет evidence, ожидает результат. `V/cpp_cli.py:10–30` блокируется на subprocess.run до 30 секунд; stdout/stderr сохраняет файлами, онлайн-состояние не предоставляет. `V/python_model.py:1–19` явно обозначен как перенос функции, не Unity model_03. Возможности Python DAG/паспортов не являются возможностями Java Supervisor.

Исследованы существующие `experiment-data`, `test-results` и `validation-results`, в том числе `validation-results/model_05/live-20261221-01/report.json` и номинальные exports публикаций, а также manifests в `validation/build/`. В верхнем `experiment-data/*/models/*/publications.jsonl` непустых журналов не обнаружено ([инвентаризация](../test-results/observability-audit/historical-publications.json)). Старые API-тесты Python/C и Unity-интеграционные каталоги относятся к прежним пакетам/путям; они не устраняют ошибку запуска текущего commit. Документация `README.md:168–186` всё ещё описывает Python=model_01, C=model_02, Unity=model_03. `docs/model_05_validation.md:28` фиксирует исправление modelId и Dockerfile для прямой model_05; Java mapping там не исправлен. Документальные утверждения оценены отдельно от текущего кода и свежих запусков.

## 11. Supervisor: фактическая цепочка и ограничения

1. `J/controller/SupervisorController.startExperiment`, строки 22–35: POST `/api/experiments/start`, ответ 202.
2. `J/service/ExperimentService.processExperiment`,60–81: validate, experimentId, сохранение configuration/status, worker.submit. Один активный эксперимент; модели последовательно по order.
3. `ExperimentService.validate`,83–104: только PYTHON/C/UNITY; Unity только отдельной моделью. Mapping **PYTHON→model_01, C→model_02, UNITY→model_03**; настоящий model_05 отклоняется ещё до выполнения.
4. `ExperimentService.execute`,114–139: StartJsonFactory → ModelRunContext → ModelExecutorRegistry → execute. Python output E_start/E_end может передаваться старому C. Универсальной цепочки оборудования нет.
5. `J/service/execmodels/UnityModelExecutor.validatePackage`,39–54: жёстко проверяет `models/model_03/Builds/ModelApi`, manifest, исходники Phi, dedicated server. В нынешнем model_03 этих файлов нет.
6. `AbstractDockerModelExecutor.Session.run`,139–175: docker build `models/{modelPath}/Dockerfile.api`, docker create/start с одноразовым localhost-портом; GET readiness; POST run. Готовый `skif-model-05:local` автоматически не выбирается.
7. Там же 177–194: GET run → запись `model-status.json` → `collect()` → journals logs/publications с after/limit → sleep 200 ms (плюс время запросов). **Не только ожидание завершения**: промежуточные запросы реализованы.
8. `journals/collect`,84–98: проверка роста seq, дописывание NDJSON, локальный cursor. `run`,195–212: финальный result/metadata, проверка целостности/схемы, сохранение. `cleanup`,111–137: последние журналы, inspect/logs/copy /runs, stop/remove своего контейнера.

**Результат свежей проверки:** `./gradlew bootJar --offline` успешно собрал текущий исходник. Supervisor поднят с отдельным `supervisor.paths.experiments-root` внутри audit-results. Штатный `/example/unity` принят, затем FAILED/UNITY_BUILD_MISSING. Изменение только modelPath на model_05 даёт **400 `{ "error": "modelPath must be model_03 for UNITY" }`**. Сырые HTTP: [supervisor-http-2](../test-results/observability-audit/supervisor-http-2); сохранённый experiment: [supervisor-experiments](../test-results/observability-audit/supervisor-experiments). Первый диагностический клиент ошибся на пустом NDJSON, его ответы сохранены в supervisor-http; повторный клиент корректно обрабатывает пустой журнал. Это ошибка диагностического парсера, не модели.

У PYTHON/C тоже отсутствуют необходимые `models/model_01/Dockerfile.api` и `models/model_02/Dockerfile.api` в текущем дереве. Поэтому старые образы запускаются напрямую, но нынешний Supervisor не становится работоспособным для них только от наличия images. ModelLanguage.C — не универсальный C++ CLI executor; model_06 имеет другой вход, выход и запуск. Для model_01–04 вообще нет совместимого run API.

### Что сохраняется и что доступно клиенту

`experiment-data/{experimentId}`: configuration.json, status.json, events.log. `models/{order}`: parameters.json, request.json, model-status.json (последний ответ), logs.jsonl, publications.jsonl, result.json, metadata.json, build.log, docker-commands.log, image.id, container.json/inspect, cleanup.json и wrapper-files. Доказательства: ExperimentService:66–80,126–127,164; AbstractDockerModelExecutor:84–98,124–137,143–156,179,210–219. Итоговые файлы существуют только при прохождении соответствующей стадии.

| Endpoint Supervisor | Что реально предоставляет | Код |
|---|---|---|
| GET `/api/experiments/{id}/status` | lifecycle/стадии моделей, **не snapshot оборудования** | SupervisorController:43–44; ExperimentService:166–169 |
| GET `/{id}/configuration`, `/{id}/models/{order}/request` | конфигурация и фактический запрос | Controller:50–51,59–62 |
| GET `/{id}/models/{order}/publications` | сохранённый файл NDJSON, допускается при RUNNING, если файл уже создан | Controller:71–74; ExperimentService.modelFile:182–187 |
| GET `/{id}/models/{order}/logs`, `/{id}/logs` | model NDJSON / страницы событий Supervisor | Controller:63–70 |
| GET `/{id}/results`, `/{id}/models/{order}/result` | метаданные / сохранённый финальный результат | Controller:52–58 |
| POST `/{id}/cancel` | отмена через HTTP модели, затем cleanup | Controller:45–49; executor:99–110 |

Префикс сокращённых строк — `/api/experiments`. Для model publications в Supervisor нет `after`, курсорной страницы, endpoint последнего state и push. Это FileSystemResource изменяющегося файла: при конкурентном дописывании не обещана атомарная страница NDJSON. Model-status на диске есть, отдельного GET для него нет. Снимок самой модели и данные из файла Supervisor имеют разную задержку/срок жизни. После cleanup прямой model API исчезает, Supervisor сохраняет результаты.

## 12. Практические эксперименты: методика

Исходные ответы model_05 сохранены **без переформатирования** в `phi-polled-1/NNNN.json`; `requests.jsonl` фиксирует URL, метод, тело запроса, runId, sentAt/receivedAt UTC, HTTP status, durationSeconds, calculationStatus, snapshot, lastPublicationSeq и имя raw-файла. Для публикационной страницы статус не добавлялся в исходный ответ: факт RUNNING коррелируется с соседними GET run и отсутствием finishedAt. Далее показаны реальные значения и полные примеры.

Скрипт [poll_phi.py](../scripts/observability-audit/poll_phi.py) требует ≥5 разных промежуточных значений **и** ≥5 разных углов публикаций, полученных до server finishedAt; проверяет идентичность runId, монотонность модельных часов/угла, неизменность acceptedAt/startedAt на повторном POST, единственный acceptance/start в logs и неизменность состояния после конца. Клиент и контейнер используют часы одного Docker-хоста; дополнительно последовательность запросов показывает публикации до последующего RUNNING и до первого SUCCEEDED. Контроль без опроса использует новый контейнер и те же 90°,4.5°/s; после POST спит 23 s, затем читает результат.

Сборка model_05 проверена штатным `scripts/model_05/verify-build.py`, manifest внутри образа побайтно совпал с локальным. Image ID: `sha256:0082275238b82eaf2ccfdc56258be632d0ae20d8351f992a381b7643b3fc11fe`; buildId `314a08311b9340f1848ef65ad71c4d4d`; Unity `6000.5.5f1`. [containers.json](../test-results/observability-audit/containers.json), [image-build.json](../test-results/observability-audit/image-build.json). Прямой docker run использовал тот же CMD/env образа, что штатный run.sh; `/runs` затем скопирован в evidence.

Для C++ [observe_cpp.py](../scripts/observability-audit/observe_cpp.py) не читает память модели: запускает оригинальный идентифицированный C++ бинарник, сохраняет **все stdout bytes в gzip без потерь**, stderr, вход/выход и наблюдения примерно каждые 150 ms. За 5.266 s получено 214577782 stdout bytes, 35 наблюдений живого процесса с изменяющимся процентом, output.json во всех этих наблюдениях отсутствовал; финальный файл появился к завершению. Много stdout вызвано busy loop в исходной модели, не искусственной генерацией диагностикой. Такой объём и backpressure делают текущий вывод неудобным для промышленного транспорта.

Headless-пробы model_02/04 исполняли **их собственные бинарники**, read-only mount `/audit`, в базовом образе model_05 только ради библиотек. Параметры: `-batchmode -nographics -logFile -`. Обе пробы завершились exit 139. Логи: [model-02-container.log](../test-results/observability-audit/model-02-container.log), [model-04-container.log](../test-results/observability-audit/model-04-container.log). Это не замена моделей model_05 и не подтверждение работоспособности их вычислительных сценариев.

## 13. Минимальные дальнейшие изменения — предложение, не реализация

| Объект | Минимальная доработка | Что использовать из существующего |
|---|---|---|
| model_05/Phi | Сначала исправить Java mapping/manifest path на model_05, проверить сквозной сбор. Для визуального прототипа текущие endpoints достаточны | GET run snapshot и cursor publications |
| model_05 полностью | Отдельно согласовать оси/нули/единицы и сценарии других приводов; добавить состояния только после их проверки | Transform/MoveObj, не legacy UI-строки |
| model_01 | Native server build, команды движения; неизменяемый снимок четырёх положений и вычисленной апертуры после шага | GetAxisValue, текущие расчёты BeamController; DTO только после подключения |
| model_02 | Исправная headless-сборка; main-thread DTO позиции/Openness01/FSM/block/fault | BladeController + ShutterCoordinator; помечать mock temperature/pressure |
| model_03 | Server build и main-thread transport; единый снимок после обновлений, deep copy, run/time/seq | ShutterStateSnapshotDto, motor/carriage/beam DTO; отдельно проверить единицы и связь actual с visual smoothing |
| model_04 | Headless package и API чтения сохранённого State; run на RefreshModel, GET не вызывает RefreshModel | RuntimeState/ModelUpdated |
| model_06 | CLI-адаптер прогресса + явные stages; позже согласованный механизм промежуточных результатов, если необходим | stdout parser по CR, exit/stderr, final image_CSR |
| Supervisor | Реестр действительных modelId/пакетов/адаптеров; выдача последнего сохранённого состояния и курсорного журнала; восстановление архивного доступа | уже существующие collect/journals/experiment files |

Предлагаемый внешний контракт адаптеров: GET `/runs/{runId}/state` и GET `/runs/{runId}/publications?after={sequence}&limit={n}`. **Это предлагаемые пути, не объявление существующих endpoints.** Для model_05 адаптер может маппить state на имеющийся GET `/api/v1/runs/{runId}`, не менять алгоритм модели. Полезные поля: modelId/equipmentId/runId, schemaVersion, frame/sequence, capturedAt, modelTime с единицей или null, actual отдельно от target/command, status/quality, coordinateFrame/units, terminal/error. Нельзя заполнять отсутствующее модельное время или фактическое положение вычисленной из команды догадкой.

Следует определить отдельные понятия `stateSequence` и `publicationSequence`: нынешний кадровый snapshot model_05 меняется чаще публикаций. Для L4 предпочтительны неизменяемые кадры с явной границей обновления. Первая версия может опрашивать 100–200 ms и забирать новые публикации по sequence, хранить последний кадр и архив. Визуализация может интерполировать только между реальными опубликованными ориентациями с учётом кватернионной эквивалентности q/−q и родительского frame; нельзя выдавать интерполированные кадры за измеренные. Streaming имеет смысл после измерений потерь/нагрузки и восстановления по cursor; Kafka/WebSocket для установления наблюдаемости не требуются и здесь не добавлены.

Для model_06 допускается другой внутренний механизм, а для короткого синхронного model_04 — только последний завершённый расчёт. Единый внешний envelope не требует одинаковой реализации моделей. Приёмочные критерии следующего этапа: несколько разных live состояний до конца, согласованность кадра, единицы/оси, повторные GET без изменения состояния, восстановление после разрыва клиента и чтение после cleanup контейнера.

## 14. Фактические JSON и временные ряды

Следующий раздел сформирован из сохранённых HTTP-ответов и результатов измерений; округление применяется только в сравнительных таблицах, raw JSON остаётся неизменным.

### Изменение состояния Phi в одном runId `phi-polled-1`

| HTTP № | Получен UTC | Статус | model s | real s | Угол ° | Остаток ° | lastPublicationSeq |
|---|---|---|---:|---:|---:|---:|---:|
| 3 | 2026-12-22T19:06:00.665595+00:00 | RUNNING | 0.000000 | 0.000674 | 0.000000 | 90.000000 | 1 |
| 25 | 2026-12-22T19:06:02.382589+00:00 | RUNNING | 1.734478 | 1.703364 | 7.805160 | 82.194840 | 7 |
| 64 | 2026-12-22T19:06:06.034037+00:00 | RUNNING | 5.386434 | 5.355117 | 24.239028 | 65.760972 | 21 |
| 114 | 2026-12-22T19:06:10.621094+00:00 | RUNNING | 9.973425 | 9.942673 | 44.880578 | 45.119422 | 39 |
| 164 | 2026-12-22T19:06:15.210507+00:00 | RUNNING | 14.563604 | 14.532474 | 65.536295 | 24.463705 | 57 |
| 222 | 2026-12-22T19:06:20.534384+00:00 | RUNNING | 19.886553 | 19.855314 | 89.489510 | 0.510490 | 77 |
| 224 | 2026-12-22T19:06:20.717175+00:00 | SUCCEEDED | 20.020019 | 19.989769 | 90.000075 | -0.000075 | 79 |

`startedAt=2026-12-22T19:06:00.6608150Z`, `finishedAt=2026-12-22T19:06:20.6587950Z`. Все выбранные RUNNING-ответы получены до finishedAt. Полный ряд: [phi-timeline.csv](../test-results/observability-audit/phi-timeline.csv).

### Исходный ответ на GET состояния во время RUNNING

HTTP 200, GET `/api/v1/runs/phi-polled-1`, отправлен 2026-12-22T19:06:06.017494+00:00, получен 2026-12-22T19:06:06.034037+00:00. Исходные байты: [ответ 64](../test-results/observability-audit/phi-polled-1/0064.json).

```json
{"runId":"phi-polled-1","status":"RUNNING","acceptedAt":"2026-12-22T19:06:00.6591920Z","startedAt":"2026-12-22T19:06:00.6608150Z","finishedAt":null,"lastPublicationSeq":21,"resultAvailable":false,"error":null,"snapshot":{"accumulatedRotationDeg":24.239028059352641,"remainingAngleDeg":65.760971940647352,"modelElapsedSeconds":5.386433782055974,"realElapsedSeconds":5.3551172,"localOrientation":{"x":0.576140165,"y":-3.64785642E-08,"z":4.827875E-08,"w":0.817351}}}
```

### Исходная публикационная страница до завершения

HTTP 200, GET `/api/v1/runs/phi-polled-1/publications?after=9&limit=1000`, отправлен 2026-12-22T19:06:03.098330+00:00, получен 2026-12-22T19:06:03.114741+00:00. Следующий GET состояния №34 ещё RUNNING (2026-12-22T19:06:03.282627+00:00). Страница закрыта=false; это дополнительное доказательство онлайн-доступности, независимое от одного сравнения часов.

```json
{"runId":"phi-polled-1","items":[{"seq":10,"publishedAt":"2026-12-22T19:06:03.0140240Z","values":{"accumulatedRotationDeg":10.730462962845767,"remainingAngleDeg":79.269537037154237,"modelElapsedSeconds":2.3845459166914225,"realElapsedSeconds":2.3531467,"localOrientation":{"x":0.476011574,"y":-4.1903494E-08,"z":4.365343E-08,"w":0.879439056}}}],"nextAfter":10,"hasMore":false,"closed":false}
```

### Исходное состояние и окончание

До POST readiness вернул:

```json
{"apiVersion":"1","modelId":"model_05","ready":true,"reason":null,"activeRunId":null,"sceneInitialLocalOrientation":{"x":0.3916949,"y":-4.58016558E-08,"z":3.95440019E-08,"w":0.9200952},"currentLocalOrientation":{"x":0.3916949,"y":-4.58016558E-08,"z":3.95440019E-08,"w":0.9200952}}
```

Итоговый GET result вернул:

```json
{"angleDeg":90.0,"speedDegPerSec":4.5,"initialLocalOrientation":{"x":0.3916949,"y":-4.58016558E-08,"z":3.95440019E-08,"w":0.9200952},"finalLocalOrientation":{"x":0.9275759,"y":-4.42492754E-09,"z":6.034855E-08,"w":0.373634815},"accumulatedRotationDeg":90.0000748187737,"remainingAngleDeg":-7.4818773697415963E-05,"toleranceDeg":0.01,"orientationErrorDeg":7.673093278272818E-05,"modelElapsedSeconds":20.020018948242068,"realElapsedSeconds":19.9897688}
```

### Сравнение запуска с опросом и без опроса

| Метрика | Опрос | Без промежуточных HTTP |
|---|---:|---:|
| realElapsedSeconds | 19.989768800 | 19.981401600 |
| modelElapsedSeconds | 20.020018948 | 20.015111055 |
| accumulatedRotationDeg | 90.000074819 | 89.992775036 |
| orientationErrorDeg | 0.000076731 | 0.007223183 |

Разница realElapsedSeconds: 0.008367 s. Медиана GET задержки с опросом 16.316 ms, p95 17.422 ms, максимум 80.147 ms. Между циклами sleep=150 ms; цикл включает два последовательных GET, поэтому фактический интервал около 183 ms. Пара опытов не является статистическим доказательством нулевого влияния опроса. Оба результата в допуске 0.01°, но не побитово одинаковы из-за Time.deltaTime и критерия окончания.

### Живой прогресс model_06

| Клиентское время s | stdout % | Процесс жив | output.json существует |
|---:|---:|---|---|
| 0.014357 | 0.0 | True | False |
| 1.237082 | 23.2486 | True | False |
| 2.605197 | 48.7955 | True | False |
| 3.968229 | 75.0475 | True | False |
| 5.173804 | 98.4148 | True | False |

Всего наблюдений: 35. Exit=0; длительность 5.265627 s; финальный output.json существует. Исходный stdout: [stdout.raw.gz](../test-results/observability-audit/cpp-long/stdout.raw.gz), [stderr](../test-results/observability-audit/cpp-long/stderr.log), [input](../test-results/observability-audit/cpp-long/input.json), [output](../test-results/observability-audit/cpp-long/output.json), [наблюдения и digest](../test-results/observability-audit/cpp-long/summary.json).

## 15. Воспроизведение и завершение

Диагностические команды выполняются из корня Supervisor. Для каждого опыта Phi нужен свежий контейнер и новый каталог результатов; скрипт откажется перезаписывать существующий каталог. Параметры внутри poll_phi.py: 90°, 4.5°/s. Пример воспроизведения:

```bash
PORT=18085 CONTAINER=skif-observe-repeat scripts/model_05/run.sh
python3 scripts/observability-audit/poll_phi.py http://127.0.0.1:18085 test-results/observability-audit/phi-repeat
# Для контроля создать ещё один свежий контейнер на другом порту:
PORT=18086 CONTAINER=skif-observe-control scripts/model_05/run.sh
python3 scripts/observability-audit/poll_phi.py http://127.0.0.1:18086 test-results/observability-audit/phi-control --no-poll
python3 scripts/observability-audit/observe_cpp.py cpp-repeat 1e-5
```

observe_cpp.py использует существующий manifest и бинарник из validation/artifacts.json, не пересобирает и не правит модель. Вход — validation_demo/input.json с экспозицией, указанной последним аргументом. В проведённом опыте seed=42, threads_num=1, exposure_time=1e-5; физическая применимость этого диагностического входа не сертифицируется. summarize.py повторяемо строит таблицы из конкретных сохранённых phi-polled-1/phi-baseline/cpp-long, не запускает модели.

Архивы models/model_03.zip, model_05.zip, model_06.zip просмотрены по спискам файлов: дополнительные независимые native-модели не выявлены; старые mybuild дифрактометра не подменяют проверенный DedicatedServer artifact. [archive-inventory.json](../test-results/observability-audit/archive-inventory.json).

Сырые ответы проверены на корреляцию, целостность финального result с metadata и существование ссылок отчёта. **76 публикационных страниц с ненулевым углом сопровождались последующим ответом RUNNING**, то есть доказательство не зависит только от сравнения часов: [verification.json](../test-results/observability-audit/verification.json). Во время первого запуска диагностик sandbox запрещал localhost: пустой каталог phi-polled и images.json относятся к неуспешным подготовительным действиям; доказательные данные находятся в phi-polled-1 и image-inventory.json. Они не подменены успешными данными задним числом.

Все шесть собственных тестовых контейнеров остановлены/удалены после сохранения логов и inspect; чужие контейнеры не затронуты. Изолированный Java Supervisor остановлен. [containers-final.json](../test-results/observability-audit/containers-final.json) фиксирует состояния до удаления. Сервер модели на порту 18085 после аудита не оставлен работающим: для нового запроса запустите свежий контейнер по инструкции выше. Исходные модели, Java-код, старые результаты и архивы сохранены.
