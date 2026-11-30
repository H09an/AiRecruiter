# Этап 3.2a, шаг 7 — журнал `llm_calls` (P1)

- ID эпика: `3.2a-E1`
- Роль: planner
- Вердикт: PASS — декомпозиция готова; открытый вопрос Q1 не
  блокирует план
- Blocking: нет; Q1 — открытый вопрос к чекпойнту владельца
- Next: оркестратору — вынести Q1 на чекпойнт, затем карточка
  `3.2a-E1-S1-T1`
- Профиль шага: risky (схема БД, промпт, PII); сложность: высокая

## Источники и границы

Источник объёма — [roadmap, этап 3.2a](../../roadmap.md): шаг 7 в
таблице «Порядок работ», раздел «Схема БД и миграции», DoD
(строки 570–574) и заметка об ADR-0014. Текущее состояние —
[architecture](../../architecture.md). Решения —
[ADR-0001](../../adr/0001-sqlite-state.md),
[ADR-0012](../../adr/0012-full-description-prompt.md),
[ADR-0013](../../adr/0013-network-errors-stop-run.md). Правила
процесса — [process](../../process.md), [agents](../../agents.md).

Входит в шаг 7 (и только это):

- таблицы `llm_calls`, `prompt_versions`, `candidate_profiles`;
- `GigaChatCallResult`: токены, модель запроса и ответа, `http_attempts`;
- сумма токенов за прогон в итоговом отчёте;
- политика `raw_response` (неудачные, брошенные, повторные; ≤ 64 КБ);
- `main_text_source` (`description` / `requirements`, только анализ);
- ADR-0014 о журнале.

Не входит: шаги 8–9; письмо и `purpose = letter` (3.3); ретенция
`llm_calls`; `--replay-failed` из БД; пересчёт оценок из журнала;
политика `score` / `weighted`; DI и офлайн-тесты с
`HttpMessageHandler` (технический бэклог после 3.6).

Граница коммита: roadmap фиксирует один коммит на шаг 7 —
`feat(storage): журнал llm_calls (этап 3.2a, коммит 7)`. Задачи ниже —
commit-sized контрольные точки внутри этого коммита; отдельные
коммиты по задачам не создаются. Изменение порядка — только решением
владельца.

## Эпик, стори, задачи

| ID | Стори | Задача | Сложность | Профиль |
|---|---|---|---|---|
| `3.2a-E1-S1-T1` | S1. Решение и схема | ADR-0014 и контракт журнала | standard | standard |
| `3.2a-E1-S1-T2` | S1. Решение и схема | Таблицы, индексы и запись журнала | risky | risky |
| `3.2a-E1-S2-T1` | S2. Захват вызова | `GigaChatCallResult`, токены, модель, метаданные промпта | risky | risky |
| `3.2a-E1-S2-T2` | S2. Захват вызова | Запись на всех путях, `attempt_no`, сумма токенов | risky | risky |
| `3.2a-E1-S3-T1` | S3. Документы | Сверка документов и приёмка шага | standard | standard |

Порядок исполнения: T1 → T2 → T3 → T4 → T5. T2 и T3 проверяются
тестировщиком независимо (хранилище и анализатор разделены), T4
требует обеих.

## 3.2a-E1-S1-T1 — ADR-0014 и контракт журнала

- Цель: зафиксировать решение о журнале до кода: граница записи,
  семантика полей, политика `raw_response`, хэши, PII, сумма токенов.
- Границы: только документы; кода, схемы и правок roadmap нет;
  уникальный ключ не меняется; ретенция и письмо не решаются.
- Роль: coder (docs). Скиллы: `docs-quality`, `stage-runbook`,
  `gigachat-contract`, `sqlite-migration`.
- Сложность: standard. Профиль: standard.
- Зависимости: ответ на Q1 для раздела `attempt_no`; остальные
  разделы можно готовить до ответа.
- Файлы:
  - `docs/adr/0014-llm-calls-journal.md` — новый, не длиннее 60 строк;
  - `docs/decisions.md` — ADR-0014 в разделе «Данные и журнал».
