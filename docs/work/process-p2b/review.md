# P2-2-1-1 — review

- ID: `P2-2-1-1`
- Роль: reviewer
- Дата: 2026-11-30
- Карточка: [`breakdown.md`](breakdown.md)
- Входы: [`coder.md`](coder.md), [`qa.md`](qa.md), `docs/agents.md`,
  `docs/process.md`, `docs/roadmap.md`, затронутые policy-документы.
- Вердикт: **PASS** (APPROVE)
- Blocking: нет

Загружены: code-review, docs-quality

## Объём diff

Read-only `git diff HEAD` (HEAD `05be058`). Изменены только документы из
обеих таблиц «Файлы» карточки и журнал `docs/work/process-p2b/`:

- [`AGENTS.md`](../../../AGENTS.md),
  [`.opencode/skills/dotnet-acceptance/SKILL.md`](../../../.opencode/skills/dotnet-acceptance/SKILL.md),
  [`.opencode/skills/stage-runbook/SKILL.md`](../../../.opencode/skills/stage-runbook/SKILL.md),
  [`.opencode/skills/qa-verification/SKILL.md`](../../../.opencode/skills/qa-verification/SKILL.md),
  [`.opencode/skills/gigachat-contract/SKILL.md`](../../../.opencode/skills/gigachat-contract/SKILL.md),
  [`.opencode/agents/tester.md`](../../../.opencode/agents/tester.md),
  [`docs/process.md`](../../process.md),
  [`docs/roadmap.md`](../../roadmap.md),
  [`docs/decisions.md`](../../decisions.md),
  [`CHANGELOG.md`](../../../CHANGELOG.md).

Нет правок C#/`src/`, `tests/`, схемы БД, промптов GigaChat, `scripts/`,
конфигов моделей, `model`, `steps`, `permissions`, `opencode.jsonc`;
`git diff HEAD --name-only` подтверждает. В `tester.md` изменён только
пункт о `samples`/`failed_responses`. В `.opencode/agents/` — только
`tester.md`. Код/тесты не менялись.

## Проверка DoD 1–16 (карточка `breakdown.md`)

