# P2-2-1-1: отчёт coder

- ID: `P2-2-1-1`
- Роль: coder
- Дата: 2026-11-30
- Карточка: [`breakdown.md`](breakdown.md)
- Вердикт: **PASS**

## Загруженные скиллы

`Загружены: stage-runbook, docs-quality, dotnet-acceptance`

- `stage-runbook` — PASS: preflight HEAD `05be058`, дерево чистое,
  кроме нового каталога карточки; порядок этапа и приёмка по §4
  соблюдены.
- `docs-quality` — PASS: один H1, проза ≤80 колонок (таблицы, код и
  ссылки не переносятся), относительные ссылки с `#L`, запись в
  `CHANGELOG.md` в `[Unreleased]` без метки `Документация:`.
- `dotnet-acceptance` — PASS: build 0/0, тесты 198/0/0, format exit=0,
  `check-docs.sh` без WARNING; parse/replay не запускались, причина
  ниже.

## Файлы

| Файл | Правка |
|---|---|
| [`AGENTS.md:60-65`](../../../AGENTS.md#L60-L65) | пункт «Приёмка перед отчётом»: coder — build/тесты/format/check-docs; tester — тот же набор один раз и Fixtures по условию; real-data — только владелец; ссылка на `dotnet-acceptance` |
| [`dotnet-acceptance/SKILL.md:24-65`](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L24-L65) | разделы «Coder», «Tester», «Владелец (вне агентной сессии)», критерии успеха по ролям; агентные команды без replay и `samples`; числа 92/6 не тронуты |
| [`qa-verification/SKILL.md:12-45`](../../../.opencode/skills/qa-verification/SKILL.md#L12-L45) | команды tester без replay; Fixtures по условию; real-data — владелец; «проверено владельцем, результат …»; учёт процесса 5–10 задач |
| [`stage-runbook/SKILL.md:55-61`](../../../.opencode/skills/stage-runbook/SKILL.md#L55-L61) | §4: краткое разделение ролей, ссылка на `dotnet-acceptance`, команды не дублируются |
| [`gigachat-contract/SKILL.md:53-61`](../../../.opencode/skills/gigachat-contract/SKILL.md#L53-L61) | replay — только владелец; Fixtures — приёмка у tester один раз |
| [`tester.md:50-52`](../../../.opencode/agents/tester.md#L50-L52) | только пункт о `samples`/`failed_responses`; `model`, `steps`, `permissions` побайтно прежние |
| [`docs/process.md:72-75`](../../process.md#L72-L75) | один пункт учёта на 5–10 задачах; 139 строк ≤ 220 |
| [`docs/roadmap.md:607-614`](../../roadmap.md#L607-L614) | DoD 3.2a: агентный пункт + пункт владельца; статусы 3.1–3.6 не менялись |
| [`docs/roadmap.md:1247-1248`](../../roadmap.md#L1247-L1248) | «Вне этапов»: строки A18 и `scripts/acceptance.sh` |
| [`docs/decisions.md:167-181`](../../decisions.md#L167-L181) | пять append-записей 2026-11-30 по решениям 1–5 |
| [`CHANGELOG.md:82-88`](../../../CHANGELOG.md#L82-L88) | запись в `[Unreleased]`/`Изменено` без метки `Документация:` |

## DoD

| DoD | Статус | Как проверено |
|---|---|---|
| 1 | PASS | AGENTS: coder — build/тесты/format/check-docs; tester — один раз и Fixtures по условию; real-data — владелец; ссылка на скилл; `wc -l` = 138 ≤ 250 |
| 2 | PASS | dotnet-acceptance: разделы Coder/Tester/Владелец; в агентных блоках нет `--replay-failed` и `--parse-samples samples`; Fixtures — только tester по условию; real-data — «вне агентной сессии»; критерии по ролям; тесты не ослаблены |
| 3 | PASS | qa-verification: команды tester — build, тесты, format, check-docs, Fixtures по условию; replay отсутствует; real-data — владелец; «проверено владельцем, результат …»; до отчёта — «не проверено»; каталоги PASS не дают |
| 4 | PASS | stage-runbook §4: coder — build/тесты/format/check-docs, tester — полный набор один раз и Fixtures по условию, real-data — владелец; ссылка на `dotnet-acceptance`; команды не дублируются |
| 5 | PASS | `git diff -- .opencode/agents/`: только `tester.md`, только пункт о `samples`/`failed_responses`; `model`, `steps`, `permissions` без правок |
| 6 | PASS | process.md, «Раунды, бюджет, эскалация»: один пункт учёта 5–10 задач; 139 ≤ 220 |
| 7 | PASS | roadmap DoD 3.2a: агентный пункт — build 0/0, тесты, format, check-docs, Fixtures; пункт владельца — `samples`, replay, «проверено владельцем»; прочие пункты и статусы не тронуты |
| 8 | PASS | roadmap «Вне этапов»: A18 — телеметрия OpenCode отложена, условие пересмотра — видимый usage дочерних сессий; сейчас не реализуется |
| 9 | PASS | roadmap «Вне этапов»: `scripts/acceptance.sh` отложен до baseline-замеров 5–10 задач; сейчас не реализуется |
| 10 | PASS | decisions.md: пять append-записей 2026-11-30, прежние не переписаны; статусы «сделано (после коммита)» / «отложено» |
| 11 | PASS | `grep -in 'Q2'` по decisions, roadmap, AGENTS — пусто |
| 12 | PASS | `grep -n 'A02\|A08\|A09\|A11\|A14\|A16\|A17\|A19\|A20'` по roadmap, decisions — пусто |
| 13 | PASS | CHANGELOG `[Unreleased]`/`Изменено`: разделение приёмки, real-data, A18 и `acceptance.sh`, учёт; метки `Документация:` нет |
| 14 | PASS | `check-docs.sh` — 0 WARNING; ссылки и якоря целы; один H1; проза ≤80; AGENTS 138 ≤ 250, process.md 139 ≤ 220 |
| 15 | PASS | `git diff --stat` — 10 файлов из таблицы «Файлы» и каталог журналов; C#, тесты, конфиги моделей, `permissions`, `opencode.jsonc` не тронуты; статусы 3.1–3.6 прежние; build/tests/format/check-docs выполнены; Fixtures не запускались (парсер, фикстуры и формат GigaChat не менялись) |
| 16 | PASS | gigachat-contract, «Проверки»: replay — владелец вне агентной сессии; Fixtures — приёмка у tester один раз; test-first не менялся |

## Приёмка

- `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental
  -p:TreatWarningsAsErrors=true` — «Сборка успешно завершена»,
  `Предупреждений: 0`, `Ошибок: 0`.
- `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` —
  «Пройден!»: не пройдено 0, пройдено 198, пропущено 0, всего 198.
  Базовое число 92 в скилле устарело — известное расхождение, вне
  scope задачи, не правилось.
- `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` —
  exit=0.
- `bash scripts/check-docs.sh` — 0 WARNING.
- `--parse-samples tests/Fixtures` и `--replay-failed failed_responses`
  не запускались: парсер, фикстуры и формат ответа GigaChat не
  менялись; real-data выполняет владелец вне агентной сессии.
- Grep-проверки карточки: `replay-failed` и `parse-samples samples` —
  только в контексте владельца; `проверено владельцем` — в
  qa-verification и roadmap; `acceptance.sh` и «телеметр» — обе строки
  в «Вне этапов»; `Q2` и запрещённые A-пункты — пусто.
- `wc -l` — AGENTS 138, process.md 139.

## Регулировка сдвига строк

Правки добавили строки в `docs/roadmap.md` и
`dotnet-acceptance/SKILL.md`; из-за этого якоря `#L` в чужих журналах
[`process-p1/coder.md`](../process-p1/coder.md#L70) и
[`audit-chatgpt-2026-11-30/breakdown.md`](../audit-chatgpt-2026-11-30/breakdown.md#L44)
указывали на пустые строки. Чужие журналы не менялись; сдвиг выровнен
разбивкой DoD-блока 3.2a и пункта Tester так, чтобы каждый якорь
остался на непустой строке. `check-docs.sh` — 0 WARNING.

## Границы и риски

- Объём ограничен таблицей «Файлы» карточки: код C#, тесты, схема БД,
  промпты, `scripts/`, конфиги моделей, `permissions`,
  `opencode.jsonc` и статусы этапов не менялись.
- A18 и `acceptance.sh` записаны как «отложено» с адресом в roadmap,
  не как задачи; Q2 и прочие «новые» пункты аудита не включены.
- Риск: при будущих правках тех же файлов якоря чужих журналов снова
  сдвинутся; `check-docs.sh` обязателен перед отчётом.

## Blocking

Нет.

## Уточнение A04: append после уточнения карточки

- 2026-11-30 — карточка уточнена: полный набор build/тесты/format/
  `check-docs.sh` выполняет tester один раз; coder полный набор не
  повторяет и делает только направленные локальные проверки изменённых
  файлов. Разделы выше сохранены как история и не переписаны.

### Переходный факт

Полный прогон из раздела «Приёмка» выше (build 0/0, тесты 198, format
exit=0, `check-docs.sh` 0 WARNING) выполнен по первой версии карточки до
уточнения A04. Это разовый лишний переходный прогон, а не постоянная
процедура и не новый порядок: повторно coder полный набор не запускает.
Финальную независимую приёмку полного набора один раз выполняет tester.

### Новая политика приёмки

- Coder — только направленные локальные проверки изменённых файлов;
  точные команды и результаты — в отчёте.
- Tester — полный набор один раз за задачу.
- `--parse-samples tests/Fixtures` — tester по условию: парсер, фикстуры
  или формат GigaChat менялись.
- Real-data (`samples`, `failed_responses`) — владелец вне агентной
  сессии.

### Файлы дельты

| Файл | Правка |
|---|---|
| [`AGENTS.md:60-67`](../../../AGENTS.md#L60-L67) | tester — полный набор один раз, Fixtures по условию; coder — направленные проверки и точные команды в отчёте; real-data — владелец |
| [`dotnet-acceptance/SKILL.md:26-91`](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L26-L91) | «Coder» — направленные проверки без полного набора; «Tester» — полный набор один раз; успех разделён по ролям; числа 92/6 сохранены |
| [`stage-runbook/SKILL.md:55-62`](../../../.opencode/skills/stage-runbook/SKILL.md#L55-L62) | §4: coder — целевые проверки, tester — полный набор один раз, real-data — владелец; ссылка на `dotnet-acceptance` |
| [`roadmap.md:607-611`](../../roadmap.md#L607-L611) | агентный пункт DoD 3.2a: полный набор у tester один раз, Fixtures по условию, coder — целевые проверки; пункт владельца прежний |
| [`decisions.md:182-190`](../../decisions.md#L182-L190) | append-уточнение A04 после пяти записей; прежние записи не переписаны |
| [`CHANGELOG.md:82-91`](../../../CHANGELOG.md#L82-L91) | уточнена существующая запись `[Unreleased]`/`Изменено`; второй записи нет |

`qa-verification`, `gigachat-contract`, `tester.md`, `process.md`, код,
тесты, `scripts/`, конфиги и `opencode.jsonc` не менялись.

### Целевые проверки дельты

- `git diff --check` — пусто, exit=0.
- `grep -n 'тот же набор' AGENTS.md CHANGELOG.md
  .opencode/skills/dotnet-acceptance/SKILL.md
  .opencode/skills/stage-runbook/SKILL.md docs/roadmap.md` — пусто,
  exit=1: полный набор назван явно.
- `grep -n 'направленн'` по AGENTS, `dotnet-acceptance`,
  `stage-runbook`, roadmap — 5 совпадений, направленные проверки coder
  есть во всех четырёх файлах.
- `grep -n 'Coder и tester\|coder — сборка\|coder — build'` по AGENTS,
  скиллам, roadmap, CHANGELOG — пусто, exit=1.
- `grep -n 'replay-failed\|parse-samples samples'` по AGENTS и
  `dotnet-acceptance` — только блок владельца
  ([SKILL.md:63-64](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L63-L64))
  и критерии владельца
  ([SKILL.md:89-91](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L89-L91)).
- `grep -in 'Q2'` по decisions, roadmap, AGENTS — пусто; запрещённые
  A-пункты — пусто.
- `wc -l AGENTS.md docs/process.md` — 140 и 139: лимиты 250 и 220
  соблюдены.
- Ширина строк (скрипт на Python, без кода/таблиц/ссылок): новых строк
  свыше 80 нет; в файлах остались только прежние строки-ссылки и
  front-matter.
- `bash scripts/check-docs.sh`, build, тесты и format повторно не
  запускались: прямой запрет оркестратора в этом проходе; полный набор
  один раз выполняет tester.

DoD дельты: 1, 2, 4, 7, 10, 13 — выполнены; 15 — diff ограничен
таблицами «Файлы» и журналом coder; 14 (механическая проверка
`check-docs.sh`) делегирован tester по указанию оркестратора.

## Исправление якоря по blocking tester

- 2026-11-30 — tester сообщил blocking: в
  [`coder.md:160`](coder.md#L160) ссылка на критерии владельца начиналась
  с пустой строки 88 и давала WARNING `check-docs.sh`. Якорь заменён на
  фактически непустой диапазон
  [`SKILL.md:89-91`](../../../.opencode/skills/dotnet-acceptance/SKILL.md#L89-L91);
  содержимое прежнего отчёта не переписано.
- `bash scripts/check-docs.sh` — exit=0, но 3 WARNING: все в чужом
  журнале `qa.md`, там ссылка на `dotnet-acceptance` всё ещё начинается
  с пустой строки 88. `coder.md` предупреждений не даёт; `qa.md` coder
  не правит — исправление за tester.
- `git diff --check` — пусто, exit=0.
- build, тесты и format не запускались: правка только в журнале coder.
