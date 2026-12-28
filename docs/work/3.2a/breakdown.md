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

---

## Шаг 8 — эпик `3.2a-E2`: Telegram, новый вид и лимит 4096

- ID эпика: `3.2a-E2`
- Роль: planner
- Вердикт: PASS — декомпозиция готова, blocking нет
- Blocking: нет
- Next: карточка `3.2a-E2-S1-T1` (профиль risky: coder-deep →
  tester → reviewer → security)
- Профиль шага: risky — подтверждён владельцем 2026-12-28 (внешний API
  Telegram); TDD обязателен для всех код-задач
- Учёт Q5: шаг 8 — задачи `3.2a-E2-S1-T1` … `3.2a-E2-S5-T1` (каждая
  задача цепочки учитывается); время и лимиты — не передано / не
  измерено

### Источники и границы

Источник объёма — [roadmap, этап 3.2a](../../roadmap.md): раздел
«4. Telegram» (строки 442–455), таблица «Порядок работ» шаг 8 (строка
522), DoD (строки 600–606), риски (строки 627–628), тесты этапа
(строка 671). Текущее состояние — [architecture](../../architecture.md):
модуль `TelegramNotifier` и известное расхождение «Telegram не разбивает
сообщения длиннее 4096», закрывается этим шагом. Решения —
[ADR-0009](../../adr/0009-min-score-3.md) (троттлинг отложен),
[ADR-0013](../../adr/0013-network-errors-stop-run.md) (семантика сетевых
ошибок GigaChat не меняется), [ADR-0016](../../adr/0016-agent-process-docs.md).
Правила процесса — [process](../../process.md), [agents](../../agents.md).

Решения владельца 2026-12-28 (вход оркестратора, обязательны):

1. Правило 4096: сообщение режется по границам строк на N частей
   ≤ 4096 символов, текст не обрезается; статус `sent` — только если все
   части отправлены успешно; сбой любой части → `send_failed`, на
   следующем прогоне повтор всех частей; повтор уже доставленной первой
   части возможен — принятый риск (roadmap, строка 628: Telegram не
   поддерживает ключ идемпотентности).
2. Профиль risky подтверждён.

Входит в шаг 8 (и только это):

- новый вид сообщения в порядке roadmap: метка, оценка, комментарий,
  вакансия, стек, компания, зарплата, опыт, занятость, формат работы,
  дата публикации, ссылка; письмо — в `blockquote`;
- пустые поля не выводятся; значения экранируются
  `WebUtility.HtmlEncode`;
- лимит 4096: разбивка по границам строк на N частей, текст не
  обрезается;
- retry: новые поля `experience`, `employment`, `work_format`,
  `published_at` из `vacancies`; старые строки с `NULL` — строка не
  выводится; типизированный `PendingSend`;
- `SendAndRecord` — единая точка «отправка + запись статуса» для
  основного потока и retry вместо двух копий;
- тесты (TDD, офлайн, без сети, Telegram API и GigaChat): худший случай
  (комментарий 800, стек 2000, заголовок 200), пустые поля,
  экранирование, retry с `NULL`, разбивка по границам строк, статус при
  частичном сбое;
- документы: ADR-0017 (решение о разбивке и статусе), `docs/decisions.md`
  (указатель), `docs/architecture.md`, `CHANGELOG.md`; статус шага 8 в
  roadmap и пункт DoD Telegram — при фактическом закрытии.

Не входит: генерация письма (3.3), Playwright и отклики (3.4), чаты
(3.5), метрики (3.6); изменение схемы БД (поля уже есть); изменение
промпта и правила комментария 10–800; троттлинг 429 и повторы
(отложено, ADR-0009); разбивка сообщения алерта; DI и офлайн-тесты с
`HttpMessageHandler` (технический бэклог после 3.6); шаг 9 (финальная
сверка) — отдельно; новые скрипты; живые отправки в Telegram и запуск
приложения с реальным конфигом; `samples/` и `failed_responses/`.

Граница коммита: roadmap фиксирует один коммит на шаг 8 —
`feat(telegram): новый вид и лимит 4096 (этап 3.2a, коммит 8)`. Задачи
ниже — commit-sized контрольные точки внутри этого коммита; отдельные
коммиты по задачам не создаются. Изменение порядка — только решением
владельца.

### Эпик, стори, задачи

| ID | Стори | Задача | Сложность | Профиль |
|---|---|---|---|---|
| `3.2a-E2-S1-T1` | S1. Сообщение и разбивка | Чистые функции: новый вид, экранирование, пустые поля, 4096 | risky | risky |
| `3.2a-E2-S2-T1` | S2. Транспорт | Части сообщения, единый транспорт, сбой части | risky | risky |
| `3.2a-E2-S3-T1` | S3. Данные retry | `PendingSend`, новые поля из `vacancies` | risky | risky |
| `3.2a-E2-S4-T1` | S4. Отправка и статус | `SendAndRecord`, основной поток и retry | risky | risky |
| `3.2a-E2-S5-T1` | S5. Документы и приёмка | ADR-0017, architecture, CHANGELOG, приёмка | standard | standard |