- DoD:
  - разделы `Статус`, `Дата`, `Контекст`, `Решение`, `Последствия`;
  - решение фиксирует: запись каждого логического вызова через sink
    анализатора, `purpose` / `call_no` / `attempt_no`, счёт
    `http_attempts` только по `POST /chat/completions`;
  - `raw_response`: неудачный вызов, `purpose = repair`,
    `attempt_no > 1`; обрезка до 65 536 байт UTF-8 без разрыва
    символа; иначе `NULL`; `analysis_abandoned` отдельного правила не
    требует — его последний вызов уже неудачный;
  - `prompt_versions`: `sha256-<16 hex>`, `kind` = `system` / `repair`,
    `INSERT OR IGNORE`, старые версии не перезаписываются;
  - `candidate_profiles`: один ряд на hash, hash от полного текста
    сводки, `INSERT OR IGNORE`;
  - `main_text_source` по ADR-0012: `description` для блока
    `ПОЛНОЕ ОПИСАНИЕ`, `requirements` для секций; для repair — `NULL`;
  - PII: `prompt_text`, `raw_response`, `candidate_profiles.text` не
    попадают в логи и отчёты; тесты — на синтетической сводке;
  - сумма токенов за прогон считается по записанным вызовам, `NULL`
    не ломает сумму;
  - поведение при ошибке записи журнала описано без новых колонок.
- Приёмка: `bash scripts/check-docs.sh "" docs/adr/0014-llm-calls-journal.md`
  и `docs/decisions.md`; ручная сверка разделов, ссылок и отсутствия
  PII; лимит 60 строк.
- Документы: ADR-0014, `docs/decisions.md`. `CHANGELOG.md` — в T5,
  чтобы не дублировать запись шага.

## 3.2a-E1-S1-T2 — Таблицы, индексы и запись журнала

- Цель: создать схему журнала и единственную точку записи, которая
  гарантирует лимит `raw_response` и идемпотентность версий.
- Границы: анализатор и `Program` не меняются; запросов для
  калибровки и ретенции нет; `SaveAnalysis` и `attempts` не трогаются.
- Роль: coder-deep. Скиллы: `sqlite-migration`, `gigachat-contract`,
  `docs-quality`, `dotnet-acceptance`, `stage-runbook`.
- Сложность: risky. Профиль: risky.
- Зависимости: T1 (контракт).
- Файлы:
  - `src/AiRecruiter/Storage/VacancyRepository.cs`;
  - `tests/AiRecruiter.Tests/LlmJournalTests.cs` — новый;
  - `docs/architecture.md`, `CHANGELOG.md`.
- DoD:
  - `llm_calls` со всеми колонками roadmap, `UNIQUE(link, purpose,
    attempt_no, call_no)`, индексы по `link` и `created_at`;
  - `prompt_versions` (`version` PK, `kind`, `system_prompt`,
    `created_at`) и `candidate_profiles` (`hash` PK, `text`,
    `created_at`);
  - индекс `vacancies(status, analyzed_at)` создан, если его ещё нет;
  - DDL в транзакции `Initialize` через `CREATE ... IF NOT EXISTS`;
    повторный вызов не меняет схему и данные, старая БД открывается
    без потери строк;
  - методы записи: вызов журнала, версия промпта, профиль кандидата;
    `prompt_versions` и `candidate_profiles` — `INSERT OR IGNORE`;
  - `raw_response` обрезается в хранилище до 65 536 байт UTF-8 без
    разрыва символа; тест на кириллицу больше лимита;
  - `GetAttempts(link)` для `attempt_no` (если выбран вариант Q1,
    требующий счётчика) без изменения `SaveAnalysis`;
  - тесты: схема с нуля, повторный `Initialize`, конфликт уникального
    ключа, лимит `raw_response`, одна строка на hash, неизменность
    старой версии промпта; временная БД и очистка `.db` / `-wal` /
    `-shm` / `-journal`;
  - `docs/architecture.md`: ER-диаграмма, схема, таблица полей
    журнала, таблица модулей;
  - `CHANGELOG.md`, `[Unreleased]`, `Добавлено`: таблицы и запись
    журнала.
