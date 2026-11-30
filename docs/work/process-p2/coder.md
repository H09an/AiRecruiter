# P2-1-1-1 — модели reviewer и security: отчёт coder

- ID: `P2-1-1-1`
- Карточка: [`breakdown.md`](breakdown.md)
- Вердикт: PASS
- Blocking: нет
- Next: tester — механические пункты DoD, затем reviewer

## Что изменено

| Файл | Правка |
|---|---|
| [`reviewer.md`](../../../.opencode/agents/reviewer.md#L4) | `model:` → `opencode-go/claude-haiku-5-5#high` |
| [`security.md`](../../../.opencode/agents/security.md#L4) | `model:` → `opencode-go/qwen3.8-flash#xhigh` |
| [`docs/agents.md`](../../agents.md#L18) | ростер reviewer/security, обоснование трёх семейств, fallback orchestrator |
| [`docs/decisions.md`](../../decisions.md#L99) | решение 2026-11-30, запись free-overrides, политика OpenRouter для orchestrator |
| [`CHANGELOG.md`](../../../CHANGELOG.md#L79) | `[Unreleased]` / `Изменено`, без `Документация:` |
| [`docs/roadmap.md`](../../roadmap.md#L1270) | P2: `planned` → `in progress` |

Детали:

- В конфигах изменена только строка `model:`; `mode`, `steps` (20 и 25),
  блок `permissions` и тело промпта не тронуты — `git diff -U0` даёт ровно
  по одной замене на файл.
- [`tester.md`](../../../.opencode/agents/tester.md#L4) не изменён:
  `opencode-go/gpt-6-luna#high`, `steps: 30`; diff по файлу пуст.
- В `docs/agents.md` три проверяющих — три семейства на OpenCode Go
  (OpenAI, Anthropic, Qwen); уровни ролей прежние (reviewer high,
  security xhigh). Объём — 102 строки при лимите 200.
- В `docs/decisions.md` запись с моделями, причиной, условием возврата по
  триггерам карточки и явной оговоркой, что orchestrator, planner, coder и
  coder-deep не менялись; отдельная запись уточняет состав временных
  free-overrides по карточке и границу «только запуск».
- Временный override этого запуска (free-модель) в постоянные конфиги не
  записан: штатные модели reviewer/security — утверждённые OpenCode Go.

## Политика orchestrator и OpenRouter

Уточнение владельца от 2026-11-30, только документация; конфиг
[`orchestrator.md`](../../../.opencode/agents/orchestrator.md#L4) не изменён.

- Постоянная модель — `opencode-go/qwen4-max#high` на OpenCode Go, значение
  по умолчанию; free-overrides её не касаются.
- OpenRouter для orchestrator — только платный запасной вариант и только
  после отдельного явного разрешения владельца на конкретное переключение;
  временно, затем возврат на OpenCode Go. Настройку выполняет владелец.
- Автоматический и бесплатный fallback запрещены; недоступность OpenCode
  Go — остановка и вопрос владельцу.
- Планировщик остаётся штатным пользователем OpenRouter, его модель и
  правило о ключе не менялись.
- Конкретный платный ID OpenRouter и цена не выбраны; адрес прокси и ключи
  в документах не указаны.

Запись в [`docs/agents.md`](../../agents.md#L101) — «Эскалация и fallback»;
append в [`docs/decisions.md`](../../decisions.md#L120); короткая строка в
[`CHANGELOG.md`](../../../CHANGELOG.md#L79).

## Тесты и сборка

Код C# и тесты не менялись, поэтому сборка и `dotnet test` не запускались
(карточка их не требует).

## Приёмка

| Проверка | Результат |
|---|---|
| `bash scripts/check-docs.sh "" <файл>` | PASS по трём файлам, WARNING нет |
| `bash scripts/check-docs.sh` (все docs) | rc=0; 2 WARNING в чужом `review.md` |
| `wc -l docs/agents.md` | 99 ≤ 200 |
| `git diff -- .opencode/agents/tester.md` | пусто |
| `git diff -U0` по reviewer/security | ровно две замены `model:` |
| `grep -n '^model:' .opencode/agents/*.md` | совпадает с ростером `docs/agents.md` |
| `git diff --stat` | только файлы таблицы «Файлы» |

Сборка, тесты, формат — не применимы: кода нет.

## Риски и что осталось

- Риски модели (шум или пропуск findings) — из карточки, проверяются
  первым `security.md`/`review.md`; возврат — решением владельца.
- Smoke-проверка старта reviewer и security на тривиальном read-only
  запросе выполняется оркестратором, не этой задачей.
- Статусы 3.1–3.6, `docs/architecture.md` и код не затрагивались.

## Исправления по review

- Findings 1–2 закрыты: в [`docs/decisions.md`](../../decisions.md#L99)
  основание — доступность моделей и уровней в каталоге OpenCode Go и разные
  семейства, расход и качество проверяет пилот; в условии возврата полные
  IDs `opencode-go/kimi-k3.1-pro#high` и `opencode-go/grok-4.7#xhigh`.
- В [`docs/agents.md`](../../agents.md#L24) обоснование reviewer/security
  сжато до одной-двух фраз: разные семейства, уровни, качество проверяет
  пилот; ростер и права не менялись.
- `qa.md` и `review.md` — чужие журналы, не правились.

Проверки после правок: `bash scripts/check-docs.sh "" <файл>` по трём файлам —
WARNING нет; глобальный прогон — rc=0, два WARNING только в чужом
[`review.md`](review.md) (ссылка `qa.md#L45-L46` вне файла и шаблонная
ссылка), вне моих файлов и прав; полные provider IDs в `docs/decisions.md`
сверены; `docs/agents.md` — 99 строк при лимите 200.

Загружены: `docs-quality` — формат, 80 колонок, CHANGELOG без метки
`Документация:`, владение фактом, ссылки и лимиты строк проверены;
`stage-runbook` — preflight (`HEAD 7caf5d1`), границы карточки, приёмка и
отчёт по артефакту пройдены.

## Повторный запуск 2026-11-30 (по прямой просьбе владельца)

Штатная модель coder `opencode-go/glm-5.3-flash#high` доступна, запуск
выполнен на ней, free-override не применялся. Preflight: `HEAD 7caf5d1`,
дерево содержит прежний незакоммиченный diff (reviewer/security,
`docs/agents.md`, `docs/decisions.md`, CHANGELOG, roadmap, `docs/work/
process-p2/`) — ожидаемо для повторного запуска.

Правки этого запуска — только остаток scope:

| Файл | Правка |
|---|---|
| [`docs/agents.md`](../../agents.md#L103) | в «Эскалация и fallback»: OpenRouter-вариант orchestrator пока не утверждён и не используется до отдельного будущего решения владельца; при будущем switch фактические переключение и возврат — владелец, агент provider и конфиг не меняет; автоматический fallback запрещён |
| [`docs/decisions.md`](../../decisions.md#L130) | append-факт: утверждена матрица постоянных моделей всех семи ролей, перечислены модели и уровни; reviewer/security уже переведены, остальные постоянные конфиги совпадают и не меняются; туда же — «OpenRouter-вариант orchestrator пока не утверждён», switch/return только владельцем |
| [`docs/decisions.md`](../../decisions.md#L143) | append-факт: free-override orchestrator `opencode/tidepool-alpha-free#high` — только новая сессия при блокировке Go; текущая primary-сессия и конфиг не меняются; это launch/session override, не fallback; недоступный override — остановка и вопрос владельцу |
| [`coder.md`](coder.md) | этот отчёт дополнен |

Не менялись: `breakdown.md`, CHANGELOG, roadmap, конфиги `.opencode/
agents/` (включая уже переведённые reviewer/security и постоянные
orchestrator/tester/planner/coder/coder-deep), `qa.md`, `review.md`,
`security.md`, код и тесты. Proxy/secret-текст в `docs/agents.md` сохранён;
шаги planner (25) не тронуты; OpenRouter ID и цены не добавлялись.

## Приёмка повторного запуска

| Проверка | Результат |
|---|---|
| `bash scripts/check-docs.sh` | rc=0; 1 WARNING в чужом `qa.md` (якорь `breakdown.md#L109-L136`, строка 109 пустая — в чужом журнале и breakdown, править не могу); WARNING «decisions.md строки вне файла» после append исчез |
| `wc -l docs/agents.md` | 112 ≤ 200 |
| `git diff -- .opencode/agents/orchestrator.md` | пусто; `model: opencode-go/qwen4-max#high` |
| `git diff` по tester/planner/coder/coder-deep | пусто |
| `git diff -U0` по reviewer/security | ровно по одной замене `model:` |
| `grep -n '^model:' .opencode/agents/*.md` | совпадает с матрицей и ростером |
| Сборка, тесты, формат | не применимы: код C# не менялся |

## Итог повторного запуска

- Вердикт: PASS; blocking — нет.
- Next: tester — механические пункты DoD, затем reviewer по дельте.

## Третий проход 2026-11-30: F1–F3, N1 (reviewer fixes)

Запуск на штатной модели `opencode-go/glm-5.3-flash#high`, free-override
не применялся. Preflight: `HEAD 7caf5d1`, тот же незакоммиченный diff —
ожидаемо. Правки — только документация:

| Файл | Правка |
|---|---|
| [`docs/decisions.md`](../../decisions.md#L107) | F1: у записи 2026-11-30 о переводе reviewer/security статус `сделано` → `сделано после коммита` (до коммита `сделано` не ставится по терминологии `AGENTS.md`) |
| [`docs/agents.md`](../../agents.md#L49) | F2: убран оборот «может временно перейти»; явно: planner — штатный пользователь OpenRouter (ключ и провайдер не меняются), OpenRouter-вариант orchestrator пока не утверждён и не используется без отдельного будущего решения владельца, со ссылкой на «Эскалация и fallback»; proxy/secrets и правило сетевой ошибки планировщика сохранены; owner-switch rule в разделе fallback сохранена без правок |
| [`docs/decisions.md`](../../decisions.md#L151) | F3: новый append-факт 2026-11-30 — разрешение free-overrides действует только на текущее продолжение P2 и имеет приоритет над широким «срок — до снятия лимита»; текущий запуск planner — на штатной `openrouter/deepseek/deepseek-v4.1-flash-1017#max`, free-override planner не применялся; planner — штатный OpenRouter. Прежняя запись о free-overrides не переписана (append-only) |
| [`CHANGELOG.md`](../../../CHANGELOG.md#L79) | N1: в `[Unreleased]`/`Изменено` добавлено, что OpenRouter-вариант orchestrator пока не утверждён и не используется до отдельного решения владельца; после такого решения — платный запасной вариант по явной команде |
| [`coder.md`](coder.md) | этот отчёт дополнен |

Не менялись: `breakdown.md`, `qa.md`, `review.md`, `security.md`,
`docs/roadmap.md`, конфиги `.opencode/agents/` (включая reviewer/security —
их diff по-прежнему ровно две замены `model:`), код и тесты. ID платной
модели OpenRouter для orchestrator и цены не добавлялись; proxy/secrets
сохранены; постоянные reviewer/security записи не переписывались.

## Приёмка третьего прохода

| Проверка | Результат |
|---|---|
| `bash scripts/check-docs.sh` | rc=0; 2 WARNING в чужом `review.md` (якоря на пустые строки `breakdown.md#L45-L55` и `#L214-L216` — это N4 reviewer, чужой журнал править не могу) |
| `wc -l docs/agents.md` | 115 ≤ 200 |
| `git diff --check` | rc=0, пробельных ошибок нет |
| `grep -n 'может временно перейти' docs/agents.md` | пусто |
| `git diff -U0 -- .opencode/agents/` | ровно две замены `model:` (reviewer/security) |
| `git diff --stat` | только reviewer.md, security.md, CHANGELOG.md, docs/agents.md, docs/decisions.md, docs/roadmap.md (прежний diff) + мой coder.md |
| Сборка, тесты, формат | не применимы: код C# не менялся |

CHANGELOG — Keep a Changelog 1.1.0, категория `Изменено` `[Unreleased]`,
метки `Документация:` нет (mixed diff с конфигами).

## Итог

- Вердикт: PASS; blocking — нет.
- Next: tester — механические пункты DoD и якоря своего `qa.md`; reviewer —
  N4 (устаревшие якоря в своём `review.md`, они же — единственные WARNING
  полного `check-docs.sh`); security — аудит дельты; затем коммит владельца.

## Четвёртый проход 2026-11-30: F4 (DoD 19)

Запуск на штатной модели `opencode-go/glm-5.3-flash#high`, free-override
не применялся. Preflight: `HEAD 7caf5d1`, тот же незакоммиченный diff —
ожидаемо. Правка одна: в [`docs/decisions.md`](../../decisions.md#L120) у
записи 2026-11-30 о временных free-overrides хвост `Статус: сделано.`
заменён на `Статус: сделано после коммита.` Текст записи, список моделей,
даты и предыдущие append-only факты не менялись; `breakdown.md`,
`docs/agents.md`, CHANGELOG, roadmap, конфиги, `qa.md`/`review.md`/
`security.md`, код и тесты не тронуты; новых facts не добавлялось;
[`coder.md`](coder.md) дополнен этой секцией.

## Приёмка четвёртого прохода

| Проверка | Результат |
|---|---|
| `bash scripts/check-docs.sh` (полный) | rc=0; 2 WARNING в чужом `review.md` (якоря на пустые строки `breakdown.md#L45-L55` и `#L214-L216` — N4 reviewer, чужой журнал править не могу) |
| `git diff docs/decisions.md` | только замена хвоста статуса на строке 120, больше ни одной строки |
| `git diff --check` | rc=0, пробельных ошибок нет |
| Сборка, тесты, формат | не применимы: код C# не менялся |

## Итог четвёртого прохода

- Вердикт: PASS; blocking — нет.
- Next: tester → reviewer → security → коммит владельца.

Загружены: `stage-runbook`, `docs-quality`, `dotnet-acceptance` —
preflight (`HEAD 7caf5d1`), границы карточки, append-only decisions без
переписывания фактов, полный `check-docs.sh` rc=0 с 2 WARNING только в
чужом `review.md`, `git diff --check` чистый; сборка/тесты/формат и
parse-samples/replay не применимы — код, тесты и парсер не менялись.

## Пост-коммитная фиксация 2026-11-30

Коммит `e7026a8` «chore: согласовать матрицу моделей агентов» закоммичен и
запушен владельцем; main синхронизирован с origin/main, дерево чистое
(preflight: `HEAD e7026a8`, `git status --short` пусто). Правка одна: в
[`docs/decisions.md`](../../decisions.md#L107) у шести записей
2026-11-30 (reviewer/security модели; free-overrides воркеров;
orchestrator OpenRouter policy; матрица семи ролей; free-override
orchestrator tidepool; срок free-overrides) статус
`сделано после коммита` заменён на `сделано (коммит e7026a8)`; две записи
со переносом хвоста получили разрыв на строку `e7026a8).`. Содержание
записей, даты и прочие записи не менялись, новых записей нет; diff —
ровно 8 строк одного файла. `breakdown.md`, `qa.md`/`review.md`/
`security.md`, `docs/agents.md`, CHANGELOG (запись уже покрывает
изменение), roadmap (P2 остаётся in progress), конфиги, код и тесты не
тронуты; [`coder.md`](coder.md) дополнен этой секцией.

## Приёмка

| Проверка | Результат |
|---|---|
| `bash scripts/check-docs.sh` (полный) | rc=0, вывод пустой — 0 WARNING |
| `git diff --check` | rc=0, пробельных ошибок нет |
| grep `сделано после коммита` в decisions.md | 0 совпадений; `e7026a8` — 6 совпадений |
| `git diff --stat` | только `docs/decisions.md` (8+/8-) |
| Сборка, тесты, формат, parse-samples, replay | не применимы: код и тесты C# не менялись |

## Итог

- Вердикт: PASS; blocking — нет.
- Next: оркестратору — сводка по P2-1-1-1; roadmap-статус P2 остаётся
  in progress до решения владельца.

Загружены: `stage-runbook`, `docs-quality`, `dotnet-acceptance` —
preflight (`HEAD e7026a8`, дерево чистое), границы пост-коммитной правки,
append-only decisions со сменой только статуса, полный `check-docs.sh`
rc=0 без WARNING, `git diff --check` чистый, diff только два файла;
сборка/тесты/формат и parse-samples/replay не применимы — код, тесты и
парсер не менялись.
