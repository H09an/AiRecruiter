# QA — этап 3.2a

## 3.2a-E1-S1-T2 — Таблицы, индексы и запись журнала

**Вердикт: PASS.** T2 DoD и заданные acceptance-пункты пройдены.

**Профиль:** risky.

**Загружены:** `qa-verification`, `dotnet-acceptance` — целевые и общие проверки ниже.

**Preflight:** `git rev-parse --short HEAD` → `44ea58d`; `git status --short` показал изменения T2 в `VacancyRepository.cs`, документах и новый `LlmJournalTests.cs`. Других изменённых тестов нет.

### Команды и результаты

| Команда | Фактический результат |
|---|---|
| `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | **PASS**, exit 0; предупреждений 0, ошибок 0. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | **PASS**, exit 0; 159 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo --filter FullyQualifiedName~LlmJournalTests` | **PASS**, exit 0; 13 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo --filter FullyQualifiedName~GetPendingSendRetries_ReturnsSendableRecordsWithTechStack` | **PASS**, exit 0; 1 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | **PASS**, exit 0; вывода нет. |
| `bash scripts/check-docs.sh` | **PASS**, exit 0; вывода и WARNING нет. |
| `dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release --no-build -- --parse-samples tests/Fixtures` | **PASS**, exit 0; 9 фикстур обработаны, исключений нет. |
| `dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release --no-build -- --parse-samples samples` | **НЕ ПРОВЕРЕНО**: каталог существует, его локальные файлы защищены от чтения; команда не запускалась. |
| `dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release --no-build -- --replay-failed failed_responses` | **НЕ ПРОВЕРЕНО**: каталог существует, его локальные файлы защищены от чтения; команда не запускалась. |

### Целевые проверки T2

- **PASS** — схема с нуля, 17 колонок `llm_calls`, таблицы и индексы по `link`, `created_at` и `(status, analyzed_at)`: [тесты схемы и индексов](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L110-L153), [DDL](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L233-L271).
- **PASS** — `UNIQUE(link, purpose, attempt_no, call_no)` отклоняет конфликт; `letter(1,1)` не конфликтует с `analysis(1,1)`: [тесты уникальности](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L204-L236).
- **PASS** — UTF-8 обрезка до лимита без разрыва кириллицы и четырёхбайтового emoji; граничный размер и `NULL` проверены: [тесты raw_response](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L298-L332).
- **PASS** — `prompt_versions` и `candidate_profiles` сохраняют первую запись через `INSERT OR IGNORE`; одна запись на hash: [тесты справочников](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L335-L367), [методы записи](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L634-L676).
- **PASS** — повторный `Initialize` сохраняет схему и данные; миграция legacy-БД не теряет строки: [тесты идемпотентности и миграции](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L369-L452).
- **PASS** — `attempt_no = MAX+1` считается независимо по `(link, purpose)`; `vacancies.attempts` не читается и не меняется: [тесты счётчика и repair-контракта](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L238-L295), [реализация записи](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L540-L606), [SQL MAX по `(link, purpose)`](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L662-L672).
- **PASS** — в исходниках обнаружена одна точка `INSERT INTO llm_calls`: [SaveLlmCall](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L540-L591).
- **PASS** — отклонение по `GetPendingSendRetries` не ломает регрессию: `ORDER BY analyzed_at, link` сохранён в [запросе](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L494-L511), существующий тест прошёл. Файл существующего теста не менялся; добавлен только новый `LlmJournalTests.cs`.

**Баги:** нет.

**Blocking:** нет для T2. Непроверенные локальные `samples/` и `failed_responses/` не считаются PASS и не блокируют эту задачу схемы и хранилища.

## 3.2a-E1-S2-T1 (T3) — `GigaChatCallResult`, токены и метаданные

**Вердикт: PASS.** Целевые проверки T3 и обязательный replay пройдены.

**Профиль:** risky.

**Загружены:** `qa-verification`, `dotnet-acceptance`.

**Preflight:** `git rev-parse --short HEAD` → `44ea58d`. В дереве были изменения
T2 и T3, перечисленные в журнале кодера; тесты существующего
`JobAnalyzerDtoTests.cs` не изменены.

### Команды и результаты

| Команда | Фактический результат |
|---|---|
| `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | **PASS**, exit 0; предупреждений 0, ошибок 0. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo --filter FullyQualifiedName~JobAnalyzerCallTests` | **PASS**, exit 0; 24 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo --filter FullyQualifiedName~JobAnalyzerDtoTests` | **PASS**, exit 0; 33 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | **PASS**, exit 0; 183 пройдено, 0 не пройдено, 0 пропущено (159 + 24). |
| `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | **PASS**, exit 0; вывода нет. |
| `bash scripts/check-docs.sh "" docs/work/3.2a/qa.md` | **PASS**, exit 0; WARNING нет. |
| `dotnet run --project src/AiRecruiter -c Release -- --parse-samples tests/Fixtures` | **PASS**, exit 0; 9 фикстур, исключений нет. Базовое число 6 в скилле устарело; прежний QA T2 также сообщает 9. |
| `dotnet run --project src/AiRecruiter -c Release -- --replay-failed failed_responses` | **PASS**, exit 0; агрегат stdout: 4 записи, OK=4, FAIL=0, scores=8,8,4,7. Имена файлов и содержимое не сохранялись в отчёт. |

`samples/` существует; отдельный запуск на нём не выполнялся, так как он не
входит в критерии этой задачи. Содержимое файлов не читалось.

### Целевые проверки T3

- **PASS** — `usage` и `model` при наличии читаются; отсутствие usage,
  отдельных token-полей или model даёт `NULL`, без ошибки:
  [JobAnalyzerCallTests](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L55-L114).
- **PASS** — версии system/repair prompt и хэш сводки стабильны, формат
  `sha256-<16 hex>`; одинаковый hash передаётся analysis и repair:
  [тесты хэшей](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L166-L216),
  [JournalHashes](../../../src/AiRecruiter/Storage/JournalHashes.cs#L13-L22).
- **PASS** — `main_text_source`: описание длиной 6000, 6001 с секциями и
  без секций, пустое описание с секциями; repair получает `NULL`:
  [тесты источника текста](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L220-L271),
  [repair](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L1117-L1147).
- **PASS** — политика `raw_response`: неудача, repair, повторная попытка и
  пустое содержимое покрыты тестами:
  [тесты raw_response](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L285-L329).
- **PASS по проверке кода** — `HttpAttempts` увеличивается непосредственно
  перед `POST /chat/completions`; предел — 3; вызов токена расположен вне
  счётчика. Сетевые повторы намеренно не запускались:
  [CallGigaChatAsync](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L597-L616),
  [обработка повторов и сетевых статусов](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L731-L774).
- **PASS** — совместимость `BuildUserPrompt` / `AnalyzeVacancyAsync`:
  33 `JobAnalyzerDtoTests` прошли, существующий файл тестов не менялся;
  [перегрузки анализатора](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L234-L237).
- Тесты не обращались к сети и не вызывали GigaChat; проверка HTTP-счётчика
  выполнена чтением кода, не сетевым тестом.

**Баг-репорты:** нет, дефектов кода не выявлено.

### P2-находки

1. Скилл `dotnet-acceptance` содержит устаревшее ожидание 6 фикстур;
   фактически `tests/Fixtures` содержит 9, парсер завершился с exit 0 без
   исключений.
2. Уточнить приватность локальных входов для CLI-проверок: запуск через shell
   допустим, если в артефакт попадают только агрегированные счётчики/статусы;
   содержимое и идентификаторы файлов не выводить.

**Blocking:** нет. **Next:** передать `qa.md` оркестратору.

## 3.2a-E1-S2-T2 (T4) — Запись на всех путях, attempt_no и сумма токенов

**Вердикт: PASS** по функциональным критериям T4.

**Профиль:** risky.

**Загружены:** `qa-verification`, `dotnet-acceptance` — целевые проверки и
общая приёмка ниже.

**Preflight:** `git rev-parse --short HEAD` → `44ea58d`. В рабочем дереве
находились ожидающие изменения этапа T2–T4; из тестов Git показывал только
новые файлы `JobAnalyzerCallTests.cs`, `LlmJournalTests.cs` и
`LlmJournalFlowTests.cs` (`git diff -- tests` пуст). Два файла T2/T3 были
untracked уже на preflight, поэтому сравнить их содержимое с версией до T4
через Git независимо нельзя: неизменность содержимого T2/T3 — **не проверено**
по этой причине. T4 добавил отдельный `LlmJournalFlowTests.cs`; тесты не
обращаются к сети и используют синтетические данные.

### Команды и результаты

| Команда | Фактический результат |
|---|---|
| `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | **PASS**, exit 0; предупреждений 0, ошибок 0. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo --filter FullyQualifiedName~LlmJournalFlowTests` | **PASS**, exit 0; 11 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | **PASS**, exit 0; 194 пройдено, 0 не пройдено, 0 пропущено (включая 11 `LlmJournalFlowTests`). |
| `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | **PASS**, exit 0; изменений форматирования нет. |
| `bash scripts/check-docs.sh` | **PASS**, exit 0; WARNING нет. |
| `dotnet run --project src/AiRecruiter -c Release --no-build -- --parse-samples tests/Fixtures` | **PASS**, exit 0; обработано 9 фикстур, исключений нет. Число фикстур справочное, не гейт; вывод ограничен агрегатом. |
| `dotnet run --project src/AiRecruiter -c Release -- --replay-failed failed_responses` | **PASS**, exit 0; агрегат stdout: 4 записи, OK=4, FAIL=0, scores=8,8,4,7. Имена файлов и содержимое в отчёт не включены; файлы инструментом не читались. |
| `--parse-samples samples` | **НЕ ПРОВЕРЕНО**: команда не входит в приёмку T4 и не запускалась; наличие/содержимое каталога не использовалось для вывода PASS. |

