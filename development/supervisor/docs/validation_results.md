# Фактические результаты валидации

Главный отчёт: [20261221T180408Z-demo-58f8821b](../validation-results/20261221T180408Z-demo-58f8821b/report.html).

291 тест pytest и 5 тестов прежнего validation_demo прошли. Реальные T01–T12 и положительные границы Unity прошли.

Все решения E01–E20 совпали с ожиданиями. Допуск относится к integration-demo; физическая калибровка и научная адекватность не подтверждены.

| Опыт | Изменение | A | B | C | Время C, с |
|---|---|---|---|---|---|
| E01 | Корректная демонстрационная цепочка | ADMITTED | ADMITTED | ADMITTED | 4.5511 |
| E02 | Повтор корректного расчёта | ADMITTED | ADMITTED | ADMITTED | 4.5260 |
| E03 | Градусы вместо радиан | ADMITTED | ADMITTED | REJECTED | 4.5038 |
| E04 | Метры вместо миллиметров | ADMITTED | ADMITTED | REJECTED | 4.4384 |
| E05 | Неверная ось вращения | ADMITTED | ADMITTED | REJECTED | 4.4971 |
| E06 | Неизвестная единица | ADMITTED | ADMITTED | INSUFFICIENT_DATA | 4.4889 |
| E07 | Отсутствие калибровки | ADMITTED | ADMITTED | INSUFFICIENT_DATA | 4.4808 |
| E08 | Несовместимые диапазоны | ADMITTED | ADMITTED | REJECTED | 4.5388 |
| E09 | Отсутствующий обязательный вход | NOT_APPLICABLE | ADMITTED | REJECTED | 0.1248 |
| E10 | Несовместимый тип | REJECTED | REJECTED | REJECTED | 4.4506 |
| E11 | Отсутствие общего допуска | ADMITTED | INSUFFICIENT_DATA | INSUFFICIENT_DATA | 0.0969 |
| E12 | Нарушение идентичности | NOT_APPLICABLE | REJECTED | REJECTED | 0.0983 |
| E13 | Устаревший результат | ADMITTED | ADMITTED | REJECTED | 0.1354 |
| E14 | Результат другого эксперимента | ADMITTED | ADMITTED | REJECTED | 0.1304 |
| E15 | Потребитель до готовности входов | ADMITTED | ADMITTED | REJECTED | 0.1294 |
| E16 | Цикл графа | NOT_APPLICABLE | ADMITTED | REJECTED | 0.1247 |
| E17 | Нулевой std, exit=0 и error JSON | ADMITTED | REJECTED | REJECTED | 4.4996 |
| E18 | Сфера и неверная ось при совпадающем изображении | ADMITTED | ADMITTED | REJECTED | 4.4697 |
| E19 | Нет независимых научных данных | ADMITTED | INSUFFICIENT_DATA | INSUFFICIENT_DATA | 0.1337 |
| E20 | Новая версия статического преобразования | ADMITTED | ADMITTED | ADMITTED | 4.4969 |

A: три NOT_APPLICABLE (E09, E12, E16) исключены из знаменателей. E13–E15 — контрактные имитации поверх первичных результатов настоящей цепочки.

## Метрики

| Подход | Метрика | Числитель / знаменатель | Доля |
|---|---|---|---|
| A | detected | 1 / 10 | 0.100000 |
| A | falseAdmissions | 9 / 10 | 0.900000 |
| A | unsupportedAdmissionsInsufficientData | 4 / 4 | 1.000000 |
| A | falseAdmissionsKnownViolations | 9 / 10 | 0.900000 |
| A | falseRejections | 0 / 3 | 0.000000 |
| A | correctlyInsufficient | 0 / 4 | 0.000000 |
| B | detected | 3 / 13 | 0.230769 |
| B | falseAdmissions | 10 / 13 | 0.769231 |
| B | unsupportedAdmissionsInsufficientData | 2 / 4 | 0.500000 |
| B | falseAdmissionsKnownViolations | 10 / 13 | 0.769231 |
| B | falseRejections | 0 / 3 | 0.000000 |
| B | correctlyInsufficient | 2 / 4 | 0.500000 |
| C | detected | 13 / 13 | 1.000000 |
| C | falseAdmissions | 0 / 13 | 0.000000 |
| C | unsupportedAdmissionsInsufficientData | 0 / 4 | 0.000000 |
| C | falseAdmissionsKnownViolations | 0 / 13 | 0.000000 |
| C | falseRejections | 0 / 3 | 0.000000 |
| C | correctlyInsufficient | 4 / 4 | 1.000000 |

