# Журнал кодера — 3.2a

## 3.2a-E1-S1-T1 — ADR-0014 и контракт журнала llm_calls

Статус: готово. Профиль: standard. HEAD на старте: ca0a91e.

### Файлы

- `docs/adr/0014-llm-calls-journal.md` — новый, 60 строк (лимит 60).
- `docs/decisions.md` — в разделе «Данные и журнал» добавлен указатель
  [ADR-0014](../../adr/0014-llm-calls-journal.md).
- `CHANGELOG.md` не менялся — запись шага в T5 (по карточке).

### Содержание решения

- Разделы ADR: Статус, Дата, Контекст, Решение, Последствия; открытых
  вопросов нет.
- Запись каждого логического вызова — через sink анализатора:
  `JobAnalyzer` отдаёт результат вызова (`GigaChatCallResult`), репозиторий
  вставляет строку; ключ `(link, purpose, attempt_no, call_no)` не менялся.
- `attempt_no` — Q1, вариант B (решение владельца): `MAX(attempt_no)+1`
  по `(link, purpose)`; `vacancies.attempts` остаётся бюджетом неудач и
  не меняется; калибровка не фильтрует по `attempt_no <= 3`.
- `http_attempts` — только HTTP-повторы `CallGigaChatAsync` по
  `POST /chat/completions`; запросы токена не считаются.
- `raw_response` — неудачный вызов, `purpose = repair` либо
  `attempt_no > 1`; обрезка 65 536 байт UTF-8 без разрыва символа; иначе
  `NULL`; для `analysis_abandoned` отдельного правила нет.
- `prompt_versions`: `sha256-<16 hex>`, `kind` = `system` / `repair`,
  `INSERT OR IGNORE`; `candidate_profiles`: один ряд на hash,
  `INSERT OR IGNORE`.
- `main_text_source` по ADR-0012: `description` / `requirements`, только
  для `purpose = analysis`; repair — `NULL`.
- PII: `prompt_text`, `raw_response`, `candidate_profiles.text` не в логах
  и отчётах; тесты — на синтетической сводке.
- Сумма токенов за прогон — по записанным вызовам, `NULL` не ломает сумму.
- Ошибка записи журнала не меняет исход анализа и не требует новых колонок.
- Ретенция и `purpose = letter` вне границ задачи; ретенция помечена как
  план «Вне этапов» 3.2a.

### Тесты и сборка

Код и схема не менялись — сборку и тесты по карточке T1 не запускал.

### Приёмка

- `bash scripts/check-docs.sh "" docs/adr/0014-llm-calls-journal.md` — без
  предупреждений.
- `bash scripts/check-docs.sh "" docs/decisions.md` — без предупреждений.
- `wc -l docs/adr/0014-llm-calls-journal.md` — 60, лимит соблюдён.
- Ручная сверка: разделы ADR на месте, ссылки валидированы check-docs,
  PII-содержимого нет (проверено grep по ADR и decisions).

### Риски

- ADR описывает контракт до кода: `docs/architecture.md` в T5/шаге 7
  нужно привести к решению (в ADR помечено, что журнал в коде пока нет).
- Число строк ADR — ровно 60: при любой правке вниз проверять лимит.

### Загружены

- `docs-quality` — формат, лимиты, ссылки; check-docs по двум файлам без
  предупреждений, ADR 60 строк.
- `stage-runbook` — preflight (HEAD ca0a91e, дерево чистое кроме
  `docs/work/3.2a/`), границы этапа, отчёт.
- `gigachat-contract` — контракт вызовов, repair, лимиты, `raw_response`,
  приватность — отражены в ADR без противоречий со скиллом.
- `sqlite-migration` — только чтение: схема `llm_calls` / `prompt_versions`
  / `candidate_profiles` сверена с roadmap, миграции не менялись.

## 3.2a-E1-S1-T2 — Таблицы, индексы и запись журнала

Статус: готово. Профиль: risky. HEAD на старте: ca0a91e.

### Файлы

- [VacancyRepository.cs](../../../src/AiRecruiter/Storage/VacancyRepository.cs) —
  DDL журнала и индексы в транзакции `Initialize` —
  [VacancyRepository.cs:233-271](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L233-L271);
  записи `LlmCallRecord` / `PromptVersionRecord` / `CandidateProfileRecord`,
  константы purpose / kind / main_text_source —
  [VacancyRepository.cs:35-112](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L35-L112);
  лимит `RawResponseMaxBytes = 65536` —
  [VacancyRepository.cs:125-126](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L125-L126);
  методы записи `SaveLlmCall` / `GetNextAttemptNo` / `SavePromptVersion` /
  `SaveCandidateProfile` —
  [VacancyRepository.cs:551-677](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L551-L677);
  обрезка UTF-8 —
  [VacancyRepository.cs:701-721](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L701-L721);
  tie-break в `GetPendingSendRetries` —
  [VacancyRepository.cs:516-549](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L516-L549).
- [LlmJournalTests.cs](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs) —
  новый, 13 тестов; существующие тесты не менялись.
- [architecture.md](../../architecture.md) — ER-диаграмма (4 таблицы), раздел
  о журнале, таблица полей `llm_calls`, модули, «Известные расхождения»;
  все сместившиеся якоря по `VacancyRepository.cs` перепроверены.
- [0001-sqlite-state.md](../../adr/0001-sqlite-state.md) — только якорь
  ссылки на `Initialize`: строки сдвинулись из-за вставки кода.
- [CHANGELOG.md](../../../CHANGELOG.md) — четыре записи в `[Unreleased]`,
  `Добавлено`.

### Содержание решения

- Q1 = B (решение владельца): `SaveLlmCall` вычисляет журнальный
  `attempt_no` как `MAX(attempt_no)+1` по `(link, purpose)` из `llm_calls`
  в той же транзакции со вставкой; `vacancies.attempts` не читается и не
  меняется — тест `SaveLlmCall_IgnoresVacanciesAttempts` ставит
  `attempts = 7` и получает 1, 2. `SaveAnalysis` и `attempts` не тронуты.
- `UNIQUE(link, purpose, attempt_no, call_no)` в DDL: прямой дубль-вставка
  даёт `SqliteException` «UNIQUE constraint failed»; `letter (1,1)` не
  конфликтует с `analysis (1,1)` — `purpose` входит в ключ.
- Индексы `idx_llm_calls_link`, `idx_llm_calls_created_at`,
  `idx_vacancies(status, analyzed_at)`.
- `raw_response` обрезается в хранилище: граница отступает назад до байта,
  не являющегося продолжением UTF-8. Тесты: кириллица 80 000 байт → ровно
  65 536 байт / 32 768 символа без U+FFFD; эмодзи (4 байта) не разрывается;
  ровно 65 536 байт хранится без изменений; `NULL` остаётся `NULL`.
- `prompt_versions` и `candidate_profiles` — `INSERT OR IGNORE`, метод
  возвращает флаг вставки: старая версия промпта (PK `version`) не
  перезаписывается, одна строка на hash сводки, сохраняется текст первой
  вставки.
- DDL — в одной транзакции `Initialize` через `CREATE ... IF NOT EXISTS`:
  повторный вызов не меняет схему (17 колонок, 3 индекса) и данные;
  legacy-БД получает три таблицы без потери строк, `meta` не возвращается.
- `GetNextAttemptNo` — публичный читающий счётчик для варианта B.

### Отклонение от карточки

- Новый индекс `vacancies(status, analyzed_at)` изменил порядок выборки при
  равных `analyzed_at` в `GetPendingSendRetries`: упал существующий тест
  `GetPendingSendRetries_ReturnsSendableRecordsWithTechStack` (ожидание
  [1, 2], факт [2, 1]). Исправлено в источнике, существующие тесты не
  правлены: `ORDER BY analyzed_at, link` — детерминированный tie-break;
  `ORDER BY` без tie-break недетерминирован по стандарту SQL.
- В новом тесте `SaveLlmCall_StoresAllColumns` селект второй строки
  исправлен на `call_no = 2`: repair-вызов получает собственный журнальный
  `attempt_no` (счётчик по `(link, purpose)`), вызовы внутри попытки
  различаются `call_no` (ADR-0014).

### Тесты и сборка

- `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental
  -p:TreatWarningsAsErrors=true` — 0 предупреждений, 0 ошибок.
- `dotnet test AiRecruiter.slnx -c Release --no-build` — 159 пройдено,
  0 не пройдено, 0 пропущено (было 146, +13 `LlmJournalTests`).
- `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` —
  exit 0.
- `bash scripts/check-docs.sh` — без WARNING.

### Приёмка

- `bash scripts/check-docs.sh "" docs/work/3.2a/coder.md` — без WARNING.
- `--parse-samples` / `--replay-failed` не запускались: парсер, фикстуры и
  формат ответа GigaChat не менялись. Тесты не ходят в сеть и не вызывают
  GigaChat.
- `vacancies.db` не открывался: тесты на временных БД, очистка
  `.db` / `-wal` / `-shm` / `-journal` в `Dispose`; локальный backup уже
  существует.

### Риски

- Строки в журнал пока не появляются: `JobAnalyzer` не отдаёт вызовы
  репозиторию (шаг 7 этапа 3.2a); в [architecture.md](../../architecture.md)
  отражено в «Известных расхождениях».
- `candidate_profiles` будет хранить полный текст сводки: доступ к
  `vacancies.db` — та же категория риска, что сводка кандидата (ADR-0014).
- Порядок `GetPendingSendRetries` при равных `analyzed_at` стал
  детерминированным (tie-break по `link`) — изменение видимого поведения,
  записано в [architecture.md](../../architecture.md).

### Загружены

- `sqlite-migration` — аддитивный DDL (`CREATE IF NOT EXISTS`) в транзакции
  `Initialize`, идемпотентность, временные БД с очисткой `.db` / `-wal` /
  `-shm` / `-journal`, `meta` не возвращается, строки legacy-БД сохранены.
- `gigachat-contract` — ключ `(link, purpose, attempt_no, call_no)`,
  `http_attempts` колонкой, обрезка `raw_response` 64 КБ, приватность:
  тесты на синтетических строках, `prompt_text` / `raw_response` в логи не
  выводятся.
- `docs-quality` — ссылки с якорями перепроверены, check-docs по
  изменённым документам и по журналу без WARNING.
- `dotnet-acceptance` — сборка 0/0, тесты 159/159, format exit 0,
  check-docs 0 WARNING; `--parse-samples` / `--replay-failed` не требуются —
  парсер и формат ответа не менялись.
- `stage-runbook` — preflight (HEAD ca0a91e, дерево: только ожидаемые
  файлы), границы этапа соблюдены, отчёт в этом файле.

## 3.2a-E1-S2-T1 (T3) — `GigaChatCallResult`, токены и метаданные

Статус: готово. Профиль: risky. HEAD на старте: 44ea58d; в дереве
несмерженные изменения шага T2 (ожидаемо, коммитит владелец).

### Файлы

- [GigaChatCallResult.cs](../../../src/AiRecruiter/Models/GigaChatCallResult.cs) —
  новый; результат логического вызова: содержимое, `request_model` /
  `response_model`, токены, `http_attempts`, `purpose`, `call_no`,
  `prompt_text`, `main_text_source`, признак успеха, версия промпта и hash
  сводки; политика `raw_response` — метод `JournalRawResponse(attemptNo)`.
- [JournalHashes.cs](../../../src/AiRecruiter/Storage/JournalHashes.cs) —
  новый; `PromptVersion` / `CandidateHash` — `sha256-<16 hex>` от полного
  UTF-8 текста (хэши в хранилище не живут — вынесены по карточке).
- [JobAnalyzer.cs](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs) —
  перегрузка `AnalyzeVacancyAsync(vacancy, onCall)` —
  [JobAnalyzer.cs:245](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L245);
  `BuildUserPromptWithSource` возвращает `(Prompt, MainTextSource)` —
  [JobAnalyzer.cs:451](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L451);
  разбор конверта — тестируемая `TryParseChatResponse` —
  [JobAnalyzer.cs:817](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L817);
  `CallGigaChatAsync` возвращает результат вызова —
  [JobAnalyzer.cs:608](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L608);
  repair-вызов с `purpose = repair`, `call_no = 2`, `main_text_source =
  NULL` —
  [JobAnalyzer.cs:1091](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L1091).
- [JobAnalyzerCallTests.cs](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs) —
  новый, 24 теста; существующие тесты не менялись.
- [architecture.md](../../architecture.md) — модули (выход анализатора),
  абзац о результате вызова и политике, расхождение «`usage` не читается»
  снято, якоря по сдвинутым строкам `JobAnalyzer.cs`.
- [CHANGELOG.md](../../../CHANGELOG.md) — две записи в `[Unreleased]`,
  `Добавлено`.
- Якоря по сдвигу строк (кода не меняли): [ADR-0003](../../adr/0003-gigachat-pro-model.md),
  [ADR-0004](../../adr/0004-max-tokens-1200.md) — якорь и состояние
  «`usage` не читается», [ADR-0008](../../adr/0008-no-candidate-level-in-code.md),
  [ADR-0012](../../adr/0012-full-description-prompt.md),
  [README.md](../../../README.md).

### Содержание решения

