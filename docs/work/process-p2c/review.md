# Ревью: P2-3-1-1 — хвост P2

ID: `P2-3-1-1`. Роль: reviewer. Профиль: standard. Дата: 2026-12-25.
HEAD: `dd19acb`. Повторный запуск по явной команде владельца; карточка та же.

Загружены: `code-review` — PASS (границы этапа, PII, формат findings;
код, тесты и конфиги не менялись); `docs-quality` — PASS (один H1 в каждом
из 10 файлов; добавленная проза не длиннее 80 символов, длиннее — только
строки таблиц; ссылки и якоря проверены чтением файлов).
`check-docs.sh` reviewer не запускал (shell ограничен git). Факт: exit=0,
0 WARNING — по `coder.md` (раздел «Финальный статус») и по повторной
приёмке `qa.md`.

## Вердикт

**APPROVE.** Blocking: нет. Should-fix: 1 (S1). Nit: 4 (N1–N4).

## Preflight и объём

- `git rev-parse --short HEAD` — `dd19acb`; `git status --short` — 11
  изменённых файлов и два untracked каталога; совпадает с карточкой.
- `git diff HEAD --name-only` — 10 файлов задачи: 6 скиллов,
  `CHANGELOG.md`, `docs/agents.md`, `docs/decisions.md`,
  `docs/roadmap.md`. `Directory.Packages.props` — отдельная chore
  `chore-stj-1-1-1`, вне объёма P2; здесь не ревьюится и в findings не
  входит.
- `git diff HEAD -- .opencode/agents/ src/ tests/ scripts/
  .opencode/opencode.jsonc` — 0 строк.
- ADR-0016 не менялся. Тег не ставился.
- В добавленных строках PII, токенов и адреса прокси нет (поиск по
  `://`, `@`, token, прокси, proxy, ключ, секрет — пусто).

## DoD 1–16