Порядок исполнения: T1 → T2 → T3 → T4 → T5. Зависимости: T2 требует
T1; T3 независима от T1–T2; T4 требует T2 (семантика
`SendVacancyAsync`) и T3 (`PendingSend`); T5 требует T1–T4. Код-задачи
T1–T4 — профиль risky (цепочка coder-deep → tester → reviewer →
security), TDD: тест из DoD пишется первым, red → green; крайние случаи
перечислены в карточках явно.

### Задачи

#### 3.2a-E2-S1-T1 — Чистые функции сообщения и разбивки 4096

- Цель: выделить построение текста нового вида и разбивку 4096 в чистые
  статические функции, тестируемые офлайн без сети.
- Границы: `TelegramNotifier.cs`, `Program.cs`, `VacancyRepository.cs`
  не меняются; сеть и Telegram API не вызываются; промпт и правило
  комментария 10–800 не меняются; существующие тесты не меняются;
  алерт не меняется; документы этапа — в S5-T1.
- Роль: coder-deep. Скиллы: `stage-runbook`, `docs-quality`,
  `dotnet-acceptance`.
- Сложность: risky. Профиль: risky.
- Зависимости: нет.
- Файлы:
  - `src/AiRecruiter/Notifiers/TelegramMessage.cs` — новый;
  - `tests/AiRecruiter.Tests/TelegramMessageTests.cs` — новый.
- Контракт (точный, для TDD):
  - `internal static class TelegramMessage` в namespace
    `AiRecruiter.Notifiers`;
  - `internal const int MaxLength = 4096`;
  - `internal static string Build(Vacancy vacancy, AnalysisResult result,
    string priorityLabel)`;
  - `internal static IReadOnlyList<string> Split(string text,
    int maxLength = MaxLength)`.
- DoD `Build`:
  - порядок строк: метка, оценка, комментарий, вакансия, стек,
    компания, зарплата, опыт, занятость, формат работы, дата
    публикации, ссылка; письмо — `blockquote expandable` после ссылки;
  - точные подписи строк: `Оценка: {score}/10`, `Комментарий: `,
    `Вакансия: `, `Стек: `, `Компания: `, `Зарплата: `, `Опыт: `,
    `Занятость: `, `Формат работы: `, `Дата публикации: `,
    `Ссылка: `, блок письма —
    `<blockquote expandable>Сопроводительное письмо:\n…</blockquote>`;
  - пустая/пробельная метка → `Найдена вакансия!` (как сейчас в коде);
  - все подставляемые значения, включая ссылку и текст письма,
    экранируются `WebUtility.HtmlEncode`; разметочные теги и метка не
    кодируются;
  - пустые/пробельные поля не выводятся: строка поля отсутствует
    целиком, без `Поле: ` с пустым значением; блоки (метка; оценка и
    комментарий; поля вакансии; ссылка; письмо) разделяются ровно одной
    пустой строкой, пустой блок пропускается, двойных пустых строк и
    пустой строки в конце нет;
  - письмо: перед выводом `\n` (литеральная пара символов) заменяется
    на перевод строки, как сейчас; письмо-заглушка `Cover letter not
    requested yet` (trim, OrdinalIgnoreCase) и пустое письмо не
    выводятся;
  - текст никогда не обрезается.
- DoD `Split`:
  - `text.Length <= maxLength` → один элемент, равный тексту;
  - иначе — жадная разбивка по границам строк (`\n`) на N частей
    длиной ≤ `maxLength`; целые строки не разрезаются, пока строка
    помещается; восстановление `string.Join("\n", parts)` равно
    исходному тексту, если нет одиночной строки длиннее лимита;
  - одиночная строка длиннее лимита разрезается принудительно на
    сегменты ≤ `maxLength` без потери символов и без разрыва
    суррогатной пары (при границе на паре сдвиг на один символ);
  - пустой текст → пустой список; завершающий перевод строки не даёт
    пустой последней части; пустых частей в результате нет;
  - длина считается по `string.Length` (консервативно для эмодзи).