| DoD | Итог | Основание |
|---|---|---|
| 1 | PASS | `AGENTS.md`, «Приёмка перед отчётом»: полный набор (сборка 0/0, тесты, формат, `check-docs.sh`) один раз — tester; Fixtures — tester по условию (парсер/фикстуры/формат GigaChat); coder — направленные локальные проверки + точные команды, полный набор не повторяет; `--parse-samples samples` и `--replay-failed failed_responses` — только владелец вне агентной сессии; ссылка на `dotnet-acceptance`. Строк ≤250 (см. «Проверки»). |
| 2 | PASS | `dotnet-acceptance`: разделы «Coder», «Tester», «Владелец (вне агентной сессии)»; «Coder» — только направленные проверки + точные команды, без полного набора; «Tester» — полный набор один раз + Fixtures по условию; в агентных блоках нет `--replay-failed` и `--parse-samples samples`; real-data — «владелец, вне агентной сессии»; критерии успеха разделены по ролям; пороги 0/0, `exit=0`, без `WARNING`, фикстуры без исключений; тесты не ослаблены. Известное расхождение чисел 92/6 не в scope (см. «Границы»). |
| 3 | PASS | `qa-verification`: команды tester — build, тесты, format, `check-docs`, Fixtures по условию; `replay-failed` отсутствует; real-data — только владелец; «проверено владельцем, результат …»; до отчёта владельца — «не проверено», не PASS; наличие `samples/`, `failed_responses/` PASS не даёт; каталоги не создаются; учёт Q5. |
| 4 | PASS | `stage-runbook` §4: полный набор один раз — tester; coder — направленные проверки + точные команды в отчёте; Fixtures — tester по условию; real-data — владелец; ссылка на `dotnet-acceptance`; команды не дублируются. |
| 5 | PASS | `git diff HEAD -- .opencode/agents/`: только `tester.md`, только пункт о `samples`/`failed_responses`; `model`, `steps`, `permissions` побайтно прежние. |
| 6 | PASS | `docs/process.md`, «Раунды, бюджет, эскалация»: один пункт учёта на 5–10 задачах — wall-time по ролям, раунды доработки, PASS с первой попытки, повторные запуски из-за лимитов; tester фиксирует в `qa.md` по отчётам ролей; данные о времени/лимитах — в карточке. Строк ≤220 (см. «Проверки»). |
| 7 | PASS | `docs/roadmap.md`, DoD 3.2a: агентный пункт — полный набор у tester один раз, Fixtures по условию, coder — направленные проверки; пункт владельца — `--parse-samples samples` + `--replay-failed failed_responses` вне агентной сессии, результат в `qa.md` как «проверено владельцем, результат …»; новых пунктов нет; другие пункты DoD не тронуты. |
| 8 | PASS | `docs/roadmap.md`, «Вне этапов» (Q1): телеметрия OpenCode (A18) — плагин, метаданные и usage дочерних сессий, SQLite/JSONL, без PII; отложено; условие пересмотра — видимая телеметрия usage дочерних сессий; сейчас не реализуется. Бюджеты остаются мягкими (шаги), новых жёстких лимитов нет. |
| 9 | PASS | `docs/roadmap.md`, «Вне этапов» (A05/Q4): `scripts/acceptance.sh` — компактная сводка PASS/FAIL, полный вывод в файл, без PII; отложено до baseline-замеров на 5–10 задачах; сейчас не реализуется; скрипт не создан, `scripts/` не менялся. |
| 10 | PASS | `docs/decisions.md`, «Процесс и инструменты»: пять append-записей 2026-11-30 по решениям 1–5 (real-data у владельца; A04; Q1/A18; Q4; Q5) + append-уточнение A04 со ссылкой на карточку `P2-2-1-1` и на прежнюю запись о приёмке без дубля; `git diff` — только добавленные строки; прежние записи не переписаны; статусы `сделано (после коммита)` / `отложено` по терминам `AGENTS.md`. |
| 11 | PASS | Q2 не записан: нет нового правила планирования по лимитам Go. Собственный grep `Q2` (case-insensitive) по `docs/decisions.md`, `docs/roadmap.md`, `AGENTS.md` — пусто. |
| 12 | PASS | A02, A08, A09, A11, A14, A16, A17, A19, A20 не добавлены ни в roadmap, ни в decisions, ни как задачи. Собственный grep по `docs/roadmap.md`, `docs/decisions.md` — пусто. |
| 13 | PASS | `CHANGELOG.md`, `[Unreleased]`/`Изменено`: одна существующая запись уточнена (полный набор один раз у tester; coder — направленные проверки; real-data у владельца; A18 и `acceptance.sh` отложены; учёт 5–10 задач; DoD 3.2a не ослаблен); второй дублирующей записи нет; метки `Документация:` нет (смешанный коммит, менялся `.opencode/`); вышедшие версии не переписаны. |
| 14 | PASS | `bash scripts/check-docs.sh` без WARNING; ссылки/якоря целы; один H1; проза ≤80; AGENTS ≤250; process.md ≤220. Итог checker — из `qa.md` (см. «Проверки»): после fix B1 `exit=0`, **0 WARNING**. Reviewer сам `check-docs.sh` не запускал (shell ограничен git). Собственный `git diff HEAD --check` — чисто. |
| 15 | PASS | `git diff HEAD --stat` / `--name-only`: только файлы из обеих таблиц «Файлы» + журналы ролей; нет C#, тестов, конфигов моделей, `steps`, `permissions`, `opencode.jsonc`, `scripts/`. Статусы 3.1–3.6 и их DoD, порядок этапов и вехи — прежние; менялись только формулировки агентного пункта и real-data в 3.2a. **A04:** полный набор — tester один раз; coder — только направленные проверки. **Первый полный прогон coder** (build 0/0, тесты 198/0/0, format exit=0, check-docs 0 WARNING) по первой версии карточки до уточнения A04 сохранён в `coder.md` («Переходный факт» + append) как разовый переходный факт с причиной, **не как процедура**; повторно coder полный набор не запускал (`git diff --check`, точечные grep, `check-docs.sh`, после правки журнала — якорь). Fixtures не запускались: парсер/фикстуры/формат GigaChat не менялись. **Tester** выполнил одну финальную независимую приёмку полного набора; полный набор не повторялся. |
| 16 | PASS | `gigachat-contract`, «Проверки»: `--replay-failed failed_responses` убран из агентских проверок и помечен «владелец, вне агентной сессии»; `--parse-samples tests/Fixtures` — приёмка у tester один раз при изменениях блоков описания, не у coder; test-first и тесты `JobAnalyzerDtoTests`/промпта/repair не менялись. |