| # | Итог | Проверка |
|---|---|---|
| 1 | PASS | [stage-runbook §3](../../../.opencode/skills/stage-runbook/SKILL.md#L39-L53) — 15 строк; `## 4. Приёмка` на 55; файл 91 строка. Канал и handoff соответствуют [process.md](../../process.md#L7-L24). |
| 2 | PASS | [stage-runbook 22–26](../../../.opencode/skills/stage-runbook/SKILL.md#L22-L26) — 5 строк; есть `docs/agents.md` и `docs/process.md`. |
| 3 | PASS | [stage-runbook 77–78](../../../.opencode/skills/stage-runbook/SKILL.md#L77-L78): `done` после DoD и CHANGELOG, тег «если предусмотрен»; 79–81 не менялись. |
| 4 | PASS | [git-workflow 18–19](../../../.opencode/skills/git-workflow/SKILL.md#L18-L19): 2 строки, ссылка на `docs/agents.md`, прежних ролей нет. |
| 5 | PASS | [docs-quality 8–10](../../../.opencode/skills/docs-quality/SKILL.md#L8-L10) — источник `docs/documentation.md`; [12–16](../../../.opencode/skills/docs-quality/SKILL.md#L12-L16) — роли v2; [18–28](../../../.opencode/skills/docs-quality/SKILL.md#L18-L28) — выжимка реестра (N1). 95 строк. |
| 6 | PASS | [code-review 8](../../../.opencode/skills/code-review/SKILL.md#L8): «после отчёта coder». |
| 7 | PASS | [dotnet-acceptance 81–84](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L81-L84): 198 и 9 фикстур; `tests/Fixtures/*.html` — 9 файлов; [`README.md:237`](../../../README.md#L237) — «Всего 198 тестов». Блоки владельца [59–66](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L59-L66) и [87–95](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L87-L95) вне diff. 112 строк. |
| 8 | PASS | [qa-verification 30–32](../../../.opencode/skills/qa-verification/SKILL.md#L30-L32): ссылка на `dotnet-acceptance`, раздел «Tester»; чисел 92 и «6 фикстур» в скилле нет. Строк: 66 по `wc -l`, 67 по awk (см. «Проверено»). |
| 9 | PASS | [agents.md 14](../../agents.md#L14) — 40. Ростер 40/40/40/60/30/20/25 совпадает с `steps:` конфигов; `model:` в семи конфигах совпадает с ростером. Diff — одна ячейка. |
| 10 | PASS | [roadmap.md 1277](../../roadmap.md#L1277): P2 `in progress` → `done`, одна ячейка; P3 `planned`; статусы 3.1–3.6 прежние. Порядок — см. «Проверено». |
| 11 | PASS | [decisions.md 191–208](../../decisions.md#L191-L208): добавлено 18 строк, удалено 0; P2-запись 191–200, chore-запись 201–208. Дата P2-записи — N2. |
| 12 | PASS | [CHANGELOG 82–89](../../../CHANGELOG.md#L82-L89) — P2 в `[Unreleased]`/`Изменено`, без `Документация:`; [390–395](../../../CHANGELOG.md#L390-L395) — chore в `[Unreleased]`/`Безопасность`. Добавлено 15, удалено 0. |
| 13 | PASS | Поиск «Координатор|Архитектор|Кодер» и «92», «6 фикстур» по `.opencode/skills` — пусто. Ростер и `steps:` — 7 из 7. |
| 14 | PASS | По одному H1 в 10 файлах; проза ≤80 символов (проверено подсчётом по символам); `git diff --check` и `check-docs.sh` — по `coder.md` exit=0, 0 WARNING. Якоря чужих журналов — непустые цели (см. «Проверено»). |
| 15 | PASS | Diff — 10 файлов таблицы «Файлы»; `.opencode/agents/`, `src/`, `tests/`, `scripts/`, `opencode.jsonc` — пусто. `samples/`, `failed_responses/` не читались. |
| 16 | PASS | Повторная приёмка tester ([qa.md](qa.md#L211-L266)): build 0/0, test 198/0/0, format exit=0, check-docs 0 WARNING. Fixtures и real-data не требуются; real-data — «не проверено» (владелец). |

## Смысл и согласованность

- Скиллы — выжимки со ссылками на владельцев правил (ADR-0016). Пересказа
  правил сверх выжимок не найдено; единственная выжимка, на которой
  стоит внимание, — N1.
- Канал §3 согласован с графом: владелец общается только с оркестратором
  ([process.md](../../process.md#L24)); субагенты получают карточку;
  handoff — через `docs/work/<этап>/`; один писатель на файл
  ([process.md](../../process.md#L122-L124)).
- Матрица скиллов ([agents.md](../../agents.md#L81-L88)): загрузки в
  журналах (coder — `stage-runbook`, `docs-quality`, `dotnet-acceptance`;
  tester — `qa-verification`, `dotnet-acceptance`; reviewer —
  `code-review`, `docs-quality`; planner — `task-decomposition`,
  `docs-quality`) — в пределах матрицы.
- Числа приёмки: владелец — `dotnet-acceptance`; `qa-verification`
  ссылается и не дублирует.
- Записи P2 и chore не дублируют друг друга: запись P2 не упоминает
  `System.Text.Json`; chore — категория «Безопасность» и отдельная запись
  decisions.
- Порядок `done`: повторная приёмка PASS ([qa.md](qa.md#L211)) → финальный
  статус coder ([coder.md](coder.md#L257-L271)) → `done` в roadmap. Записи
  раунда 0 («P2 закрыт», «переведён в `done`») согласованы с итоговым
  состоянием: в момент коммита все три места говорят одно и то же.
  Формулировка [coder.md](coder.md#L143-L144) «Статус P2 = done поставлен
  по карточке» — историческая, снята финальным статусом.

## Findings

### S1 — should-fix: правило о тегах в записи без канона

- Где: [decisions.md 197–198](../../decisions.md#L197-L198).
- Что: «тег не ставится (теги — только для продуктовых этапов)». Общего
  правила такого вида в каноне нет: поиск «продуктов» в `roadmap.md`,
  `process.md`, `AGENTS.md`, `documentation.md` — пусто. В roadmap
  [«Теги отмечают состояние плана, а не только завершённые этапы»](../../roadmap.md#L1285)
  и правило [«тега, если он предусмотрен»](../../roadmap.md#L1314-L1315).
- Почему дефект: запись фиксирует обобщение, которое владелец не вводил
  в канон; оно читается шире решения по P2 и расходится со строкой
  roadmap. Факт «P2 — без тега» верен и опирается на решение владельца 3.
- Минимальный фикс: в [decisions.md 198](../../decisions.md#L198) заменить
  «(теги — только для продуктовых этапов)» на «(для P2 тег не
  предусмотрен — решение владельца 2026-12-01, решение 3)». Общее правило
  — только отдельным решением владельца в roadmap, «Вехи и теги». Запись
  не закоммичена, поэтому правка допустима; прежние записи не трогать.
- Не blocking: по P2 решение читается однозначно.

### N1 — nit: «Владение фактом» — выжимка вместо буквального списка

- Где: [docs-quality 18–28](../../../.opencode/skills/docs-quality/SKILL.md#L18-L28);
  DoD 5 — [breakdown.md 181–186](breakdown.md#L181-L186).
- Что: DoD 5 говорит «список заменён ссылкой на реестр»; остались пять
  строк-выжимок и ссылка. Факты совпадают с
  [реестром](../../documentation.md#L13-L26).
- Почему не дефект: скилл допускает краткие выжимки со ссылкой
  (раздел «Дубли и противоречия»).
- Фикс не нужен. Оркестратор принимает DoD 5 с выжимкой. Если нужна
  буквальная формулировка, сократить до одной ссылки с сохранением
  95 строк и непустого якоря `#L18-L28`.

### N2 — nit: дата append-записи P2

- Где: [decisions.md 191](../../decisions.md#L191); DoD 11 —
  [breakdown.md 200–204](breakdown.md#L200-L204).
- Что: DoD 11 задаёт «append-запись 2026-12-01»; запись датирована
  2026-12-25 с пометкой «карточка создана 2026-12-01». Отступление описано
  в [coder.md 3–5](coder.md#L3-L5).
- Фикс не нужен. Оркестратор явно принимает отступление при проверке
  по DoD.

### N3 — nit: формулировка второго advisory в записи chore

- Где: [CHANGELOG.md 391–395](../../../CHANGELOG.md#L391-L395).
- Что: «два high-advisory (CVE-2026-128145 и CVE-2026-136570, DoS при
  разборе JSON)». По [chore-stj/coder.md 46–48](../chore-stj/coder.md#L46-L48)
  первый — DoS по CPU при разборе JSON, второй — DoS по памяти через
  неограниченное кэширование имён свойств.
- Фикс: «(CPU-DoS при разборе JSON и DoS по памяти)». Запись chore, не P2;
  не блокер. Если правка S1 идёт тем же проходом, можно учесть и её.

### N4 — nit: `done` ставится до вердикта reviewer

- Где: [roadmap.md 1277](../../roadmap.md#L1277); порядок — [coder.md
  257–271](coder.md#L257-L271).
- Что: ячейка P2 уже `done`, а карточка в «Приёмке» перечисляет проверку
  reviewer ([breakdown.md 254–255](breakdown.md#L254-L255)). DoD 1–16 и
  правило [roadmap 1314–1315](../../roadmap.md#L1314-L1315) проверку
  reviewer не требуют, поэтому это не дефект.
- Фикс: не нужен при APPROVE. Оркестратор не коммитит до вердикта по этому
  файлу. При REQUEST CHANGES — вернуть ячейку в `in progress` и записать
  причину в `coder.md`.

## Проверено, находок нет

- Якоря чужих журналов на изменённые файлы указывают на непустые строки:
  stage-runbook 22–26, 39–55, 75–81; dotnet-acceptance 59–66, 63–64,
  78–95; docs-quality 8–10, 12–16, 18–28; code-review 8; git-workflow
  18–19; qa-verification 12–29, 12–45.
- `qa-verification/SKILL.md` не заканчивается переводом строки. Это было
  в `HEAD`, diff не вводит; `wc -l` = 66, awk = 67. Счёт карточки «67
  (awk)» — принят; править в этой задаче не нужно.
- Счёт 9 P2-файлов в `qa.md` при повторной приёмке верен: roadmap тогда
  был возвращён к `HEAD` (B3). После финального `done` — 10 файлов; журнал
  tester исправлять не нужно.
- Строчные «кодеру/кодера» в `qa-verification` и `orchestration`, слово
  «Кодер» в description `coder`/`coder-deep` — вне объёма карточки и
  конфигов; не finding.
- Историческая запись P2b в `CHANGELOG.md` («P2 — in progress») не
  переписана — верно (append-only).
- Nit P2a N2, N6–N8, кандидаты аудита, P3 и `Directory.Packages.props` не
  включены в findings.

## Next

1. Оркестратор решает S1: правка одной строки в незакоммиченной записи
   [decisions.md 198](../../decisions.md#L198) — coder; затем проверка
   `check-docs.sh` coder-ом (направленно) и оркестратором. N1, N2 —
   принять явно; N3 — по желанию.
2. Повторный ревью не нужен, если правка только S1; оркестратор
   сверяет строку сам.
3. Коммит — владелец; тег не ставится; ячейка P2 уже `done`.

## Правка формата ссылки

Дата: 2026-12-26. Вердикт APPROVE, findings и история не менялись.

- Факт: полный `bash scripts/check-docs.sh` после создания файла дал
  1 WARNING — голая запись о строке 237 файла README в таблице DoD 7
  (строка 43).
- Исправление: запись заменена на markdown-ссылку
  [`README.md:237`](../../../README.md#L237) (путь от `docs/work/process-p2c/`).
  Других правок в таблице и отчёте нет.
- Контрольный прогон `check-docs.sh` выполняет оркестратор: shell в этой
  сессии ограничен git, reviewer скрипт не запускал.
