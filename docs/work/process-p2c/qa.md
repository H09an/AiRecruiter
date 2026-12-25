# QA: P2-3-1-1

ID: `P2-3-1-1`. Роль: tester. Профиль: standard.

## Вердикт

**PASS (после исправлений раунда 1; первичный прогон — FAIL, сохранён как история).**

Первичные blocking B1–B3 и результаты первого прогона сохранены ниже без
переписывания.

Загружены: `qa-verification` — чек-лист и формат баг-репортов применены,
real-data помечены «не проверено»; `dotnet-acceptance` — FAIL: полный набор
запущен один раз, сборка завершилась ошибкой, остальные три команды успешны.

## Preflight

Команды: `git rev-parse --short HEAD`; `git status --short`.

PASS: HEAD `dd19acb`; статус совпал с ожиданием: шесть изменённых скиллов,
`CHANGELOG.md`, `docs/agents.md`, `docs/decisions.md`, `docs/roadmap.md`,
untracked `docs/work/process-p2c/breakdown.md` и `coder.md`.

## Полный набор приёмки

Запущен один раз, из корня репозитория и в предписанном порядке.

1. **FAIL**, exit=1:

   ```sh
   dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true
   ```

   Restore вернул `NU1903` как ошибку: `System.Text.Json` 11.0.0,
   severity high, advisory `GHSA-jhxf-6qff-p2jg` и
   `GHSA-mr7c-36pq-2g89`; ошибки повторились для проектов приложения и
   тестов.

   Фактический итог: `Предупреждений: 0`, `Ошибок: 4`.

2. **PASS**, exit=0:

   ```sh
   dotnet test AiRecruiter.slnx -c Release --no-build --nologo
   ```

   Фактически: не пройдено 0, пройдено 198, пропущено 0, всего 198.

3. **PASS**, exit=0:

   ```sh
   dotnet format AiRecruiter.slnx --verify-no-changes --no-restore
   ```

   Ошибок форматирования нет. Вывод команды сообщил предупреждение при
   загрузке рабочей области; команда завершилась успешно.

4. **PASS**, exit=0:

   ```sh
   bash scripts/check-docs.sh
   ```

   Фактически: вывода нет, `WARNING` нет.

`--parse-samples tests/Fixtures` не запускался: парсер, фикстуры и формат
ответа GigaChat не менялись, что соответствует DoD 16.

Real-data (`--parse-samples samples`, `--replay-failed failed_responses`)
в этой агентной сессии не запускались; файлы и каталоги не читались и не
создавались. Для этой проверки: **не проверено**. Карточка сообщает, что
пункт владельца для DoD 3.2a был закрыт ранее, на `dd19acb`; это не
результат новой проверки в рамках данной задачи.

## DoD 1–16