- Приёмка: целевые тесты `LlmJournalTests`, существующие тесты без
  изменений; сборка 0/0; `dotnet format --verify-no-changes`;
  `check-docs.sh` без WARNING.
- Документы: `docs/architecture.md`, `CHANGELOG.md`.

## 3.2a-E1-S2-T1 — `GigaChatCallResult`, токены и метаданные

- Цель: вернуть из вызова всё, что нужно журналу: содержимое, модель
  ответа, токены, число HTTP-попыток; связать вызов с версией
  промпта, сводкой и источником основного текста.
- Границы: `Program` и отчёт не меняются; схема не меняется;
  письмо и `purpose = letter` не добавляются; тесты не ходят в сеть.
- Роль: coder-deep. Скиллы: `gigachat-contract`, `docs-quality`,
  `dotnet-acceptance`, `stage-runbook`.
- Сложность: risky. Профиль: risky.
- Зависимости: T2 (типы записи).
- Файлы:
  - `src/AiRecruiter/Analyzers/JobAnalyzer.cs`;
  - `src/AiRecruiter/Models/GigaChatCallResult.cs` — новый;
  - `src/AiRecruiter/Storage/JournalHashes.cs` — новый, если хэши не
    живут в хранилище;
  - `tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs` — новый;
  - `docs/architecture.md`, `CHANGELOG.md`.
- DoD:
  - `GigaChatCallResult`: содержимое, `request_model`,
    `response_model`, `prompt_tokens` / `completion_tokens` /
    `total_tokens`, `http_attempts`, `purpose`, `call_no`,
    `prompt_text`, `main_text_source`, признак успеха;
  - разбор ответа вынесен в тестируемую функцию: `model` и `usage`
    читаются, отсутствие `usage` даёт `NULL`, а не ошибку;
  - `http_attempts` считает попытки `POST /chat/completions`
    (включая повтор после `400 response_format`), запрос токена не
    считается; значение 1..3;
  - версия system-промпта и repair-промпта — `sha256-<16 hex>`,
    регистрация `INSERT OR IGNORE`; `prompt_version` вызова заполнен
    для анализа и repair;
  - hash сводки и строка `candidate_profiles` создаются один раз за
    прогон; `candidate_hash` одинаков для всех вызовов прогона;
  - `main_text_source` возвращается вместе с user-сообщением:
    `description` / `requirements`, для repair — `NULL`;
  - сигнатуры `BuildUserPrompt` и `AnalyzeVacancyAsync` совместимы с
    существующими тестами; при необходимости — перегрузка, а не
    правка тестов;
  - политика `raw_response` реализована по T1: неудачный вызов,
    repair, `attempt_no > 1`; иначе `NULL`;
  - тесты: `usage` есть/нет, `model` есть/нет, стабильность хэшей,
    `main_text_source` на границах 6000 / 6001, пустом описании и
    секциях, политика `raw_response`;
  - `docs/architecture.md`: анализатор отдаёт результат вызова, поле
    `main_text_source` в таблице полей; снято расхождение «`usage` не
    читается»;
  - `CHANGELOG.md`, `[Unreleased]`: чтение токенов и модели.
- Приёмка: `JobAnalyzerCallTests`, `JobAnalyzerDtoTests` без правок;
  сборка 0/0; формат; `check-docs.sh`.
- Документы: `docs/architecture.md`, `CHANGELOG.md`.

## 3.2a-E1-S2-T2 — Запись на всех путях и сумма токенов

- Цель: записывать журнал при успехе, ошибке разбора, repair и
  сетевой остановке; вывести сумму токенов за прогон.
- Границы: схема и разбор ответа не меняются; Telegram, письмо и
  ретенция не входят; новых статусов нет.
- Роль: coder-deep. Скиллы: `sqlite-migration`,
  `gigachat-contract`, `docs-quality`, `dotnet-acceptance`,
  `stage-runbook`.
