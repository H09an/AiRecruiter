# Текущая архитектура

## Назначение

Этот документ описывает то, что код делает сейчас: поток одного прогона, модули,
статусы и схему БД. Расхождения с принятыми решениями собраны в отдельном
разделе
[«Известные расхождения с решениями»](#известные-расхождения-с-решениями).
Почему решено так — в [docs/adr/](adr/).

## Поток одного прогона

1. Старт; Ctrl+C: первый — остановка после текущей вакансии, второй — жёсткий
   выход — [Program.cs:83-97](../src/AiRecruiter/Program.cs#L83-L97).
2. Конфигурация: `appsettings.json` (optional) + переменные окружения —
   [Program.cs:101-105](../src/AiRecruiter/Program.cs#L101-L105).
3. Секреты `GIGACHAT_AUTH_KEY` / `TELEGRAM_BOT_TOKEN` / `TELEGRAM_CHAT_ID` —
   [Program.cs:107-174](../src/AiRecruiter/Program.cs#L107-L174).
4. Контакты `Contacts:Fio/Tg/Phone/Email` обязательны, иначе выход —
   [Program.cs:119-143](../src/AiRecruiter/Program.cs#L119-L143). В анализ они
   не передаются; появятся в письме в 3.3 —
   [ADR-0011](adr/0011-contacts-in-cover-letter.md).
5. `candidate_summary.md` читается один раз и обязательна: валидатор
   `CandidateSummaryValidator` останавливает прогон до парсинга, если файла нет
   или он пуст — [Program.cs:145-159](../src/AiRecruiter/Program.cs#L145-L159).
   `resume.txt` и `profile.md` не читаются.
6. `workFormat`: area `113` → REMOTE, area `4` → любой, иначе REMOTE —
   [Program.cs:183-195](../src/AiRecruiter/Program.cs#L183-L195).
7. Инициализация хранилища `vacancies.db` —
   [Program.cs:198-199](../src/AiRecruiter/Program.cs#L198-L199).
8. Порог `Analyzer:MinScore` (по умолчанию 3) —
   [Program.cs:201](../src/AiRecruiter/Program.cs#L201).
9. `GetLinksToSkip()` — уже обработанные ссылки из БД —
   [Program.cs:203](../src/AiRecruiter/Program.cs#L203).
10. Поиск hh.ru: страницы 0..10 —
    [Program.cs:205](../src/AiRecruiter/Program.cs#L205).
11. Сводка прогона парсера и лог —
    [Program.cs:209-210](../src/AiRecruiter/Program.cs#L209-L210).
12. Пороги `HhParser:Thresholds:*`, `Filters:MinSalary`,
    `Filters:ExcludeTitleWords` —
    [Program.cs:213-219](../src/AiRecruiter/Program.cs#L213-L219).
13. Предупреждения о вёрстке hh.ru —
    [Program.cs:222-271](../src/AiRecruiter/Program.cs#L222-L271).
14. Создание анализатора — [Program.cs:274](../src/AiRecruiter/Program.cs#L274);
    строка сводки уже проверена —
    [CandidateSummaryValidator.cs](../src/AiRecruiter/Analyzers/CandidateSummaryValidator.cs).
15. Создание notifier — [Program.cs:281](../src/AiRecruiter/Program.cs#L281).
16. Алерт о смене вёрстки в Telegram, если есть предупреждения —
    [Program.cs:283-288](../src/AiRecruiter/Program.cs#L283-L288).
17. Повторная отправка из сохранённого результата (`PendingSend`, новые
    retry-поля `experience` / `employment` / `work_format` / `published_at`)
    через ту же точку `SendAndRecordAsync` — до цикла вакансий —
    [Program.cs:291](../src/AiRecruiter/Program.cs#L291).
18. Цикл вакансий —
    [Program.cs:300-448](../src/AiRecruiter/Program.cs#L300-L448):
    1. пропуск уже виденных —
       [Program.cs:308](../src/AiRecruiter/Program.cs#L308);
    2. фильтр по стоп-словам в заголовке —
       [Program.cs:316](../src/AiRecruiter/Program.cs#L316);
    3. фильтр по зарплате —
       [Program.cs:328-339](../src/AiRecruiter/Program.cs#L328-L339);
    4. запись со статусом `new` до анализа —
       [Program.cs:343](../src/AiRecruiter/Program.cs#L343);
    5. анализ GigaChat — [Program.cs:347-349](../src/AiRecruiter/Program.cs#L347-L349);
    6. без описания → `analysis_failed` —
       [Program.cs:351-368](../src/AiRecruiter/Program.cs#L351-L368); полное
       описание сохраняется в колонку `description` —
       [Program.cs:365](../src/AiRecruiter/Program.cs#L365);
    7. оценка ниже порога → `analyzed_low`, в Telegram не отправляется,
       `description` очищается —
       [Program.cs:369-385](../src/AiRecruiter/Program.cs#L369-L385);
    8. `analyzed_ok` → отправка в Telegram → `sent` / `send_failed`,
       `description` очищается —
       [Program.cs:386-414](../src/AiRecruiter/Program.cs#L386-L414); метка
       🔥/💭 и запись статуса — единая точка `SendAndRecordAsync` —
       [Program.cs:606-616](../src/AiRecruiter/Program.cs#L606-L616);
    9. исключения: сетевые ошибки и `401` останавливают прогон
       ([ADR-0013](adr/0013-network-errors-stop-run.md)), строка остаётся
       `new`, попытка не списывается —
       [Program.cs:416-424](../src/AiRecruiter/Program.cs#L416-L424); Ctrl+C —
       [Program.cs:425-429](../src/AiRecruiter/Program.cs#L425-L429); остальные
       исключения → `analysis_failed` с причиной в `fail_reason`,
       `attempts + 1` —
       [Program.cs:430-447](../src/AiRecruiter/Program.cs#L430-L447).
19. Итог: остановка прогона, отфильтровано по зарплате, брошенные
    `analysis_abandoned` за прогон, распределение оценок, неудачи JSON —
    [Program.cs:450-477](../src/AiRecruiter/Program.cs#L450-L477); строки
    `[Abandoned]` — чистая функция [Program.cs:581-585](../src/AiRecruiter/Program.cs#L581-L585).
20. Прогон ждёт Enter — [Program.cs:485-486](../src/AiRecruiter/Program.cs#L485-L486).

Правило блоков user-сообщения — [ADR-0012](adr/0012-full-description-prompt.md):
`Description` ≤ 6000 — один блок `ПОЛНОЕ ОПИСАНИЕ`; > 6000 при непустых секциях
— блоки секций; > 6000 без секций — первые 6000 символов; пустое описание при
непустых секциях — секции; нет ни описания, ни секций — GigaChat не вызывается
— [JobAnalyzer.cs:247-258](../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L247-L258).

## Модули

| Файл | Вход | Выход | Что пишет в БД |
|---|---|---|---|
| [Program.cs](../src/AiRecruiter/Program.cs) | конфигурация, секреты, контакты, входные файлы | запуск всех этапов, повторная отправка через `SendAndRecordAsync` / `RetryPendingSendsAsync`, лог, итоговый отчёт, сумма токенов за прогон | статусы всех вакансий через `SaveFiltered` / `SaveAnalysis`: `new`, `filtered_stopword`, `filtered_salary`, `analysis_failed`, `analysis_abandoned`, `analyzed_low`, `analyzed_ok`, `sent`, `send_failed`; журнал вызовов — sink `LlmCallJournal` (колбэк в `AnalyzeVacancyAsync`): строки `llm_calls`, версии промпта `prompt_versions`, сводки `candidate_profiles` |
| [HhParser.cs](../src/AiRecruiter/Parsers/HhParser.cs) | поисковый запрос, area, workFormat, skipLinks | список `Vacancy` + сводка прогона | нет |
| [JobAnalyzer.cs](../src/AiRecruiter/Analyzers/JobAnalyzer.cs) | вакансия, строка сводки кандидата, конфигурация GigaChat | `AnalysisResult` (score, comment, cover_letter, fail_reason), `GigaChatCallResult` — результат логического вызова ([GigaChatCallResult.cs](../src/AiRecruiter/Models/GigaChatCallResult.cs)) | нет |
| [TelegramNotifier.cs](../src/AiRecruiter/Notifiers/TelegramNotifier.cs) | вакансия, результат анализа, метка; текст алерта | части сообщения ≤ 4096 последовательно, алерт одним сообщением; единый транспорт, без БД | нет |
| [TelegramMessage.cs](../src/AiRecruiter/Notifiers/TelegramMessage.cs) | вакансия, результат анализа, метка | текст сообщения нового вида (`Build`: порядок блоков, пустые поля не выводятся, экранирование значений, письмо в `blockquote expandable`) и части ≤ 4096 (`Split`: по границам строк, принудительный разрез без разрыва суррогатной пары и без расщепления HTML-сущности, блок письма атомарен, переполненный блок режется на сегменты в собственных обёртках); чистые функции, без БД | нет |
| [VacancyRepository.cs](../src/AiRecruiter/Storage/VacancyRepository.cs) | `VacancyRecord`, статусы, `LlmCallRecord`, `PromptVersionRecord`, `CandidateProfileRecord` | ссылки для пропуска, записи `PendingSend` для повторной отправки (включая retry-поля `experience` / `employment` / `work_format` / `published_at`), распределение оценок, итоговый статус и попытки `SaveAnalysis`, журнальный счётчик `GetNextAttemptNo` | запись и обновление строк `vacancies`, миграция колонок, sweep `analysis_abandoned`, запись вызовов `llm_calls`, версий промпта `prompt_versions` и сводок `candidate_profiles` — [VacancyRepository.cs:562-677](../src/AiRecruiter/Storage/VacancyRepository.cs#L562-L677) |
| [VacancyStatus.cs](../src/AiRecruiter/Storage/VacancyStatus.cs) | — | константы статусов и полный список `All` | нет |
| [TitleFilter.cs](../src/AiRecruiter/Filters/TitleFilter.cs) | заголовок вакансии, стоп-слова | найденное стоп-слово или null | нет |
| [SalaryFilter.cs](../src/AiRecruiter/Filters/SalaryFilter.cs) | строка зарплаты, порог `Filters:MinSalary` | решение «пропустить» + нижняя граница | нет |
| [IntConfigReader.cs](../src/AiRecruiter/Configuration/IntConfigReader.cs) | конфигурация | целое число с значением по умолчанию | нет |
| [StringListConfigReader.cs](../src/AiRecruiter/Configuration/StringListConfigReader.cs) | конфигурация | список строк с значением по умолчанию | нет |
| [Logger.cs](../src/AiRecruiter/Logger.cs) | сообщения | `app.log` с ротацией 5 МБ | нет |
| [Vacancy.cs](../src/AiRecruiter/Models/Vacancy.cs) | — | поля вакансии, собранные парсером | нет |

## Диаграмма потока

```mermaid
flowchart TD
    A[Старт] --> B[Конфигурация, секреты, контакты]
    B --> C[Инициализация vacancies.db]
    C --> E[GetLinksToSkip из БД]
    E --> F[Поиск hh.ru, страницы 0..10]
    F --> G[Сводка прогона и пороги]
    G --> H{Предупреждения о вёрстке}
    H -->|есть| I[Алерт в Telegram]
    H -->|нет| J
    I --> J[Повторная отправка из БД]
    J --> K[Цикл вакансий]
    K --> L{Стоп-слово в заголовке}
    L -->|да| M[filtered_stopword]
    L -->|нет| N{Зарплата ниже порога}
    N -->|да| O[filtered_salary]
    N -->|нет| P2[Запись со статусом new]
    P2 --> P[Анализ GigaChat]
    P --> Q{Оценка}
    Q -->|score 0| R[analysis_failed]
    Q -->|ниже порога| S[analyzed_low]
    Q -->|проходит| T[Отправка частями через SendAndRecordAsync]
    T --> U[sent — все части / send_failed — сбой части]
    P -->|исключение| X{Тип исключения}
    X -->|сетевая / 401| STOP[Остановка прогона, new]
    X -->|другое| R
    R -->|attempts >= 3| AB[analysis_abandoned]
    AB --> Z
    STOP --> Z
    M --> Z[Итоговый отчёт]
    O --> Z
    R --> Z
    S --> Z
    U --> Z
```

## Статусы

| Статус | Где ставится | Что дальше |
|---|---|---|
| `new` | до анализа — [Program.cs:343](../src/AiRecruiter/Program.cs#L343) | не входит в `GetLinksToSkip`; обновляется ветками анализа; сетевая остановка оставляет `new` без списания попытки — [ADR-0013](adr/0013-network-errors-stop-run.md), [Program.cs:416-424](../src/AiRecruiter/Program.cs#L416-L424) |
| `seen` | legacy: только старые строки, новые с ним не создаются | попадает в `GetLinksToSkip`, не парсится заново |
| `filtered_stopword` | до GigaChat — [Program.cs:316-326](../src/AiRecruiter/Program.cs#L316-L326) | в `GetLinksToSkip`, не анализируется повторно |
| `filtered_salary` | до GigaChat — [Program.cs:328-339](../src/AiRecruiter/Program.cs#L328-L339) | в `GetLinksToSkip`, не анализируется повторно |
| `analysis_failed` | анализ без описания или провал — [Program.cs:351-368](../src/AiRecruiter/Program.cs#L351-L368), не-сетевое исключение — [Program.cs:430-447](../src/AiRecruiter/Program.cs#L430-L447) | не попадает в `GetLinksToSkip` — [VacancyRepository.cs:475-488](../src/AiRecruiter/Storage/VacancyRepository.cs#L475-L488); переанализируется при следующем появлении в выдаче; `attempts + 1`; после 3 неудач → `analysis_abandoned` |
| `analysis_abandoned` | 3 неудачных попытки: в `SaveAnalysis` — [VacancyRepository.cs:352-432](../src/AiRecruiter/Storage/VacancyRepository.cs#L352-L432) или sweep на старте — [VacancyRepository.cs:217-231](../src/AiRecruiter/Storage/VacancyRepository.cs#L217-L231) | терминальный: в `GetLinksToSkip`, в Telegram не уходит, попытки не списываются; возврат — SQL в [README.md](../README.md) |
| `analyzed_low` | оценка ниже порога — [Program.cs:369-385](../src/AiRecruiter/Program.cs#L369-L385) | в `GetLinksToSkip`, в Telegram не отправляется |
| `analyzed_ok` | оценка не ниже порога — [Program.cs:386-414](../src/AiRecruiter/Program.cs#L386-L414) | живёт только между `SaveAnalysis` и `SetStatus` в одной итерации цикла |
| `sent` / `send_failed` | итог `SendAndRecordAsync` после всех частей — [Program.cs:606-616](../src/AiRecruiter/Program.cs#L606-L616): `sent` — доставлены все части, `send_failed` — сбой части, оставшиеся не отправляются, следующий прогон повторяет все части с первой ([ADR-0017](adr/0017-telegram-message-split.md)) | обе попадают в повторную отправку из сохранённого результата — [VacancyRepository.cs:490-549](../src/AiRecruiter/Storage/VacancyRepository.cs#L490-L549) |

Строки статусов — константы [VacancyStatus.cs](../src/AiRecruiter/Storage/VacancyStatus.cs);
полный список — `VacancyStatus.All`; строковые литералы статусов в C# не
используются (исключение — legacy-миграция
[VacancyRepository.cs:208-215](../src/AiRecruiter/Storage/VacancyRepository.cs#L208-L215)).

## Схема БД

```mermaid
erDiagram
    vacancies {
        TEXT link PK
        TEXT employer_id
        TEXT title
        TEXT company
        TEXT salary
        INTEGER score
        TEXT status NOT NULL
        TEXT first_seen NOT NULL
        TEXT analyzed_at
        TEXT fail_reason
        TEXT comment
        TEXT cover_letter
        TEXT tech_stack
        TEXT experience
        TEXT employment
        TEXT work_format
        TEXT published_at
        TEXT description
        INTEGER attempts
    }
    llm_calls {
        INTEGER id PK
        TEXT link
        INTEGER attempt_no
        INTEGER call_no
        TEXT purpose
        TEXT prompt_version
        TEXT candidate_hash
        TEXT request_model
        TEXT response_model
        TEXT prompt_text
        TEXT raw_response
        INTEGER prompt_tokens
        INTEGER completion_tokens
        INTEGER total_tokens
        INTEGER http_attempts
        TEXT main_text_source
        TEXT created_at
    }
    prompt_versions {
        TEXT version PK
        TEXT kind
        TEXT system_prompt
        TEXT created_at
    }
    candidate_profiles {
        TEXT hash PK
        TEXT text
        TEXT created_at
    }
```

Схема создаётся —
[VacancyRepository.cs:139-166](../src/AiRecruiter/Storage/VacancyRepository.cs#L139-L166),
отсутствующие колонки добавляются миграцией —
[VacancyRepository.cs:172-203](../src/AiRecruiter/Storage/VacancyRepository.cs#L172-L203);
sweep `analysis_failed` с `attempts >= 3` → `analysis_abandoned` выполняется
после миграции в той же транзакции —
[VacancyRepository.cs:217-231](../src/AiRecruiter/Storage/VacancyRepository.cs#L217-L231).

Журнал вызовов GigaChat: `llm_calls` — один логический вызов на строку,
`prompt_versions` — версии system-промпта, `candidate_profiles` — сводные
тексты кандидата по hash. Таблицы и индексы `idx_llm_calls_link`,
`idx_llm_calls_created_at`, `idx_vacancies(status, analyzed_at)` создаются в
той же транзакции `Initialize` через `CREATE ... IF NOT EXISTS` —
[VacancyRepository.cs:233-271](../src/AiRecruiter/Storage/VacancyRepository.cs#L233-L271).
Ключ `UNIQUE(link, purpose, attempt_no, call_no)` защищает от дублей
логического вызова; foreign key между таблицами нет: `link`, `prompt_version`
и `candidate_hash` — текстовые ссылки.

Запись журнала — единственная точка в репозитории. Для `analysis` и иных
`purpose` `SaveLlmCall` вычисляет журнальный `attempt_no` как
`MAX(attempt_no)+1` по `(link, purpose)` (ADR-0014, вариант B:
`vacancies.attempts` не читается и не меняется); для `repair` номер попытки
анализа обязателен и передаётся явно — repair переиспользует номер попытки
своего анализа, join анализ↔repair по `(link, attempt_no)` держится, а
отсутствие номера даёт `ArgumentException` (независимого `MAX+1` по
`purpose = repair` нет). `SaveLlmCall` обрезает `raw_response` до 65 536
байт UTF-8 без разрыва символа и вставляет строку в одной транзакции —
[VacancyRepository.cs:562-613](../src/AiRecruiter/Storage/VacancyRepository.cs#L562-L613),
обрезка —
[VacancyRepository.cs:701-721](../src/AiRecruiter/Storage/VacancyRepository.cs#L701-L721).
`SavePromptVersion` и `SaveCandidateProfile` пишут через `INSERT OR IGNORE` —
[VacancyRepository.cs:634-652](../src/AiRecruiter/Storage/VacancyRepository.cs#L634-L652),
[VacancyRepository.cs:659-676](../src/AiRecruiter/Storage/VacancyRepository.cs#L659-L676).
Счётчик попыток —
[VacancyRepository.cs:622-627](../src/AiRecruiter/Storage/VacancyRepository.cs#L622-L627).

Анализатор после каждого логического вызова формирует результат вызова
`GigaChatCallResult` —
[GigaChatCallResult.cs](../src/AiRecruiter/Models/GigaChatCallResult.cs):
содержимое ответа, `request_model` / `response_model`, токены `usage`
(отсутствие — NULL, не ошибку), `http_attempts` (только POST
/chat/completions, 1..3, запрос токена не входит), `purpose`, `call_no`,
`prompt_text`, `main_text_source`, признак успеха; версия промпта и hash
сводки — `sha256-<16 hex>` —
[JournalHashes.cs](../src/AiRecruiter/Storage/JournalHashes.cs). Политика
`raw_response` (неудачный вызов, `purpose = repair`, `attempt_no > 1`) —
метод `JournalRawResponse`.

Запись в журнал — sink `LlmCallJournal` в `Program`: колбэк передаётся в
`AnalyzeVacancyAsync` —
[Program.cs:347-349](../src/AiRecruiter/Program.cs#L347-L349) — и на каждый
результат вызова sink пишет строку `llm_calls` сразу после логического
вызова (метод `Record` —
[Program.cs:726-776](../src/AiRecruiter/Program.cs#L726-L776)); строка есть
и при сетевой остановке прогона, потому что анализатор фиксирует результат
до выброса исключения, включая `HttpRequestException` POST и сбой OAuth
после уже сделанного POST. Номер попытки: у анализа — `MAX(attempt_no)+1` по
`(link, purpose = analysis)`; repair переиспользует номер попытки своего
анализа — sink помнит его по записанной строке анализа; при неудаче записи
analysis контекст текущей попытки инвалидируется и repair-строка не пишется
вовсе, иначе старое значение или `MAX+1` без строки analysis дали бы чужую
попытку. Версия промпта и hash сводки разрешаются справочными строками:
`prompt_versions` — версия по тексту system-промпта (анализ — статический
промпт рубрики, repair — статическая инструкция ремонта), для иных `purpose`
версии пока не заводятся; `candidate_profiles` — полный текст сводки по
hash; вставка `INSERT OR IGNORE` —
[Program.cs:809-827](../src/AiRecruiter/Program.cs#L809-L827). Ошибка записи
журнала не меняет исход анализа: строка не создаётся, причина пишется в лог
приложения без `prompt_text` и содержимого ответов. Суммы токенов за прогон
sink копит по записанным вызовам; NULL в токен-колонках суммы не меняет;
строка `[ИТОГ]` печатает их одной строкой —
[Program.cs:592-598](../src/AiRecruiter/Program.cs#L592-L598),
вызов — [Program.cs:479-483](../src/AiRecruiter/Program.cs#L479-L483).

## Поля

| Поле | Тип | Смысл | Источник в коде |
|---|---|---|---|
| `employer_id` | TEXT NULL | идентификатор работодателя | из ссылки компании — [HhParser.cs:391](../src/AiRecruiter/Parsers/HhParser.cs#L391), извлечение — [HhParser.cs:1576-1603](../src/AiRecruiter/Parsers/HhParser.cs#L1576-L1603) |
| `score` | INTEGER NULL | оценка GigaChat 1..10 | [JobAnalyzer.cs:1160](../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L1160) |
| `first_seen` | TEXT NOT NULL | время первой записи в БД | [Program.cs:314](../src/AiRecruiter/Program.cs#L314) |
| `analyzed_at` | TEXT NULL | время анализа или отправки | [Program.cs:550](../src/AiRecruiter/Program.cs#L550), [VacancyRepository.cs:437-443](../src/AiRecruiter/Storage/VacancyRepository.cs#L437-L443) |
| `tech_stack` | TEXT NULL | стек из описания вакансии | [HhParser.cs:686](../src/AiRecruiter/Parsers/HhParser.cs#L686) |
| `experience` | TEXT NULL | опыт по белому списку | [HhParser.cs:393-443](../src/AiRecruiter/Parsers/HhParser.cs#L393-L443) |
| `employment` | TEXT NULL | тип занятости | [HhParser.cs:501-526](../src/AiRecruiter/Parsers/HhParser.cs#L501-L526) |
| `work_format` | TEXT NULL | формат работы | [HhParser.cs:445-471](../src/AiRecruiter/Parsers/HhParser.cs#L445-L471) |
| `published_at` | TEXT NULL | дата публикации | [HhParser.cs:590](../src/AiRecruiter/Parsers/HhParser.cs#L590) |
| `attempts` | INTEGER NOT NULL DEFAULT 0 | число неудачных попыток анализа; растёт только в `SaveAnalysis` одной транзакцией с результатом — [VacancyRepository.cs:352-432](../src/AiRecruiter/Storage/VacancyRepository.cs#L352-L432); `Upsert` и `SetStatus` не меняют; после 3 неудач — `analysis_abandoned` (лимит 3, константа — [VacancyRepository.cs:123](../src/AiRecruiter/Storage/VacancyRepository.cs#L123)) |
| `description` | TEXT NULL | полное описание, только для `analysis_failed` / `analysis_abandoned`; при успехе очищается | [Program.cs:365](../src/AiRecruiter/Program.cs#L365) — запись, [Program.cs:381](../src/AiRecruiter/Program.cs#L381), [Program.cs:397](../src/AiRecruiter/Program.cs#L397) — очистка; политика — [ADR-0012](adr/0012-full-description-prompt.md) |
| `fail_reason` | TEXT NULL | причина неудачи анализа, не длиннее 500 символов — [VacancyRepository.cs:120](../src/AiRecruiter/Storage/VacancyRepository.cs#L120) | `result.FailReason` — [JobAnalyzer.cs:28](../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L28), обрезка — [VacancyRepository.cs:354-357](../src/AiRecruiter/Storage/VacancyRepository.cs#L354-L357) |

### Поля журнала llm_calls

Все поля заполняются в `SaveLlmCall` —
[VacancyRepository.cs:562-613](../src/AiRecruiter/Storage/VacancyRepository.cs#L562-L613);
семантика полей — [ADR-0014](adr/0014-llm-calls-journal.md).

| Поле | Тип | Смысл |
|---|---|---|
| `id` | INTEGER PK | автоприращение |
| `link` | TEXT NOT NULL | ссылка на вакансию |
| `attempt_no` | INTEGER NOT NULL | номер попытки анализа: `analysis` — `MAX(attempt_no)+1` по `(link, purpose = analysis)`, вариант B — [VacancyRepository.cs:684-694](../src/AiRecruiter/Storage/VacancyRepository.cs#L684-L694); `repair` переиспользует номер попытки своего анализа — [VacancyRepository.cs:562-613](../src/AiRecruiter/Storage/VacancyRepository.cs#L562-L613); `vacancies.attempts` не читается |
| `call_no` | INTEGER NOT NULL | 1 — анализ, 2 — repair; для `letter` — 1 |
| `purpose` | TEXT NOT NULL | `analysis` / `repair` / `letter` — константы [VacancyRepository.cs:77-88](../src/AiRecruiter/Storage/VacancyRepository.cs#L77-L88) |
| `prompt_version` | TEXT NOT NULL | версия system-промпта, `sha256-<16 hex>` из `prompt_versions` |
| `candidate_hash` | TEXT NOT NULL | хэш `candidate_summary.md` из `candidate_profiles` |
| `request_model` | TEXT NOT NULL | модель запроса |
| `response_model` | TEXT NULL | модель из ответа |
| `prompt_text` | TEXT NULL | user-сообщение; только в БД, не в логах |
| `raw_response` | TEXT NULL | сырой ответ неудачных, брошенных и повторных вызовов; обрезается до 65 536 байт UTF-8 без разрыва символа — [VacancyRepository.cs:700-720](../src/AiRecruiter/Storage/VacancyRepository.cs#L700-L720) |
| `prompt_tokens` | INTEGER NULL | токены запроса |
| `completion_tokens` | INTEGER NULL | токены ответа |
| `total_tokens` | INTEGER NULL | всего токенов |
| `http_attempts` | INTEGER NOT NULL | число HTTP-запросов `POST /chat/completions` внутри логического вызова |
| `main_text_source` | TEXT NULL | `description` / `requirements`, только для `analysis` (ADR-0012) — константы [VacancyRepository.cs:103-112](../src/AiRecruiter/Storage/VacancyRepository.cs#L103-L112) |
| `created_at` | TEXT NOT NULL | время записи вызова |

Справочные таблицы: `prompt_versions` (`version` — `sha256-<16 hex>`, PK;
`kind` — `system` / `repair` / `letter`; `system_prompt`; `created_at`) и
`candidate_profiles` (`hash` — sha256 полного текста сводки, PK; `text`;
`created_at`). Обе пишутся через `INSERT OR IGNORE`: старые версии промпта не
перезаписываются, одна строка на hash сводки.

## Известные расхождения с решениями

- `GetPendingSendRetries` сортирует по `analyzed_at` с tie-break по `link` —
  [VacancyRepository.cs:516-549](../src/AiRecruiter/Storage/VacancyRepository.cs#L516-L549);
  порядок при равных метках детерминирован с 3.2a.
- `GetScoreDistribution` —
  [VacancyRepository.cs:459](../src/AiRecruiter/Storage/VacancyRepository.cs#L459)
  — вызывается только из тестов; гистограмма в итоговом отчёте считается в
  памяти — [Program.cs:293](../src/AiRecruiter/Program.cs#L293),
  [Program.cs:470](../src/AiRecruiter/Program.cs#L470); исправление —
  технический бэклог после 3.6 в [roadmap](roadmap.md).
- Контакты `Contacts:Fio/Tg/Phone/Email` проверяются на старте —
  [Program.cs:119-143](../src/AiRecruiter/Program.cs#L119-L143) — и в анализатор
  не передаются; письмо — [roadmap 3.3](roadmap.md)
  ([ADR-0011](adr/0011-contacts-in-cover-letter.md)).

## Правило обновления

- При изменении потока, схемы БД, статусов или модулей обновить этот документ в
  том же коммите и перепроверить все ссылки на строки.
- Новое архитектурное решение — новый ADR в [docs/adr/](adr/).
- Обязательное правило и чеклист перед коммитом — в разделе
  [«Документация»](../AGENTS.md#документация) файла [AGENTS.md](../AGENTS.md).