- DoD TDD (тесты пишутся первыми, red → green; синтетические данные):
  - `Build_OrderAndLabels_AllFields`: все поля заполнены — порядок и
    подписи строк по списку, письмо в `blockquote` после ссылки;
  - `Build_EmptyFields_Omitted`: пустые и пробельные поля не дают
    строк; нет `Поле:` без значения, нет двойных и хвостовых пустых
    строк;
  - `Build_EncodesHtml`: `<`, `>`, `&`, кавычки в комментарии,
    заголовке, компании, зарплате, стеке, опыте, занятости, формате,
    дате, ссылке и письме экранированы; теги `blockquote` остаются
    разметкой;
  - `Build_CoverLetterStub_Omitted` и
    `Build_CoverLetterBlockquote_Expandable_Escaped`;
  - `Build_EmptyPriorityLabel_Fallback`;
  - `Split_ExactLimit_SinglePart` (ровно 4096 — одна часть);
  - `Split_OverLimit_SplitsByLines`: 4097+ по строкам — части
    ≤ 4096, `string.Join("\n", parts)` равен исходному тексту, части
    не начинаются с пустой строки;
  - `Split_WorstCase_Comment800_Stack2000_Title200`: худший случай
    roadmap — каждая часть ≤ 4096; либо одна часть ≤ 4096, либо
    ≥ 2 частей; заголовок, комментарий и стек сохранены полностью,
    метка в первой части, ссылка и письмо в последней;
  - `Split_SingleLineOverLimit_HardSplit`: строка 5000 символов — две
    части ≤ 4096, `string.Concat(parts)` равен строке;
  - `Split_SurrogatePair_NotBroken`: эмодзи на границе 4095/4096 —
    суррогатная пара не разорвана (нет непарных суррогатов), длина
    частей ≤ 4096, текст сохранён;
  - `Split_ManyLines_ThreeParts`: текст > 8192 — ≥ 3 частей, каждая
    ≤ 4096;
  - `Split_TrailingNewline_NoEmptyPart` и
    `Split_Empty_EmptyList`.
- Приёмка (направленные проверки, полный набор не запускать):
  - `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
    --filter FullyQualifiedName~TelegramMessageTests`;
  - `git diff --check`;
  - в `coder.md` — порядок red → green, точные команды и результаты;
    полный набор не запускался.
- Документы: `docs/architecture.md` и `CHANGELOG.md` — в S5-T1; XML-
  комментарии в новом файле. Итог — в `coder.md`.

#### 3.2a-E2-S2-T1 — Отправка частей и единый транспорт

- Цель: `TelegramNotifier` отправляет сообщение вакансии всеми частями
  по правилу владельца и использует один транспорт для вакансии и
  алерта.
- Границы: `TelegramMessage.cs` не менять (использовать API S1-T1);
  `Program.cs`, `VacancyRepository.cs`, БД не меняются; алерт не
  разбивается, его текст и флаг `disable_web_page_preview=true`
  сохраняются; сигнатуры `SendVacancyAsync(Vacancy, AnalysisResult,
  string)` и `SendParserAlertAsync(string)` сохраняются; троттлинг 429 и
  повторы не вводятся (ADR-0009, вне этапа); DI/`HttpMessageHandler` не
  вводятся (техбэклог после 3.6); сеть в тестах не используется;
  существующие тесты не меняются.
- Роль: coder-deep. Скиллы: `stage-runbook`, `docs-quality`,
  `dotnet-acceptance`.
- Сложность: risky. Профиль: risky.
- Зависимости: S1-T1.
- Файлы:
  - `src/AiRecruiter/Notifiers/TelegramNotifier.cs`;
  - `tests/AiRecruiter.Tests/TelegramNotifierSendTests.cs` — новый.
- Контракт:
  - единый приватный транспорт `SendSingleMessageAsync`(
    `text`, `disableWebPagePreview`, контекст лога): payload `chat_id`,
    `text`, `parse_mode = "HTML"`, `disable_web_page_preview`; не-2xx —
    лог ошибки и `false`; `OperationCanceledException` пробрасывается;
    остальные исключения — лог и `false`; тело сообщения, письмо и
    токен в лог не пишутся;
  - `SendParserAlertAsync` переводится на этот транспорт без изменения
    поведения: одно сообщение, `disable_web_page_preview=true`,
    прежний лог превью; разбивка алерта не добавляется — обоснование:
    алерт — диагностическое сообщение парсера, в объём шага не входит,
    цель — убрать вторую копию POST/обработки ошибок;
  - `SendVacancyAsync`: строит текст через
    `TelegramMessage.Build`, режет `TelegramMessage.Split`, логирует
    только счётчики/длины/части (без тела сообщения), затем
    `SendPartsAsync(parts, part => SendSingleMessageAsync(...))`;
  - `internal static async Task<bool> SendPartsAsync(
    IReadOnlyList<string> parts, Func<string, Task<bool>> sendPart)`:
    отправляет части последовательно; пустой список → `false` (ничего не
    отправлено, `sent` не ставится); при первом `false` прекращает
    отправку оставшихся частей и возвращает `false`; все `true` →
    `true`; исключения делегата, включая `OperationCanceledException`,
    пробрасываются, а не превращаются в `false`.