- Сложность: risky. Профиль: risky.
- Зависимости: T2, T3; Q1 для `attempt_no`.
- Файлы:
  - `src/AiRecruiter/Program.cs`;
  - `src/AiRecruiter/Analyzers/JobAnalyzer.cs` — проводка sink;
  - `src/AiRecruiter/Storage/VacancyRepository.cs` — при необходимости;
  - `tests/AiRecruiter.Tests/LlmJournalFlowTests.cs` — новый;
  - `docs/architecture.md`, `CHANGELOG.md`.
- DoD:
  - `attempt_no` берётся по решению Q1 и одинаков для анализа и
    repair одной попытки; `call_no` = 1 для анализа, 2 для repair;
  - sink пишет строку сразу после логического вызова, поэтому строка
    есть и при исключении, остановившем прогон; `link`, `purpose`,
    `prompt_version`, `candidate_hash` заполнены;
  - записаны все пути: успех, ошибка валидации, repair, сетевая
    остановка, отсутствие описания — строки нет, вызова не было;
  - уникальный ключ не даёт дублей; повторный прогон после сетевой
    остановки не теряет вызовы (проверка варианта Q1);
  - сумма токенов за прогон выводится в `[ИТОГ]` одной строкой;
    `NULL` токены не ломают сумму;
  - ошибка записи журнала не маскирует результат анализа; поведение
    по T1, без PII в логе;
  - тесты: sink на временной БД без сети, repair-строка, строка при
    сетевом исключении, уникальность, сумма токенов;
  - `docs/architecture.md`: поток и таблица модулей — кто пишет
    `llm_calls`, откуда сумма токенов;
  - `CHANGELOG.md`, `[Unreleased]`: журнал на всех путях, сумма
    токенов.
- Приёмка: целевые тесты, существующие тесты без изменений; сборка
  0/0; формат; `check-docs.sh`; `--replay-failed failed_responses`.
- Документы: `docs/architecture.md`, `CHANGELOG.md`.

## 3.2a-E1-S3-T1 — Документы и приёмка шага

- Цель: свести документы шага к фактическому коду и пройти полную
  приёмку перед коммитом.
- Границы: новых правок поведения нет; шаги 8–9 и P1-отчёт не
  входят; roadmap меняется только в статусе шага 7 и пунктах DoD.
- Роль: coder (docs), затем tester — приёмка шага. Скиллы:
  `docs-quality`, `dotnet-acceptance`, `stage-runbook`.
- Сложность: standard. Профиль: standard.
- Зависимости: T1–T4.
- Файлы:
  - `docs/architecture.md`, `CHANGELOG.md`, `README.md`;
  - `docs/roadmap.md` — статус шага 7 и DoD;
  - `docs/decisions.md` — проверка указателя на ADR-0014.
- DoD:
  - `architecture` соответствует коду: ER, поля, модули, поток,
    известные расхождения без журнала и без «`usage` не читается»;
    ссылки на код с якорями, строки совпадают;
  - `CHANGELOG.md`, `[Unreleased]`: запись шага 7 без метки
    `Документация:` (коммит смешанный);
  - `README.md`: счётчик «Всего N тестов» обновлён;
  - `docs/roadmap.md`: шаг 7 — `done`; пункты DoD строк 570–574
    отмечены только при фактическом закрытии;
  - ADR-0014 принят, указатель в `docs/decisions.md` есть;
  - полная приёмка: сборка 0/0, все тесты, `dotnet format`,
    `check-docs.sh` без WARNING, `--parse-samples tests/Fixtures`,
    `--replay-failed failed_responses`;
  - результаты приёмки — в `coder.md` и `qa.md`.
- Приёмка: команды и критерии — скилл `dotnet-acceptance`.
- Документы: все перечисленные в файлах задачи.

## Трассировка DoD (строки 570–574)

| Пункт DoD roadmap | Задачи | Чем закрывается |
|---|---|---|
| `llm_calls` на каждый логический вызов | T2, T3, T4 | таблица, sink, все пути |
| `attempt_no`, `call_no`, `http_attempts` корректны | T2, T3, T4 | поля, разбор, проводка |
| `purpose` заполнен | T3, T4 | `analysis` / `repair`, `letter` — 3.3 |
| `raw_response` только неудачные, брошенные, повторные; ≤ 64 КБ | T2, T3 | политика и обрезка в хранилище |
| `prompt_versions` по хэшу с `kind`, старые не перезаписываются | T2, T3 | таблица, `INSERT OR IGNORE`, хэш |
| `candidate_profiles` — одна строка на hash | T2, T3 | таблица, регистрация, тест |

