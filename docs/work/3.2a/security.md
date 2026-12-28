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

---

# Аудит безопасности шага 8 этапа 3.2a — разбивка и отправка Telegram-сообщений

- ID: `3.2a-E2`, шаг 8; профиль: risky (внешний API Telegram).
- База: HEAD `66d0cc5`; просмотрены tracked diff и новые файлы.
- Секция шага 7 выше — история, не переписывалась.
- Вердикт: **PASS**.
- Blocking: нет.
- Findings: critical 0, high 0, medium 0, low 1.
- Next: оркестратору — по безопасности шаг можно закрывать; low-фикс
  — по решению владельца, границ этапа не требует.
- Загружены: `security-audit` — сверены PII/секреты в логах, полнота
  HtmlEncode (включая новые поля), токен бота и прокси, семантика
  статусов и принятый риск ADR-0017, границы (SQL, схема, промпт, сеть,
  тесты офлайн), diff документов и журналов; фикс в границах шага не
  блокирующий.

## Findings

### SEC-8-01 — low (закрыт раундом 2, см. «Закрытие SEC-8-01 (раунд 2)»)

- Место:
  [TelegramMessage.cs:326-346](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L326-L346),
  [TelegramMessage.cs:234-248](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L234-L248).
- Сценарий: принудительный разрез строки длиннее лимита (нет перевода
  строки в окне) смещается только против суррогатной пары и может попасть
  внутрь HTML-сущности, например `&lt;` после `WebUtility.HtmlEncode`
  — часть заканчивается на `&l`. Возможно для одного очень длинного
  абзаца тела письма без переводов строк.
- Последствие: Telegram отвечает 400 «can't parse entities», вся отправка
  → `send_failed`, повтор детерминированно падает. Инъекции тегов нет:
  осколок сущности — литеральный текст, `Injection` невозможен. Влияние —
  доставка, не конфиденциальность.
- Минимальный фикс: при принудительном разрезе дополнительно сдвигать
  границу влево за пределы незакрытой `&...;` сущности (если между
  последней `;`/обычным символом и cut есть `&` без `;` — резать до
  `&`). Уровень low, не blocking.

## Проверено

### 1. PII и секреты в логах

Лог отправки печатает только счётчики, метку, длины частей и длины
поля письма/стека, без тела сообщения
([TelegramNotifier.cs:70-71](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L70-L71)).
Из строки «Отправка» убраны `Title`/`Link` — ужесточение относительно
прежнего кода. `logContext` в OK/ОШИБКА/ИСКЛЮЧЕНИЕ содержит заголовок и
ссылку вакансии ([TelegramNotifier.cs:75](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L75)) —
публичные данные вакансии, прежний паттерн без ухудшения; тела письма,
резюме, комментария анализа, токена и URL с токеном в лог не идёт.
Комментарий `SendSingleMessageAsync`
([TelegramNotifier.cs:86-92](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L86-L92))
соответствует коду. Новых `Logger.Log` в
[Program.cs](../../../src/AiRecruiter/Program.cs) и
[VacancyRepository.cs](../../../src/AiRecruiter/Storage/VacancyRepository.cs)
в diff нет. Тестовые данные синтетические (`p1..p3`, условные ссылки
`hh.ru/vacancy/N`), PII не являются.

### 2. Экранирование (инъекция в HTML Telegram)