- DoD:
  - `sent` (результат `true`) только если все части отправлены успешно;
  - сбой любой части → `false`; оставшиеся части не отправляются;
  - повторный вызов `SendVacancyAsync` после частичного сбоя снова
    начинает с первой части (повтор ВСЕХ частей — принятый риск
    владельца, ADR-0017);
  - в `TelegramNotifier` один POST-путь `sendMessage` (обе копии
    транспорта устранены), `parse_mode` и флаги превью как раньше;
  - `SendVacancyAsync` не тестируется офлайн напрямую: `HttpClient`
    создаётся внутри без DI; поток проверяется тестами `SendPartsAsync`
    и `TelegramMessageTests`, разводка — по коду.
- DoD TDD (тесты пишутся первыми; fake-делегат, без сети):
  - `SendPartsAsync_AllTrue_ReturnsTrue_InOrder`: части [p1, p2, p3]
    отправлены по порядку, результат `true`;
  - `SendPartsAsync_FailsOnSecondPart_StopsAndReturnsFalse`: третий
    вызов не происходит, результат `false`;
  - `SendPartsAsync_Empty_ReturnsFalse`: пустой список частей —
    `false`, делегат не вызывается;
  - `SendPartsAsync_Canceled_Propagates`: делегат бросает
    `OperationCanceledException` — исключение пробрасывается;
  - `SendPartsAsync_SinglePart_True`;
  - `SendPartsAsync_FailureThenRetry_ResendsAllPartsFromFirst`: первый
    прогон падает на второй части, второй — успешен; последовательность
    второго прогона начинается с первой части (повтор всех частей);
  - проверка по коду/grep: `sendMessage` POST-path один, вызывают его
    обе публичные операции; алерт не режется; в логах нет текста
    сообщения/письма.
- Приёмка (направленные проверки):
  - `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
    --filter FullyQualifiedName~TelegramNotifierSendTests`;
  - `git diff --check`; в `coder.md` — red → green, команды, факт
    отсутствия сети и полный набор не запускался.
- Документы: в S5-T1. Итог — в `coder.md`.

#### 3.2a-E2-S3-T1 — `PendingSend` и новые поля retry в хранилище

- Цель: типизированный `PendingSend` вместо `VacancyRecord` в retry и
  чтение новых полей `experience`, `employment`, `work_format`,
  `published_at` из `vacancies`.
- Границы: схема БД и миграция не меняются (колонки есть с шага 4);
  `GetLinksToSkip`, `SetStatus`, `SaveAnalysis`, `Upsert` не меняются;
  `Program.cs` и `TelegramNotifier.cs` не меняются (это S4-T1);
  существующий тест `GetPendingSendRetries_ReturnsSendableRecordsWithTechStack`
  не редактируется и должен проходить; порядок
  `ORDER BY analyzed_at, link` сохраняется; фильтр
  `send_failed`/`analyzed_ok`, `score IS NOT NULL`, непустой `comment`
  сохраняется.
- Роль: coder-deep. Скиллы: `stage-runbook`, `sqlite-migration`,
  `docs-quality`, `dotnet-acceptance`.
- Сложность: risky. Профиль: risky.
- Зависимости: нет (независима от S1–S2).
- Файлы:
  - `src/AiRecruiter/Storage/VacancyRepository.cs`;
  - `tests/AiRecruiter.Tests/VacancyRepositoryTests.cs` — только новые
    тесты.
- Контракт:
  - новый `internal sealed record PendingSend` в
    `VacancyRepository.cs`: `Link`, `Title`, `Company`, `Salary`,
    `Score`, `Comment`, `CoverLetter`, `TechStack`, `Experience`,
    `Employment`, `WorkFormat`, `PublishedAt` — все, кроме `Link` и
    `Score`, nullable; неиспользуемые retry поля (`EmployerId`,
    `Status`, `FirstSeen`, `AnalyzedAt`, `FailReason`) не входят;
  - `GetPendingSendRetries()` возвращает `IReadOnlyList<PendingSend>`;
  - `SELECT` добавляет `experience,employment,work_format,published_at`
    (существующие колонки), `WHERE` и `ORDER BY` без изменений;
  - старые строки с `NULL` в новых колонках дают `null` в записи
    (без подстановки пустых строк — это делает S4-T1).
- DoD TDD (новые тесты первыми; временная БД, очистка
  `.db`/`-wal`/`-shm`/`-journal`):
  - `GetPendingSendRetries_NewFields_RoundTrip`: строка со всеми
    четырьмя полями возвращает точные значения;
  - `GetPendingSendRetries_LegacyNullFields_Null`: строка, записанная
    без новых полей (`NULL` в колонках), возвращает `null` по всем
    четырём;
  - `GetPendingSendRetries_ExcludesNonSendable`: `analysis_failed`,
    `send_failed` с пустым `comment` и `score IS NULL` не попадают;
  - существующий тест на `TechStack`/`Comment`/`Link` не изменён и
    проходит; при компиляционном конфликте — обоснование в `coder.md`
    (ожидается без конфликта: имена полей сохранены).
