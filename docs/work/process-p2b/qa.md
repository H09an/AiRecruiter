# P2-2-1-1 — финальная приёмка (tester)

- ID: `P2-2-1-1`
- Карточка: [`breakdown.md`](breakdown.md)
- Отчёт кодера: [`coder.md`](coder.md)
- Вердикт: **PASS** (после исправления B1 coder; первичный прогон —
  FAIL, сохранён как история ниже)
- Blocking: нет (B1 закрыт coder, см. addendum)
- Next: reviewer — ревью diff по DoD.

## Загруженные скиллы

`Загружены: qa-verification, dotnet-acceptance`

- `qa-verification` — PASS после B1: полный checker без WARNING;
  остальные пункты проверены по карточке.
- `dotnet-acceptance` — PASS: build 0/0, тесты 198/0/0, format exit=0;
  `check-docs.sh` — 0 WARNING; Fixtures и real-data не запускались по
  условиям карточки.

## Полный набор (один раз)

| # | Команда | Фактический результат | Итог |
|---|---|---|---|
| 1 | `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | «Сборка успешно завершена», Предупреждений: 0, Ошибок: 0, 00:00:04.86 | PASS |
| 2 | `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | «Пройден!»: не пройдено 0, пройдено 198, пропущено 0, всего 198 | PASS |
| 3 | `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | exit=0 | PASS |
| 4 | `bash scripts/check-docs.sh` | первичный прогон: exit=0; 1 WARNING: `docs/work/process-p2b/coder.md` — `SKILL.md#L88-L90`: строка 88 пустая (исторический факт первого прогона); после B1 — exit=0, 0 WARNING | PASS (после B1) |

- `--parse-samples tests/Fixtures` не запускался: парсер, фикстуры и
  формат ответа GigaChat не менялись.
- `--parse-samples samples` и `--replay-failed failed_responses` не
  запускались: real-data выполняет владелец вне агентной сессии.
- Сеть и GigaChat не использовались.

## DoD 1–16

| DoD | Итог | Улика / команда |
|---|---|---|
| 1 | PASS | AGENTS «Приёмка перед отчётом»: tester — полный набор один раз, Fixtures по условию; coder — направленные проверки; real-data — владелец; ссылка на `dotnet-acceptance`; `wc -l AGENTS.md` = 140 ≤ 250 |
| 2 | PASS | `dotnet-acceptance`: разделы «Coder», «Tester», «Владелец (вне агентной сессии)»; в агентных блоках нет `--replay-failed` и `--parse-samples samples`; real-data — «вне агентной сессии»; критерии по ролям |
| 3 | PASS | `qa-verification`: команды tester — build, тесты, format, check-docs, Fixtures по условию; replay отсутствует; real-data — владелец; «проверено владельцем, результат …»; до отчёта — «не проверено» |
| 4 | PASS | `stage-runbook` §4: coder — целевые проверки; tester — полный набор один раз; Fixtures по условию; real-data — владелец; ссылка на `dotnet-acceptance`; команды не дублируются |
| 5 | PASS | `git diff -- .opencode/agents/`: только `tester.md`, только пункт о `samples`/`failed_responses`; `model`, `steps`, `permissions` без правок |
| 6 | PASS | `docs/process.md`, «Раунды, бюджет, эскалация»: один пункт учёта 5–10 задач; 139 ≤ 220 |
| 7 | PASS | `roadmap` DoD 3.2a: агентный пункт — полный набор у tester один раз, Fixtures по условию, coder — целевые проверки; пункт владельца — `samples`, replay, «проверено владельцем»; прочие пункты и статусы не тронуты |
| 8 | PASS | `roadmap` «Вне этапов»: A18 — телеметрия OpenCode отложена, условие пересмотра — видимый usage дочерних сессий |
| 9 | PASS | `roadmap` «Вне этапов»: `scripts/acceptance.sh` отложен до baseline-замеров 5–10 задач |
| 10 | PASS | `decisions.md`: пять append-записей 2026-11-30 и append-уточнение A04; прежние записи не переписаны; статусы «сделано (после коммита)» / «отложено» |
| 11 | PASS | `grep -in 'Q2'` по decisions, roadmap, AGENTS — пусто |
| 12 | PASS | `grep -n 'A02\|A08\|A09\|A11\|A14\|A16\|A17\|A19\|A20'` по roadmap, decisions — пусто |
| 13 | PASS | `CHANGELOG` `[Unreleased]`/`Изменено`: разделение приёмки, real-data, A18 и `acceptance.sh`, учёт; метки `Документация:` нет; второй дублирующей записи нет |
| 14 | PASS | `bash scripts/check-docs.sh`: после исправления B1 coder — exit=0, 0 WARNING (см. addendum). Первичный прогон — FAIL (история, B1) |
| 15 | PASS | `git diff --stat`: 10 файлов из таблицы «Файлы»; C#, тесты, конфиги моделей, `permissions`, `opencode.jsonc`, статусы 3.1–3.6 не тронуты; coder полный набор не повторял |
| 16 | PASS | `gigachat-contract`, «Проверки»: replay — владелец вне агентной сессии; Fixtures — приёмка у tester один раз; test-first не менялся |

