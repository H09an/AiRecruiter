# Аудит безопасности шага 7 этапа 3.2a — журнал `llm_calls`

- ID: `3.2a-E1`, шаг 7; профиль: risky.
- База: HEAD `e1dab70`; просмотрены tracked diff и новые файлы.
- Вердикт: **PASS**.
- Blocking: нет.
- Findings: critical 0, high 0, medium 0, low 0.
- Next: оркестратору — по безопасности шаг можно закрывать.
- Загружены: `security-audit` — сверены PII в логах и `[ИТОГ]`,
  SQL-параметры, секреты diff, prompt-injection, пути и read-deny,
  синтетика тестов; фикса в границах шага не требуется.

## Findings

Findings уровней critical, high, medium и low нет.

## Проверено

### PII в логах и отчёте

Новые строки журнала не печатают `prompt_text`, `raw_response` и текст
сводки. Пропуск repair — фиксированная фраза без полей вызова
([Program.cs:702](../../../src/AiRecruiter/Program.cs#L702)). Ошибка
записи — тип исключения и `Message`, без подстановки текста промпта,
ответа или сводки
([Program.cs:746](../../../src/AiRecruiter/Program.cs#L746)).
`ArgumentException` для repair — статическая строка
([VacancyRepository.cs:544-546](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L544-L546)).
SQL параметризован, значения колонок в текст команды не входят.

`[ИТОГ]` по токенам — только суммы и число вызовов
([Program.cs:589-595](../../../src/AiRecruiter/Program.cs#L589-L595),
вызов — [Program.cs:476-480](../../../src/AiRecruiter/Program.cs#L476-L480)).
Сборка user-сообщения по-прежнему логирует длину сводки и имена блоков,
не текст.

Сетевой сбой POST и повторный OAuth после уже сделанного POST пишут
строку журнала до исключения; в эту строку тело ошибки не кладётся
(`Content` пустой)
([JobAnalyzer.cs:627-632](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L627-L632),
[JobAnalyzer.cs:679-684](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L679-L684),
[JobAnalyzer.cs:793-807](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L793-L807)).
Политика `raw_response` — в
[GigaChatCallResult.cs:35-36](../../../src/AiRecruiter/Models/GigaChatCallResult.cs#L35-L36).

### SQL и обрезка

Вставка и `MAX(attempt_no)` используют `@link` / `@purpose` и остальные
параметры, конкатенации нет
([VacancyRepository.cs:555-567](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L555-L567),
[VacancyRepository.cs:668-671](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L668-L671)).
DDL журнала статический. `link` и `purpose` приходят из кода и URL
вакансии, но в запрос попадают только параметрами.

Обрезка `raw_response` отступает от байтов-продолжений UTF-8 и не
отдаёт оборванный символ
([VacancyRepository.cs:679-699](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L679-L699)).
Тест на кириллицу и emoji —
[LlmJournalTests.cs:297-317](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L297-L317).

### Секреты

В diff нет `appsettings.json`, токенов, учётных данных и адреса прокси.
Ключ GigaChat по-прежнему из окружения; новый код его не логирует.
Документы шага (ADR-0014, architecture, CHANGELOG, README, decisions,
roadmap) значений секретов не содержат.

### Пути и категория БД

`failed_responses/` и `samples/` в глобальном read-deny; шаг их не
читает. `vacancies.db` и сопутствующие `-wal` / `-shm` / `-journal` в
gitignore
([.gitignore:26-29](../../../.gitignore#L26-L29)).
Журнал пишет в ту же локальную БД, не в путь из ссылки вакансии.

`prompt_text`, `raw_response` и `candidate_profiles.text` лежат в БД.
Это принятая категория риска сводки, не утечка в лог:
[ADR-0014](../../adr/0014-llm-calls-journal.md),
[roadmap.md:616](../../roadmap.md#L616),
[architecture.md:334-335](../../architecture.md#L334-L335).

### Тесты

Новые тесты на синтетической сводке, без сети и без чтения локальных
PII-файлов
([LlmJournalFlowTests.cs:16](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L16),
[LlmJournalTests.cs:353](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L353)).
Временная БД и файлы `-wal` / `-shm` / `-journal` удаляются в тесте.

## Оценка prompt-injection

Текст вакансии — недоверенные данные и попадает в user-сообщение
([JobAnalyzer.cs:457-460](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L457-L460),
блоки описания — [JobAnalyzer.cs:527-532](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L527-L532)).
System-промпт прямо запрещает исполнять команды из этого текста
([JobAnalyzer.cs:1218](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L1218));
текст правила в diff шага не менялся. Repair кладёт предыдущий ответ
модели в user-часть
([JobAnalyzer.cs:1112](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L1112)).

Риск остаточный: модель может всё же сдвинуть оценку или комментарий.
Исполнения текста вакансии как SQL или команды приложения нет; `link` и
`purpose` в журнал идут параметрами. Шаг только сохраняет уже
отправляемое user-сообщение в локальную БД. Усиление границы промпта
вне шага 7; реализацию здесь не требую.

## Вне шага

- Ретенция `llm_calls` — [roadmap.md:1229](../../roadmap.md#L1229),
  «Вне этапов». В этот шаг не входит.
- Шифрование `vacancies.db` в шаге нет; отдельной работы здесь не
  предлагаю.
- Расширение read-deny на файл БД — конфиг процесса, не код журнала.
  Категория риска уже зафиксирована в ADR-0014.

## Предсуществующее, не дефект шага

Сообщения `HttpRequestException` с телом ответа API и лог `ex.Message`
при остановке прогона в diff не добавлялись: шаг только вызывает запись
журнала до прежнего `throw`. В строку `llm_calls` это тело не попадает.
`SaveFailedResponse` и разбор `fail_reason` шаг не менял.

## Не проверено

- Сборка, тесты, format и `check-docs.sh` не запускались: shell роли
  ограничен `git status` / `diff` / `log` / `show`. Якоря сверены
  чтением указанных строк.
- `appsettings.json`, `candidate_summary.md`, `failed_responses/`,
  `samples/` не читались: read-deny, в diff их нет.
- Текст сообщения SQLite при ошибке записи не снимался исполнением.
  По коду в лог не подставляются поля журнала.