- Приёмка (направленные проверки):
  - `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
    --filter FullyQualifiedName~GetPendingSendRetries`;
  - `git diff --check`; в `coder.md` — red → green, команды и
    результаты, факт неизменности существующего теста.
- Документы: в S5-T1. Итог — в `coder.md`.

#### 3.2a-E2-S4-T1 — `SendAndRecord`, основной поток и retry

- Цель: единая точка «метка → отправка → запись статуса» для
  основного потока и retry; retry собирает `Vacancy` с новыми полями и
  опускает пустые; две копии логики устранены.
- Границы: `TelegramNotifier.cs`, `TelegramMessage.cs`,
  `VacancyRepository.cs` не меняются (API S2/S3); анализ, промпт,
  схема БД, статусы-константы, итоговые счётчики и формат `[ИТОГ]` не
  меняются; порядок основного потока сохраняется: `SaveAnalysis`
  (`analyzed_ok`) → отправка → статус `sent`/`send_failed`; правило
  «score < minScore в retry → `analyzed_low`, без отправки» сохраняется;
  троттлинг и ожидание не вводятся; сеть в тестах не используется.
- Роль: coder-deep. Скиллы: `stage-runbook`, `docs-quality`,
  `dotnet-acceptance`.
- Сложность: risky. Профиль: risky.
- Зависимости: S2-T1, S3-T1.
- Файлы:
  - `src/AiRecruiter/Program.cs`;
  - `tests/AiRecruiter.Tests/TelegramSendFlowTests.cs` — новый.
- Контракт:
  - `internal static async Task<bool> SendAndRecordAsync(
    VacancyRepository repository,
    Func<Vacancy, AnalysisResult, string, Task<bool>> send,
    Vacancy vacancy, AnalysisResult result)`:
    единственное место правила метки (`Score >= 7` →
    `🔥 откликаться`, иначе `💭 на подумать`), вызова
    `send(vacancy, result, label)` и
    `SetStatus(link, sent ? sent : send_failed, result.Score)`;
    возвращает `sent`;
  - основная ветка `analyzed_ok` вызывает
    `SendAndRecordAsync(repository, notifier.SendVacancyAsync, vacancy,
    result)` и при `true` увеличивает `sentCount` (остальной код ветки
    и логи без изменений по смыслу);
  - `internal static async Task RetryPendingSendsAsync(
    VacancyRepository repository,
    Func<Vacancy, AnalysisResult, string, Task<bool>> send,
    int minScore)`: цикл по `GetPendingSendRetries()`; `Score <
    minScore` → `SetStatus(analyzed_low, score)` и прежний лог, без
    отправки; иначе `Vacancy` из `PendingSend` с новыми полями
    (`Experience`, `Employment`, `WorkFormat`, `PublishedAt`, а также
    `Title`, `Company`, `Salary`, `TechStack` — `?? string.Empty`),
    `AnalysisResult` (`Score = record.Score ?? 0`,
    `Comment`/`CoverLetter` — `?? string.Empty`), вызов
    `SendAndRecordAsync`; логи успеха/ошибки без тела сообщения;
  - вызов в `Main` (строка 291) передаёт `notifier.SendVacancyAsync`;
  - повтор после частичного сбоя: `SendVacancyAsync` вернул `false` →
    `send_failed`; строка остаётся в выборке retry; следующий прогон
    снова вызывает отправку с первой части; состояние «с какой части
    продолжить» не вводится (решение владельца 1).
- DoD TDD (новые тесты первыми; временная БД, fake-делегат отправки):
  - `SendAndRecord_Success_WritesSent`: строка создана, fake вернул
    `true` → статус `sent`, score сохранён;
  - `SendAndRecord_Failure_WritesSendFailed`: fake вернул `false` →
    статус `send_failed`;
  - `SendAndRecord_LabelRule` (Theory: 10 и 7 → `🔥 откликаться`, 6 и
    3 → `💭 на подумать`);
  - `Retry_NewFieldsPopulated_MappedToVacancyAndMessage`: все поля в
    БД → fake получает `Vacancy` с новыми полями, `Build` содержит
    строки `Опыт:`, `Занятость:`, `Формат работы:`,
    `Дата публикации:`; статус `sent`;
  - `Retry_LegacyNullFields_EmptyNotShown`: старые `NULL` → поля
    `Vacancy` пустые, `Build` не содержит этих строк; статус `sent`;
  - `Retry_BelowThreshold_AnalyzedLow_NoSend`: `score < minScore` →
    fake не вызван, статус `analyzed_low`;
  - `Retry_AfterFailure_ResendsOnNextRun`: fake `false` → статус
    `send_failed`; повторный вызов с `true` → отправка вызвана снова,
    статус `sent`;
  - `Retry_LabelRule` (порог 7 / 6).
