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
  [VacancyRepository.cs:529-647](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L529-L647);
  обрезка UTF-8 —
  [VacancyRepository.cs:666-691](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L666-L691);
  tie-break в `GetPendingSendRetries` —
  [VacancyRepository.cs:494-527](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L494-L527).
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
  [Program.cs:648-790](../../../src/AiRecruiter/Program.cs#L648-L790):
  `Record` —
  [Program.cs:683-731](../../../src/AiRecruiter/Program.cs#L683-L731),
  номер попытки для repair —
  [Program.cs:733-743](../../../src/AiRecruiter/Program.cs#L733-L743),
  сборка строки —
  [Program.cs:745-762](../../../src/AiRecruiter/Program.cs#L745-L762),
  версии промпта —
  [Program.cs:764-789](../../../src/AiRecruiter/Program.cs#L764-L789);
  подключение колбэка —
  [Program.cs:276-279](../../../src/AiRecruiter/Program.cs#L276-L279),
  вызов —
  [Program.cs:347-349](../../../src/AiRecruiter/Program.cs#L347-L349);
  строка `[ИТОГ]` —
  [Program.cs:584-595](../../../src/AiRecruiter/Program.cs#L584-L595),
  вызов —
  [Program.cs:476-480](../../../src/AiRecruiter/Program.cs#L476-L480).
- [VacancyRepository.cs](../../../src/AiRecruiter/Storage/VacancyRepository.cs) —
  `SaveLlmCall` с явным номером для repair —
  [VacancyRepository.cs:529-583](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L529-L583)
  (сигнатура —
  [VacancyRepository.cs:539](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L539));
  комментарий `GetNextAttemptNo` —
  [VacancyRepository.cs:585-598](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L585-L598);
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
  ([540-591](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L540-L591),
  проверка
  [542-547](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L542-L547));
  независимый `MAX+1` остался только purpose, которым он нужен по
  контракту (analysis и иные).
- [Program.cs](../../../src/AiRecruiter/Program.cs) — S2: repair без
  зафиксированного analysis текущей попытки не пишется
  ([700-704](../../../src/AiRecruiter/Program.cs#L700-L704)); при неудаче
  записи analysis контекст попытки инвалидируется
  ([740-745](../../../src/AiRecruiter/Program.cs#L740-L745)).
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
  [VacancyRepository.cs:540-655](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L540-L655),
  ввод «Поля журнала llm_calls» —
  [540-591](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L540-L591),
  `attempt_no` —
  [662-672](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L662-L672)
  и
  [540-591](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L540-L591),
  `raw_response` —
  [679-699](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L679-L699),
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