Все недоверенные значения кодируются `WebUtility.HtmlEncode`: комментарий
([TelegramMessage.cs:41](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L41)),
ссылка ([TelegramMessage.cs:62](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L62)),
письмо ([TelegramMessage.cs:69](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L69)),
поля вакансии через `AddField`
([TelegramMessage.cs:79-85](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L79-L85))
— включая новые опыт, занятость, формат, дата публикации
([TelegramMessage.cs:49-52](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L49-L52)).
Не кодируются только метка/заголовок-константа и обёртка blockquote —
by design. `priorityLabel` формируется из фиксов
([Program.cs:612](../../../src/AiRecruiter/Program.cs#L612)), недоверенных
значений не принимает. Инъекция через описание вакансии/заголовок/
комментарий/письмо/ссылку в разметку сообщения невозможна; подтверждено
тестами яда
([TelegramMessageTests.cs:100-118](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L100-L118),
[TelegramMessageTests.cs:168-183](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L168-L183)).
Остаточный edge-case разреза сущности — SEC-8-01 (не инъекция).

### 3. Токен бота и прокси

Токен используется только в URL запроса
([TelegramNotifier.cs:104-106](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L104-L106));
в diff нет хардкода токенов и адресов прокси. Лог прокси — host:port без
учётных данных
([TelegramNotifier.cs:45-49](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L45-L49)),
блок конструктора в diff не менялся — существующее поведение не
ухудшено.

### 4. Семантика статусов, принятый риск

`sent` — только все части true, `send_failed` — сбой любой части, повтор
всего текста с первой части (состояние продолжения не введено, см.
док-строки [TelegramNotifier.cs:129-135](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L129-L135),
[Program.cs:618-626](../../../src/AiRecruiter/Program.cs#L618-L626)).
Дубль доставленной части при ретрае зафиксирован принятым риском в
[ADR-0017](../../adr/0017-telegram-message-split.md) владельцем — не
уязвимость. `SetStatus` — константы `VacancyStatus`
([Program.cs:614](../../../src/AiRecruiter/Program.cs#L614)). Единая
точка записи статуса для основного потока и retry —
[Program.cs:606-616](../../../src/AiRecruiter/Program.cs#L606-L616),
расхождение метки/статуса между ветками исключено.

### 5. Границы

Схема БД и миграции не менялись: diff `VacancyRepository.cs` — только
SELECT и проекция
[VacancyRepository.cs:496-509](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L496-L509),
[VacancyRepository.cs:515-551](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L515-L551);
SQL — константа, значения через Dapper-параметры `@SendFailed` /
`@AnalyzedOk`, конкатенации нет. Новые поля в retry-запись добавлены
проекцией SELECT'а, `NULL` → `string.Empty` на стороне отправителя
([Program.cs:648-651](../../../src/AiRecruiter/Program.cs#L648-L651)),
prompt-файлы в diff отсутствуют. Новые сетевые вызовы — только
`sendMessage` частями последовательно
([TelegramNotifier.cs:136-152](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L136-L152)),
троттлинг не вводился (вне границ). Тесты офлайн: `SendPartsAsync` —
fake-делегат без инстанцирования нотификатора
([TelegramNotifierSendTests.cs:1-60](../../../tests/AiRecruiter.Tests/TelegramNotifierSendTests.cs#L1-L60)),
флоу — временная БД и fake-делегат
([TelegramSendFlowTests.cs:15](../../../tests/AiRecruiter.Tests/TelegramSendFlowTests.cs#L15));
в новых тестах нет `HttpClient`/сети/GigaChat (grep). Смена
`private` → `internal` — тестовая доступимость, границу сборки не
расширяет.

### 6. Документы и журналы

Добавленные строки diff документов (`CHANGELOG.md`, ADR-0002/0007/0009,
architecture, decisions, roadmap, журналы `docs/work/3.2a/`) и новый
`docs/adr/0017-telegram-message-split.md` проверены grep на маски
токена Telegram, `TELEGRAM_PROXY*`, host:port, e-mail — совпадений нет.
Тела сообщений и резюме в документах не цитируются.

## Предсуществующее, не дефект шага

- Полное тело ответа Telegram при не-2xx пишется в лог
  ([TelegramNotifier.cs:110-111](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L110-L111)) —
  перенесено в общий транспорт без изменений; описание ошибки Telegram
  обычно не эхо сообщения, риск утечки тела письма — теоретический,
  поведение было и осталось равным прежнему.
- `ALERT отправка: {preview}` (100 символов) — прежний лог без изменений;
  источник строки алерта — внутренние диагностические сообщения.

## Вне шага

- Троттлинг/пауза между частями — не вводился, в границах шага его нет;
  при 429 части уйдут в `send_failed` с повтором — риск доставки
  покрыт ADR-0017.

## Не проверено

- Сборка, тесты, format, `check-docs.sh` не запускались (shell роли
  ограничен git); приняты факты qa.md: build 0/0, 238/238, format,
  check-docs — PASS. Якоря сверены чтением строк рабочего дерева.
- Реального вызова Telegram API в этом аудите не выполнялось; поведение
  400 на осколок сущности — вывод из формата parse_mode HTML, не из
  исполнения.

## Закрытие SEC-8-01 (раунд 2) — closed

- Дата: 2026-12-29. Статус: **closed**. Вердикт аудита шага 8 не меняется:
  **PASS**; из 1 low findings закрыто 1, blocking не было.
- Основание — код: фикс `AdjustCutToEntity`
  ([TelegramMessage.cs:362-371](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L362-L371))
  вызывается в обоих путях принудительного разреза: одиночная строка
  длиннее лимита ([TelegramMessage.cs:345](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L345),
  в `FindSplitEnd`) и содержимое переполненного блока при re-wrap
  ([TelegramMessage.cs:245](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L245),
  в `SplitBlockContent`). Сдвиг назад на незакрытую `&...;` только
  укорачивает часть — лимит ≤4096 сохраняется; возврат границы, если `&`
  в начале окна
  ([TelegramMessage.cs:365-367](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L365-L367)),
  исключает пустую часть и зацикливание. Порядок «суррогатная пара →
  сущность» безопасен: `&` и имена сущностей — ASCII, сдвиг на `&` пару
  не разрывает. Границы по переводу строки в сущность не попадают —
  сущности `HtmlEncode` переводов строк не содержат.
- Основание — тесты: новые проверки на оба пути и остаточный порядок
  ([TelegramMessageTests.cs:507-627](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L507-L627),
  инвариант `HasOpenEntityTail`
  [TelegramMessageTests.cs:640](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L640));
  всего в файле 26 фактов. Приёмка tester раунда 2: 245/245 PASS;
  ревью раунда 2: APPROVE.
- Остаточный случай («`&` в начале окна, сущность не закрыта во всём
  окне») зафиксирован в
  [0017-telegram-message-split.md:58](../../adr/0017-telegram-message-split.md#L58).
  Оценка: для вывода `Build` недостижим — `HtmlEncode` даёт только
  короткие закрытые сущности (`&amp;`, `&lt;`, `&gt;`, `&quot;`, `&#39;`),
  разметка blockquote и метка `&` не содержат; единственный теоретический
  вход — окно, целиком занятое незакрытой сущностью длиннее лимита, что
  для экранированного текста невозможно. Даже при достижимости последствие
  — `send_failed` (доставка), не инъекция и не утечка. Принято, не
  критично.
- Перепроверка якорей находки: диапазоны в SEC-8-01 обновлены на строки
  исправленного кода; содержательный текст находки не переписывался.