- Приёмка (направленные проверки):
  - `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
    --filter FullyQualifiedName~TelegramSendFlowTests`;
  - `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
    --filter FullyQualifiedName~GetPendingSendRetries_ReturnsSendableRecordsWithTechStack`
    (регрессия существующего теста);
  - `git diff --check`; в `coder.md` — red → green, команды,
  результаты; полный набор не запускался.
- Документы: в S5-T1. Итог — в `coder.md`.

#### 3.2a-E2-S5-T1 — ADR-0017, документы и приёмка шага

- Цель: зафиксировать решение о разбивке и статусе, привести
  architecture, CHANGELOG, decisions и roadmap к фактическому коду,
  пройти полную приёмку шага.
- Границы: нового поведения нет; README и AGENTS не меняются; шаг 9 и
  остальные пункты DoD этапа не входят; принятые ADR не переписываются
  (только номера строк в ссылках при сдвиге); roadmap — только статус
  шага 8 и пункт DoD Telegram; живые проверки и real-data — только
  владелец; `samples/` и `failed_responses/` не создавать.
- Роль: coder (docs), затем tester — приёмка шага; security — аудит
  diff шага по risky-профилю (отдельный шаг цепочки). Скиллы coder:
  `stage-runbook`, `docs-quality`, `dotnet-acceptance`.
- Сложность: standard. Профиль: standard (аудит безопасности — по
  risky-профилю шага).
- Зависимости: S1-T1 … S4-T1.
- Файлы:
  - `docs/adr/0017-telegram-message-split.md` — новый, ≤ 60 строк;
  - `docs/decisions.md` — указатель на ADR-0017;
  - `docs/architecture.md`;
  - `CHANGELOG.md`;
  - `docs/roadmap.md` — статус шага 8 и пункт DoD Telegram;
  - проверка ссылок в `README.md`, `AGENTS.md`, `docs/decisions.md`,
    `docs/adr/0001`, `0002`, `0005`, `0007`, `0009`, `0011` — только
    номера строк, если сдвинулись.
- DoD ADR-0017 (обоснование выбора ADR, не `decisions.md`):
  - решение владельца 2026-12-28 меняет поведение доставки (разбивка,
    семантика `sent`/`send_failed`, принятый риск дубля) и содержит
    отклонённые альтернативы; по [documentation](../../documentation.md)
    «почему решено так» — владелец `docs/adr/`, `docs/decisions.md` —
    только указатель, `architecture` — текущее состояние без
    обоснований; поэтому новый ADR, а не запись в decisions;
  - разделы: `Статус` (Принято), `Дата` (2026-12-28), `Контекст`
    (лимит 4096, roadmap без обрезки, решение владельца), `Решение`
    (разбивка по границам строк на N частей ≤ 4096, текст не
    обрезается; одиночная строка длиннее 4096 — принудительные
    сегменты ≤ 4096 без разрыва суррогатной пары; части отправляются
    последовательно; `sent` только если все части успешны; сбой любой
    части → `send_failed`, оставшиеся части не отправляются, следующий
    прогон повторяет ВСЕ части, дубль доставленной части принят —
    Telegram не поддерживает ключ идемпотентности; алерт не делится,
    транспорт общий без изменения поведения; троттлинг 429 — ADR-0009),
    `Последствия` (ссылки на код, статусы, снятое расхождение, риск
    дубля); `Рассмотренные варианты` — обрезка текста отклонена
    roadmap; разбивка по символам отклонена владельцем; `sent` при
    частичной доставке отклонён владельцем (потеря части без повтора);
  - ссылки на код — с якорями и актуальными строками после кода.
- DoD architecture:
  - таблица модулей: новая строка `TelegramMessage.cs` (чистые
    `Build`/`Split`, без БД), обновлены `TelegramNotifier.cs` (части,
    единый транспорт, без БД), `VacancyRepository.cs` (вход/выход
    `PendingSend`, новые поля retry), `Program.cs` (`SendAndRecord`,
    retry, статусы);
  - поток: повторная отправка использует `SendAndRecord` и новые поля;
    ветка `analyzed_ok` — `SendAndRecord` → части → `sent` только все
    части / `send_failed`; новый вид сообщения (порядок, пустые поля,
    экранирование, `blockquote`); алерт не разбивается;
  - таблица статусов: `sent`/`send_failed` — семантика частей и
    повтора, ссылка на ADR-0017;
  - снять пункт «Известные расхождения» про 4096; остальные
    расхождения не трогать;
  - все ссылки на `Program.cs`, `VacancyRepository.cs`,
    `TelegramNotifier.cs`, `TelegramMessage.cs` перепроверены по
    фактическим строкам и содержимому.
