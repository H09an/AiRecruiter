# Отчёт coder — chore-planner-provider-1-1-1

Задача: постоянный перевод planner на провайдер opencode
(`opencode/deepseek-v4.1-flash-free#max`) по решению владельца 2026-12-28
(два отказа OpenRouter «User not found» на 1214).

## Preflight

- `git rev-parse --short HEAD` → `98e684a` — совпал с ожидаемым.
- `git status --short` — дерево чистое.

## Изменённые файлы

- [.opencode/agents/planner.md:4](../../../.opencode/agents/planner.md#L4) —
  `model: opencode/deepseek-v4.1-flash-free#max`; только эта строка,
  steps/permissions/текст роли не менялись.
- [docs/agents.md:14](../../../docs/agents.md#L14) — ячейка модели planner в
  ростере.
- [docs/agents.md:29-30](../../../docs/agents.md#L29-L30) — обоснование:
  модель через провайдер opencode (free), уровень max; формулировка про
  OpenRouter убрана.
- [docs/agents.md:49-56](../../../docs/agents.md#L49-L56) — абзац переписан:
  planner на opencode (free, постоянная); OpenRouter не используется ни одной
  ролью; правило об orchestrator-варианте сохранено; proxy-переменные и
  правило сетевой ошибки приведены к planner/opencode.
- [docs/agents.md:114-115](../../../docs/agents.md#L114-L115) — пункт
  «Эскалация и fallback» приведён к новому состоянию.
- [docs/decisions.md:218-229](../../../docs/decisions.md#L218-L229) —
  append-запись 2026-12-28; прежние записи (матрица 2026-11-30, запись
  2026-12-26, в части planner устарели) не переписаны.
- [CHANGELOG.md:82-88](../../../CHANGELOG.md#L82-L88) — одна запись в
  `[Unreleased]`/Изменено, без метки «Документация:»; прежние записи целы.

Прочие конфиги `.opencode/agents/`, код, тесты, `scripts/`,
`opencode.jsonc`, roadmap, исторические записи — не тронуты. Тесты не
менялись и не добавлялись (изменения не затрагивают код).

## Сохранение якорей

Абзацы `docs/agents.md` приведены к прежнему числу строк (обоснование — 2,
абзац 49–56 — 8, пункт эскалации — 2); `wc -l` до/после — 115 = 115, якоря
старых журналов на `docs/agents.md` не сдвинуты. Inline-code в новых строках
не переносится.

## Направленные проверки (полный набор не запускался — за tester)

- `bash scripts/check-docs.sh` → exit=0; WARNING: 2, оба дословно
  воспроизводятся на HEAD `98e684a` (проверено `git stash` → прогон →
  `git stash pop`): голые записи [agents.md:14](../../../docs/agents.md#L14)
  и [planner.md:4](../../../.opencode/agents/planner.md#L4) в чужом
  журнале `docs/work/chore-planner-model/qa.md` прошлой задачи. Новых
  WARNING от моих правок нет (сдвиги строк устранены). Журналы других ролей
  не правлю — вынесено оркестратору.
- `git diff --check` — чисто.
- `python3` подсчёт символов: строки >80 в изменённых файлах — только
  заранее существовавшие (таблицы ростера/прав/матриц, старые строки
  CHANGELOG, описание в
  [planner.md:2](../../../.opencode/agents/planner.md#L2)); все вновь
  добавленные строки ≤80.
- `grep -n 'deepseek-v4.1-flash-free' .opencode/agents/planner.md
  docs/agents.md` —
  [planner.md:4](../../../.opencode/agents/planner.md#L4),
  [agents.md:14](../../../docs/agents.md#L14) — на месте.
- `grep -n 'openrouter' .opencode/agents/planner.md` — пусто (rc=1).
- `grep -in 'штатный пользователь OpenRouter\|Ключ OpenRouter — только
  планировщик' docs/agents.md` — пусто (rc=1).
- `git diff .opencode/agents/` — только `planner.md`, только строка `model`.
- `git diff --stat` — ровно 4 файла: `.opencode/agents/planner.md` (2 ±),
  `docs/agents.md` (12 ±), `docs/decisions.md` (+12), `CHANGELOG.md` (+7) +
  этот журнал.
- `git diff docs/decisions.md CHANGELOG.md` — удалённых строк 0
  (append-only).

## Риски

- Предсуществующие 2 WARNING в `chore-planner-model/qa.md` — чужой журнал,
  вне моих границ; оркестратор решает, кто его чинит.
- Q5: задача 7 из 5–10; время/лимиты не переданы — не угаданы.

Загружены: stage-runbook (preflight 98e684a, чистое дерево, порядок
выполнен), docs-quality (строки ≤80 для новых строк, inline-code не
переносится, Keep a Changelog без «Документация:» для смешанного
.opencode-коммита, append-only), dotnet-acceptance (направленные проверки
выполнены, точные команды и результаты выше; полный набор не запускался).

## Правка формата ссылок (2026-12-28)

Факт: `bash scripts/check-docs.sh` давал 10 WARNING в этом журнале — 7
ссылок «файл не найден» (относительные пути от корня вместо пути от
каталога журнала) и 3 голые записи `путь:строка`. Содержание отчёта и
историю не менял. Исправление: все ссылки на файлы приведены к
относительному пути от `docs/work/chore-planner-provider/` с префиксом
`../../../` ([planner.md](../../../.opencode/agents/planner.md#L4),
[agents.md](../../../docs/agents.md#L14),
[agents.md](../../../docs/agents.md#L29-L30),
[agents.md](../../../docs/agents.md#L49-L56),
[agents.md](../../../docs/agents.md#L114-L115),
[decisions.md](../../../docs/decisions.md#L218-L229),
[CHANGELOG.md](../../../CHANGELOG.md#L82-L88)); голые записи оформлены
markdown-ссылками с якорем `#L`. Якоря сверены по текущим файлам: строки
существуют, непустые и соответствуют описанному тексту. Оставшиеся 2
WARNING в чужом журнале `chore-planner-model/qa.md` — не мой периметр,
правит tester.