## Согласованность A04 (tester full acceptance one time, coder targeted)

- **AGENTS.md** — полный набор один раз tester; coder — направленные
  проверки + точные команды; Fixtures — tester по условию; real-data —
  владелец.
- **dotnet-acceptance** — «Coder» без полного набора; «Tester» полный
  набор один раз; критерии успеха по ролям; в агентных блоках нет replay
  и `parse-samples samples`.
- **stage-runbook §4** — то же разделение, ссылка на `dotnet-acceptance`,
  команды не дублируются.
- **roadmap DoD 3.2a** — агентный пункт + пункт владельца.
- **decisions.md** — append-уточнение A04; прежние записи не переписаны.
- **CHANGELOG** — одна уточнённая запись `[Unreleased]`.
- **coder.md** — новая политика; точная целевая команда; первый полный
  прогон — разовый переходный факт, не процедура (`Переходный факт`).
- **qa.md** — tester полный набор один раз; финальный PASS после целевой
  перепроверки; полный build/test/format не повторялся.

## Owner-only real-data (B2/A06, Решение 1)

`--parse-samples samples` и `--replay-failed failed_responses` — только
владелец вне агентной сессии; агентная приёмка — `tests/Fixtures`.
В агентных блоках команд нет. Результат tester записывает в `qa.md` как
«проверено владельцем, результат …»; до отчёта владельца — «не
проверено», не PASS; наличие каталогов PASS не даёт; каталоги `samples/`,
`failed_responses/` не создаются. README/CLI не менялись: команды
остаются продуктовыми для владельца. `hh-fixtures` не менялся.
В `qa.md`, раздел «Real-data»: `--parse-samples samples` — не проверено;
`--replay-failed failed_responses` — не проверено. Согласовано в
`tester.md`, `qa-verification`, `gigachat-contract`, `dotnet-acceptance`
(«Владелец» + критерии), roadmap «пункт владельца», decisions.

## Q1 / Q4 / Q5

- **Q1:** бюджеты мягкие (шаги); A18 телеметрия отложена — roadmap
  «Вне этапов» + decisions append; ничего не реализовано.
- **Q4/A05:** `scripts/acceptance.sh` отложен до baseline 5–10 задач —
  roadmap «Вне этапов» + decisions append; скрипт не создан.
- **Q5:** ручной учёт на 5–10 задачах — `docs/process.md` + decisions
  append; tester фиксирует в `qa.md` по отчётам ролей; `qa.md` содержит
  раздел «Учёт процесса», задача 1 из 5–10, неугаданные метрики честно
  «не передано / не измерено».

## Q2 и нерешённые пункты аудита

- **Q2** (правило планирования по лимитам Go) — не записан ни в один
  документ; собственный grep `Q2` по `docs/decisions.md`,
  `docs/roadmap.md`, `AGENTS.md` — пусто.