- DoD CHANGELOG, decisions, roadmap:
  - `CHANGELOG.md`, `[Unreleased]`, смешанный коммит — без метки
    `Документация:`: `Изменено` — новый вид сообщения, пустые поля,
    экранирование, лимит 4096 по границам строк, `sent` только все
    части, `send_failed` при сбое части и повтор всех частей, поля
    retry и `NULL`, `SendAndRecord`, `PendingSend`; `Добавлено` —
    ADR-0017 (при необходимости `TelegramMessage`);
  - `docs/decisions.md`: указатель на ADR-0017 (append-only, прежние
    записи не переписываются); новый раздел или указатель в
    подходящем — без пересказа решения;
  - `docs/roadmap.md`: строка 522 — шаг 8 `done`; пункт DoD Telegram
    (строки 600–601) отметить только при фактическом закрытии;
    остальные пункты DoD строк 602–606 — шаг 9.
- Приёмка:
  - coder (docs), направленные: `bash scripts/check-docs.sh ""
    docs/adr/0017-telegram-message-split.md` и по каждому
    изменённому документу; `wc -l` для ADR ≤ 60; `git diff --check`;
  - tester — полный набор один раз за задачу: сборка 0/0,
    `dotnet test AiRecruiter.slnx -c Release --no-build --nologo`
    198 + новые / 0 / 0 (прирост объяснить в `qa.md`),
    `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore`
    exit 0, `bash scripts/check-docs.sh` — 0 WARNING;
    `--parse-samples tests/Fixtures` — не требуется (парсер, фикстуры
    и формат GigaChat не менялись; зафиксировать в `qa.md`);
  - reviewer — ревью diff и документов; security — аудит diff шага по
    risky-профилю (логи без текста/письма/токена, принятый риск
    дубля, экранирование); результаты — в `review.md`, `security.md`,
    `qa.md`.
- Документы: все перечисленные в файлах задачи и артефакты ролей
  (`coder.md`, `qa.md`, `review.md`, `security.md`).

### Трассировка DoD

| Пункт roadmap | Задачи | Чем закрывается |
|---|---|---|
| Новый вид сообщения, порядок строк, письмо в `blockquote` (строки 444–446, 450) | S1-T1, S5-T1 | `TelegramMessage.Build`, тесты порядка; architecture |
| Пустые поля не выводятся (строка 447) | S1-T1, S3-T1, S4-T1 | рендер пропускает пустые; retry `NULL` → пусто; тесты |
| Экранирование `WebUtility.HtmlEncode` (строка 448) | S1-T1 | тесты `<`, `>`, `&`, кавычек, ссылки, письма |
| Лимит 4096, текст не обрезается, части по строкам (строки 449, 455; решение владельца 1) | S1-T1, S2-T1, S5-T1 | `Split`, отправка частей, ADR-0017; тесты худшего случая, восстановления текста, суррогатной пары |
| Поля в retry из `vacancies`, `NULL` не выводится (строка 452) | S3-T1, S4-T1 | `PendingSend`, SELECT новых полей, сборка `Vacancy`; тесты |
| `SendAndRecord` вместо двух копий отправки (строка 522) | S4-T1 | единая точка метки, отправки и статуса; метод в основном потоке и retry |
| Типизированный `PendingSend` вместо dynamic (строка 522) | S3-T1 | выделенный record; уточнение: `dynamic` в коде уже нет, `VacancyRecord` заменён на `PendingSend` |
| Статус `sent` только если все части, сбой части → `send_failed`, повтор всех частей (решение владельца 1) | S2-T1, S4-T1, S5-T1 | `SendPartsAsync`, `SendAndRecord`, ADR-0017; тесты частичного сбоя и повтора |
| Тест худшего случая: комментарий 800, стек 2000, заголовок 200 (строки 454–455) | S1-T1 | отдельный тест разбивки/помещения в 4096 |
| Тесты Telegram: пустые поля, экранирование, второе сообщение при > 4096 (строка 671) | S1-T1, S2-T1, S3-T1, S4-T1 | офлайн-тесты без сети; существующие тесты не меняются |
| Существующие тесты не менялись без обоснования (строка 603) | все код-задачи | правки существующих тестов запрещены; отклонение — только с обоснованием в `coder.md` |
| `docs/architecture.md`, `CHANGELOG.md`, ADR (строки 604–606) | S5-T1 | architecture без расхождения 4096, CHANGELOG `[Unreleased]`, ADR-0017, указатель в decisions |
| Приёмка A04 (строки 607–609) | S5-T1 | coder — направленные проверки; tester — полный набор один раз; `--parse-samples tests/Fixtures` не требуется (парсер, фикстуры, формат GigaChat не менялись) |
| Риск «Telegram > 4096» (строка 627) | S1-T1, S2-T1 | разбивка и тест худшего случая |
| Риск «падение между отправкой и статусом», нет идемпотентности (строка 628) | S2-T1, S4-T1, S5-T1 | статус одним `SendAndRecord` после всех частей; принятый риск дубля в ADR-0017 |
| Троттлинг отложен (ADR-0009; roadmap, «Вне этапов») | — | не входит; не расширять |