## Время и повторная валидация

```json
{
  "timing": {
    "generalSeconds": 30.647567219995835,
    "cacheLookupSeconds": 0,
    "scenarioSeconds": 54.91530068900829,
    "executionSeconds": 52.310063106004236,
    "scenarioValidationOverheadSeconds": 2.60524423800598,
    "note": "A/B используют те же первичные результаты без повторного вычисления. A/B seconds — стоимость проверки; C seconds включает управление и контрольный запуск. Эти величины не являются сопоставимыми полными временами расчёта."
  },
  "revalidation": [
    {
      "id": "R01",
      "reused": [
        "model_03_beam_python",
        "model_05",
        "model_06"
      ],
      "rechecked": [],
      "scenarioChecks": "S01–S15 повторены полностью",
      "affected": [],
      "reason": "Неизменные модели используют прежний общий протокол; изменения конфигурации всегда требуют сценарной проверки",
      "configurationHash": "b1c8ea6c533eba52c7f69cba5f2654052ea0ec69d481fb06529881e3ab5e08ce",
      "decision": "ADMITTED",
      "folder": "/home/onegigaflops/diploma_dev/skif_platform/development/supervisor/validation-results/20261221T180408Z-demo-58f8821b/protocols/20261221T180621Z-scenario-E01-2cb9264b",
      "durationSeconds": 4.595464145000733,
      "generalCheckSeconds": 0.12789002000135952,
      "estimatedAvoidedGeneralSeconds": 30.647567219995835
    },
    {
      "id": "R02",
      "reused": [
        "model_03_beam_python",
        "model_05",
        "model_06"
      ],
      "rechecked": [],
      "scenarioChecks": "S01–S15 повторены полностью",
      "affected": [
        "beam",
        "detector"
      ],
      "reason": "Неизменные модели используют прежний общий протокол; изменения конфигурации всегда требуют сценарной проверки",
      "configurationHash": "f07461ef0beede8fa1a60023a083c80fc85e10836be6187ef3bed1ed653be217",
      "decision": "ADMITTED",
      "folder": "/home/onegigaflops/diploma_dev/skif_platform/development/supervisor/validation-results/20261221T180408Z-demo-58f8821b/protocols/20261221T180626Z-scenario-E01-a106eb97",
      "durationSeconds": 4.685876058996655,
      "generalCheckSeconds": 0.14909851099946536,
      "estimatedAvoidedGeneralSeconds": 30.647567219995835
    },
    {
      "id": "R03",
      "reused": [
        "model_05",
        "model_06"
      ],
      "rechecked": [
        "model_03_beam_python"
      ],
      "scenarioChecks": "S01–S15 повторены полностью",
      "affected": [
        "beam",
        "detector"
      ],
      "reason": "Неизменные модели используют прежний общий протокол; изменения конфигурации всегда требуют сценарной проверки",
      "configurationHash": "12df68e4c6735af628b7472f72856711e2fd9c4ee1e55d6ccc6353433bc1f84f",
      "decision": "ADMITTED",
      "folder": "/home/onegigaflops/diploma_dev/skif_platform/development/supervisor/validation-results/20261221T180408Z-demo-58f8821b/protocols/20261221T180631Z-scenario-E01-8051a463",
      "durationSeconds": 4.747926766998717,
      "generalCheckSeconds": 0.1463778210018063,
      "estimatedAvoidedGeneralSeconds": 30.568631755999377
    }
  ]
}
```

Накладные расходы C отделены от контрольного исполнения. Время A/B — проверка тех же первичных материалов; сравнивать его с полным временем исполнения C как ускорение нельзя. Оценка предотвращённых затрат общей проверки использует измеренное время предыдущей проверки, а не прогноз для другой среды.

R02/R03 затрагивают beam → detector: связи horizontal и vertical. Общая проверка phi переиспользуется. Все сценарные проверки повторяются полностью.

B.3: отдельное значение 0.002 м → 2 мм PASS; диапазон [0;0.007] м → [0;7] мм FAIL; неизвестный диапазон UNKNOWN. Эти данные синтетические.

Сфера SX/SZ: полное изображение совпало, неверная ось отклонена. X1/X2/Z/D/U/SX/SZ доступны отдельными JSON-файлами и представлены эквивалентными случаями новой программы.

Нормативный контракт model_06: REJECTED. Деревья исходников до сборочных исправлений совпадали. Физические формулы не изменены.