- `GigaChatCallResult` — record: `Purpose`, `CallNo`, `Success`,
  `RequestModel`, `ResponseModel`, `Content`, `PromptTokens` /
  `CompletionTokens` / `TotalTokens`, `HttpAttempts`, `PromptText`,
  `MainTextSource`, `PromptVersion`, `CandidateHash`. Цель карточки —
  «связать вызов с версией промпта и сводкой» — закрыта этими двумя
  полями; значение `prompt_version` для repair — хэш repair-промпта.
- Разбор ответа — `TryParseChatResponse`: `model` и `usage` читаются,
  отсутствие `usage` / `model` / отдельных токенов даёт NULL, а не ошибку;
  false только для тела, которое не разобрать как вызов (не JSON, choices
  пусты, content отсутствует или не строка). JSON-null content — пустая
  строка, как раньше; раньше это было исключение разбора конверта, исход
  анализа сохранён: `lastRaw` остаётся NULL, repair не запускается.
- `http_attempts`: счётчик инкрементируется только перед POST
  /chat/completions; запрос токена вынесен до инкремента, повтор после 400
  response_format и таймауты считаются; максимум 3 попытки — значение
  1..3. Проверено по коду, DI и сеть в тесты не втягивались.
- Отчёт о вызове — один раз: успешный/невалидный разбор — после валидации
  в анализаторе (`onCall`), сетевая остановка — внутри `CallGigaChatAsync`
  перед выбросом исключения (строка есть и при остановке прогона —
  задел под T4). Неудача запроса токена до первого POST — строки нет.
- Политика `raw_response` — `JournalRawResponse(attemptNo)`: неудачный
  вызов, `purpose = repair`, `attempt_no > 1`; иначе NULL. Журнальный
  `attempt_no` анализатору неизвестен (вычисляет `SaveLlmCall`) — T4
  вызывает метод перед вставкой строки, `attempt_no = GetNextAttemptNo`.
- `main_text_source` возвращается вместе с user-сообщением:
  `description` (блок ПОЛНОЕ ОПИСАНИЕ, включая обрезку до 6000) или
  `requirements` (секции); для repair — NULL (константы `MainTextSource`).
- Хэши: `sha256-<16 hex>` от полного текста; сводка обязательна; hash
  сводки вычисляется один раз в `AnalyzeVacancyAsync` и передаётся обоим
  вызовам — одинаковый для анализа и repair.
- `Program`, отчёт, схема БД, письмо (`purpose = letter`) не менялись.

### Тесты и сборка

- `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental
  -p:TreatWarningsAsErrors=true` — 0 предупреждений, 0 ошибок.
- `dotnet test AiRecruiter.slnx -c Release --no-build` — 183 пройдено,
  0 не пройдено, 0 пропущено (было 159, +24 `JobAnalyzerCallTests`).
- `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` —
  exit 0.
- `bash scripts/check-docs.sh` — без WARNING.

### Приёмка

- Целевые: `JobAnalyzerCallTests` (24) и `JobAnalyzerDtoTests` (31) —
  без правок существующих.
- `--parse-samples tests/Fixtures` — 6 фикстур, без исключений (менялся
  разбор конверта — проверил сверх карточки).
- `--replay-failed failed_responses` — 4 ответа `OK` (8, 8, 4, 7).
- Тесты не ходят в сеть и не вызывают GigaChat; данные синтетические;
  `prompt_text` / содержимое ответов в логи и отчёт не выводятся.

### Риски

- Строки в журнал по-прежнему не появляются: sink подключается на T4
  (проводка в `Program`); в [architecture.md](../../architecture.md)
  отражено в «Известных расхождениях».
- T4 применяет `JournalRawResponse(attemptNo)` в sink; попытка передать
  attempt_no анализатору потребовала бы БД в анализаторе — не делал.
- Неудача запроса токена до первого POST остаётся без строки журнала
  (поведение как до изменения; вызов не дошёл до GigaChat).
- Политика «неудачный вызов» хранит и пустой ответ: `Content = ""` даёт
  `raw_response = ""`, не NULL — соответствует правилу ADR-0014
  (неудачный вызов пишется).

### Загружены

- `gigachat-contract` — блоки ADR-0012 и границы `main_text_source`,
  разбор `usage`/`model` без ошибок, `http_attempts` только POST
  /chat/completions, политика `raw_response`, приватность (синтетика,
  без PII в логах), 4 логических вызова на прогон не расширены.
- `dotnet-acceptance` — сборка 0/0, тесты 183/183 (существующие без
  правок), format exit 0, check-docs 0 WARNING, `--parse-samples` 6
  фикстур, `--replay-failed` 4 ответа OK.
- `docs-quality` — якоря по сдвинутым строкам перепроверены по тексту,
  check-docs по всем изменённым документам без WARNING, записи
  CHANGELOG в `[Unreleased]`, строки до 80 символов.
- `stage-runbook` — preflight (HEAD 44ea58d, дерево: ожидаемые файлы
  шага T2 и файлы этой задачи), границы соблюдены, отчёт в этом файле.

## 3.2a-E1-S2-T2 (T4) — Запись на всех путях, attempt_no и сумма токенов

Статус: готово. Профиль: risky. HEAD на старте: 44ea58d; в дереве
несмерженные изменения шагов T2–T3 (ожидаемо, коммитит владелец).

### Файлы