- **A02, A08, A09, A11, A14, A16, A17, A19, A20** — не включены, не
  отложены явно; собственный grep по roadmap/decisions — пусто; остаются
  кандидатами в разборе.
- В область задачи входят только A04, A06/B2, A05/Q4, A18/Q1, Q5, Q1, Q4;
  Q2 не записывается.

## Статусы продукта

`docs/roadmap.md`: diff — только блок DoD 3.2a и две строки «Вне
этапов»; статусы этапов 3.1–3.6, их порядок, вехи и прочие DoD не
изменены; новых пунктов нет; продуктовые статусы/код не затронуты.

## Changelog / decisions / roadmap согласованы

Один факт — один владелец: приёмка — `AGENTS.md` + `dotnet-acceptance`
(выжимки в `stage-runbook`, `qa-verification`, roadmap со ссылкой);
real-data — `dotnet-acceptance` «Владелец» + `qa-verification` +
roadmap «пункт владельца»; отложенное — roadmap «Вне этапов» +
decisions append; учёт 5–10 — `docs/process.md` + `qa-verification`.
Нет дублирующих противоречивых записей CHANGELOG; прежние записи
`decisions.md` append-only; вышедшие версии CHANGELOG не переписаны.

## Ссылки и якоря

Формат markdown-ссылок с `#L` для кода сохранён; голых `путь:строка`
нет; ссылки на документы корректны относительно `docs/work/process-p2b/`.
Итог `bash scripts/check-docs.sh` — из `qa.md` (факт, не мой прогон):
после fix B1 `exit=0`, 0 WARNING; первичный прогон с 1 WARNING
(`SKILL.md#L88-L90`, пустая строка 88) сохранён как история; правка
якоря `SKILL.md#L88-L90` → `SKILL.md#L89-L91`; coder сообщил при правке
своего журнала 3 WARNING в `qa.md`, закрыты tester (addendum B1).
Собственный `git diff HEAD --check` — чисто.

## qa.md: хвост и первичный FAIL

- **Случайный сериализованный хвост удалён.** `qa.md` завершается
  обычной markdown-строкой «Загружены: qa-verification,
  dotnet-acceptance.»; JSON/XML/сериализованных данных после неё нет;
  прочитан файл целиком (131 строка).
- **Первичный FAIL честно сохранён как история.** Вердикт помечает
  «первичный прогон — FAIL, сохранён как история»; строка 4 таблицы —
  первичный `check-docs` 1 WARNING, после B1 0 WARNING; DoD 14; раздел
  «Баг-репорт B1 (история)» (шаг/ожидание/факт/улика/минимальный
  фикс/статус); «Addendum — закрытие B1»; раздел «Учёт процесса»,
  `PASS с первой попытки`: coder PASS, tester FAIL→PASS. История не
  переписана.
- **Финальный PASS подтверждён только фактом targeted recheck.**
  После B1 (правка только якоря в `coder.md`, не код) повторён лишь
  `bash scripts/check-docs.sh` (`exit=0`, 0 WARNING) + `git diff
  --check` (чисто); полный build/test/format **не** перезапускался.
  Fixtures и real-data команды не запускались.

## Применённые проверки (этот прогон reviewer)

Собственные read-only проверки (grep-инструмент + `read` + git read-only;
shell ограничен `git status/diff/log/show`; `check-docs.sh` и
build/test/format **reviewer не запускал**, не запускал Fixtures и
real-data, не трогал конфиги/permissions):