Механические проверки DoD карточки (`grep`-проверки) выполнены:
`тот же набор` — пусто; `направленн` — есть во всех четырёх файлах;
`coder — сборка`/`coder — build`/`Coder и tester` — пусто;
`replay-failed` и `parse-samples samples` — только в контексте владельца;
`проверено владельцем` — в qa-verification и roadmap;
`acceptance.sh` и `телеметр` — обе строки в «Вне этапов»;
`Q2` и запрещённые A-пункты — пусто; `wc -l` — AGENTS 140, process.md 139.

## Coder anchors / голые ссылки

- Якорь [`coder.md:158`](coder.md#L158) в первом прогоне указывал на
  `SKILL.md#L88-L90` и давал WARNING (пустая строка 88; заголовок
  «### Владелец, real-data» на строке 87, содержимое 89–90). После
  исправления coder якорь — `SKILL.md#L89-L91`, `check-docs.sh` — 0
  WARNING. Это исторический факт первого прогона.
- Остальные якоря `coder.md` на `AGENTS`, `dotnet-acceptance`,
  `stage-runbook`, `roadmap`, `decisions`, `CHANGELOG` — WARNING
  отсутствуют.
- Голых записей вида `путь:строка` в проверяемых документах не
  обнаружено (`check-docs.sh` прошёл бы без B1).

## Real-data (владелец, вне агентной сессии)

- `--parse-samples samples` — не проверено (не запускалось агентом).
- `--replay-failed failed_responses` — не проверено (не запускалось
  агентом).
- Наличие каталогов `samples/` и `failed_responses/` PASS не даёт.
- До отчёта владельца — «не проверено», не PASS.

## Учёт процесса (Q5, baseline, задача 1 из 5–10)

Источники: `breakdown.md`, `coder.md`, этот `qa.md`. Данные о времени
и лимитах в карточке не переданы; не угадываются.

| Метрика | Значение | Источник / примечание |
|---|---|---|
| Роль planner | не передано / не измерено | wall-time в артефактах не указан |
| Роль coder | не передано / не измерено | wall-time в `coder.md` не указан |
| Роль tester | не передано / не измерено | wall-time в этом отчёте не измерялся |
| Роль reviewer | не передано / не измерено | reviewer ещё не запускался |
| Раунды доработки | не передано | в артефактах нет счётчика раундов |
| PASS с первой попытки | coder — PASS (по `coder.md`); tester — FAIL на первом прогоне (B1), затем PASS | `coder.md` вердикт PASS; этот прогон — 1 WARNING, затем 0 |
| Повторные запуски из-за лимитов | не передано / не измерено | данные о лимитах не переданы в карточке |
| Переходный полный прогон coder | разовый, до уточнения A04 | `coder.md`, раздел «Переходный факт»: build 0/0, тесты 198, format exit=0, check-docs 0 WARNING по старой карточке; не процедура, повторно не запускался |

## Баг-репорт B1 (история)

- Задача: `P2-2-1-1`.
- Шаг: `bash scripts/check-docs.sh`.
- Ожидание: checker завершается без WARNING.
- Факт (первый прогон): exit=0, одно WARNING —
  `docs/work/process-p2b/coder.md — SKILL.md#L88-L90: строка 88 пустая`.
- Улика: вывод `bash scripts/check-docs.sh` (см. выше).
- Минимальный фикс: coder меняет якорь на непустую строку
  (`#L89-L91`) и повторяет `bash scripts/check-docs.sh`.
  `coder.md` принадлежит coder; tester его не правит.
- Статус: закрыт coder (см. addendum).

## Addendum — закрытие B1

- Coder исправил якорь в `docs/work/process-p2b/coder.md` с
  `SKILL.md#L88-L90` на `SKILL.md#L89-L91` и добавил append-уточнение.
- Повторный `bash scripts/check-docs.sh` после правок tester:
  exit=0, WARNING отсутствуют.
- `git diff --check`: exit=0, пусто.
- Полный build/test/format повторно не запускался; исторически выполнен
  один раз (build 0/0, тесты 198/0/0, format exit=0).
- Fixtures и real-data команды не запускались.

## Итог

PASS: DoD 1–16 закрыты, build/test/format PASS, check-docs 0 WARNING.
B1 закрыт. Real-data не проверено (владелец, вне агентной сессии).

Загружены: qa-verification, dotnet-acceptance.