- [Program.cs](../../../src/AiRecruiter/Program.cs) — sink
  `LlmCallJournal` —
  [Program.cs:675-828](../../../src/AiRecruiter/Program.cs#L675-L828):
  `Record` —
  [Program.cs:726-776](../../../src/AiRecruiter/Program.cs#L726-L776),
  номер попытки для repair —
  [Program.cs:742-748](../../../src/AiRecruiter/Program.cs#L742-L748),
  сборка строки —
  [Program.cs:783-800](../../../src/AiRecruiter/Program.cs#L783-L800),
  версии промпта —
  [Program.cs:802-827](../../../src/AiRecruiter/Program.cs#L802-L827);
  подключение колбэка —
  [Program.cs:276-279](../../../src/AiRecruiter/Program.cs#L276-L279),
  вызов —
  [Program.cs:347-349](../../../src/AiRecruiter/Program.cs#L347-L349);
  строка `[ИТОГ]` —
  [Program.cs:587-598](../../../src/AiRecruiter/Program.cs#L587-L598),
  вызов —
  [Program.cs:479-483](../../../src/AiRecruiter/Program.cs#L479-L483).
- [VacancyRepository.cs](../../../src/AiRecruiter/Storage/VacancyRepository.cs) —
  `SaveLlmCall` с явным номером для repair —
  [VacancyRepository.cs:551-613](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L551-L613)
  (сигнатура —
  [VacancyRepository.cs:562](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L562));
  комментарий `GetNextAttemptNo` —
  [VacancyRepository.cs:615-622](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L615-L622);
  комментарий `LlmCallRecord` —
  [VacancyRepository.cs:35-43](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L35-L43).
- [GigaChatCallResult.cs](../../../src/AiRecruiter/Models/GigaChatCallResult.cs) —
  только комментарий `JournalRawResponse`: источник номера попытки.
- [LlmJournalFlowTests.cs](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs) —
  новый, 11 тестов; существующие тесты не менялись.
- [0014-llm-calls-journal.md](../../adr/0014-llm-calls-journal.md) —
  уточнение `attempt_no` (bullet —
  [0014-llm-calls-journal.md:26-29](../../adr/0014-llm-calls-journal.md#L26-L29)),
  файл остался 60 строк.
- [architecture.md](../../architecture.md) — sink в таблице модулей и
  потоке, семантика `attempt_no`, якоря `Program.cs` / `VacancyRepository.cs`
  по текущим строкам; расхождение «sink не подключён» снято.
- [CHANGELOG.md](../../../CHANGELOG.md) — четыре записи в `[Unreleased]`,
  `Добавлено`.
- Якоря по сдвигу строк (код не менялся): [ADR-0001](../../adr/0001-sqlite-state.md),
  [ADR-0002](../../adr/0002-employer-id-from-detail-page.md),
  [ADR-0005](../../adr/0005-title-stop-words.md),
  [ADR-0007](../../adr/0007-score-threshold-shadow-mode.md),
  [ADR-0009](../../adr/0009-min-score-3.md), [README.md](../../../README.md);
  в [coder.md](coder.md) (T2) и [qa.md](qa.md) обновлены только номера строк
  якорей `VacancyRepository.cs` — текст не менялся.

### Содержание решения

- Sink `LlmCallJournal`: `Program` создаёт его рядом с анализатором и
  передаёт `Record` колбэком в перегрузку `AnalyzeVacancyAsync`; на каждый
  результат вызова пишутся справочные строки (`prompt_versions` — версия по
  тексту system-промпта: анализ — промпт рубрики, repair — статическая
  инструкция ремонта, `INSERT OR IGNORE`; `candidate_profiles` — полный
  текст сводки по hash) и строка `llm_calls` через `SaveLlmCall`.
- Фикс attempt_no (дефект против DoD, найден оркестратором): счётчик
  `MAX(attempt_no)+1` по `(link, purpose)` для repair — независимая
  последовательность, номера анализа и repair одной попытки расходились,
  join для калибровки ломался. Исправлено в рамках intent Q1=B: у анализа
  номер — `MAX(attempt_no)+1` по `(link, purpose = analysis)`; repair
  переиспользует номер попытки своего анализа — sink помнит его по
  записанной строке анализа текущей попытки и передаёт в `SaveLlmCall`
  вторым аргументом (необязательный `attemptNo`, путь analysis без
  изменений, тесты T2 не менялись). `UNIQUE(link, purpose, attempt_no,
  call_no)` сохранён; сетевая остановка не теряет вызовы: при повторе
  анализа `MAX+1` даёт свежий номер. Fallback `AnalysisAttemptNo` — тем же
  правилом, когда строка анализа текущей попытки не записана (ошибка
  журнала): строка анализа отсутствует, поэтому это номер той же попытки.
- Политика `raw_response` согласована: для repair сырой ответ пишется по
  `purpose = repair` (значение номера не влияет), для анализа — по
  предсказанному номеру из `GetNextAttemptNo` (совпадает с записанным:
  вставка однопоточная).
- Все пути: успех, ошибка валидации, repair, сетевая остановка — строка
  пишется сразу после логического вызова (при остановке — до выброса
  исключения анализатором); отсутствие описания — вызова нет и строк нет.
- Сумма токенов за прогон — по записанным вызовам; NULL в токен-колонках
  суммы не меняет; `[ИТОГ]` печатает одной строкой
  `BuildTokenSummaryLine`.
- Ошибка записи журнала не меняет исход анализа: причина в логе приложения
  без `prompt_text` и содержимого ответов; новых колонок нет.

### Тесты и сборка

- `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental
  -p:TreatWarningsAsErrors=true` — 0 предупреждений, 0 ошибок.
- `dotnet test AiRecruiter.slnx -c Release --no-build` — 194 пройдено,
  0 не пройдено, 0 пропущено (было 183, +11 `LlmJournalFlowTests`).
- `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` —
  exit 0.
- `bash scripts/check-docs.sh` — без WARNING.

### Приёмка

- Целевые: `LlmJournalFlowTests` (11) — sink на временной БД без сети,
  repair-строка, строка при сетевом исключении, уникальность, сумма
  токенов, повторный прогон, join анализ↔repair после успешной попытки
  без repair; `LlmJournalTests` (13) — без правок.
- `--replay-failed failed_responses` — 4 ответа `OK` (8, 8, 4, 7).
- `--parse-samples` не запускался: парсер и фикстуры не менялись.
- Тесты не ходят в сеть и не вызывают GigaChat; данные синтетические;
  `prompt_text` / содержимое ответов в логи и отчёт не выводятся.
- `vacancies.db` не открывался: тесты на временных БД с очисткой
  `.db` / `-wal` / `-shm` / `-journal` в `Dispose`.

### Риски

- Явный номер repair передаёт sink: при прямых вызовах `SaveLlmCall` без
  номера для repair сохраняется резервное поведение `MAX+1` по
  `(link, purpose)` (тесты T2); единственный боевой вызов — sink.
- Fallback номера repair при незаписанной строке анализа даёт номер той же
  попытки; при repair без предшествующего анализа в прогоне (поток
  анализатора такого не делает) номер совпал бы со следующей попыткой —
  защитный сценарий, помечен в комментарии.
- Тексты промпта для `prompt_versions` берутся из статических
  `BuildSystemPrompt()` / `BuildRepairMessages(string.Empty).System`:
  перевод промпта на динамический текст потребует передавать текст через
  результат вызова — тесты join (`Record_SuccessfulAnalysis`,
  `Record_FailedValidationThenRepair`) упадут громко.
- Якоря секций T2/T3 этого журнала и [qa.md](qa.md) обновлены до текущих
  строк кода; текстовые утверждения секций не менялись.

### Загружены

- `sqlite-migration` — схема не менялась: только семантика записи; тесты
  на временных БД с очисткой файлов, `attempts` не тронут, `meta` нет.
- `gigachat-contract` — ключ `(link, purpose, attempt_no, call_no)`,
  `call_no` 1/2, политика `raw_response`, приватность (синтетика, без PII
  в логах), лимит 4 логических вызова не расширен.
- `dotnet-acceptance` — сборка 0/0, тесты 194/194 (существующие без правок),
  format exit 0, check-docs 0 WARNING, `--replay-failed` 4 ответа OK.
- `docs-quality` — ADR 60 строк, якоря перепроверены по тексту после
  сдвига строк, записи CHANGELOG в `[Unreleased]`, строки до 80 символов.
- `stage-runbook` — preflight (HEAD 44ea58d, дерево: ожидаемые файлы
  шагов T2–T4), границы этапа соблюдены (Telegram, письмо, ретенция,
  статусы — не тронуты), отчёт в этом файле.

## chore — правило TDD для risky code (решение владельца)

Статус: готово. Профиль: trivial (документы и скиллы, продуктовый код
`src/` / `tests/` не тронут). HEAD на старте: 44ea58d.

Файлы:

- `docs/process.md` — раздел «TDD для risky code» (владелец правила):
  тест из DoD первым (red→green), edge-случаи в карточке, слои TDD →
  тестировщик → оркестратор, точный контракт, ортогональность профиля и
  сложности, общая матрица coder/coder-deep (124 → 135 строк, ≤ 220).
- `.opencode/skills/task-decomposition/SKILL.md` — планировщик выводит
  edge-тесты из контракта, ссылка на process.md (48 строк).
- `.opencode/skills/qa-verification/SKILL.md` — раздел «Risky: крайние
  случаи и test-first», ссылка на process.md (50 строк).
- `.opencode/skills/sqlite-migration/SKILL.md` и
  `.opencode/skills/gigachat-contract/SKILL.md` — кодер: test-first для
  risky code, ссылка на process.md (78 и 59 строк, ≤ 80).
- `docs/decisions.md` — запись 2026-11-27, статус: сделано.
- `CHANGELOG.md` — `[Unreleased]` → «Изменено», без метки
  «Документация:» (меняется `.opencode/`).

Дублирование: правило сформулировано один раз — в process.md; скиллы
содержат только указатель. AGENTS.md, roadmap, конфиги, V1-поля — не
менялись.

Приёмка:

- `bash scripts/check-docs.sh` — exit 0, без WARNING;
- `dotnet build AiRecruiter.slnx -c Release --no-incremental
  -p:TreatWarningsAsErrors=true` — Предупреждений: 0, Ошибок: 0;
- `dotnet test AiRecruiter.slnx -c Release --no-build` — 0 не пройдено,
  0 пропущено, пройдено 194 (базовое 92 росло в рамках этапа 3.2a, не от
  этой задачи);
- `dotnet format --verify-no-changes --no-restore` — exit 0;
- `git status --short` — только ожидаемые файлы этапа 3.2a и правки
  этой задачи.

Риски: правки легли в рабочее дерево этапа 3.2a (HEAD 44ea58d); коммит
содержит смесь изменений шагов T2–T4 и этого chore — порядок фиксации
на решении владельца.

Загружены: docs-quality (чек-лист применён: один владелец факта —
process.md, в скиллах ссылки без дублей, CHANGELOG без метки
«Документация:», check-docs 0 WARNING), stage-runbook (preflight
HEAD 44ea58d, приёмка по разделу 4, git-операции не выполнялись),
dotnet-acceptance (build 0/0, tests 0/0/194, format exit 0, check-docs
без WARNING; parse-samples и replay не запускались — парсер и формат
GigaChat не менялись).

## 3.2a-E1-S3-T1 (T5) — Документы и приёмка шага 7

Статус: готово. Профиль: standard. HEAD на старте: e1dab70; в дереве
несмерженные изменения шагов T2–T4 и chore (ожидаемо, коммитит владелец).
Код и тесты не менялись — только документы.

### Файлы

- [architecture.md](../../architecture.md) — сведён к коду:
  «Известные расхождения» без устаревших пунктов (снят «sink ещё не
  подключён» — sink подключён в T4, поток описан в разделе о журнале;
  снят «`usage` не читается» — `usage` читается в результат вызова,
  пишется в журнал, сумма за прогон печатается в `[ИТОГ]`; факт
  `MaxTokens = 1200` остаётся в README и ADR-0004, критерий пересмотра
  решения не расходится с кодом). ER — 4 таблицы журнала, поля
  `llm_calls`, модули, поток — без правок, соответствуют коду. Все якоря
  на `Program.cs` / `VacancyRepository.cs` / `JobAnalyzer.cs` /
  `HhParser.cs` / `TelegramNotifier.cs` перепроверены по фактическим
  строкам после сдвига (сверка скриптом по содержимому якорей) —
  совпадают, сдвига нет.
- [CHANGELOG.md](../../../CHANGELOG.md) — не менялся: сводная запись
  шага 7 уже есть в `[Unreleased]`, `Добавлено` (журнал, sink,
  `attempt_no`, справочные строки, сумма токенов, `GigaChatCallResult`,
  `JournalHashes`, индекс) — из T2–T4; без метки «Документация:»
  (коммит смешанный); дублей нет.
- [README.md](../../../README.md) — счётчик «Всего 194 тестов» (было
  146); в список тестов добавлены `LlmJournalTests`,
  `JobAnalyzerCallTests`, `LlmJournalFlowTests` (48 тестов, иначе
  список расходится с кодом).
- [roadmap.md](../../roadmap.md) — шаг 7 статус `planned` → `done`;
  DoD-пункты строк 570–574 отмечены `[x]` (закрыты T2–T4: запись на
  всех путях, поля, политика `raw_response`, `prompt_versions` /
  `candidate_profiles`); остальные шаги, этапы и DoD-пункты
  (Telegram — шаг 8, финальная приёмка — шаг 9) не менялись.
- [decisions.md](../../decisions.md) — указатель на ADR-0014 в
  «Данные и журнал» подтверждён; append в «Процесс и инструменты» —
  запись о разовом git-исключении владельца (коммит и push chore
  e1dab70 оркестратором, базовое правило сохраняется).

### Тесты и сборка

Код и тесты не менялись; приёмка полная, по карточке шага:

- `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental
  -p:TreatWarningsAsErrors=true` — Предупреждений: 0, Ошибок: 0.
- `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` —
  194 пройдено, 0 не пройдено, 0 пропущено.
- `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` —
  exit 0.
- `bash scripts/check-docs.sh` — exit 0, без WARNING; точечно
  `bash scripts/check-docs.sh "" docs/decisions.md` — exit 0.
- `dotnet run --project src/AiRecruiter -c Release --no-build --
  --parse-samples tests/Fixtures` — 9 фикстур, exit 0, без исключений
  (справочно: парсер и фикстуры не менялись).
- `dotnet run --project src/AiRecruiter -c Release --no-build --
  --replay-failed failed_responses` — 4 ответа `OK` (8, 8, 4, 7),
  агрегатный вывод, без PII.
- `git status --short` — только ожидаемые файлы шагов T2–T4, chore и
  правки этой задачи (`docs/architecture.md`, `README.md`,
  `docs/roadmap.md`, `docs/decisions.md`); посторонних изменений нет.

### Содержание

- Новых правок поведения нет: `src/` и `tests/` не тронуты, проверено
  `git status` (код-файлы — только несмерженные правки T2–T4).
- Архитектурное соответствие: раздел «Известные расхождения» теперь
  содержит только фактические расхождения (tie-break
  `GetPendingSendRetries` — задел шага 7, гистограмма в памяти,
  Telegram 4096 — шаг 8, контакты — 3.3); журнальных пунктов и
  «`usage` не читается» нет.
- Шаги 8–9 и P1-отчёт не входят: пункты DoD 597–606 оставлены
  unchecked, статусы шагов 8–9 и этапов не менялись.

### Риски

- Коммит смешанный (код T2–T4 + документы всех шагов): в CHANGELOG
  запись без метки «Документация:» — корректно для смешанного коммита.
- Правка README сверх счётчика (три строки в списке тестов) — факт
  записан здесь; если владелец считает её выходом за карточку — строки
  убрать, счётчик оставить.
- Запись `decisions.md` о git-исключении — фиксация факта разрешения
  (правило разовых исключений уже в журнале, запись не создаёт нового
  правила).
- Якоря `architecture.md` сверены по содержимому; при следующих правках
  кода до коммита сверить повторно.

### Загружены

- `docs-quality` — один владелец факта (журнал — architecture,
  конфиг-дефолты — README, план — roadmap), формулировки приведены к
  времени глагола, план «исправление — шаг 7» закрыт вместе с кодом,
  дубли не внесены, строки до 80, check-docs по changes и точечно по
  `decisions.md` — 0 WARNING.
- `dotnet-acceptance` — сборка 0/0, тесты 194/0/0, format exit 0,
  check-docs 0 WARNING, `--parse-samples tests/Fixtures` 9 фикстур
  exit 0, `--replay-failed failed_responses` 4 OK (8, 8, 4, 7); падения
  нет, ничего не обходилось.
- `stage-runbook` — preflight (HEAD e1dab70, дерево — только
  ожидаемые файлы), границы шага соблюдены (шаги 8–9 и P1 не тронуты,
  roadmap изменён только в статусе шага 7 и DoD 570–574), git-операции
  не выполнялись, отчёт в этом файле.

## Фикс ревью шага 7 — B1/S1/S2/S3/N1

Статус: готово. Профиль: risky (TDD test-first). HEAD на старте: e1dab70;
в дереве несмерженные изменения шагов T2–T5 (ожидаемо, коммитит владелец).
Работа прервана лимитом и возобновлена: код, тесты и записи decisions /
CHANGELOG / roadmap внесены до паузы; в этой сессии сверены якоря
architecture.md, счётчик README и проведена полная приёмка. Код и тесты
после возобновления не менялись.

### Файлы

- [JobAnalyzer.cs](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs) —
  B1: перехват `HttpRequestException` от chat POST — отчёт вызова через
  `ReportFailedCall` с текущим `attempts` перед повторным выбросом
  ([679-685](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L679-L685));
  сбой повторного OAuth после уже сделанного POST фиксируется так же
  ([627-633](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L627-L633));
  политика повторов не менялась; internal-конструктор с `HttpClient` для
  offline-тестов
  ([109-123](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L109-L123)),
  публичный делегирует
  ([104-107](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L104-L107)).
- [VacancyRepository.cs](../../../src/AiRecruiter/Storage/VacancyRepository.cs) —
  S1: `SaveLlmCall` требует явный `attemptNo` для `repair`, отсутствие даёт
  `ArgumentException`
  ([562-613](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L562-L613),
  проверка
  [563-568](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L563-L568));
  независимый `MAX+1` остался только purpose, которым он нужен по
  контракту (analysis и иные).
- [Program.cs](../../../src/AiRecruiter/Program.cs) — S2: repair без
  зафиксированного analysis текущей попытки не пишется
  ([728-732](../../../src/AiRecruiter/Program.cs#L728-L732)); при неудаче
  записи analysis контекст попытки инвалидируется
  ([768-773](../../../src/AiRecruiter/Program.cs#L768-L773)).
- [LlmJournalFlowTests.cs](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs) —
  три регрессии B1/S2 на offline-seam
  (`StubHandler : HttpMessageHandler`,
  [126-135](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L126-L135)).
- [LlmJournalTests.cs](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs) —
  регрессия S1; тест T2 переведён на явный номер связанного analysis.
- [JobAnalyzerCallTests.cs](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs) —
  N1: переименование теста общего hash.
- [architecture.md](../../architecture.md) — prose о фиксах B1/S1/S2
  (внесено до паузы); сверка якорей по коду: исправлены
  `662-676` → `662-672`, `589-597` → `589-595`, `781-797` → `781-799`;
  перечисленные в задаче якоря сверены: строка таблицы —
  [VacancyRepository.cs:562-677](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L562-L677),
  ввод «Поля журнала llm_calls» —
  [562-613](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L562-L613),
  `attempt_no` —
  [684-694](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L684-L694)
  и
  [562-613](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L562-L613),
  `raw_response` —
  [701-721](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L701-L721),
  `score` —
  [JobAnalyzer.cs:1160](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L1160)
  (сдвиг после ctor-правки), `fail_reason` —
  [JobAnalyzer.cs:28](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L28).
- [README.md](../../../README.md) — счётчик «Всего 198 тестов» (было 194).
- [CHANGELOG.md](../../../CHANGELOG.md) — запись в `[Unreleased]`,
  «Исправлено» (внесена до паузы), без метки «Документация:».
- [roadmap.md](../../roadmap.md) — S3: коммит 7 — сделано, следующий —
  коммит 8, не начаты — 8–9 (внесено до паузы).
- [decisions.md](../../decisions.md) — запись о временных free-моделях
  воркеров на время лимита в «Процесс и инструменты» (внесена до паузы).

### Решения

- B1: строка журнала есть при сетевой остановке — `HttpRequestException`
  POST и сбой повторного OAuth после сделанного POST фиксируются через
  `onCall` до выброса исключения; запрос токена до первого POST по-прежнему
  без строки (логического вызова не было). Review-тест sink с готовым
  неуспешным результатом сохранён.
- S1: контракт хранилища приведён к ADR-0014 — repair переиспользует номер
  попытки своего analysis, независимый `MAX+1` по `(link, repair)`
  недопустим; тест T2 этапа обновлён на явный номер (новые тесты этапа,
  tracked-тесты не тронуты).
- S2: repair берёт номер только из контекста успешной записи analysis
  текущей попытки; неудача записи удаляет ключ — repair не пишется с
  чужим номером; следующая попытка получает свежий номер `MAX+1`.
- S3: прогресс roadmap согласован со статусом шага 7: сделано — коммит 7,
  следующий — коммит 8.
- N1: тест переименован в `CallRecord_SameCandidateHash_KeepsPurposeAndCallNo`
  с комментарием «проверка записи результата, а не сквозного пути»;
  сетевой seam ради находки не вводился; общий `candidate_hash` в
  production-пути подтверждён чтением кода — hash вычисляется один раз и
  передаётся обоим вызовам
  ([JobAnalyzer.cs:288](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L288),
  [1124-1132](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L1124-L1132)).

### TDD — 4 регрессии red→green

Тесты написаны до кода фикса, каждая воспроизводила дефект ревью:

1. `SaveLlmCall_RepairWithoutAttemptNo_RejectedWithClearError` (S1) —
   red: `MAX+1` по `(link, repair)` вместо исключения.
2. `Record_ChatPostNetworkFailure_WritesRowBeforeRunStop` (B1) — red:
   `HttpRequestException` POST уходил в остановку прогона без строки.
3. `Record_OAuthFailureAfterUnauthorizedRetry_WritesRowBeforeRunStop` (B1) —
   red: сбой повторного OAuth после 401-повтора без строки.
4. `Record_AnalysisWriteFailure_RepairNotWrittenWithStaleAttempt` (S2) —
   red: repair присоединялся к номеру прежней попытки.

Offline: сеть не используется — `StubHandler` подменяет `HttpMessageHandler`,
анализатор строится internal-конструктором с `HttpClient`; отказ записи
analysis — триггер SQLite `RAISE(ABORT)`. Tracked-тесты не правились:
`git diff -- tests` пуст, три файла тестов этапа новые и не отслеживаются.

### Тесты и сборка

- `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental
  -p:TreatWarningsAsErrors=true` — Предупреждений: 0, Ошибок: 0.
- `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` —
  198 пройдено, 0 не пройдено, 0 пропущено (было 194, +4 регрессии).
- `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` —
  exit 0.
- `bash scripts/check-docs.sh` — 4 WARNING, все в чужих журналах: qa.md (3)
  и review.md (1) — устаревшие якоря после сдвига строк фикса; править их
  роль не может (блокер оркестратору). Файлы этой задачи — без WARNING:
  architecture, decisions, roadmap, README, CHANGELOG (пофайлово).

### Приёмка

- Целевые: `LlmJournalFlowTests` — регрессии B1/S2; `LlmJournalTests` —
  регрессия S1; `JobAnalyzerCallTests` — переименованный тест N1.
- `dotnet run --project src/AiRecruiter -c Release --no-build --
  --replay-failed failed_responses` — 4 ответа `OK` (8, 8, 4, 7),
  агрегатный вывод, без PII.
- `dotnet run --project src/AiRecruiter -c Release --no-build --
  --parse-samples tests/Fixtures` — 9 фикстур, exit 0, без исключений
  (справочно: парсер и фикстуры не менялись).
- Тесты не ходят в сеть и не вызывают GigaChat: сетевые ветки — на
  `StubHandler`, данные синтетические; `prompt_text` и содержимое ответов
  в логи и отчёт не выводятся.
- `vacancies.db` не открывался: тесты на временных БД; `failed_responses/`
  существовал до запуска, командой не создавался.
- `git status --short` — только ожидаемые файлы шагов T2–T5, фикса ревью
  и правки этой сессии (architecture, README, coder.md); посторонних нет.

### Риски

- Поверхность `JobAnalyzer` расширена internal-конструктором с
  `HttpClient` (публичный делегирует на статический клиент) — минимальный
  seam только для offline-тестов сетевых веток.
- Guard «repair без зафиксированного analysis» в sink: поток анализатора
  repair без предшествующего analysis не делает; при появлении нового
  purpose (шаг 3.3, письмо) правило потребует пересмотра.
- `StubHandler` в тестах выбрасывает `HttpRequestException` на chat POST —
  offline-имитация DNS/TLS/обрыва; реальная сеть в тестах не используется.
- Счётчик README 198 зафиксирован по факту приёмки; при добавлении тестов
  до коммита обновить.
- Якоря qa.md и review.md устарели после сдвига строк фикса (check-docs
  даёт 4 WARNING) — обновление за их владельцами, роль ограничена правилом
  «чужой журнал не правится».

### Загружены

- `docs-quality` — один владелец факта (фикс — здесь, канон поведения —
  architecture, запись процесса — decisions), якоря перепроверены по
  тексту кода после сдвига строк, записи CHANGELOG в `[Unreleased]`
  без метки «Документация:», строки до 80, пофайловый check-docs по своим
  документам без WARNING.
- `dotnet-acceptance` — build 0/0, tests 198/0/0 (tracked-тесты без правок),
  format exit 0, check-docs 4 WARNING только в чужих журналах qa.md /
  review.md (не скрывались), `--parse-samples tests/Fixtures` 9 фикстур
  exit 0, `--replay-failed failed_responses` 4 OK (8, 8, 4, 7); падений
  нет, ничего не обходилось.
- `stage-runbook` — preflight (HEAD e1dab70, дерево — ожидаемые файлы
  этапа и фикса), границы соблюдены (шаги 8–9 и P1 не тронуты, roadmap
  изменён только в прогрессе коммитов), git-операции не выполнялись,
  отчёт в этом файле.

## Финальная сверка документов перед коммитом шага 7

Статус: готово. Только документы; код и тесты не менялись.

### Файлы

- `CHANGELOG.md` — удалена устаревшая запись «Журнальный счётчик
  `attempt_no`: `MAX(attempt_no)+1` по `(link, purpose)` из `llm_calls`
  (вариант B)»: она противоречила исправленной семантике и дублировала
  запись «Номер попытки в журнале». Секция `### Исправлено` в
  `[Unreleased]` уже содержала фикс ревью шага 7 (B1, S1, S2, N1, S3) без
  метки «Документация:» — правок не потребовалось.
- `docs/decisions.md` — у записи о временных free-моделях дата
  `2026-11-27` заменена на `2026-11-30` (правило журнала: дата — день
  внесения записи). Содержание и соседние записи не менялись.

### Приёмка

- `bash scripts/check-docs.sh` — exit 0, вывод пуст (ноль WARNING).
- `grep -c` по образцу «MAX(attempt_no)+1 по `(link, purpose)`» в
  `CHANGELOG.md` — 0 совпадений.
- `### Исправлено` присутствует в `[Unreleased]` (до `## [3.1]`).
- `dotnet build` — 0 предупреждений, 0 ошибок; `dotnet test --no-build` —
  198 пройдено, 0 не пройдено (код и тесты не менялись, проверка
  контрольная).

### Риски

- Две даты `2026-11-27` у соседних записей оставлены: правило меняет
  только запись о free-моделях по карточке, остальные даты — не моя зона.

### Загружены

- `docs-quality` — один владелец факта (CHANGELOG — что изменилось,
  decisions — процессное решение), категория `Исправлено` и отсутствие
  метки «Документация:», строки до 80, противоречащая запись удалена, а не
  переписана рядом.
- `stage-runbook` — preflight (HEAD e1dab70, дерево — файлы этапа), границы
  соблюдены (только CHANGELOG и decisions, код, тесты и чужие журналы не
  менялись), git-операции не выполнялись, отчёт в этом файле.

## chore — real-data результат владельца (DoD 3.2a)

Статус: готово. Профиль: trivial (только документы; код, тесты, конфиги,
скрипты не тронуты). HEAD на старте: 9e7ff09, дерево чистое.

Факты владельца (real-data проверки вне агентной сессии, 2026-12-01,
HEAD 9e7ff09):

- `dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release
  --no-build -- --parse-samples samples` — 6 образцов, без исключений;
  штатные предупреждения парсера о ненайденных секциях: Responsibilities —
  2 образца, KeySkills — 2 образца, Conditions — 1 образец; владелец
  подтвердил: секции на страницах действительно отсутствуют, значения
  полей корректны.
- `dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release
  --no-build -- --replay-failed failed_responses` — 4 ответа OK, оценки
  8, 8, 4, 7; FAIL нет. Совпадение с критерием скилла
  `dotnet-acceptance` (владелец, real-data).
- Агент real-data команды не запускал; каталоги `samples/`,
  `failed_responses/` не читал и не создавал.

Файлы:

- `docs/roadmap.md` — чекбокс «пункт владельца» в DoD 3.2a отмечен
  `[x]`; только этот чекбокс, текст и остальные пункты не менялись.
- `CHANGELOG.md` — `[Unreleased]` → «Изменено», одна запись с префиксом
  «Документация:» (изменение чисто документационное), без значений полей,
  имён файлов, PII; дублей не создавалось.
- `docs/work/3.2a/coder.md` — эта секция (append, прежние секции не
  переписывались).

Запись результата в `docs/work/3.2a/qa.md` как «проверено владельцем,
результат …» — следующий шаг tester; чужие журналы coder не менял.

Направленные проверки (полный набор не запускался — A04, его один раз
выполнит tester):

- `bash scripts/check-docs.sh` — exit 0, без WARNING;
- `git diff --check` — чисто, без замечаний о пробелах;
- `git diff docs/roadmap.md` — ровно одно изменение: чекбокс
  «пункт владельца» `[ ]` → `[x]`;
- ширина новых прозаических строк в roadmap, CHANGELOG, coder.md —
  ≤ 80 символов (проверено точечным подсчётом).

Риски: запись в CHANGELOG ссылается на результат в `qa.md`, который
tester запишет следующим шагом — в коммите должно идти вместе.

Загружены: docs-quality (чек-лист применён: один владелец факта — qa.md
следующим шагом, CHANGELOG с меткой «Документация:» так как менялись
только файлы документации, без дублей), dotnet-acceptance (полный набор
coder не запускал; направленные проверки документов выполнены и
перечислены выше с фактическими результатами).

## 3.2a-E2-S1-T1 (шаг 8) — TelegramMessage: текст и разбивка 4096

### Preflight

- `git rev-parse --short HEAD` — `66d0cc5`, совпал с ожидаемым.
- `git status --short` — только `M docs/work/3.2a/breakdown.md` (append
  planner шага 8), расхождений нет. Работа начата.

### Что сделано

- Новый
  [TelegramMessage.cs](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L1-L372)
  — internal static класс, namespace `AiRecruiter.Notifiers`:
  [MaxLength = 4096](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L18),
  `Build` —
  [TelegramMessage.cs:34-73](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L34-L73)
  — порядок строк метка; оценка и комментарий; вакансия, стек,
  компания, зарплата, опыт, занятость, формат работы, дата публикации;
  ссылка; письмо в `blockquote expandable` после ссылки;
  `Split` —
  [TelegramMessage.cs:102-163](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L102-L163)
  — жадная разбивка по границам строк,
  `FindSplitEnd` —
  [TelegramMessage.cs:326-346](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L326-L346)
  — принудительный разрез без разрыва суррогатной пары.
- Новый
  [TelegramMessageTests.cs](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L13-L364)
  — 14 тестов: все пункты списка TDD карточки (Build ×6, Split ×8).
  Синтетические данные, сеть и GigaChat не вызываются.
- `InternalsVisibleTo` для тестов уже был в csproj — не добавлялся.
- Границы соблюдены: `TelegramNotifier.cs`, `Program.cs`,
  `VacancyRepository.cs`, существующие тесты, схема, промпт, правило
  комментария 10–800 и алерт не менялись. Документы этапа
  (architecture, CHANGELOG, roadmap) — задача S5-T1, здесь не тронуты.

### Решения в границах карточки

- Пустые/пробельные поля проверяются `IsNullOrWhiteSpace` — строка
  поля не выводится целиком; блоки соединяются `Join("\n\n", blocks)` —
  ровно одна пустая строка, двойных и хвостовых нет.
- Значения (включая ссылку и письмо) экранируются `WebUtility.HtmlEncode`;
  подписи, метка и тег `blockquote` не экранируются. Ссылка в текущем
  `TelegramNotifier` не экранирована — расхождение закроет задача
  интеграции шага 8, здесь код notifier не менялся.
- Проверка заглушки письма «Cover letter not requested yet»
  (trim, OrdinalIgnoreCase) и пустого письма выполняется на значении
  после замены литеральной пары `\n` на перевод строки.
- `Split`: длина по `string.Length`; `Join("\n", parts)` восстанавливает
  текст, если нет одиночной строки длиннее лимита; завершающий `\n` не
  даёт пустой части (хвост ровно `\n` не добавляется); пустой текст —
  пустой список.

### TDD: red → green (точные команды и результаты)

1. Тесты написаны первыми; затем заглушка с сигнатурами по контракту
   (тела `throw new NotImplementedException()`).
2. Red — `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
   --filter FullyQualifiedName~TelegramMessageTests --nologo` →
   «Не пройден!: не пройдено 14, пройдено 0, пропущено 0, всего 14» —
   все падения на `NotImplementedException`, компиляция без
   предупреждений.
3. Реализация Build и Split в том же файле.
4. Green — та же команда → «Пройден! : не пройдено 0, пройдено 14,
   пропущено 0, всего 14».

### Направленные проверки (полный набор не запускался — A04, один раз
выполнит tester; парсер, фикстуры и формат GigaChat не менялись,
`--parse-samples` не требуется)

- `git diff --check` — exit 0, замечаний о пробелах нет.
- `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore
  --include src/AiRecruiter/Notifiers/TelegramMessage.cs
  tests/AiRecruiter.Tests/TelegramMessageTests.cs` — exit 0, без
  изменений; предупреждений после правок нет.
- `git status --short` — ожидаемые: `M docs/work/3.2a/breakdown.md`,
  `M docs/work/3.2a/coder.md` (эта секция), `??` два новых файла выше.
- Первая формат-проверка показала CA1865 ×2 и xUnit2013 в тестах; при
  Release-сборке tester с `TreatWarningsAsErrors` это упало бы.
  Исправлено причиной, не подавлением: перегрузки `StartsWith('\n')`,
  `EndsWith('\n')` по символу и `Assert.Single` вместо
  `Assert.Equal(1, …)`; затем повторно 14/14 и формат без замечаний.

### Риски и учёт

- Q5 (учёт): задача `3.2a-E2-S1-T1` учтена как первая в цепочке шага 8;
  время и лимиты не переданы — не измерял и в отчёт не выношу.
- Худший случай roadmap (комментарий 800, стек 2000, заголовок 200)
  даёт сообщение ~3.4k символов и помещается в 4096; тест допускает
  обе ветки DoD (одна часть или ≥ 2) и проверяет сохранность заголовка,
  комментария, стека, метки в первой части, ссылки и письма в последней.
- Разбивка ссылку и письмо не соединяет с полями вакансии в один поток
  гарантированно только при отсутствии строк длиннее лимита — для
  писем с очень длинными строками сработает принудительный разрез
  (символы не теряются); поведение покрыто тестами 10–11.

Загружены: stage-runbook (preflight совпал с карточкой; границы задачи
соблюдены, чужие журналы и документы этапа не менялись, отчёт по
формату артефакта), docs-quality (строки прозы ≤ 80, ссылки с якорями
#L по фактическим строкам, без голых `путь:строка`, дублей и правок
чужих фактов), dotnet-acceptance (полный набор не запускался;
направленные: фильтр-тесты red 14/0 → green 0/14, `git diff --check`
exit 0, `dotnet format --include` exit 0 без предупреждений,
`git status` — только ожидаемые файлы).

## 3.2a-E2-S2-T1 (шаг 8) — TelegramNotifier: единый транспорт и части

### Preflight

- `git rev-parse --short HEAD` — `66d0cc5`, совпал с ожидаемым.
- `git status --short` — `M breakdown.md`, `M coder.md`, `??` два файла
  S1-T1 — совпал с ожидаемым. Работа начата.

### Что сделано

- [TelegramNotifier.cs:65-76](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L65-L76)
  `SendVacancyAsync`: текст через `TelegramMessage.Build`, разбивка
  `TelegramMessage.Split`, лог счётчиков/длин/частей, отправка через
  `SendPartsAsync`. Сигнатура `(Vacancy, AnalysisResult, string)`
  сохранена.
- [TelegramNotifier.cs:78-84](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L78-L84)
  `SendParserAlertAsync` переведён на транспорт: одно сообщение
  целиком, `disable_web_page_preview=true`, прежний лог превью; алерт
  не разбивается.
- [TelegramNotifier.cs:92-127](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L92-L127)
  — единый приватный транспорт `SendSingleMessageAsync`: payload
  `chat_id`/`text`/`parse_mode = "HTML"`/`disable_web_page_preview`;
  не-2xx — лог ошибки и `false`; `OperationCanceledException`
  пробрасывается; прочие исключения — лог и `false`.
- [TelegramNotifier.cs:136-152](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L136-L152)
  — `SendPartsAsync` internal static: последовательно; пустой список —
  `false` без вызова делегата; первый `false` останавливает оставшиеся
  части; исключения делегата пробрасываются.
- Новый
  [TelegramNotifierSendTests.cs](../../../tests/AiRecruiter.Tests/TelegramNotifierSendTests.cs#L10-L121)
  — 6 тестов, все пункты TDD-списка карточки. Fake-делегат, сеть не
  вызывается, `TelegramNotifier` не инстанцируется (HttpClient не
  создаётся).
- Границы: `TelegramMessage.cs`, `Program.cs`, `VacancyRepository.cs`,
  существующие тесты, схема, промпт, алерт-поведение не менялись;
  троттлинг 429 и повторы не введены (ADR-0009); DI/`HttpMessageHandler`
  не введены (техбэклог). Документы этапа — S5-T1.

### Решения в границах карточки

- Лог отправки вакансии: score, label, счётчик частей, длины частей,
  длины письма и стека; заголовок и ссылка из этой строки убраны — они
  остаются в контексте лога транспорта (OK/ошибка/исключение), как в
  текущем коде. Тело сообщения нигде не логируется.
- Контекст лога транспорта: вакансия — `"{Title} | {Link}"` (строки OK,
  ошибки и исключения совпадают с прежними дословно), алерт — `ALERT`:
  строки нормализованы в единый формат (`[Telegram] ОШИБКА {status}:
  {errorBody} | ALERT`, `[Telegram] OK: ALERT`,
  `[Telegram] ИСКЛЮЧЕНИЕ: … | ALERT`), та же информация, одна копия
  обработки. Обязанное карточкой поведение алерта сохранено: одно
  сообщение, флаг превью, прежний лог превью, без разбивки.
- Длина письма в логе — `result.CoverLetter.Length` (сырое поле); в
  прежнем коде — длина после замены литеральных `\n` (диагностика).
- Повтор всех частей после частичного сбоя: состояние продолжения не
  вводится, `SendPartsAsync` не хранит состояние — любой повтор
  начинается с первой части; ADR-0017 — в S5.

### TDD: red → green (точные команды и результаты)

1. Тесты написаны первыми; заглушка `SendPartsAsync` с телом
   `throw new NotImplementedException()`.
2. Red — `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
   --filter FullyQualifiedName~TelegramNotifierSendTests --nologo` —
   «не пройдено 6, пройдено 0», все на `NotImplementedException`.
3. Реализация транспорта, перевода обеих операций и `SendPartsAsync`.
4. Первый green-прогон: 5/6; падение
   `SendPartsAsync_FailureThenRetry_ResendsAllPartsFromFirst` — дефект
   моего нового теста: снимок первого прогона снимался после второго;
   реализация отработала по контракту. Исправлен только мой тест —
   снимок `afterFirstRun` фиксируется после первого прогона;
   существующие тесты не менялись.
5. Green — та же команда — «не пройдено 0, пройдено 6».

### Направленные проверки (полный набор не запускался — его один раз
выполнит tester; парсер, фикстуры и формат GigaChat не менялись,
`--parse-samples` не требуется)

- `dotnet build tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj -c
  Release --no-incremental -p:TreatWarningsAsErrors=true --nologo` —
  «Предупреждений: 0, Ошибок: 0». Первая сборка поймала CA1861 ×7
  (константные массивы в аргументах) в новых тестах — исправлено
  причиной: `private static readonly string[]`; подавления нет.
- Регрессия S1: `dotnet test … --filter
  FullyQualifiedName~TelegramMessageTests --nologo` — «не пройдено 0,
  пройдено 14».
- `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore
  --include src/AiRecruiter/Notifiers/TelegramNotifier.cs
  tests/AiRecruiter.Tests/TelegramNotifierSendTests.cs` — exit 0.
- `git diff --check` — exit 0, замечаний о пробелах нет.
- `bash scripts/check-docs.sh` — 3 WARNING о метках ссылок в секции
  S1-T1 (`Build:31-70`, `Split:91-124`, `FindSplitEnd:131-151`: имя в
  метке не совпадало с именем файла). Исправлены только метки ссылок
  (имя файла вместо имени члена в метке, имя члена перенесено в текст
  перед ссылкой), содержание секции не менялось; повторный прогон — без
  WARNING.
- Проверки по коду/grep:
  - `grep -c sendMessage TelegramNotifier.cs` — 1: POST-путь один
    (строка 105, внутри транспорта; второе совпадение в комментарии
    устранено переформулировкой);
  - обе публичные операции ведут в транспорт: `SendVacancyAsync` —
    `SendPartsAsync` → `SendSingleMessageAsync` (строки 73–75),
    `SendParserAlertAsync` — `SendSingleMessageAsync` (строка 83);
  - `Split` вызывается только в `SendVacancyAsync` (строка 68) — алерт
    не режется;
  - `_botToken` только в интерполяции URL запроса (строка 105), в логах
    его нет;
  - в логах нет тела сообщения и текста письма: строка отправки —
    счётчики/длины/части; транспорт логирует статус, `errorBody`
    (ответ API) и контекст (заголовок|ссылка или ALERT); лог превью
    алерта сохранён по карточке.
- `git status --short` — только ожидаемые файлы: `M breakdown.md`,
  `M coder.md` (эта секция), `M TelegramNotifier.cs`, `??` три новых
  файла (два S1-T1 и тесты этой задачи).

### Риски и учёт

- `SendVacancyAsync` офлайн напрямую не тестируется: `HttpClient`
  создаётся внутри без DI (по карточке). Поток закрыт тестами
  `SendPartsAsync` (6), `TelegramMessageTests` (14) и разводкой выше.
- Q5 (учёт): время и лимиты не переданы — не измерял и в отчёт не
  выношу.
- Повтор всех частей — принятый риск владельца (ADR-0017 в S5); в коде
  пометка в XML-комментарии `SendPartsAsync`.

Загружены: stage-runbook (preflight совпал; границы соблюдены, чужие
журналы не правились, полный набор не запускался), docs-quality (проза
≤ 80, ссылки с якорями #L по фактическим строкам, без голых
`путь:строка`, один владелец факта), dotnet-acceptance (направленные
проверки выполнены и перечислены с фактическими результатами: red 6/0 →
green 0/6, регрессия S1 14/14, Release-сборка 0/0, format --include
exit 0, git diff --check чисто, grep-проверки по коду).

## 3.2a-E2-S3-T1 (шаг 8) — PendingSend и новые поля retry в хранилище

### Что сделано

- Новый `internal sealed record PendingSend` в
  [VacancyRepository.cs:490-508](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L490-L508):
  Link, Title, Company, Salary, Score, Comment, CoverLetter, TechStack,
  Experience, Employment, WorkFormat, PublishedAt; все, кроме Link и
  Score, nullable; retry-поля (EmployerId, Status, FirstSeen,
  AnalyzedAt, FailReason) в запись не входят.
- [GetPendingSendRetries](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L510-L549)
  возвращает `IReadOnlyList<PendingSend>`; SELECT добавляет experience,
  employment, work_format, published_at (колонки существуют с шага 4);
  WHERE (send_failed/analyzed_ok, score IS NOT NULL, непустой comment)
  и ORDER BY analyzed_at, link — без изменений.
- NULL в новых колонках возвращается как null, без подстановки пустых
  строк (подстановку делает отправитель — S4-T1); зафиксировано в
  XML-комментарии метода.
- Прежняя сигнатура возвращала VacancyRecord со статус-заглушками
  (Status из выборки, FirstSeen: string.Empty, AnalyzedAt и FailReason:
  null); с PendingSend заглушки устранены, VacancyRecord остался для
  остальных методов без изменений.
- Схема БД и миграции не менялись; GetLinksToSkip, SetStatus,
  SaveAnalysis, Upsert, SaveFiltered, Program.cs, TelegramNotifier.cs
  не менялись. Program.cs собирается без правок: retry-цикл использует
  только Link, Score, Title, Company, Salary, Comment, CoverLetter,
  TechStack — все входят в PendingSend.

### TDD: red → green

- Сначала добавлены три новых теста в
  [VacancyRepositoryTests.cs:635-719](../../../tests/AiRecruiter.Tests/VacancyRepositoryTests.cs#L635-L719);
  существующие тесты не редактировались: diff файла — 87 добавленных
  строк, 0 удалённых.
  - `GetPendingSendRetries_NewFields_RoundTrip` (строка 636) — строка со
    всеми четырьмя новыми полями возвращает точные значения;
  - `GetPendingSendRetries_LegacyNullFields_Null` (строка 667) — строка,
    записанная без новых полей (NULL в колонках), возвращает null по
    всем четырём;
  - `GetPendingSendRetries_ExcludesNonSendable` (строка 697) —
    analysis_failed со score и comment, send_failed с comment "   " и
    analyzed_ok со score IS NULL не попадают; sendable-контроль
    попадает.
- Red: `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
  --filter FullyQualifiedName~GetPendingSendRetries --nologo` — не
  пройдено 1, пройдено 3, всего 4. Падение — RoundTrip: Expected «От 3
  до 6 лет», Actual null (SELECT ещё не читал новые колонки). Guard-тесты
  LegacyNullFields_Null и ExcludesNonSendable зелёные и до правки:
  фильтр и null-семантика существовали, тесты фиксируют их от регрессий.
- В red-прогоне появилось предупреждение CA1861 (массив в Assert.Equal
  нового теста Excludes) — устранено на Assert.Single + Assert.Equal в
  самом новом тесте; предупреждения в green-прогоне нет.
- Green: тот же фильтр после правки VacancyRepository.cs — не пройдено
  0, пройдено 4, пропущено 0, всего 4, длительность 121 ms.
- Существующий тест
  `GetPendingSendRetries_ReturnsSendableRecordsWithTechStack` не
  редактировался и проходит без компиляционного конфликта: имена полей
  Link/TechStack/Comment сохранены, тесты используют var.

### Приёмка (направленные проверки)

- `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
  --filter FullyQualifiedName~GetPendingSendRetries --nologo`:
  - до правки кода (red): не пройдено 1, пройдено 3, всего 4;
  - после правки (green): не пройдено 0, пройдено 4, пропущено 0,
    всего 4; предупреждений в выводе нет.
- `git diff --check` — чисто.
- Инварианты diff: VacancyRepositoryTests.cs — только добавления
  (0 удалённых строк); VacancyRepository.cs — только PendingSend и
  GetPendingSendRetries; проект src собрался в тестовом прогоне, то
  есть Program.cs компилируется с новой сигнатурой без правок.
- Временная БД: тесты класса используют _dbPath с очисткой
  .db/-wal/-shm/-journal в Dispose — новые тесты других файлов не
  создают.
- Полный набор (сборка/тесты/format/check-docs) не запускался — за
  tester'ом; документы этапа — в S5-T1 по карточке, здесь не менялись.

### Риски и учёт

- Guard-тесты зелёные в red-фазе: их ценность — фиксация фильтра
  sendable и null-семантики хранилища; подстановка пустых строк в
  S4-T1 произойдёт в нотификаторе, не в хранилище, поэтому тест
  LegacyNullFields_Null останется зелёным.
- Прочтение retry по-прежнему без обработки ошибок соединения SQLite:
  поведение не менялось (вне этапа).
- Q5 (учёт): время и лимиты не переданы — не измерял и в отчёт не
  выношу.

Загружены: stage-runbook (preflight совпал: HEAD 66d0cc5, статус —
ожидаемые результаты S1–S2; границы карточки соблюдены, чужие журналы
не правились, полный набор не запускался), sqlite-migration (схема БД и
миграции не менялись, колонки существовали с шага 4; тесты на
временной БД, очистка .db/-wal/-shm/-journal в Dispose класса),
docs-quality (проза ≤ 80, ссылки с якорями #L по фактическим строкам,
без голых `путь:строка`; документы этапа не менялись — они в S5-T1,
CHANGELOG и architecture не тронуты), dotnet-acceptance (направленные
проверки: фильтр GetPendingSendRetries red не пройдено 1/пройдено 3 →
green не пройдено 0/пройдено 4, git diff --check чисто, полный набор
не запускался, факт неизменности существующего теста подтверждён
diff-статистикой).

## 3.2a-E2-S4-T1 (шаг 8) — SendAndRecord, основной поток и retry

### Preflight

- `git rev-parse --short HEAD` — `66d0cc5`, совпал с ожидаемым.
- `git status --short` — `M breakdown.md`, `M coder.md`, `M
  TelegramNotifier.cs`, `M VacancyRepository.cs`, `M
  VacancyRepositoryTests.cs`, `?? TelegramMessage.cs`, `??
  TelegramMessageTests.cs`, `?? TelegramNotifierSendTests.cs` —
  совпал с ожидаемым (результаты S1–S3). Работа начата.

### Что сделано

- Новый
  [Program.cs:600-616](../../../src/AiRecruiter/Program.cs#L600-L616) —
  `internal static async Task<bool> SendAndRecordAsync(repository,
  send, vacancy, result)`: единственное место правила метки
  (`Score >= 7` → «🔥 откликаться», иначе «💭 на подумать»), вызова
  `send(vacancy, result, label)` и `SetStatus(link, sent ? Sent :
  SendFailed, result.Score)`; возвращает `sent`. Статусы — константы
  `VacancyStatus`, литералов нет.
- Основная ветка
  [analyzed_ok](../../../src/AiRecruiter/Program.cs#L399-L413): порядок
  сохранён — `SaveAnalysis` (analyzed_ok) →
  `SendAndRecordAsync(repository, notifier.SendVacancyAsync, vacancy,
  result)` → при `true` `sentCount++`; `skipLinks.Add` и
  `scoreCounts` без изменений; прежняя локальная переменная
  `priorityLabel` удалена вместе со второй копией правила метки.
- [Program.cs:618-672](../../../src/AiRecruiter/Program.cs#L618-L672) —
  `internal static async Task RetryPendingSendsAsync(repository,
  send, minScore)`: цикл по `GetPendingSendRetries()`; `Score <
  minScore` → `SetStatus(AnalyzedLow, score)` и прежний лог, без
  отправки; иначе `Vacancy` из `PendingSend` с новыми полями
  (`Experience`, `Employment`, `WorkFormat`, `PublishedAt`;
  `Title`, `Company`, `Salary`, `TechStack` — `?? string.Empty`),
  `AnalysisResult` (`Score = record.Score ?? 0`, `Comment`/
  `CoverLetter` — `?? string.Empty`), вызов `SendAndRecordAsync`;
  логи успеха/ошибки — дословно прежние, без тела сообщения.
- Вызов в [Main](../../../src/AiRecruiter/Program.cs#L290-L291) передаёт
  `notifier.SendVacancyAsync` (метод-группа → `Func<Vacancy,
  AnalysisResult, string, Task<bool>>`).
- Новый
  [TelegramSendFlowTests.cs](../../../tests/AiRecruiter.Tests/TelegramSendFlowTests.cs#L17-L279)
  — 8 методов (12 кейсов с Theory), все пункты TDD-списка карточки.
  Временная БД (`.db/-wal/-shm/-journal` чистятся в `Dispose`),
  fake-делегат `SendSpy`, сеть и GigaChat не вызываются.
- Границы: `TelegramNotifier.cs`, `TelegramMessage.cs`,
  `VacancyRepository.cs` не менялись; анализ, промпт, схема БД,
  статусы-константы, итоговые счётчики и формат `[ИТОГ]` не
  менялись; троттлинг и ожидания не введены; существующие тесты не
  редактировались. Документы этапа — S5-T1, здесь не тронуты.

### Решения в границах карточки

- `Retry_LabelRule`: «порог 7/6» раскрыт как Theory по score 7 → 🔥 и
  6 → 💭 при `minScore = 6` — при `minScore = 7` запись со score 6
  ушла бы в `analyzed_low` и метка была бы недостижима (этот случай
  закрывает отдельный тест BelowThreshold).
- `SetStatus` в Program.cs — два места: итоговый статус
  sent/send_failed в `SendAndRecordAsync` и ветка `analyzed_low` в
  retry по контракту; правило метки в коде одно — в
  `SendAndRecordAsync` (ссылка выше).
- Состояние «с какой части продолжить» не введено: после `false`
  строка остаётся send_failed в выборке retry, следующий прогон
  снова отправляет с первой части; тест AfterFailure проверяет и
  «строка остаётся в выборке retry» между прогонами через
  `GetPendingSendRetries()`.
- `SendSpy` возвращает заготовленные результаты по порядку и падает
  `InvalidOperationException` на лишнем вызове: точное число
  отправок фиксировано конфигурацией (NoSend ловит лишнюю отправку).

### TDD: red → green (точные команды и результаты)

1. Тесты написаны первыми; затем заглушки в Program.cs: обе
   сигнатуры по контракту, тела `throw new
   NotImplementedException()`, вызов в Main уже переведён на новые
   сигнатуры.
2. Red — `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
   --filter FullyQualifiedName~TelegramSendFlowTests --nologo` →
   «Не пройден!: не пройдено 12, пройдено 0, пропущено 0, всего 12»
   — все падения на `NotImplementedException` (8 методов; Theory
   раскрываются в 4 и 2 кейса).
3. Реализация `SendAndRecordAsync` и `RetryPendingSendsAsync` в том
   же файле; заглушки заменены.
4. Green — та же команда → «Пройден! : не пройдено 0, пройдено 12,
   пропущено 0, всего 12».

### Приёмка (направленные проверки)

- Полный набор не запускался — его один раз выполнит tester
  (A04); парсер, фикстуры и формат GigaChat не менялись,
  `--parse-samples` не требуется.
- Регрессия S3: `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
  --filter
  FullyQualifiedName~GetPendingSendRetries_ReturnsSendableRecordsWithTechStack
  --nologo` → «Пройден! : не пройдено 0, пройдено 1, пропущено 0,
  всего 1».
- `dotnet build tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj -c
  Release --no-incremental -p:TreatWarningsAsErrors=true --nologo`
  — «Предупреждений: 0, Ошибок: 0» (readonly-массивы и формы
  Assert подобраны под анализаторы сразу; замечаний не было).
- `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore
  --include src/AiRecruiter/Program.cs
  tests/AiRecruiter.Tests/TelegramSendFlowTests.cs` — exit 0.
- `git diff --check` — exit 0, замечаний о пробелах нет.
- `bash scripts/check-docs.sh "" docs/work/3.2a/coder.md` (направленный
  прогон по одному файлу, не полный набор) — до правок: 3 WARNING
  «файл не найден» по моим ссылкам с путём от корня репозитория и
  3 WARNING «строка пустая» по якорям шага 7; после исправления
  путей на `../../../` и сдвига якорей — 3 WARNING «файл не найден»
  только по секции S3-T1 (до моих правок, см. Риски). Прогон по всем
  документам не запускался — его выполнит tester.
- `git status --short` — ожидаемые: `M breakdown.md`, `M coder.md`
  (эта секция), `M TelegramNotifier.cs`, `M VacancyRepository.cs`,
  `M VacancyRepositoryTests.cs`, `M Program.cs`, `??` четыре новых
  файла (TelegramMessage.cs, TelegramMessageTests.cs,
  TelegramNotifierSendTests.cs, TelegramSendFlowTests.cs).
- Проверки по коду: grep правил меток — одно вхождение в
  [SendAndRecordAsync](../../../src/AiRecruiter/Program.cs#L612);
  порядок основного потока и логи сверены с прежними по смыслу.

### Риски и учёт

- `RetryPendingSendsAsync` стал `internal` и принимает делегат
  вместо `TelegramNotifier`: внутренняя сигнатура, публичный API не
  менялся; `TelegramNotifier` в Main остаётся владельцем HttpClient.
- Повтор после частичного сбоя — решение владельца 1, зафиксировано
  в XML-комментарии
  [RetryPendingSendsAsync](../../../src/AiRecruiter/Program.cs#L618-L626);
  ADR-0017 — в S5.
- Мои правки сдвинули Program.cs на +28 строк после метода retry
  (801 → 829). Три якоря секций шага 7 в этом журнале попали на
  пустые строки (check-docs: «строка пустая») — исправлены только
  номера строк: 733-743 → 761-771, 700-704 → 728-732, 740-745 →
  768-773 (прецедент S2→S1; содержание секций не менялось). Прочие
  якоря Program.cs в секциях шага 7 (LlmCallJournal и [ИТОГ] токенов)
  сдвинуты на +28 и +1 соответственно без «пустых» первых строк —
  механически не ловятся; перечислить и поправить номера строк —
  в S5-T1.
- Ссылки секции S3-T1 с путями от корня репозитория check-docs
  помечает «файл не найден» (резолв от каталога документа) —
  до моих правок; секция история, не тронута, решение в S5-T1.
- Q5 (учёт): время и лимиты не переданы — не измерял и в отчёт не
  выношу.

Загружены: stage-runbook (preflight совпал с карточкой; границы
соблюдены, чужие журналы не правились, полный набор не запускался),
docs-quality (проза ≤ 80, ссылки с якорями #L по фактическим
строкам, без голых `путь:строка`, документы этапа не менялись — они
в S5-T1), dotnet-acceptance (направленные проверки с фактическими
результатами: red 12/0 → green 0/12, регрессия S3 1/1, Release-сборка
0/0, format --include exit 0, git diff --check чисто, полный набор
не запускался).

## 3.2a-E2-S5-T1 (шаг 8) — ADR-0017, документы и приёмка шага

### Preflight

- `git rev-parse --short HEAD` — `66d0cc5`, совпал с ожидаемым.
- `git status --short` — ожидаемый набор из карточки (`M breakdown.md`,
  `M coder.md`, `M TelegramNotifier.cs`, `M VacancyRepository.cs`,
  `M Program.cs`, `M VacancyRepositoryTests.cs`, `??` четыре новых
  файла). Работа начата.

### Что сделано

- Новый [ADR-0017](../../adr/0017-telegram-message-split.md) — 59 строк
  (лимит 60): Статус (Принято), Дата (2026-12-28), Контекст (лимит 4096,
  roadmap без обрезки, решение владельца), Решение (разбивка по границам
  строк на N частей ≤ 4096 без обрезки; одиночная строка длиннее лимита —
  принудительные сегменты без разрыва суррогатной пары; последовательная
  отправка; `sent` только все части; сбой части → `send_failed`,
  оставшиеся не отправляются, следующий прогон повторяет ВСЕ части,
  дубль принят — у Telegram нет идемпотентности; алерт не делится,
  транспорт общий; троттлинг — ADR-0009), Рассмотренные варианты
  (обрезка — отклонена roadmap; разбивка по символам — отклонена
  владельцем; `sent` при частичной доставке — отклонён владельцем),
  Последствия (ссылки на код с якорями, статусы, снятое расхождение,
  принятый риск дубля).
- [architecture.md](../../architecture.md) — приведён к коду:
  таблица модулей (новая строка `TelegramMessage.cs` — чистые
  `Build`/`Split` без БД; `TelegramNotifier.cs` — части и единый
  транспорт; `VacancyRepository.cs` — `PendingSend` и retry-поля;
  `Program.cs` — `SendAndRecordAsync` / `RetryPendingSendsAsync`);
  поток (item 17 — retry через ту же точку и новые поля; item 8 —
  `analyzed_ok` → `SendAndRecordAsync` → части → статусы); mermaid —
  отправка частями; таблица статусов `sent`/`send_failed` — семантика
  частей и повтора со ссылкой на ADR-0017; СНЯТ пункт «Известные
  расхождения» про 4096, остальные три расхождения не тронуты; все
  якоря `Program.cs` / `VacancyRepository.cs` / `TelegramMessage.cs` /
  `TelegramNotifier.cs` перепроверены по фактическим строкам И
  содержимому (сдвиги после S1–S4: Program.cs +3 с old 404 и +28 с
  old 645, VacancyRepository.cs +21 после old 489).
- [CHANGELOG.md](../../../CHANGELOG.md) — `[Unreleased]`, смешанный
  коммит, без метки «Документация:»: «Изменено» — новый вид сообщения
  (порядок блоков, пустые поля не выводятся, экранирование,
  `blockquote`), лимит 4096 по границам строк, `sent` только все части,
  `send_failed` при сбое части и повтор всех частей, retry-поля и
  `PendingSend`, `SendAndRecordAsync`; «Добавлено» — ADR-0017 и
  `TelegramMessage`.
- [decisions.md](../../decisions.md) — указатель на ADR-0017 в разделе
  «Данные и журнал (этап 3.2a)», append-only; прежние записи не тронуты.
- Якоря по сдвигу строк, текст решений и README/AGENTS по содержанию не
  менялись: [ADR-0002](../../adr/0002-employer-id-from-detail-page.md)
  (509→512, 540→543), [ADR-0007](../../adr/0007-score-threshold-shadow-mode.md)
  (387-412→386-414), [ADR-0009](../../adr/0009-min-score-3.md)
  (401→612, 606-612→632-638); сдвига нет и правок не потребовали:
  [README.md](../../../README.md), [AGENTS.md](../../../AGENTS.md),
  [ADR-0001](../../adr/0001-sqlite-state.md),
  [ADR-0005](../../adr/0005-title-stop-words.md),
  [ADR-0011](../../adr/0011-contacts-in-cover-letter.md).
- В своём журнале (пункт 6 карточки): исправлены 3 WARNING check-docs —
  root-relative пути секции S3-T1 (префикс `../../../`); сверены и
  поправлены номера строк якорей шага 7: по `Program.cs` — sink 648-790
  → 675-828, Record 683-731 → 726-776, repair-номер 761-771 → 742-748,
  сборка строки 745-762 → 783-800, версии промпта 764-789 → 802-827,
  `[ИТОГ]` 584-595 → 587-598, вызов 476-480 → 479-483; по
  `VacancyRepository.cs` (+21) — методы записи 529-647 → 550-676,
  сигнатура 539 → 561, комментарий `GetNextAttemptNo` 585-598 → 614-621,
  обрезка 666-691 → 700-720, tie-break 494-527 → 515-548, сверка
  architecture в фикс-ревью 540-655 → 561-676, 540-591 → 561-612,
  542-547 → 563-568, 662-672 → 683-693, 679-699 → 700-720; содержание
  секций не менялось.
- [roadmap.md](../../roadmap.md) НЕ менялся (пункт 7 карточки): статус
  шага 8 и пункт DoD Telegram устанавливаются финальным шагом ПОСЛЕ
  PASS полной приёмки tester (порядок закрытия, урок B3 задачи
  P2-3-1-1).

### Границы

- Код и тесты не менялись (в `git status` — только несмерженные
  изменения S1–S4 и документы этой задачи); README/AGENTS по содержанию
  не менялись; шаг 9 и остальные пункты DoD этапа не входят; принятые
  ADR не переписывались; `samples/` и `failed_responses/` не читались и
  не создавались; живых Telegram-отправок нет; git commit/tag/push не
  выполнялись; чужие журналы (breakdown.md, qa.md) не правились.

### Направленные проверки (полный набор НЕ запускался — один раз
выполнит tester; парсер, фикстуры и формат GigaChat не менялись,
`--parse-samples tests/Fixtures` не требуется)

- `bash scripts/check-docs.sh` — 1 WARNING, не в моих файлах: qa.md,
  устаревший якорь `методы записи … #L613-L655` — «строка 613 пустая»
  (сдвиг VacancyRepository.cs после S3-T1: методы записи теперь
  561-676). Мой журнал qa.md править не может; обновление якоря — за
  владельцем qa.md (tester), блокер оркестратору.
- `wc -l docs/adr/0017-telegram-message-split.md` — 59, лимит ≤ 60
  соблюдён.
- `git diff --check` — exit 0, замечаний о пробелах нет.
- `git diff --stat` — ожидаемый набор: документы (`architecture.md`
  76, `CHANGELOG.md` 24, `decisions.md` 3, ADR-0002/0007/0009, журналы
  `breakdown.md`/`coder.md`) плюс несмерженный код S1–S4
  (TelegramNotifier.cs, Program.cs, VacancyRepository.cs,
  VacancyRepositoryTests.cs); новый файл `docs/adr/0017` — `??` в
  `git status`.
- Проза ≤ 80 символов проверена по символам (не по байтам): строки
  свыше 80 — только таблицы, отдельные строки-ссылки и строки с
  inline-code (переносить запрещено правилом), новых длинных строк
  прозы нет; `check-docs.sh` по этим файлам предупреждений не даёт.

### Риски и учёт

- ADR-0017 фиксирует принятое владельцем: при сбое части после первой
  получатель может увидеть дубль части — повтор всегда с первой части,
  идемпотентности у Telegram нет; при сомнении — ручная проверка.
- Якоря qa.md и, возможно, review.md/security.md устарели после сдвигов
  S1–S4 (qa.md — 1 WARNING) — обновление за их владельцами, роль
  ограничена правилом «чужой журнал не правится».
- Q5 (учёт): время и лимиты не переданы — не измерял и в отчёт не
  выношу.

Загружены: stage-runbook (preflight совпал с карточкой; границы
соблюдены — roadmap не менялся, README/AGENTS по содержанию не менялись,
git-операции не выполнялись, чужие журналы не правились), docs-quality
(один владелец факта — «почему» в ADR-0017, architecture без
обоснований, decisions только указатель, CHANGELOG без метки
«Документация:» для смешанного коммита, строки прозы ≤ 80, ссылки с
якорями #L по фактическим строкам и содержимому), dotnet-acceptance
(полный набор не запускался; направленные: check-docs 1 WARNING только
в чужом qa.md, ADR 59 ≤ 60 строк, git diff --check чисто, git diff
--stat — ожидаемый набор; парсер, фикстуры и формат GigaChat не
менялись, `--parse-samples` не требуется).

## Финальный статус шага 8 после PASS

- Задача: 3.2a-E2-S5-T1 (финальный статус).
- Дата: 2026-12-28.
- Основание: полная приёмка tester — PASS
  ([qa.md](qa.md), секция «Шаг 8, приёмка (3.2a-E2)»: сборка 0/0,
  тесты пройдены, format exit=0, check-docs 0 WARNING, DoD шага
  закрыты). Порядок закрытия соблюдён: статус ставится после PASS.
- Правки:
  - [docs/roadmap.md:522](../../roadmap.md#L522) — ячейка статуса
    шага 8: `planned` → `done`. Только эта ячейка; текст строки и
    остальные строки таблицы не менялись.
  - [docs/roadmap.md:600-601](../../roadmap.md#L600-L601) — пункт
    DoD «Telegram отправляет сообщения нового вида, не выводит
    пустые поля, экранирует значения и отправляет длинные сообщения
    вторым сообщением»: `[ ]` → `[x]`. Остальные пункты DoD
    (602–606, шаг 9) и статусы этапов не тронуты.
- Направленные проверки (полный набор не запускался, по карточке):
  - `bash scripts/check-docs.sh` — exit=0, 0 WARNING;
  - `git diff --check` — чисто (exit=0, без замечаний);
  - `git diff docs/roadmap.md` — ровно 2 изменённые строки
    (статус шага 8 и чекбокс DoD Telegram), подтверждено diff;
  - `grep -n '| 8 |' docs/roadmap.md` — строка 522 со статусом
    `done`.
- Границы: больше ничего не менялось; commit/tag/push не
  выполнялись, тег не ставится.
- Загружены: stage-runbook (preflight: HEAD 66d0cc5, дерево шага 8
  совпало с ожидаемым составом; закрытие по разделу 4–5),
  docs-quality (правки точечные, формат таблицы и списков
  сохранён, 80 символов соблюдены), dotnet-acceptance (полный
  набор не запускался; направленные: check-docs 0 WARNING,
  git diff --check чисто, diff roadmap — ровно 2 строки, grep
  шага 8 — `done`).

## Раунд 1: B1, S1, N1 (доработка шага 8 по ревью)

### Основание и preflight

- Основание: [review.md](review.md), секция «Шаг 8, ревью (3.2a-E2)» —
  вердикт REQUEST_CHANGES: B1 blocking (пустая часть в `Split`), S1
  should-fix (разрыв `blockquote expandable` между частями), N1 nit
  (XML-комментарий `PendingSend`). Решение владельца 2026-12-29 по S1
  (передано оркестратором): атомарный блок + re-wrap — контракт S1
  расширен, зафиксирован здесь и в [ADR-0017](../../adr/0017-telegram-message-split.md);
  `breakdown.md` — журнал planner, не правился.
- Preflight (повторно, после прерывания сеанса): `git rev-parse --short
  HEAD` — `66d0cc5`, совпал; дерево — шаг 8 + `M docs/work/3.2a/review.md`,
  совпало. Работа начата.

### Что сделано

- B1: [TelegramMessage.cs:183-201](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L183-L201)
  — тело разбивки вынесено в `SplitLines`, хвост добавляется только при
  `tail.Length > 0 && tail != "\n"`: текст ровно 4096 символов с
  завершающим `\n` больше не даёт пустой части `""` (DoD «пустых частей
  нет»; до фикса — 400 Telegram на пустой части → `send_failed` →
  бесконечный повтор доставленной части). `FindSplitEnd` без изменений.
- S1 (решение владельца: атомарный блок + re-wrap):
  [Split](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L102-L163)
  находит первый полный блок `<blockquote expandable>…</blockquote>`
  ([константы 22-23](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L22-L23))
  и обрабатывает его атомарно:
  1) блок помещается в текущую часть — присоединяется к ней целиком
     ([148-153](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L148-L153));
  2) не помещается, но ≤ лимита — целиком в следующую часть; на границе
     снимается ровно один стыковой `\n`
     ([MoveToNextPart, 169-175](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L169-L175)),
     его добавит `string.Join("\n", parts)`;
  3) блок длиннее лимита — содержимое режется на сегменты с бюджетом
     «лимит минус длина обёртки» (4096 − 36 = 4060), каждый сегмент
     оборачивается в собственный блок
     ([137-147](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L137-L147),
     сегментация
     [213-281](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L213-L281)):
     по границам строк, одиночная строка длиннее бюджета — принудительно
     без разрыва суррогатной пары; каждая часть — валидный HTML, символы
     письма не теряются, обёртки дублируются by design.
  Вне блока — прежняя разбивка по границам строк (`SplitLines`),
  `TelegramNotifier.cs`, `Program.cs`, статусы, схема и промпт не менялись.
  Хвост после закрывающего тега (в `Build` всегда пуст) продолжается
  разбивкой по строкам
  ([290-318](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L290-L318)).
- N1: [VacancyRepository.cs:490-495](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L490-L495)
  — XML-комментарий `PendingSend`: «Link не-nullable; Score объявлен int?
  и не null — SQL фильтрует score IS NOT NULL». Код не менялся; от
  комментария все последующие строки файла сдвинулись на +1 — якоря в
  architecture и прежних секциях этого журнала обновлены по факту.
- Документы: [ADR-0017](../../adr/0017-telegram-message-split.md) —
  правило атомарного блока и re-wrap в «Решении», вариант «закрывать/
  переоткрывать блок на границе» — отклонён владельцем, якоря актуальны,
  60 строк (лимит 60). [architecture.md:105](../../architecture.md#L105) —
  семантика `Split` дополнена атомарным блоком и re-wrap; якоря
  `VacancyRepository` обновлены по сдвигу. [CHANGELOG.md](../../../CHANGELOG.md) —
  запись про 4096 уточнена (атомарный блок, пустых частей нет), запись
  ADR-0017 дополнена, дублей нет. `README.md` и `AGENTS.md` не менялись.

### TDD: red → green (точные команды и результаты)

- Пять новых тестов в [TelegramMessageTests.cs](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs)
  написаны первыми, существующие 14 не редактировались:
  `Split_ExactLimitTrailingNewline_NoEmptyPart` (B1);
  `Split_BlockquoteFits_JoinedToCurrentPart`;
  `Split_Blockquote_MovedToNextPart_WhenNotFit`;
  `Split_LetterOverLimit_Rewrap_BalancedTags`;
  `Split_BlockOverflow_SingleLineHardSplit_SurrogateSafe`.
- Red подтверждён фактом (прогон до правок, зафиксирован до прерывания
  сеанса): `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
  --filter FullyQualifiedName~TelegramMessageTests --nologo` → «не
  пройдено 4, пройдено 15, всего 19»: B1 — `Assert.Single` с
  коллекцией `["aaa…", ""]` (пустая часть); Moved/Rewrap/HardSplit —
  часть с разорванным блоком (`"<blockquote expandabl"` в частях без
  закрывающего тега); `Split_BlockquoteFits_JoinedToCurrentPart` —
  зелёный уже на старом коде (блок случайно попадал в хвостовую часть)
  и оставлен как регрессионная защита при переписывании.
- Реализация — в том же файле; green (повторно после возобновления):
  та же команда → «не пройдено 0, пройдено 19, всего 19».
- Восстановление по контракту S1: без переполненного блока
  `string.Join("\n", parts)` равен исходному тексту (тесты Fits и Moved
  проверяют равенство); при re-wrap тест сверяет содержимое блока
  посегментно (обёртки дублируются by design) и отсутствие пустых
  частей и непарных суррогатов; поля карточки — целиком в первой части.

### Направленные проверки (полный набор не запускался — за tester)

- `dotnet test … --filter FullyQualifiedName~TelegramMessageTests` —
  0 не пройдено, 19 пройдено (14 прежних + 5 новых).
- Регрессии: `--filter TelegramNotifierSendTests` — 6/6;
  `--filter TelegramSendFlowTests` — 12/12; `--filter
  GetPendingSendRetries` — 4/4. Тесты офлайн, сеть и GigaChat не
  вызываются.
- `dotnet build AiRecruiter.slnx --no-restore --nologo` — Предупреждений:
  0, Ошибок: 0.
- `dotnet format … --include TelegramMessage.cs VacancyRepository.cs
  TelegramMessageTests.cs` — exit 0, без замечаний.
- `bash scripts/check-docs.sh` — 2 WARNING, оба в чужом
  [review.md](review.md): устаревшие якоря на строки 131-140 и 112-114
  прежнего `TelegramMessage.cs` — эти строки после сдвига фикса пустые;
  править чужой журнал роль не может — блокер оркестратору (прецедент
  раунда шага 7: reviewer обновит якоря при повторном ревью). Файлы
  этой задачи без WARNING — coder.md, architecture, ADR-0017,
  CHANGELOG (пофайлово, скриптом).
- `wc -l docs/adr/0017-telegram-message-split.md` — 60 (лимит ≤ 60).
- `git diff --check` — exit 0, замечаний нет.

### Границы, риски и учёт

- Не менялись: `TelegramNotifier.cs`, `Program.cs`, схема БД, промпт,
  статусы, существующие тесты; чужие журналы (`breakdown.md`, `qa.md`,
  `review.md`) не правились; git commit/tag/push не выполнялись;
  полный набор приёмки не запускался.
- Дегенеративные случаи зафиксированы в XML-комментариях: незакрытый
  тег блока — обычная разбивка; хвост после блока в `Build` всегда
  пуст; при лимите ≤ длины обёртки сегменты не помещаются в лимит
  (продакшен-лимит 4096 недостижим для этого случая).
- Решение владельца по S1 записано в coder.md и ADR-0017 по карточке;
  `docs/decisions.md` не трогался (в карточке не указан) — если
  владельцу нужна запись процесса, это вне текущего объёма.
- Q5 (учёт): раунд доработки 1 шага 8, задача 3.2a-E2 (B1/S1/N1);
  время и лимиты не переданы — не измерял и в отчёт не выношу.

Загружены: stage-runbook (preflight: HEAD 66d0cc5 и дерево шага 8 +
`M review.md` совпали, проверено до и после прерывания; границы и чужие
журналы соблюдены; отчёт по формату артефакта), docs-quality (строки
прозы ≤ 80, ссылки с якорями #L по фактическим строкам, метки и якоря
согласованы, ADR-0017 60 строк, описание Split в architecture
дополнено, CHANGELOG без дублей), dotnet-acceptance (полный набор не
запускался; направленные: фильтр TelegramMessageTests red 4/15 →
green 0/19, регрессии 6/6, 12/12, 4/4, сборка 0/0, format exit 0,
check-docs 2 WARNING только в чужом review.md, git diff --check
чисто, ADR 60 строк).

## Раунд 2: SEC-8-01 (доработка шага 8 по security)

### Основание и preflight

- Основание: [security.md](security.md), секция «Шаг 8», находка SEC-8-01
  (low) — принудительный разрез одиночной строки длиннее лимита мог
  попасть внутрь HTML-сущности (`&l` в конце части) → Telegram 400
  «can't parse entities» → `send_failed` с детерминированным повтором.
  Решение владельца 2026-12-29 (передано оркестратором): фикс сейчас, в
  том же коммите 8; уровень low, не blocking.
- Preflight: `git rev-parse --short HEAD` — `66d0cc5`, совпал; `git
  status --short` — дерево шага 8 + `M docs/work/3.2a/security.md`
  (append аудита), совпало. Работа начата.

### Что сделано

- Точка фикса — общая для обоих путей принудительного разреза: новый
  приватный хелпер `AdjustCutToEntity`
  ([TelegramMessage.cs:348-371](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L348-L371)).
  Если последний `&` до границы не закрыт `;` до границы, граница
  переносится на этот `&` — сущность целиком уходит в следующую часть
  (сегмент), часть не заканчивается осколком вида `&lt`. Сдвиг назад
  только укорачивает часть — лимит ≤ maxLength сохраняется; защита
  суррогатных пар сохраняется, порядок проверок обоснован в
  XML-комментарии хелпера: сначала суррогатная пара (существующая,
  уже покрытая тестами логика не переезжает), затем сущность — `&` и
  символы сущности ASCII и не могут быть половиной пары, поэтому
  перенос на `&` пару не разрывает, а незакрытая сущность после сдвига
  пары всё равно переносится целиком. Хелпер после сдвига пары ищет `&`
  только до уже сдвинутой границы.
- Вызов 1 — разрез содержимого переполненного блока при re-wrap:
  [SplitBlockContent, 237-245](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L237-L245)
  — `cut = AdjustCutToEntity(content, position, cut)` после защиты пары.
- Вызов 2 — принудительный разрез одиночной строки вне блока:
  [FindSplitEnd, 345](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L345)
  — `return AdjustCutToEntity(text, start, cut)`; путь разреза по
  границе строки `\n` без изменений (сущность не содержит `\n`).
- Граница без сдвига (поведение хелпера, зафиксировано в
  XML-комментарии и [ADR-0017](../../adr/0017-telegram-message-split.md)):
  `;` ближе границы (сущность закрыта в части) — разрез как был; `&` не
  найден — разрез как был; `&` в начале окна разреза (сущность не
  закрыта во всём окне ≤ 4096 символов) — граница не меняется: сдвиг
  дал бы пустую часть и зацикливание, а такой вход сам содержит
  незакрытую сущность (Telegram откажет и без разреза; вне этапа).
- Документы: [ADR-0017](../../adr/0017-telegram-message-split.md) —
  правило entity-safe разреза в «Решении», вариант «сдвиг границы
  вперёд, за `;`» отклонён (часть стала бы длиннее лимита), остаточный
  случай `&` в начале окна — в «Последствиях», 60 строк (лимит 60);
  [architecture.md:105](../../architecture.md#L105) — описание `Split`
  дополнено «без расщепления HTML-сущности»;
  [CHANGELOG.md:93-99](../../../CHANGELOG.md#L93-L99) — запись про 4096
  дополнена, дублей нет.

### TDD: red → green (точные команды и результаты)

- Новые 7 тестов в
  [TelegramMessageTests.cs](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs)
  написаны первыми, существующие 19 не редактировались:
  `Split_SingleLine_EntityAtCut_MovedToNextPart` (`&lt;` на границе);
  `Split_SingleLine_NumericEntityAtCut_MovedToNextPart` (`&#x27;`);
  `Split_SingleLine_EntityInsidePart_KeepsHardSplit` (сущность в
  середине части не трогается, hard-split прежний);
  `Split_SingleLine_SurrogateBeforeEntityAtCut_PairIntact` (эмодзи
  перед сущностью — пара цела и сущность не расщеплена);
  `Split_SingleLine_AmpersandAtStart_NoSemicolon_Terminates`
  (завершаемость при `&` в начале окна); `Split_LetterRewrap_EntityAtCut_MovedToNextSegment`
  и `Split_LetterRewrap_EntityInsideSegment_KeepsHardSplit` (те же
  случаи для re-wrap блока). Проверки на каждый граничный тест: в
  каждом сегменте нет незакрытой сущности на конце
  (хелпер `HasOpenEntityTail`: последний `&` без `;` после него),
  `string.Concat` сегментов равен исходной строке, сегменты ≤ 4096;
  в re-wrap — посегментное восстановление содержимого блока.
- Red: `dotnet test tests/AiRecruiter.Tests/AiRecruiter.Tests.csproj
  --filter FullyQualifiedName~TelegramMessageTests --nologo` → «не
  пройдено 4, пройдено 22, всего 26»: red на
  `EntityAtCut`, `NumericEntityAtCut`, `SurrogateBeforeEntityAtCut`,
  `LetterRewrap_EntityAtCut` (часть/сегмент заканчивалась `&lt`/`&#x2`/
  `&amp`). Замечание честности: у двух из четырёх красных тестов
  (`EntityAtCut`, `SurrogateBeforeEntityAtCut`) первичные фикстуры
  ставили границу разреза строго после `;` — сущность целиком попадала
  в первую часть и red давало точное ожидание `parts[0]` без сущности;
  до реализации фикстуры сдвинуты так, чтобы граница была строго
  внутри сущности (`&` на `MaxLength-2` / после эмодзи на `MaxLength-2`),
  red на финальных фикстурах отдельно не повторялся — реализация уже
  была написана. `EntityInsidePart`, `AmpersandAtStart`,
  `LetterRewrap_EntityInsideSegment` зелёные на старом коде — оставлены
  как защита ветки «без сдвига» и завершаемости.
- Green: та же команда → «не пройдено 0, пройдено 26, всего 26»
  (19 прежних + 7 новых).

### Направленные проверки (полный набор не запускался — за tester)

- `dotnet test … --filter FullyQualifiedName~TelegramMessageTests` —
  0 не пройдено, 26 пройдено (19 прежних + 7 новых).
- Регрессии: `--filter TelegramNotifierSendTests` — 6/6; `--filter
  TelegramSendFlowTests` — 12/12; `--filter GetPendingSendRetries` —
  4/4. Тесты офлайн, сеть и GigaChat не вызываются.
- `dotnet build AiRecruiter.slnx --no-restore --nologo` — Предупреждений:
  0, Ошибок: 0.
- `dotnet format --include TelegramMessage.cs TelegramMessageTests.cs
  --verify-no-changes` — exit 0, без замечаний.
- `bash scripts/check-docs.sh` — 8 WARNING: 6 в чужом
  [review.md](review.md) и 1 в чужом [qa.md](qa.md) — устаревшие якоря
  на строки 193-197, 136-146, 118-122 прежнего `TelegramMessage.cs`
  (сдвиг от фикса раунда 1 и раунда 2; править чужие журналы роль не
  может — оркестратору; прецедент раунда шага 7 и раунда 1), 1 в моём
  coder.md — исправлен в этом раунде: все якоря секций шага 8 и
  раунда 1 на `TelegramMessage.cs` актуализированы по факту
  (`Split` 102-163, `SplitLines` 183-201, `SplitBlockContent` 213-281,
  ветка переполненного блока 137-147, `MoveToNextPart` 169-175,
  `AppendAfterBlock` 290-318, `FindSplitEnd` 326-346, весь файл 1-372).
  Отдельно: устаревшие по содержанию (не по пустой строке, скрипт не
  ловит) якоря SEC-8-01 в чужом [security.md](security.md)
  ([334-342](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L334-L342),
  [232-245](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L232-L245))
  теперь указывают на уже исправленный код — security при повторном
  проходе подтвердит закрытие находки.
- `wc -l docs/adr/0017-telegram-message-split.md` — 60 (лимит ≤ 60).
- `git diff --check` — exit 0, замечаний нет.

### Границы, риски и учёт

- Не менялись: `TelegramNotifier.cs`, `Program.cs`,
  `VacancyRepository.cs`, схема БД, промпт, статусы, существующие
  тесты; чужие журналы (`breakdown.md`, `qa.md`, `review.md`,
  `security.md`) не правились; git commit/tag/push не выполнялись;
  полный набор приёмки не запускался.
- Риски: остаточный случай `&` в начале окна разреза без `;` во всём
  окне — граница не сдвигается (обоснование выше, зафиксировано в
  ADR-0017 «Последствия»); вход с незакрытой сущностью вне границ
  этапа. Поведение re-wrap (дубли обёрток) и статусов не изменилось.
- Q5 (учёт): раунд доработки 2 шага 8, задача 3.2a-E2 (SEC-8-01);
  время и лимиты не переданы — не измерял и в отчёт не выношу.

Загружены: stage-runbook (preflight: HEAD 66d0cc5 и дерево шага 8 +
`M security.md` совпали; границы этапа и чужие журналы соблюдены; git
commit/tag/push не выполнялись; отчёт по формату артефакта), docs-quality
(строки прозы ≤ 80, ссылки с якорями #L по фактическим строкам,
ADR-0017 60 строк с правилом entity-safe и актуальными якорями,
architecture и CHANGELOG согласованы с кодом, якоря моих секций
coder.md актуализированы), dotnet-acceptance (полный набор не
запускался; направленные: фильтр TelegramMessageTests red 4/22 →
green 0/26, регрессии 6/6, 12/12, 4/4, сборка 0/0, format exit 0,
check-docs 8 WARNING — 7 в чужих qa/review, 1 в своём исправлен,
git diff --check чисто, ADR 60 строк).