- `git diff HEAD` / `--stat` / `--name-only` — объём; только 10 policy-документов + `docs/work/process-p2b/`.
- `git diff HEAD -- .opencode/agents/` — только `tester.md`, один пункт.
- `git diff HEAD -- docs/decisions.md` — только добавленные строки.
- `git diff HEAD -- docs/roadmap.md` — только DoD 3.2a + 2 строки «Вне этапов»; статусы не изменены.
- `git diff HEAD --check` — чисто, exit=0.
- `git log -1 --format=%h` — HEAD `05be058`.
- grep `тот же набор` (AGENTS, CHANGELOG, dotnet-acceptance, stage-runbook, roadmap) — пусто.
- grep `направленн` (AGENTS, dotnet-acceptance, stage-runbook, roadmap) — 4 файла.
- grep `coder — сборка|coder — build|Coder и tester` (AGENTS, скиллы, roadmap, CHANGELOG) — пусто.
- grep `replay-failed` (AGENTS, dotnet-acceptance, qa-verification, gigachat-contract) — только контекст «владелец».
- grep `parse-samples samples` (AGENTS, скиллы, roadmap) — только владелец; в DoD roadmap — пункт владельца. (Вне scope: README продуктовая команда владельца; прежние `docs/work`.)
- grep `parse-samples tests/Fixtures` (gigachat-contract) — tester один раз, не coder.
- grep `проверено владельцем` (qa-verification, roadmap) — в обоих.
- grep `acceptance.sh|телеметр` (roadmap) — обе строки в «Вне этапов».
- grep `Q2` case-insensitive (decisions, roadmap, AGENTS) — пусто.
- grep `A02|A08|A09|A11|A14|A16|A17|A19|A20` (roadmap, decisions) — пусто.
- grep `переходн` (`docs/work/process-p2b/coder.md`) — первый полный прогон — разовый переходный факт, не процедура.
- `read` полных файлов; `qa.md`, `coder.md`, `breakdown.md` прочитаны; qa.md — без сериализованного хвоста.

**Не независимо проверены reviewer (`не запускались`):** `bash
scripts/check-docs.sh` (итог взят фактом из `qa.md`: после fixes
`exit=0`, 0 WARNING); `wc -l` (shell ограничен git; строки считаны по
выводу `read` и значения из отчётов tester/coder; AGENTS ~140 ≤250,
process.md ~139 ≤220); полный build/test/format; `--parse-samples
tests/Fixtures`; real-data; остальные grep-проверки карточки сверх
перечисленных. Выводы по ним опираются на `coder.md`/`qa.md`, а не на
собственный прогон.

**check-docs (факт из qa.md):** после fix B1 `bash scripts/check-docs.sh`
`exit=0`, **0 WARNING**. Этот факт подтверждён tester; reviewer не
запускал. Для `review.md` свой прогон check-docs недоступен; собственный
`git diff --check` чист.

## Границы этапа

Работ вне этапа не предлагаю. Известное вне scope, не finding: устаревшие
числа `dotnet-acceptance` (базовое 92 теста, 6 фикстур при факте 198)
намеренно не правятся карточкой («отдельное расхождение»); Q2,
A02/A08/A09/A11/A14/A16/A17/A19/A20 не записываются; README/CLI и
`hh-fixtures` не меняются; A18 и `acceptance.sh` только отложены в
roadmap «Вне этапов», не реализованы; DoD 3.2a не ослаблен.

## Findings

### Blocking

нет

### Should fix

нет

### Nit

нет

## Next

Оркестратору: DoD 1–16 закрыты, границы карточки соблюдены, A04 и
owner-only real-data согласованы, Q1/Q4/Q5 учтены, Q2 и нерешённые
A02/A08/A09/A11/A14/A16/A17/A19/A20 не внесены, статусы продукта
неизменны, конфиги/permissions/код/тесты не менялись, changelog/
decisions/roadmap согласованы, ссылки/якоря и `check-docs` (0 WARNING
из qa.md) целы, qa.md без сериализованного хвоста, первичный FAIL
сохранён как история, финальный PASS подтверждён целевой перепроверкой,
полный набор выполнен ровно tester один раз (переходный coder-прогон
зафиксирован как разовый факт, не повторялся). Не независимо
перепроверялись reviewer: `check-docs.sh`, `wc -l`, полный
build/test/format, Fixtures, real-data (см. выше). Готово к commit
владельцем.

Загружены: code-review, docs-quality