### Целевые проверки T4

- **PASS** — sink пишет успешный вызов в отдельную временную БД без сети;
  проверены `link`, `purpose`, `attempt_no`, `call_no`, версии промпта,
  candidate hash, токены и сумма: [тест успешной записи](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L177-L226).
- **PASS** — невалидный анализ и repair записаны двумя строками, repair имеет
  `call_no = 2`; код анализатора вызывает callback для провала валидации и
  передаёт его repair-вызову: [тест sink](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L231-L262),
  [callback после валидации](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L311-L319),
  [callback repair](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L1117-L1141).
- **PASS** — строка неуспешного вызова записывается sink; тест подаёт
  синтетический сетевой результат в sink, а проверка кода подтверждает
  callback до выброса исключения и его проводку из `Program`. Внешний сетевой
  вызов намеренно не выполнялся: [тест sink](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L303-L334),
  [перехват сетевого исключения POST](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L679-L685),
  [повторный OAuth после POST](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L627-L633),
  [обработка сетевых статусов](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L731-L774),
  [проводка sink](../../../src/AiRecruiter/Program.cs#L347-L349).
- **PASS** — уникальность без дублей и повторный запуск после сетевой
  остановки сохраняют вызовы с новым номером по варианту B:
  [уникальность](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L486-L521),
  [повторный запуск](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L526-L564).
- **PASS** — успешный анализ без необходимости repair, за которым следует
  анализ с repair, сохраняет общий `attempt_no = 2`; join анализ↔repair
  возвращает пару. Явный номер для repair используется, повторная вставка
  отклоняется UNIQUE-гардом: [крайний случай и join](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L566-L624),
  [явный номер и UNIQUE](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L626-L649),
  [передача номера sink→repository](../../../src/AiRecruiter/Program.cs#L713-L730),
  [SaveLlmCall](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L540-L591).
- **PASS** — при отсутствии описания анализатор завершает работу до вызова,
  строки журнала и справочные строки не создаются:
  [тест](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L654-L678),
  [ранний выход](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L247-L258).
- **PASS** — NULL токены не ломают сумму; вызов токенов учитывается только
  после записи строки, итоговая `[ИТОГ]` проверена как одна строка:
  [сумма и NULL](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L468-L481),
  [формат `[ИТОГ]`](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L683-L703),
  [вывод суммы](../../../src/AiRecruiter/Program.cs#L476-L480),
  [формат строки](../../../src/AiRecruiter/Program.cs#L584-L595).
- **PASS по коду** — ошибка записи sink не маскирует результат анализа:
  `Record` ловит исключение и пишет диагностическую строку без prompt/ответа;
  отказ БД отдельным тестом не моделировался:
  [обработка ошибки sink](../../../src/AiRecruiter/Program.cs#L698-L748).
- **НЕ ПРОВЕРЕНО** — неизменность содержимого тестов T2/T3 нельзя доказать
  обычным `git diff`, так как эти тестовые файлы не отслеживаются Git в
  текущем рабочем дереве. `git diff -- tests` пуст; новых правок
  отслеживаемых тестов нет.

**Баг-репорты:** дефектов кода T4 не выявлено.

### P2-находки

1. Кодер сообщил, что в рамках T4 обновлял якоря `VacancyRepository.cs` в
   этом tester-owned `qa.md`: [отчёт кодера](coder.md#L358-L364). Это cross-write
   нарушает правило одного писателя — `qa.md` пишет tester
   ([docs/process.md](../../process.md#L107-L109)). Якоря перепроверены;
   ссылка T2 на `MAX(attempt_no)` дополнена прямой ссылкой на SQL helper.
   Минимальная мера: правки журнала передавать tester-у, не редактировать его
   напрямую. Находка процессная, не блокирует функциональные критерии T4.

**Blocking:** нет по функциональным критериям; неизменность T2/T3 тестов
нельзя независимо подтвердить из-за отсутствия Git-базиса для untracked-файлов.
**Next:** оркестратору сверить состояние T2/T3 тестов с исходной версией перед
закрытием шага; учесть P2 cross-write.

## Шаг 7 — полная приёмка

**ID:** `3.2a-E1-S3-T1` (полная независимая приёмка шага 7).
**Вердикт: PASS.** Функциональные проверки, документы и покрытие крайних
случаев DoD пройдены. Ретроактивное red→green для T2–T4 не требуется:
задачи начаты до принятия TDD-правила.

**Загружены:** `qa-verification`, `dotnet-acceptance`.

**Preflight:** `git rev-parse --short HEAD` → `e1dab70`. В рабочем дереве —
ожидающие изменения кода и документов шагов T2–T5. `git diff -- tests` и
`git diff --cached -- tests` пусты; три целевых тестовых файла новые и
untracked. Существующие tracked-тесты не изменены. Git commit/tag/push не
выполнялись.

### Полная приёмка: команды и фактический результат

| Команда | Фактический результат |
|---|---|
| `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | **PASS**, exit 0; предупреждений 0, ошибок 0. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | **PASS**, exit 0; 194 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | **PASS**, exit 0; изменений форматирования нет. |
| `bash scripts/check-docs.sh` | **PASS**, exit 0; WARNING нет. |
| `dotnet run --project src/AiRecruiter -c Release -- --parse-samples tests/Fixtures` | **PASS**, exit 0; 9 фикстур, исключений нет. Вывод ограничен агрегатом, данные фикстур не сохранялись. |
| `dotnet run --project src/AiRecruiter -c Release -- --replay-failed failed_responses` | **PASS**, exit 0; OK=4, FAIL=0, scores=8,8,4,7. Имена файлов и содержимое не выводились и в артефакт не записаны. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo --filter FullyQualifiedName~LlmJournalTests` | **PASS**, exit 0; 13 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo --filter FullyQualifiedName~JobAnalyzerCallTests` | **PASS**, exit 0; 24 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo --filter FullyQualifiedName~LlmJournalFlowTests` | **PASS**, exit 0; 11 пройдено, 0 не пройдено, 0 пропущено. |

Всего целевых тестов: 48; полный прогон — 194, 0/0. Парсер на локальном
`samples/` — **не проверено**: содержимое не читалось, отдельная проверка не
входит в гейт шага. Сеть и GigaChat не вызывались.

### DoD и тесты risky-профиля

| Пункт DoD roadmap 570–574 | Результат и улика |
|---|---|
| `llm_calls` на каждый логический вызов | **PASS** — записи на успехе, ошибке валидации, repair и сетевой остановке; отсутствие описания не создаёт вызов: [успех](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L177-L226), [сетевые пути](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L339-L402), [путь без описания](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L654-L678). |
| `attempt_no`, `call_no`, `http_attempts` | **PASS** — repair использует номер попытки анализа, join и повтор после сетевой остановки покрыты; HTTP-счётчик сверён по коду: он инкрементируется перед POST `/chat/completions`, токен-запрос не считается. [Flow tests](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L526-L624), [POST и обработка сетевых статусов](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L662-L685), [повторы по статусам](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L731-L774). Сетевые запросы не запускались. |
| `purpose` заполнен | **PASS** — тесты проверяют `analysis` и `repair`, включая `call_no`: [flow tests](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L231-L262). |
| `raw_response`: условия записи и лимит 64 КБ | **PASS** — политика по успеху/ошибке/repair/повтору и `NULL`: [call tests](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L287-L331); UTF-8 лимит, кириллица, emoji и граница в хранилище: [journal tests](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L298-L332). |
| `prompt_versions`: hash, `kind`, старые версии неизменны | **PASS** — хэши и варианты system/repair проверены: [call tests](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L166-L188); `INSERT OR IGNORE` — [flow tests](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L279-L293), [journal tests](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L335-L347). |
| `candidate_profiles`: одна строка на hash | **PASS** — первая запись сохраняется, повтор не перезаписывает данные: [journal tests](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L350-L367), [flow tests](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L202-L220). |

Покрытие крайних случаев risky-профиля **PASS**:

- **`LlmJournalTests` (13):** UNIQUE конфликт и отличие `letter(1,1)` от
  `analysis(1,1)` — [уникальность](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L204-L236);
  `raw_response` до 65 536 байт UTF-8, кириллица и emoji без разрыва —
  [обрезка](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L298-L318);
  `INSERT OR IGNORE` для версии и профиля —
  [версии](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L335-L347),
  [hash профиля](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L350-L367);
  повторный `Initialize` и legacy-БД —
  [миграция](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L369-L452);
  `MAX(attempt_no)+1` независимо от `vacancies.attempts` —
  [счётчик](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L238-L254),
  [repair без номера](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L256-L267),
  [неизменность vacancies.attempts](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L269-L295).
- **`JobAnalyzerCallTests` (24):** `usage`/`model` есть, отсутствуют или
  частичные — [разбор ответа](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L55-L114);
  формат hash `sha256-<16 hex>` —
  [хэши](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L166-L216);
  `main_text_source` на 6000/6001, с секциями и без, пустое описание —
  [источник текста](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L220-L271);
  политика `raw_response` —
   [политика](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L287-L331).
  `http_attempts` 1..3 проверен по коду: счётчик растёт перед каждым POST,
  включая повторы, запрос токена не считается; сетевые запросы не запускались
  ([JobAnalyzer](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L597-L774)).
- **`LlmJournalFlowTests` (15):** успех и валидация+repair —
  [записи](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L177-L301);
  сетевая остановка и отсутствие описания —
  [сеть](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L303-L402),
  [без вызова](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L654-L678);
  сумма с NULL токенами —
  [сумма](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L468-L481);
  дубли и повторный прогон варианта B —
  [дубли](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L486-L521),
  [повтор](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L526-L564);
  join анализ↔repair после успешной попытки без repair —
  [регрессия T4](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L566-L624).

**TDD scope:** по уточнению оркестратора, TDD-правило принято в середине
шага 7, после старта T2–T4, и действует prospectively. Для T2–T4 проверено
обязательное покрытие краёв; ретроактивное red→green не требуется. Для фикса
`attempt_no` в T4 test-first соблюдён: тест на расхождение предшествовал
исправлению — [регресс-тест](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L566-L624),
[описание фикса](coder.md#L374-L386).

### Сверка документов шага

- **PASS — architecture:** ER-диаграмма содержит 4 таблицы (`vacancies` и
  три таблицы журнала); 17 полей `llm_calls` и их семантика согласуются с
  DDL и sink. Таблица модулей показывает запись через `LlmCallJournal` /
  `VacancyRepository`; поток sink и сумма токенов отражены в архитектуре.
  Устаревших утверждений «sink не подключён» и «usage не читается» поиск не
  нашёл. Проверено 97 ссылок с `#L` в architecture: существование файлов и
  диапазонов строк — 97 корректны, 0 нарушений; ключевые якоря проверены по
  содержимому кода. См. [architecture](../../architecture.md#L169-L295).
- **PASS — README:** указано «Всего 194 тестов», целевые три тестовых набора
  перечислены: [README](../../../README.md#L209-L237).
- **PASS — roadmap:** шаг 7 имеет статус `done`; DoD 570–574 отмечен `[x]`.
  Фактические основания приведены в таблице выше и в целевых тестах:
  [порядок работ](../../roadmap.md#L510-L520),
  [DoD](../../roadmap.md#L570-L574).
- **PASS — CHANGELOG:** записи шага 7 находятся в `[Unreleased]` → `Добавлено`,
  без метки «Документация:»; дублирующих записей шага не обнаружено:
  [CHANGELOG](../../../CHANGELOG.md#L7-L47).
- **PASS — ADR/решения:** ADR-0014 содержит 60 строк и разделы
  `Статус`, `Дата`, `Контекст`, `Решение`, `Последствия`; указатель есть в
  [decisions](../../decisions.md#L24-L29). Запись о разовом git-исключении и
  e1dab70 присутствует: [decisions](../../decisions.md#L76-L89).
  [ADR-0014](../../adr/0014-llm-calls-journal.md).

### Баги и P2-находки

**Баги кода:** нет.

**P2-01 — правило TDD не задаёт временную границу применимости**

- **Задача:** уточнение процесса для risky-задач.
- **Шаг воспроизведения:** прочитать формулировку TDD в
  [process.md](../../process.md#L50-L59) и запись принятия в
  [decisions.md](../../decisions.md#L81-L85).
- **Ожидание:** явно указано, что правило применяется к задачам, начатым
  после принятия.
- **Факт:** дата принятия — 2026-11-27, но в текущей формулировке нет явного
  scope «задачи, начатые после принятия».
- **Минимальный фикс:** владельцу документа добавить эту границу в каноничную
  формулировку правила и синхронизировать указатель в журнале решений.

**Blocking:** нет. P2-01 не блокирует шаг 7.
**Next:** оркестратору передать P2-01 владельцу процесса; шаг 7 закрыт PASS.

## Фикс ревью шага 7 — перепроверка B1/S1/S2/S3/N1

**ID:** `3.2a-E1`, шаг 7.
**Вердикт: PASS** по фиксу и регрессиям. QA-owned якоря перепроверены по
фактическим диапазонам кода и тестов.

**Загружены:** `qa-verification`, `dotnet-acceptance`.

**Preflight:** HEAD `e1dab70`; рабочее дерево содержит изменения кода,
тестов и документов незакрытого шага 7. Чужие журналы не менялись.

### Команды и фактический результат

| Команда | Фактический результат |
|---|---|
| `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | **PASS**, exit 0; предупреждений 0, ошибок 0. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | **PASS**, exit 0; 198 пройдено, 0 не пройдено, 0 пропущено. |
| Выборочный прогон пяти тестов B1×2, S1, S2 и N1 (точная команда ниже) | **PASS**, exit 0; 5 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | **PASS**, exit 0; вывода нет. |
| `bash scripts/check-docs.sh "" docs/work/3.2a/qa.md` | Первый запуск до обновления якорей: exit 0, 3 WARNING. Повтор после обновления: **PASS**, exit 0; 0 WARNING. |
| `bash scripts/check-docs.sh` | Первый запуск: exit 0, 4 WARNING (3 в `qa.md`, 1 в `review.md`). Финальный запуск: **PASS**, exit 0; 0 WARNING после независимых правок якорей их владельцами. `review.md` тестировщик не редактировал. |
| `dotnet run --project src/AiRecruiter -c Release --no-build -- --parse-samples tests/Fixtures` | **PASS**, exit 0; 9 фикстур, 0 строк исключений. Вывод парсинга не сохранялся. |
| `dotnet run --project src/AiRecruiter -c Release -- --replay-failed failed_responses` | **PASS**, exit 0; агрегат: 4 OK, 0 FAIL, scores=8,8,4,7. Имена файлов и содержимое не выводились и не сохранялись. |

Целевой регрессионный прогон:

```sh
dotnet test AiRecruiter.slnx -c Release --no-build --nologo --filter 'FullyQualifiedName~Record_ChatPostNetworkFailure_WritesRowBeforeRunStop|FullyQualifiedName~Record_OAuthFailureAfterUnauthorizedRetry_WritesRowBeforeRunStop|FullyQualifiedName~SaveLlmCall_RepairWithoutAttemptNo_RejectedWithClearError|FullyQualifiedName~Record_AnalysisWriteFailure_RepairNotWrittenWithStaleAttempt|FullyQualifiedName~CallRecord_SameCandidateHash_KeepsPurposeAndCallNo'
```

`failed_responses/` существует; запуск replay проверен. `samples/` существует,
но его содержимое не читалось и `--parse-samples samples` не запускался:
для приёмки использованы синтетические `tests/Fixtures` (9). Сеть и GigaChat
не вызывались.

### Фикс ревью и регрессии

- **PASS B1** — два offline-теста на сбой chat POST и сбой повторного OAuth
  после 401 прошли. Код: фиксация POST
  [JobAnalyzer.cs:679-685](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L679-L685),
  повторный OAuth
  [JobAnalyzer.cs:627-633](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L627-L633),
  обработка HTTP-статусов
  [JobAnalyzer.cs:731-774](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L731-L774);
  тесты
  [LlmJournalFlowTests.cs:339-402](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L339-L402).
- **PASS S1** — repair без явного `attemptNo` отклоняется; тест
  [LlmJournalTests.cs:256-267](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L256-L267).
- **PASS S2** — при провале записи analysis repair не получает старый номер;
  тест
  [LlmJournalFlowTests.cs:407-463](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L407-L463).
- **PASS N1** — переименованный тест записи результата прошёл:
  [JobAnalyzerCallTests.cs:201-218](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L201-L218).
- **PASS S3** — прогресс согласован: шаг 7/коммит 7 сделан, следующий —
  коммит 8, шаги 8–9 не начаты
  ([roadmap.md:152-158](../../roadmap.md#L152-L158)).
- Четыре TDD-регрессии B1×2/S1/S2 записаны кодером как red до фикса и
  green после него ([coder.md:699-710](coder.md#L699-L710)); их зелёный
  прогон независимо повторён здесь. Красная фаза в этой перепроверке не
  воспроизводилась, поскольку откат кода/тестов запрещён.
- Ранний выход при отсутствии описания: **PASS**, актуальный диапазон
  [JobAnalyzer.cs:247-258](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L247-L258);
  flow-проверки analysis/repair:
  [LlmJournalFlowTests.cs:177-262](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L177-L262).

**Баг-репорты:** дефектов в проверяемом фиксе не выявлено.

**Blocking:** нет.
**Next:** оркестратору — продолжить закрытие шага 7 по артефактам; `review.md`
обновлён reviewer-ом и не редактировался тестировщиком.

## chore — real-data результат владельца (DoD 3.2a)

**Вердикт: PASS** по карточке и обязательной
приёмке.

**Профиль:** trivial. HEAD на preflight: `9e7ff09`; в дереве были изменения
coder в `docs/roadmap.md`, `CHANGELOG.md` и `coder.md`.

### Проверки владельца

Проверено владельцем вне агентной сессии 2026-12-01 на HEAD
`9e7ff09`:

- **PASS** — команда владельца:
  ```sh
  dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release \
    --no-build -- --parse-samples samples
  ```
  Результат: 6 образцов, исключений нет. Предупреждения о ненайденных
  секциях: Responsibilities — 2 образца, KeySkills — 2,
  Conditions — 1. Владелец подтвердил, что секции отсутствуют на
  страницах, значения полей корректны; критерий `dotnet-acceptance`
  соблюдён.
- **PASS** — команда владельца:
  ```sh
  dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release \
    --no-build -- --replay-failed failed_responses
  ```
  Результат: 4 ответа OK, оценки 8, 8, 4, 7; FAIL нет — точное совпадение
  с критерием.

Агент эти команды не запускал; каталоги `samples/` и
`failed_responses/` не читал и не создавал. Результат записан агрегатами,
без значений полей, имён файлов и ссылок на вакансии. Пункт владельца
DoD 3.2a отмечен coder в `docs/roadmap.md` в этом же наборе правок.

### Полная приёмка: команды и фактический результат

- **PASS** — команда сборки:
  ```sh
  dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental \
    -p:TreatWarningsAsErrors=true
  ```
  Результат: exit 0; предупреждений 0, ошибок 0.
- **PASS** — `dotnet test AiRecruiter.slnx -c Release --no-build --nologo`:
  exit 0; 198 пройдено, 0 не пройдено, 0 пропущено (194 + 4 регрессии,
  добавленные coder в предшествующем фиксе).
- **PASS** — `dotnet format AiRecruiter.slnx --verify-no-changes
  --no-restore`: exit 0; вывода нет.
- **PASS** — `bash scripts/check-docs.sh`: exit 0; вывода и WARNING нет.

`tests/Fixtures` не запускались: парсер, фикстуры и формат ответа
GigaChat не менялись. Тесты не обращаются к сети и не вызывают GigaChat.

### Границы и документы

- **PASS** — preflight diff: `docs/roadmap.md` изменён только в чекбоксе
  пункта владельца (строка 610); остальные пункты DoD и статусы этапов
  не менялись.
- **PASS** — `CHANGELOG.md`: одна запись «Документация:» в `[Unreleased]`
  → `Изменено`; дублирующей записи нет.
- **PASS** — кроме `qa.md`, изменены только `docs/roadmap.md`,
  `CHANGELOG.md` и журнал coder `docs/work/3.2a/coder.md`. Код, тесты,
  конфиги и скрипты не затронуты.
- **PASS** — `git diff --check` чист; новые ссылки и якоря не добавлены,
  существующие ссылки в изменённых строках не менялись. Новые строки
  отчёта укладываются в 80 символов.

**Баг-репорты:** нет; дефектов в проверяемой карточке не
выявлено.

**Q5 — baseline, задача 2 из 5–10:**

- wall-time по ролям: не передано / не измерено;
- раунды доработки: не передано / не измерено;
- повторы из-за лимитов: не передано / не измерено;
- PASS с первой попытки: да, по факту этого прогона.

**Blocking:** нет по карточке. Статус этапа 3.2a и остальные незакрытые
пункты DoD не менялись.
**Next:** оркестратору — принять артефакт и продолжить процесс
этапа.

### Загружены

- `qa-verification` — real-data результаты записаны как проверенные
  владельцем; агрегаты без PII; PASS/FAIL, баг-репорты и Q5 отражены.
- `dotnet-acceptance` — build 0/0, tests 198/0/0, format exit 0,
  check-docs без WARNING; real-data команды агентом не запускались;
  fixtures по условию не требовались.

### Правка якоря шага 7 — 2026-12-28

Якорь методов `SavePromptVersion` и `SaveCandidateProfile` обновлён
с `VacancyRepository.cs#L613-L655` на `#L634-L676` после сдвига
строк в шаге 8; содержание исторической секции не менялось.

## Шаг 8, приёмка (3.2a-E2)

**ID:** `3.2a-E2-S5-T1`.
**Вердикт: PASS.** Полный набор пройден; DoD шага 8 подтверждён.
**Загружены:** `qa-verification`, `dotnet-acceptance`.

### Preflight

- `git rev-parse --short HEAD` — `66d0cc5`, совпал с ожидаемым.
- `git status --short` — ожидаемые изменения S1–S5, без посторонних;
  моя правка — только этот `qa.md`. Чужие журналы не менялись.

### Полный набор: команды и фактический результат

| Команда | Фактический результат |
|---|---|
| `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | **PASS**, exit 0; предупреждений 0, ошибок 0. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | **PASS**, exit 0; 233 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | **PASS**, exit 0; вывода нет. |
| `bash scripts/check-docs.sh` | **PASS**, exit 0; вывода нет, 0 WARNING. |
| `bash scripts/check-docs.sh "" docs/work/3.2a/qa.md` | **PASS**, exit 0; вывода нет, 0 WARNING после добавления этой секции. |
| `git diff --check` | **PASS**, exit 0; замечаний о пробелах нет. |

Базовые 198 + 35 новых кейсов = 233: `TelegramMessageTests` — 14,
`TelegramNotifierSendTests` — 6, `TelegramSendFlowTests` — 12
(8 методов с Theory), новые тесты `VacancyRepositoryTests` — 3.

`--parse-samples tests/Fixtures` — **не запускалась**: парсер, фикстуры
и формат ответа GigaChat не менялись, по карточке не требуется.
`--parse-samples samples` и `--replay-failed failed_responses` —
**не проверено**: real-data-проверки этой задачей не требуются и
выполняются только владельцем вне агентной сессии. Каталоги не читались
и не создавались. Живых Telegram-отправок не было.

### DoD шага 8 — независимые проверки

- **PASS — сообщение:** [TelegramMessage.Build и тесты](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L31-L80),
  [TelegramMessageTests](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L27-L199).
  Порядок и подписи полей, fallback метки, пустые поля, HTML-экранирование,
  письмо в `blockquote expandable`, заглушка письма и замена литеральных
  `\n` покрыты.
- **PASS — лимит 4096:** [Split](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L91-L151),
  [тесты разбивки](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L201-L363).
  Проверены точный лимит, границы строк, сохранность текста, худший случай,
  одиночная длинная строка, суррогатная пара, несколько частей и пустые
  хвосты; обрезки нет.
- **PASS — транспорт:** [TelegramNotifier](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L65-L152),
  [тесты частей](../../../tests/AiRecruiter.Tests/TelegramNotifierSendTests.cs#L18-L120).
  Один `sendMessage` POST-путь (grep: 1), alert идёт одним сообщением с
  прежним флагом preview и не проходит через `Split`; пустой список даёт
  `false`, первый `false` останавливает отправку, исключения делегата
  пробрасываются. Проверка реального HTTP не выполнялась.
- **PASS — retry-хранилище:** [PendingSend и SELECT](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L490-L548),
  [добавленные проверки](../../../tests/AiRecruiter.Tests/VacancyRepositoryTests.cs#L635-L719).
  Record содержит 12 полей; SELECT читает четыре новые колонки;
  `WHERE` и `ORDER BY analyzed_at, link` сохранены. Схема БД не менялась
  (в diff DDL-операций нет).
- **PASS — единый поток:** [основная отправка](../../../src/AiRecruiter/Program.cs#L399-L414),
  [SendAndRecord и retry](../../../src/AiRecruiter/Program.cs#L606-L672),
  [flow-тесты](../../../tests/AiRecruiter.Tests/TelegramSendFlowTests.cs#L50-L199).
  Метка задаётся в одном месте, `sent`/`send_failed` записываются после
  результата отправки; retry переносит четыре поля, пропускает пустые,
  обрабатывает порог и повтор после сбоя с первой части.
- **PASS — офлайн и неизменность существующих тестов:** новые тесты
  используют чистые функции, fake-делегаты и временную БД; сетевых
  отправок и GigaChat нет. `git diff -- tests/` показывает только
  87 добавленных строк в `VacancyRepositoryTests.cs`, удалений нет;
  остальные три тестовых файла новые.
- **PASS — логи:** исходник проверен поиском по ссылкам на токен и текст
  письма; они не передаются в лог. Лог отправки содержит длины/счётчики,
  токен используется в URL запроса. Содержимое вакансии и письма в лог
  не записывается.
- **PASS — документы:** ADR-0017 — 59 строк, нужные разделы и
  альтернативы есть; якоря сверены с реализацией. Architecture описывает
  модули, поток, retry и статусы; расхождение о лимите 4096 удалено.
  CHANGELOG — `[Unreleased]`, без метки «Документация:»; decisions
  указывает на ADR-0017. `README.md` и `AGENTS.md` не изменены.
  Roadmap не менялся: шаг 8 остаётся `planned` до фиксации PASS и
  последующего обновления статуса.
- **PASS — границы:** `git status --short` содержит только файлы,
  ожидаемые карточкой, и `qa.md`; в `src/` изменены только
  `TelegramNotifier.cs`, `TelegramMessage.cs`, `Program.cs`,
  `VacancyRepository.cs`. `git diff --stat` — 13 tracked-файлов,
  1484 insertions(+), 147 deletions(-); новые ADR, `TelegramMessage` и
  три тестовых файла отображаются как untracked в статусе. Объём —
  в пределах S1–S5.
  Коммит, tag и push не выполнялись.

### TDD и Q5

По отчёту `coder.md`, S1–S4 прошли test-first red→green: S1 — 14,
S2 — 6, S3 — 3 новых теста (в green также прошёл существующий
регрессионный тест), S4 — 12 кейсов. В S2 первоначально сломался один
новый тест из-за снимка списка; автор исправил тест и повторил green
6/6. Код и тесты для повторного red не откатывались.

- Wall-time по ролям: не измерялся.
- Раунды доработки по handoff: 0.
- PASS с первой попытки: да, полный набор tester прошёл без повторов.
- Работа coder по S5 была прервана на финальной проверке и возобновлена
  в том же сеансе.
- Лимиты шагов: не переданы / не измерены.

**Баг-репорты:** нет.
**Blocking:** нет.
**Next:** оркестратору — продолжить цепочку reviewer/security; затем
зафиксировать закрытие шага и обновить статус roadmap после PASS.

## Шаг 8, приёмка раунда 1 — 3.2a-E2

**Вердикт: PASS** по B1/S1/N1 и повторному полному набору.
**Загружены:** `qa-verification`, `dotnet-acceptance`.

### Preflight

- `git rev-parse --short HEAD` — `66d0cc5`, совпал с карточкой.
- `git status --short` — изменения шага 8 и раунда 1 соответствуют
  `coder.md`; посторонних файлов нет. Изменения этого отчёта — только
  `docs/work/3.2a/qa.md`. Чужие журналы не менялись.

### Полный набор: команды и фактический результат

| Команда | Фактический результат |
|---|---|
| `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | **PASS**, exit 0; предупреждений 0, ошибок 0. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | **PASS**, exit 0; 238 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | **PASS**, exit 0; вывода нет. |
| `bash scripts/check-docs.sh` | **PASS по критерию раунда**, exit 0; ровно 2 WARNING, оба в `docs/work/3.2a/review.md`, прочие файлы без WARNING. |
| `git diff --check` | **PASS**, exit 0; замечаний нет. |

Тестов было 233 на первичной приёмке шага; прирост +5 — новые
`Split_ExactLimitTrailingNewline_NoEmptyPart`,
`Split_BlockquoteFits_JoinedToCurrentPart`,
`Split_Blockquote_MovedToNextPart_WhenNotFit`,
`Split_LetterOverLimit_Rewrap_BalancedTags` и
`Split_BlockOverflow_SingleLineHardSplit_SurrogateSafe`.
В `TelegramMessageTests.cs` сейчас 19 методов: прежние 14 и эти 5.

`check-docs.sh` вывел ровно два ожидаемых WARNING: ссылки
`review.md` на `TelegramMessage.cs` (`#L131-L140` и `#L112-L114`)
ссылаются на пустые строки после фикса. Это внешний дефект журнала
reviewer, не дефект раунда; по критерию карточки не считается FAIL.
Остальные проверенные документы WARNING не дают.

### Независимая проверка исправлений и границ

- **PASS B1** — `SplitLines` добавляет хвост только при
  `tail.Length > 0 && tail != "\n"`
  ([TelegramMessage.cs:182-199](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L182-L199)).
  Регрессия ровно на 4096 символов плюс завершающий `\n` проверяет одну
  непустую часть ([тест](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L366-L375));
  другие тесты Split также проверяют отсутствие пустых частей.
- **PASS S1** — обычная разбивка вне письма остаётся по строкам.
  Блок помещается в текущую часть или целиком переносится в следующую;
  блок длиннее 4096 режется по бюджету 4060 символов (4096 минус
  36-символьная обёртка), сегменты получают собственные сбалансированные
  теги ([Split](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L102-L163),
  [сегментация](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L211-L278)).
  Тесты проверяют все три сценария, сохранность буквенного содержимого,
  баланс тегов и целостность суррогатных пар
  ([тесты](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L378-L504)).
  При принудительном разрезе длинной строки тест явно фиксирует
  разделительный `\n` на границе частей; исходные символы не теряются.
- **PASS N1** — XML-комментарий `PendingSend` описывает nullable
  `Score` и SQL-фильтр `score IS NOT NULL`; поле записи осталось `int?`
  ([VacancyRepository.cs:490-508](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L490-L508)).
  В `coder.md` раунда 1 зафиксировано изменение комментария, не record.
- **PASS по заявленному scope раунда** — журнал coder указывает, что
  `TelegramNotifier.cs` и `Program.cs` в раунде 1 не менялись; их diff
  относительно HEAD включает реализацию шага 8. `git diff --numstat
  HEAD -- tests/` показывает только добавление `VacancyRepositoryTests.cs`
  (+87/-0), удалений нет.
- **НЕ ПРОВЕРЕНО — точная неизменность тел прежних 14 методов**
  `TelegramMessageTests`: файл untracked с шага 8, отдельного Git-базиса
  до раунда нет. Журнал coder фиксирует append пяти тестов; сейчас в файле
  19 методов, и полный тестовый прогон зелёный.
- **PASS — документы** — ADR-0017 содержит 60 строк и фиксирует
  атомарность/re-wrap; описание `Split` в architecture и CHANGELOG
  согласовано с кодом, дублирующей записи шага 8 не обнаружено.
  Ссылки ADR на `TelegramMessage.cs` соответствуют реализациям
  ([ADR-0017](../../adr/0017-telegram-message-split.md#L21-L58),
  [architecture](../../architecture.md#L104-L106)).
- **PASS — объём** — список изменений соответствует шагу 8 и раунду 1;
  `TelegramNotifier.cs`, `Program.cs`, схема, промпт и чужие журналы
  раундом 1 не редактировались. Git commit/tag/push не выполнялись.

### TDD, real-data и Q5

- Red подтверждён до прерывания по записи coder: 4 не пройдено,
  15 пройдено из 19; B1 и три сценария разрыва блока воспроизводились.
  Красную фазу повторно не запускал: откат кода/тестов запрещён.
- Green независимо подтверждён этим полным прогоном: 238 пройдено,
  включая 19 `TelegramMessageTests`; целевой green 19/19 также записан
  coder-ом.
- `--parse-samples tests/Fixtures` не запускался: парсер, фикстуры и
  формат ответа GigaChat не менялись, проверка не требуется.
- `--parse-samples samples` и `--replay-failed failed_responses` —
  **не проверено**: выполняет только владелец вне агентной сессии;
  раундом не требовались. Каталоги не читались и не создавались.
  Живых Telegram-отправок не было.
- Q5, раунд доработки 1: coder-deep прервался без отчёта на финале и
  возобновлён тем же сеансом; red подтверждён до прерывания, green —
  coder-ом и tester-ом; PASS с первой попытки — нет (ревью
  REQUEST_CHANGES); wall-time и лимиты — не передано / не измерено.

**Баг-репорты:** новых дефектов B1/S1/N1 не выявлено.
**Blocking:** нет по коду и тестовому прогону. Тела прежних 14 методов
не проверены отдельно из-за отсутствия Git-базиса; два WARNING ограничены
`review.md` и учтены как ожидаемый внешний дефект.
**Next:** оркестратору учесть ограничение diff; reviewer обновляет
устаревшие якоря при повторном ревью.

## Шаг 8, приёмка раунда 2 — 3.2a-E2

**Вердикт: BLOCKED.** Фикс SEC-8-01 и полный тестовый набор прошли;
неизменность содержимого прежних 19 тестов независимо не подтверждена.
**Загружены:** `qa-verification`, `dotnet-acceptance`.

### Preflight

- `git rev-parse --short HEAD` — `66d0cc5`, совпал с карточкой.
- `git status --short` — ожидаемые изменения шага 8 и раундов 1–2;
  посторонних файлов не обнаружено. Моя запись и одна правка якоря —
  только в этом `qa.md`; чужие журналы не менялись.

### Полный набор: команды и фактический результат

| Команда | Фактический результат |
|---|---|
| `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | **PASS**, exit 0; предупреждений 0, ошибок 0. |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | **PASS**, exit 0; 245 пройдено, 0 не пройдено, 0 пропущено. |
| `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | **PASS**, exit 0; вывода нет. |
| `bash scripts/check-docs.sh` | **FAIL первично:** 7 WARNING (6 в `review.md`, 1 в `qa.md` на устаревший якорь). После правки якоря повторный запуск: **PASS по критерию**, ровно 6 WARNING, все в `review.md`; другие файлы — без WARNING. |
| `bash scripts/check-docs.sh "" docs/work/3.2a/qa.md` | **PASS**, exit 0; WARNING нет после добавления секции раунда 2. |
| `git diff --check` | **PASS**, exit 0; замечаний нет. |

Было 238 тестов после раунда 1; прирост +7 — семь новых
`TelegramMessageTests`, итого 26 методов в файле. Новые тесты:
`Split_SingleLine_EntityAtCut_MovedToNextPart`,
`Split_SingleLine_NumericEntityAtCut_MovedToNextPart`,
`Split_SingleLine_EntityInsidePart_KeepsHardSplit`,
`Split_SingleLine_SurrogateBeforeEntityAtCut_PairIntact`,
`Split_SingleLine_AmpersandAtStart_NoSemicolon_Terminates`,
`Split_LetterRewrap_EntityAtCut_MovedToNextSegment` и
`Split_LetterRewrap_EntityInsideSegment_KeepsHardSplit`
([тесты](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L506-L638)).

### Независимые проверки раунда 2

- **PASS — SEC-8-01, одиночная строка:** после защиты суррогатной пары
  `FindSplitEnd` передаёт границу в `AdjustCutToEntity`
  ([TelegramMessage.cs:326-371](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L326-L371)).
  Если `&` до границы не закрыт `;`, граница сдвигается на `&`;
  сущность целиком переходит в следующую часть.
- **PASS — SEC-8-01, re-wrap письма:** та же защита применяется после
  коррекции суррогатной пары в `SplitBlockContent`
  ([TelegramMessage.cs:234-247](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L234-L247)).
  Тесты границы проверяют также `&lt;`, числовую сущность, сущность внутри
  части и entity-safe сегментацию переполненного письма.
- **PASS — порядок защит:** в обоих hard-split путях коррекция пары
  выполняется перед `AdjustCutToEntity`; тест с emoji перед сущностью
  проверяет цельность пары и перенос сущности
  ([TelegramMessageTests.cs:550-565](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L550-L565)).
- **PASS — лимит и завершение:** обратный сдвиг не увеличивает часть;
  тесты на разрез сущностей и сегментацию проверяют лимит частей. Тест
  `AmpersandAtStart` подтверждает завершение, отсутствие пустых частей
  и сохранение текста; остаточный случай указан в
  [ADR-0017](../../adr/0017-telegram-message-split.md#L56-L59).
- **PASS — green:** полный прогон 245/245 включает все 26 методов
  `TelegramMessageTests`. Фазу red повторно не запускал: откат
  реализации запрещён. По отчёту coder red был `4 failed / 22 passed`
  на первоначальных фикстурах; два пограничных теста затем скорректированы
  до red, эту фазу после коррекции отдельно не повторяли.
- **НЕ ПРОВЕРЕНО — содержимое прежних 19 методов не изменено:** файл
  `TelegramMessageTests.cs` остаётся untracked с начала шага 8, Git-базиса
  до раунда 2 нет. В текущем файле прежние методы находятся до строки 504,
  семь новых добавлены с 507-й; зелёный прогон не доказывает тождество
  прежних тел. Утверждение coder-а о append-only независимо подтвердить
  сравнением не удалось.
- **НЕ ПРОВЕРЕНО — изменения `TelegramNotifier.cs`, `Program.cs` и
  `VacancyRepository.cs` именно между раундами:** рабочее дерево содержит
  незафиксированный результат всего шага 8, поэтому `git diff HEAD`
  объединяет раунды и исходную реализацию; coder сообщает, что эти файлы
  в раунде 2 не менялись.
- **НЕ ПРОВЕРЕНО — неизменность других тестов именно в раунде 2:**
  `git diff --numstat HEAD -- tests/` показывает только известное
  добавление 87 строк в `VacancyRepositoryTests.cs` из шага 8; два других
  тестовых файла шага 8 untracked. Отдельной Git-базы после раунда 1 нет.
- **PASS — ADR и документация:** ADR-0017 — 60 строк; правило entity-safe
  разреза и остаточный случай `&` в начале окна присутствуют
  ([ADR-0017](../../adr/0017-telegram-message-split.md#L21-L59)).
  Architecture описывает защиту сущностей ([строка 105](../../architecture.md#L105));
  CHANGELOG фиксирует её в записи шага 8
  ([строки 93-99](../../../CHANGELOG.md#L93-L99)), дублирующей записи
  не обнаружены.
- **PASS — якорь этого отчёта:** в прежней секции раунда 1 обновлена
  только ссылка `TelegramMessage.cs#L118-L160` на `#L102-L163`;
  текст секции не менялся. Проверка `qa.md` после append — exit 0,
  WARNING нет. Последний полный запуск сообщает ровно шесть WARNING в
  `review.md`; они остаются периметром reviewer.
- **НЕ ПРОВЕРЕНО — real-data и внешняя отправка:** fixtures не требуются,
  так как парсер, фикстуры и формат ответа GigaChat не менялись.
  `--parse-samples samples` и `--replay-failed failed_responses` выполняет
  владелец вне агентной сессии; до его результата статусы не PASS.
  Каталоги не читались и не создавались; живых отправок Telegram не было.

### Баг-репорты, Q5, blocking и next

**Баг-репорты:** дефектов в проверенной реализации SEC-8-01 не выявлено.

**Q5, раунд 2 из лимита 3:** инициатор — security, finding low SEC-8-01;
владелец решил исправить сейчас. PASS по фиксу с первой попытки раунда;
wall-time и лимиты ролей — не передано / не измерено. Повтор
`check-docs.sh` потребовался только после исправления собственного якоря
в `qa.md`.

**Blocking:** независимая неизменность прежних 19 методов и точный diff
между раундами не подтверждены из-за отсутствия Git-базиса; DoD scope
остаётся неполностью проверенным.
**Next:** оркестратору разрешить это ограничение или получить базовую
версию тестового файла и сверить изменения перед закрытием шага.

### Закрытие ограничения раунда 2

Reviewer в секции [«Шаг 8, ревью раунда 2 (SEC-8-01)»](review.md#L355-L411)
подтвердил содержательной сверкой с DoD и прежними журналами, что тела и
позиции прежних 19 методов сохранены: 14 методов S1 — строки 28–199 и
202–363, пять методов раунда 1 — 366–504; семь новых методов раунда 2
добавлены на 506–638. У reviewer вердикт APPROVE, blocking: 0. Побайтовый
diff между раундами недоступен, но это ограничение снято проверкой по
содержанию; повторной приёмки не требуется.

**Итоговый вердикт раунда 2: PASS.** Фикс SEC-8-01 и полный набор,
включая 245/245 тестов, прошли. Предыдущий BLOCKED остаётся в своей
исторической секции; настоящее дополнение фиксирует его снятие.

`bash scripts/check-docs.sh` — **PASS**, exit 0; вывода нет, 0 WARNING.