Основание и критерии: [breakdown.md](breakdown.md#L165-L225).

1. **FAIL.** Остальные требования к §3 выполнены: прежних заглавных
   названий ролей нет, есть карточки, артефакты, сверка `Скиллы:` /
   `Загружены:`, возврат на доработку и ссылки на владельцев правил.
   Однако строка 41 утверждает, что канал идёт «только через владельца»,
   что противоречит графу процесса: оркестратор передаёт работу
   субагентам, владелец общается с оркестратором. §3 — 15 строк,
   файл — 91 строка, `## 4. Приёмка` — строка 55.
   Улика: [stage-runbook](../../../.opencode/skills/stage-runbook/SKILL.md#L39-L53),
   [docs/process.md](../../../docs/process.md#L7-L15),
   [AGENTS.md](../../../AGENTS.md#L15-L24).
2. **PASS.** Список чтения содержит `docs/agents.md` и `docs/process.md`,
   сохранены пять строк: [stage-runbook](../../../.opencode/skills/stage-runbook/SKILL.md#L20-L26).
3. **PASS.** Строки 77–78 требуют запись в CHANGELOG и тег только если
   предусмотрен; §5 остался двухстрочным:
   [stage-runbook](../../../.opencode/skills/stage-runbook/SKILL.md#L75-L81).
4. **PASS.** В строке 18 `git-workflow` ссылается на `docs/agents.md`;
   изменение заняло две строки, старых названий ролей нет:
   [git-workflow](../../../.opencode/skills/git-workflow/SKILL.md#L18-L19).
5. **PASS.** `docs-quality` указывает `docs/documentation.md` как источник
   стандарта и реестра, а `docs/process.md` и `docs/agents.md` —
   владельцев процесса и ростера; ложная запись об AGENTS удалена.
   Файл — 95 строк, добавленные строки не длиннее 80 символов:
   [docs-quality](../../../.opencode/skills/docs-quality/SKILL.md#L8-L28).
6. **PASS.** В `code-review` строка 8 говорит «после отчёта coder»:
   [code-review](../../../.opencode/skills/code-review/SKILL.md#L8-L9).
7. **PASS.** `dotnet-acceptance` — 112 строк; базовое число 198 и
   9 фикстур указаны. Diff содержит только изменения этих двух чисел;
   блоки владельца не менялись. Улика:
   [dotnet-acceptance](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L78-L95).
8. **PASS.** `qa-verification` — 67 строк; ссылка на критерии в
   `dotnet-acceptance` сохранена, числа 92 и «6 фикстур» отсутствуют.
   Указанные в карточке диапазоны ссылок сохранены:
   [qa-verification](../../../.opencode/skills/qa-verification/SKILL.md#L12-L45).
9. **PASS.** Ростер показывает шаги 40, 40, 40, 60, 30, 20, 25;
   `steps:` конфигов тех же семи ролей совпадают:
   [docs/agents.md](../../../docs/agents.md#L11-L19).
10. **FAIL.** Diff roadmap ограничен ячейкой P2; значение P2 — `done`,
    P3 — `planned`, остальные строки процесса и статусы 3.1–3.6 не
    менялись. Но закрытие P2 сейчас заявлено до прохождения DoD 1 и 16,
    вопреки правилу закрытия в stage-runbook. Улика:
    [roadmap.md](../../../docs/roadmap.md#L1273-L1278),
    [stage-runbook](../../../.opencode/skills/stage-runbook/SKILL.md#L75-L79).
11. **PASS.** В `docs/decisions.md` только десять добавленных строк одной
    append-записи; прежние записи не переписаны:
    [diff отчёта coder](coder.md#L105-L110).
12. **PASS.** В `[Unreleased]` добавлена одна запись в `Изменено`, без
    метки `Документация:` и без дублирования записи о шагах planner.
    Улика: [CHANGELOG.md](../../../CHANGELOG.md#L81-L90).
13. **PASS.** Независимые механические проверки:
    - `grep -rn 'Координатор\|Архитектор\|Кодер' .opencode/skills` —
      пусто, exit=1;
    - `grep -nE '92|6 фикстур'` по двум заданным скиллам — пусто,
      exit=1; `198` и `9 фикстур` в `dotnet-acceptance` найдены;
    - roster/config `steps:` совпадают для всех семи ролей.
14. **PASS.** `check-docs.sh` — exit=0, без WARNING; каждый из десяти
    изменённых файлов имеет один H1; добавленных строк длиннее 80 символов
    (кроме таблиц) не найдено. `git diff --check` — чисто.
15. **PASS.** Diff ограничен десятью файлами таблицы «Файлы»;
    diff по `.opencode/agents/`, `src/`, `tests/`, `scripts/` и
    `.opencode/opencode.jsonc` пуст. Real-data каталоги не читались и не
    создавались; PII, токены и адрес прокси в отчёт не выводились.
16. **FAIL.** Полный набор запущен один раз. Тесты — 198/0/0,
    format и `check-docs.sh` завершились успешно, но сборка — exit=1,
    четыре ошибки `NU1903`, поэтому критерий 0/0 не выполнен.
    Парсерные и real-data проверки не требовались; причины указаны выше.

## Баг-репорты

### B1 — blocking, DoD 1

- **Задача:** `P2-3-1-1`.
- **Шаг:** сравнить формулировку канала в `stage-runbook` с графом
  `docs/process.md` и правилом общения в AGENTS.
- **Ожидание:** оркестратор передаёт задачи субагентам, handoff идёт через
  карточки и артефакты; владелец общается с оркестратором.
- **Факт:** строка скилла говорит, что канал — «только через владельца».
- **Улика:** [stage-runbook](../../../.opencode/skills/stage-runbook/SKILL.md#L41-L49),
  [docs/process.md](../../../docs/process.md#L7-L15),
  [AGENTS.md](../../../AGENTS.md#L15-L24).
- **Минимальный фикс:** заменить формулировку строки 41 на точную выжимку
  графа и handoff со ссылкой на `docs/process.md`.

### B2 — blocking, DoD 16

- **Задача:** `P2-3-1-1`.
- **Шаг:** выполнить команду build из раздела «Полный набор приёмки».
- **Ожидание:** exit=0, предупреждений 0, ошибок 0.
- **Факт:** exit=1; restore превратил четыре предупреждения `NU1903` в
  ошибки из-за `TreatWarningsAsErrors=true`; пакет и advisory указаны
  в результатах команды выше.
- **Улика:** результат `dotnet build` в разделе «Полный набор приёмки».
- **Минимальный фикс:** выяснить причину audit-сообщений и разрешить
  уязвимость обновлением зависимости по принятой политике; не подавлять
  предупреждение. Полный набор уже выполнен один раз; повторный прогон —
  только отдельной приёмкой по решению оркестратора.

### B3 — blocking, DoD 10

- **Задача:** `P2-3-1-1`.
- **Шаг:** сверить статус P2 с результатами DoD и правилом закрытия.
- **Ожидание:** `done` выставляется после закрытия всех пунктов DoD.
- **Факт:** roadmap уже содержит `done`, хотя DoD 1 и 16 не закрыты.
- **Улика:** [roadmap.md](../../../docs/roadmap.md#L1277),
  [stage-runbook](../../../.opencode/skills/stage-runbook/SKILL.md#L77-L78).
- **Минимальный фикс:** не финализировать `done` до исправления blockers
  и успешной приёмки; затем привести статус в соответствие с результатом.

## Учёт Q5

Задача 3 из 5–10.

- Wall-time по ролям: не передано / не измерено.
- Раунды доработки: 0. По отчёту coder, первый `check-docs.sh` дал
  один WARNING на якоре; coder восстановил число строк до отчёта,
  повторная проверка была без WARNING.
- PASS с первой попытки: coder — да, по `coder.md`; tester — нет,
  первый полный набор завершился с блокирующей ошибкой сборки.
- Повторы из-за лимитов/отказов, по карточке:
  planner — два отказа `Access denied by security policy`, третий запуск
  по явной команде владельца успешен; coder — один отказ
  `OpenCode Go monthly usage limit reached`, повтор успешен.
- Данные о лимитах шагов: не передано / не измерено.

## Границы, blocking и next

Код, тесты, конфиги, чужие журналы не менялись; commit, tag и push
не выполнялись. Мой единственный созданный файл — этот `qa.md`.

Blocking: B1–B3. Оркестратору: передать исправление противоречия и
разбор `NU1903` в работу; не считать P2 принятым до повторной приёмки.
После исправления назначить отдельную повторную приёмку.

## Повторная приёмка (раунд 1)

ID: `P2-3-1-1`. Повторная независимая проверка после исправлений B1–B3.
Загружены: `qa-verification` и `dotnet-acceptance` — PASS; критерии,
баг-репорты, правило «не проверено» и полный набор применены.

### Preflight раунда

- `git rev-parse --short HEAD` — `dd19acb`, совпадает с карточкой.
- `git status --short` — совпало с ожиданием: шесть изменённых скиллов,
  `CHANGELOG.md`, `docs/agents.md`, `docs/decisions.md`,
  `Directory.Packages.props`, untracked `docs/work/process-p2c/` и
  `docs/work/chore-stj/`.
- Расхождений preflight нет. `Directory.Packages.props` — отдельная
  chore-задача `chore-stj-1-1-1`, не файл P2.

### Полный набор приёмки (один раз)

Команды выполнены из корня репозитория в заданном порядке.

1. **PASS**, exit=0:

   ```sh
   dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true
   ```

   Сборка успешна; предупреждений 0, ошибок 0.
2. **PASS**, exit=0:

   ```sh
   dotnet test AiRecruiter.slnx -c Release --no-build --nologo
   ```

   Пройдено 198, не пройдено 0, пропущено 0, всего 198.
3. **PASS**, exit=0:

   ```sh
   dotnet format AiRecruiter.slnx --verify-no-changes --no-restore
   ```

   Вывода нет; изменений форматирования нет.
4. **PASS**, exit=0:

   ```sh
   bash scripts/check-docs.sh
   ```

   Вывода нет; `WARNING` — 0.

`--parse-samples tests/Fixtures` не запускался: парсер, фикстуры и формат
ответа GigaChat не менялись. Real-data команды
`--parse-samples samples` и `--replay-failed failed_responses` не
запускались; `samples/` и `failed_responses/` не читались и не создавались.
Их результат **не проверено**: real-data выполняет владелец вне агентной
сессии; продукт и parser-related files не менялись.

### DoD 1–16

| DoD | Итог | Улика |
|---|---|---|
| 1 | **PASS** | §3 — 15 строк: v2 описывает владельца ↔ оркестратора, карточку субагентам, handoff через `docs/work/<этап>/` и `docs/process.md`; оркестратор сверяет DoD, артефакты и `Скиллы:`/`Загружены:`. Старого канала и v1-ролей нет. Файл — 91 строка, §4 на 55: [stage-runbook](../../../.opencode/skills/stage-runbook/SKILL.md#L39-L55). |
| 2 | **PASS** | Строки 22–26 — 5 строк; список чтения содержит `docs/agents.md` и `docs/process.md`: [stage-runbook](../../../.opencode/skills/stage-runbook/SKILL.md#L20-L26). |
| 3 | **PASS** | §5 указывает `done` после DoD и записи в CHANGELOG, тег — если предусмотрен; 77–78 остались двумя строками, 79–81 не менялись: [stage-runbook](../../../.opencode/skills/stage-runbook/SKILL.md#L75-L81). |
| 4 | **PASS** | В `git-workflow` строка 18–19 ссылается на `docs/agents.md`; git — владелец или агент по явной команде; правка — 2 строки: [git-workflow](../../../.opencode/skills/git-workflow/SKILL.md#L18-L19). |
| 5 | **PASS** | `docs-quality` указывает `docs/documentation.md`, описывает роли v2 со ссылками на `docs/process.md` и `docs/agents.md`; ложного владельца «AGENTS — роли, документация» нет. Файл — 95 строк, добавленных строк длиннее 80 нет: [docs-quality](../../../.opencode/skills/docs-quality/SKILL.md#L8-L28). |
| 6 | **PASS** | Строка 8 в `code-review` говорит «после отчёта coder»: [code-review](../../../.opencode/skills/code-review/SKILL.md#L6-L10). |
| 7 | **PASS** | `dotnet-acceptance` — 112 строк; числа 198 и 9 указаны. Diff содержит только замену чисел; блоки владельца не менялись, их диапазоны целы: [dotnet-acceptance](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L59-L66), [критерии Tester](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L78-L95). |
| 8 | **PASS** | `qa-verification` — 67 строк; чисел 92 и «6 фикстур» нет; базовые значения отсылают к `dotnet-acceptance`, раздел Tester; заданные якоря непусты: [qa-verification](../../../.opencode/skills/qa-verification/SKILL.md#L12-L45). |
| 9 | **PASS** | Ростер и `steps:` конфигов совпадают: 40, 40, 40, 60, 30, 20, 25. Diff `docs/agents.md` — только ячейка planner; `.opencode/agents/` без изменений: [agents.md](../../agents.md#L11-L19). |
| 10 | **PASS** | При приёмке P2 — `in progress`, P3 — `planned`; `git diff -- docs/roadmap.md` пуст, строка и DoD P2 не менялись. Финальный `done` будет установлен отдельным шагом после этого PASS; порядок соблюдает правило `done` только после закрытия DoD: [roadmap.md](../../../docs/roadmap.md#L1273-L1278), [stage-runbook](../../../.opencode/skills/stage-runbook/SKILL.md#L75-L78). |
| 11 | **PASS** | P2-запись в `docs/decisions.md` добавлена в конец; diff не содержит удалений или правок прежних строк. Отдельная chore-запись также append-only: [decisions.md](../../decisions.md#L191-L208). |
| 12 | **PASS** | В `[Unreleased]` одна новая P2-запись без `Документация:`; дубликата о тех же правках нет. Отдельная запись безопасности относится к chore, а не P2: [CHANGELOG.md](../../../CHANGELOG.md#L82-L89). |
| 13 | **PASS** | `grep -rnE 'Координатор|Архитектор|Кодер' .opencode/skills` — пусто (exit=1); `grep -nE '92|6 фикстур'` по двум скиллам — пусто (exit=1); в `dotnet-acceptance` найдены 198 и 9. Все семь значений `steps:` совпадают с ростером. |
| 14 | **PASS** | `check-docs.sh` — exit=0, 0 WARNING; `git diff --check` — exit=0. В каждом из девяти P2-файлов один H1; добавленных нетабличных строк длиннее 80 символов нет. Якоря карточки и отчётов целы. |
| 15 | **PASS** | P2 diff ограничен девятью файлами: шесть скиллов, `CHANGELOG.md`, `docs/agents.md`, `docs/decisions.md`. `Directory.Packages.props` — отдельная chore. Diff `.opencode/agents/`, `src/`, `tests/`, `scripts/`, `.opencode/opencode.jsonc` пуст; real-data каталоги не читались и не создавались. |
| 16 | **PASS** | Полный набор выше: build 0/0, тесты 198/0/0, format exit=0, `check-docs.sh` exit=0 без WARNING. Build выполнен после chore-фикса; `grep -RInE 'NoWarn|NU1903' --include='*.csproj' --include='*.props' .` — совпадений нет (exit=1). Chore-отчёт подтверждает PASS: [chore-stj/qa.md](../chore-stj/qa.md). Fixtures и real-data не требуются по указанным причинам. |

### Баг-репорты и закрытие первичных B1–B3

Новых багов нет; открытых blocking нет.

- B1 закрыт: текущий §3 описывает v2-канал и handoff; подтверждён DoD 1.
- B2 закрыт отдельной chore `chore-stj-1-1-1`; build после обновления
  зависимости прошёл 0/0, подавления NU1903 нет.
- B3 закрыт для приёмки: P2 возвращён в `in progress`, diff roadmap
  пуст. Исторический факт `done` в append-записях не переписывался;
  финальный `done` — отдельный следующий шаг после PASS.

### Учёт Q5 (задача 3 из 5–10; добавление раунда 1)

- Раунд доработки 1: B1 и B3 — coder; B2 — отдельная chore-задача
  владельца. Первичная tester-приёмка — FAIL; повторная приёмка —
  PASS.
- Повторы запусков: planner — 2 отказа по security policy, затем успех
  по команде владельца; coder — 1 отказ по лимиту Go, затем успех.
- Wall-time и лимиты шагов: не передано / не измерено.
- PASS с первой попытки: tester — нет (первичный FAIL); coder — PASS
  по первичному `coder.md`, затем выполнен раунд доработки.

### Blocking и next

- Blocking: нет.
- Next: после PASS отдельным шагом установить P2 в `done`; затем
  reviewer. Commit, tag и push не выполнялись; тег P2 не ставится.

Мой единственный изменяемый файл — этот `qa.md`; код, тесты и чужие
журналы не менялись.

## Приёмка P2-3-1-2 (фиксация статусов)

ID: `P2-3-1-2`. Роль: tester. Профиль: trivial.

**Вердикт: PASS.** Blocking: нет.

Загружены: `qa-verification` и `dotnet-acceptance` — PASS; критерии
приёмки и формат баг-репортов применены, полный набор выполнен один раз.

### Preflight

- `git rev-parse --short HEAD` — `21cdb13`, совпадает с ожиданием.
- `git status --short` — ровно два ожидаемых изменения:
  `docs/decisions.md` и `docs/work/process-p2c/coder.md`.

### Полный набор приёмки

Команды запущены из корня репозитория один раз и в заданном порядке.

1. **PASS**, exit=0:

   ```sh
   dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true
   ```

   Сборка успешна; предупреждений 0, ошибок 0.
2. **PASS**, exit=0:

   ```sh
   dotnet test AiRecruiter.slnx -c Release --no-build --nologo
   ```

   Пройдено 198, не пройдено 0, пропущено 0, всего 198.
3. **PASS**, exit=0:

   ```sh
   dotnet format AiRecruiter.slnx --verify-no-changes --no-restore
   ```

   Вывода нет; изменений форматирования нет.
4. **PASS**, exit=0:

   ```sh
   bash scripts/check-docs.sh
   ```

   Вывода нет; `WARNING` — 0.

`--parse-samples tests/Fixtures` не запускался: парсер, фикстуры и
формат ответа GigaChat не менялись. Real-data команды
`--parse-samples samples` и `--replay-failed failed_responses` не
запускались; каталоги не читались и не создавались. Их результат
**не проверено**: по карточке real-data не требуется для этой правки,
а такие проверки выполняет владелец вне агентной сессии.

### Независимые проверки правки

1. **PASS.** `git diff -- docs/decisions.md` — только шесть замен
   статусов; `git diff --numstat -- docs/decisions.md` — `7 7`.
   `grep -o '9e7ff09' docs/decisions.md | wc -l` — 4;
   `grep -o '21cdb13' docs/decisions.md | wc -l` — 2.
2. **PASS.** `grep -n 'после коммита' docs/decisions.md` — пусто,
   exit=1. `awk 'END{print NR}' docs/decisions.md` — `208`.
3. **PASS.** Сохранённые статусы и CHANGELOG проверены:

   ```sh
   grep -nE 'отложено \(A18\)|baseline-замеров|сделано \(коммит ec9e416\)' docs/decisions.md
   # строки 176, 178, 166 соответственно
   git diff -- CHANGELOG.md
   # пустой diff
   ```
4. **PASS.** `git diff --stat` содержит только
   `docs/decisions.md` и `docs/work/process-p2c/coder.md`.
   Diff решений — семь добавлений и семь удалений, только статусные
   строки.
5. **PASS.** `sed -n '167p;181p;182p;190p' docs/decisions.md` —
   все четыре якорных строки непустые; диапазоны `#L167-L181` и
   `#L182-L190` сохранены.
6. **PASS.** Проверка добавленных строк diff по Unicode-символам:

   ```sh
   git diff --unified=0 -- docs/decisions.md | python3 -c 'import sys; lines=[s[1:].rstrip("\n") for s in sys.stdin if s.startswith("+") and not s.startswith("+++")]; print([len(s) for s in lines]); print(all(len(s) <= 80 for s in lines))'
   ```

   Результат: `[79, 11, 45, 61, 47, 77, 54]`, `True`.

### DoD

| Пункт | Результат |
|---|---|
| Preflight | **PASS** — HEAD и рабочее дерево совпали с ожиданием |
| Build | **PASS** — 0 предупреждений, 0 ошибок |
| Tests | **PASS** — 198 пройдено, 0 не пройдено, 0 пропущено |
| Format | **PASS** — exit=0 |
| Check docs | **PASS** — exit=0, 0 WARNING |
| Шесть статусов и хэши | **PASS** — 4× `9e7ff09`, 2× `21cdb13` |
| Неизменённые статусы и CHANGELOG | **PASS** |
| Diff, якоря и длина добавленных строк | **PASS** |
| Fixtures | Не требуются: parser-related files не менялись |
| Real-data | **Не проверено** — не требуется по карточке; выполняет владелец |

### Баг-репорты

Нет.

### Учёт Q5 (задача 5 из 5–10)

- Wall-time: не измерялся.
- Раунды доработки: 0.
- PASS с первой попытки: coder — да, по его отчёту; tester — да,
  полный набор завершился PASS.
- Повторы из-за лимитов: не было.
- Лимиты шагов: не передано / не измерено.

### Blocking и next

- Blocking: нет.
- Next: оркестратору — проверить handoff; commit выполняет владелец.
- Код, тесты, чужие журналы не менялись; commit/tag/push не выполнялись.
- Единственный мой файл — `docs/work/process-p2c/qa.md`.