Сквозные пункты DoD этапа вне шага 8: шаг 9 — финальная сверка,
счётчик тестов README, остальные пункты DoD строк 602–606, полная
приёмка этапа.

### Требования к документам шага

| Документ | Задачи | Что именно |
|---|---|---|
| `docs/adr/0017-telegram-message-split.md` | S5-T1 | новый ADR ≤ 60 строк: разбивка по строкам на N частей ≤ 4096 без обрезки, `sent` только все части, сбой → `send_failed` и повтор всех частей, принятый риск дубля; альтернативы и последствия |
| `docs/decisions.md` | S5-T1 | указатель на ADR-0017 (append-only; записи шага 7 не менять) |
| `docs/architecture.md` | S5-T1 | модули (`TelegramMessage`, `TelegramNotifier`, `VacancyRepository`, `Program`), поток отправки и retry, статусы `sent`/`send_failed`, новый вид и лимит; снять известное расхождение 4096; перепроверить все ссылки на изменённые файлы |
| `CHANGELOG.md` | S5-T1 | `[Unreleased]`, смешанный коммит — без метки `Документация:`; новый вид, лимит 4096, статус частичного сбоя, поля retry, `SendAndRecord`, `PendingSend`, ADR-0017 |
| `docs/roadmap.md` | S5-T1 | строка 522 шаг 8 — `done`; пункт DoD Telegram (строки 600–601) отметить только при фактическом закрытии |
| `README.md` | — | не меняется: запуск и конфигурация не затронуты; счётчик тестов обновляется в шаге 9 |
| `AGENTS.md` | — | не меняется: правила не затронуты |
| `docs/adr/0001`, `0002`, `0005`, `0007`, `0009`, `0011` | S5-T1 | только обновление номеров строк в ссылках на `Program.cs` / `VacancyRepository.cs`, если строки сдвинулись; текст решений не переписывается |

### Риски и меры

| Риск | Мера |
|---|---|
| Разбивка теряет текст или рвёт суррогатную пару | тесты восстановления текста, одиночной строки > 4096, пары суррогатов на границе; `Split` без обрезки |
| Дубль первой части при сбое второй | принятый риск владельца, зафиксировать в ADR-0017; повтор всех частей; при сомнении — ручная проверка (roadmap, строка 628) |
| Расхождение статуса и фактической доставки | `SendAndRecord` пишет статус один раз после всех частей; окно мало, идемпотентности нет; тест частичного сбоя |
| Утечка текста сообщения или письма в лог | логировать только счётчики/части/длины без тела сообщения и письма; синтетические данные тестов; security-ревью |
| Сдвиг строк ломает ссылки на код в документах | S5-T1 перепроверяет все ссылки и запускает `check-docs.sh`; ручная сверка содержимого |
| Правка существующих тестов из-за смены типа retry | `PendingSend` сохраняет имена нужных полей (`Link`, `TechStack`, `Comment`); правка существующего теста — только с обоснованием в `coder.md` |
| Расширение объёма (разбивка алерта, троттлинг, DI) | границы в карточках; троттлинг — ADR-0009 и «Вне этапов»; DI/`HttpMessageHandler` — техбэклог после 3.6 |

### Открытые вопросы

Blocking-вопросов нет. Решения 1–2 владельца 2026-12-28 закрывают
спорные места: разбивка по границам строк на N частей, семантика
`sent`/`send_failed` и повтор всех частей. Уточнение к формулировке
roadmap «типизированный `PendingSend` вместо dynamic»: `dynamic` в
`GetPendingSendRetries` уже нет, шаг 8 вводит выделенный типизированный
`PendingSend` вместо переиспользования `VacancyRecord` — это уточнение
трактовки, не расширение объёма. Выбор «новый ADR-0017» обоснован в
карточке S5-T1.

### История перепланирования (шаг 8)

- 2026-12-28, прогон 1: прочитаны roadmap, architecture, decisions,
  ADR-0009 / 0013 / 0016, существующий `breakdown.md` и код
  `TelegramNotifier`, `Program`, `VacancyRepository`, `Vacancy`,
  `JobAnalyzer`; шаг 8 разложен на 5 задач
  (`3.2a-E2-S1-T1` … `3.2a-E2-S5-T1`), записаны трассировка DoD,
  требования к документам, риски; blocking нет. Секции шага 7 не
  изменены (append-only).