Сквозные пункты DoD этапа, относящиеся к шагу 7: тесты журнала и
миграции (T2–T4), документы и ADR (T1–T5), полная приёмка (T5).
Пункт «Telegram нового вида» — шаг 8; итоговая сверка этапа — шаг 9;
в шаг 7 не входят.

## Требования к документам шага

| Документ | Задачи | Что именно |
|---|---|---|
| `docs/adr/0014-llm-calls-journal.md` | T1 | решение о журнале, ≤ 60 строк |
| `docs/decisions.md` | T1 | указатель на ADR-0014 |
| `docs/architecture.md` | T2–T5 | ER, схема, поля, модули, поток, расхождения |
| `CHANGELOG.md` | T2–T5 | `[Unreleased]`, `Добавлено` / `Изменено` |
| `README.md` | T5 | счётчик тестов |
| `docs/roadmap.md` | T5 | статус шага 7 и пункты DoD |
| `AGENTS.md` | — | не меняется: правила не затронуты |

## Риски и меры

| Риск | Мера |
|---|---|
| Коллизия `attempt_no` после сетевой остановки | Q1, решение в ADR-0014, тест на повторный прогон |
| PII в `prompt_text`, `candidate_profiles.text` и `raw_response` | не логировать, тесты на синтетике, security-ревью, БД локальна |
| Обрезка 64 КБ рвёт UTF-8 | обрезка по байтам с проверкой кириллицы |
| `http_attempts` не проверить без сети | чистый разбор ответа и тест sink; счётчик цикла — по коду; DI не втягивать |
| Правка существующих тестов из-за сигнатур | перегрузки; правка только с обоснованием в `coder.md` |
| Ошибка записи журнала искажает прогон | поведение в ADR-0014; без новых колонок и статусов |
| Миграция ломает существующую БД | backup, временная БД, повторный `Initialize`, тест идемпотентности |
| Расширение объёма (Telegram, ретенция, 3.3) | границы шага в карточках, возврат через roadmap |

## Открытые вопросы

### Q1 — `attempt_no` при сетевой остановке (открыт)

Контекст: ADR-0013 не списывает попытку при сетевой ошибке, строка
остаётся `new` с `attempts = 0`; при этом DoD требует строку
`llm_calls` на каждый логический вызов. Следующий прогон снова даст
`attempt_no = attempts + 1 = 1`, и ключ
`UNIQUE(link, purpose, attempt_no, call_no)` столкнётся с уже
записанной неудачной попыткой.

- Вариант A — `attempt_no = vacancies.attempts + 1`: совпадает с
  «номером попытки», но теряет вызов или перезаписывает старую
  строку при повторе.
- Вариант B — `attempt_no = MAX(attempt_no) + 1` по
  `(link, purpose)` в `llm_calls`: ключ всегда уникален, каждый вызов
  сохранён; номер может превышать 3 и расходится с `attempts`.
- Вариант C — списывать попытку при сетевой ошибке: противоречит
  ADR-0013, не предлагается.

Предложение планировщика — B: журнал первичен для аудита вызовов,
`attempts` остаётся бюджетом неудач. Цена: калибровка не должна
считать `attempt_no <= 3`; лимит проверяется по `attempts` и
статусам. Решение — за владельцем на чекпойнте через оркестратора;
декомпозицию Q1 не блокирует, но T1 и T4 зависят от ответа.

## История перепланирования

- 2026-11-27, прогон 1: прочитаны roadmap, architecture, ADR, скиллы
  и код; декомпозиция на 5 задач подготовлена, артефакт не записан —
  исчерпан лимит шагов. Затронуты: весь план.
- 2026-11-27, прогон 2: артефакт записан; зафиксированы 5 задач,
  трассировка DoD, Q1 оставлен открытым без блокировки плана.
  Затронуты: `3.2a-E1-S1-T1` … `3.2a-E1-S3-T1`.
