# Ionisation chumber

## Назначение проекта
Unity-проект с 3D-сценами установки и экспериментальной визуализацией ионизационных камер, пучка и связанных объектов.

## Требования
- Unity Editor `6000.3.10f1`
- Unity Hub
- Доступ к интернету при первом открытии проекта для восстановления пакетов из `Packages/manifest.json`

## Что должно быть в репозитории
Для корректного открытия проекта в Unity в репозитории должны находиться:
- `Assets/`
- `Packages/`
- `ProjectSettings/`
- `all_objects_descriptions_by_id.json`

## Что не нужно хранить в репозитории
Эти каталоги и файлы Unity восстановит автоматически:
- `Library/`
- `Logs/`
- `UserSettings/`
- `.vscode/`
- `*.csproj`
- `*.sln`
- `*.slnx`
- `*.zip`
- `*.rar`
- `Assets/_Recovery/`

## Открытие проекта
1. Клонировать репозиторий на локальный компьютер.
2. Открыть Unity Hub.
3. Добавить папку проекта.
4. Выбрать Unity Editor версии `6000.3.10f1`.
5. Дождаться завершения импорта ассетов и восстановления пакетов.

## Основные сцены
Основные сцены проекта:
- `Assets/Scenes/Decomposition.unity`
- `Assets/Scenes/Experiment.unity`

Дополнительно в проекте присутствует:
- `Assets/Scenes/MainMenu.unity`

## Порядок запуска
1. Открыть одну из основных сцен:
   - `Decomposition`
   - `Experiment`
2. Нажать `Play` в Unity Editor.
3. Проверить, что сцена запускается без ошибок в `Console`.

## Метаданные объектов
Проект использует файл:
- `all_objects_descriptions_by_id.json`

Этот файл нужен для загрузки описаний объектов цифрового двойника.

### Важно
Сейчас загрузчик ищет файл:
- в корне проекта
- либо в `StreamingAssets`

Для стабильной работы в собранном приложении рекомендуется хранить копию файла по пути:
- `Assets/StreamingAssets/all_objects_descriptions_by_id.json`

## Сборка проекта
1. Открыть `File -> Build Profiles` или `File -> Build Settings`.
2. Проверить, что в список сцен включены:
   - `Assets/Scenes/Decomposition.unity`
   - `Assets/Scenes/Experiment.unity`
3. Выбрать целевую платформу.
4. Запустить `Build` или `Build And Run`.

## Проверка после развёртки
После открытия проекта рекомендуется проверить:
- сцены открываются без `Missing Script`
- материалы отображаются корректно
- UI элементов сцены работает
- переключение между сценами работает
- данные из `all_objects_descriptions_by_id.json` подхватываются корректно

## Используемые пакеты Unity
Ключевые пакеты проекта:
- Universal Render Pipeline
- Input System
- TextMesh Pro
- Unity Test Framework
- Timeline
- AI Navigation

Полный список пакетов находится в:
- `Packages/manifest.json`

## Версия Unity
Точная версия редактора указана в:
- `ProjectSettings/ProjectVersion.txt`

Текущее значение:
- `6000.3.10f1`

## Возможные проблемы
### Проект открылся, но часть текста или UI отображается некорректно
Проверить наличие ресурсов `TextMesh Pro` внутри `Assets/TextMesh Pro`.

### Не подгружаются описания объектов
Проверить наличие файла:
- `all_objects_descriptions_by_id.json`

Если запускается собранное приложение, дополнительно проверить наличие копии файла в:
- `Assets/StreamingAssets/`

### Unity предлагает обновить или пересобрать проект
Это нормально при первом открытии на новой машине. Нужно дождаться завершения импорта и компиляции.

## Рекомендуемый `.gitignore`
Для Unity рекомендуется игнорировать:
- `Library/`
- `Logs/`
- `UserSettings/`
- `obj/`
- `Temp/`
- `Build/`
- `Builds/`
- `MemoryCaptures/`
- `.vs/`
- `.vscode/`
- `*.csproj`
- `*.sln`
- `*.slnx`