# P2: модели ролей, free-overrides и границы provider

Этап: P2 «Процесс агентов», не этап продукта. Статусы 3.1–3.6 не
меняются. Это карточка одной задачи, а не декомпозиция всего P2: остальные
пункты DoD P2 (в том числе приведение прежних ролей в скиллах к ростеру)
в этот запуск не входят.

- ID: `P2-1-1-1`
- Дата: 2026-11-30
- Основание: решение владельца, переданное оркестратором; матрица моделей
  утверждена 2026-11-30
- Сложность: standard
- Профиль: standard (`planner → coder → tester → reviewer`); security —
  дополнительный аудит дельты по решению оркестратора, профиль не меняется
- Роль-исполнитель: coder
- Скиллы planner: `Загружены: task-decomposition, docs-quality`.
  Проверки: F1 → DoD 16, F2 → DoD 15, F3 → DoD 17, N1 → DoD 18, F4 → DoD 19
  (закрыты coder); N3 закрыл tester, N4 — reviewer, N5 и N9 — этой
  карточкой; nits N2, N6, N7, N8 остаются non-blocking. ID `P2-1-1-1`,
  объём не расширен, новых ID нет; сложность standard, TDD и edge-тесты не
  применяются; история append-only. Один H1, текст до 80, таблицы и ссылки
  не переносятся; ссылки ведут на существующие файлы; PII, токены и адрес
  прокси не выводятся. `check-docs.sh` planner не запускал и PASS не
  утверждает: shell в запуске planner недоступен (permission denied);
  полный прогон выполнен оркестратором — без WARNING.
- Статус: все DoD 1–19 закрыты; coder — PASS (F1–F4, N1), tester —
  PASS (N3, якоря `qa.md`); reviewer раунд 4 — APPROVE, blocking 0,
  should-fix 0 (F1–F4, N1, N3, N4, N5 закрыты); security — PASS,
  critical/high/medium/low = 0/0/0/0; открыты только non-blocking nits
  N2, N6, N7, N8; DoD и объём не меняют. Готово к коммиту владельцем.
- Next: владелец коммитит; после append check-docs повторит оркестратор.
- Вход: этот файл, [`../../agents.md`](../../agents.md),
  [`../../roadmap.md`](../../roadmap.md),
  [`../../decisions.md`](../../decisions.md)

## Цель

Зафиксировать утверждённую владельцем матрицу моделей всех семи ролей и
привести карточку к фактическому состоянию репозитория: reviewer и
security уже переведены на постоянные модели OpenCode Go в незакоммиченном
diff, остальные постоянные конфиги совпадают с матрицей и не меняются.
Отдельно зафиксировать временные free-overrides: только запуск/сессия,
только при блокировке OpenCode Go; orchestrator — только новая сессия.

Утверждённая матрица:

| Роль | Модель и уровень | Состояние |
|---|---|---|
| orchestrator | `opencode-go/qwen4-max#high` | не меняется, совпадает |
| planner | `openrouter/deepseek/deepseek-v4.1-flash-1017#max` | не меняется, совпадает |
| coder | `opencode-go/glm-5.3-flash#high` | не меняется, совпадает |
| coder-deep | `opencode-go/glm-5.3-flash#max` | не меняется, совпадает |
| tester | `opencode-go/gpt-6-luna#high` | не меняется, совпадает |
| reviewer | `opencode-go/claude-haiku-5-5#high` | уже в diff; было `opencode-go/kimi-k3.1-pro#high` |
| security | `opencode-go/qwen3.8-flash#xhigh` | уже в diff; было `opencode-go/grok-4.7#xhigh` |

Три проверяющих — три разных семейства на одном провайдере OpenCode Go.
Цены каталога 0.10/0.50, 0.10/0.50 и 0.15/0.47 USD за 1M input/output —
только ориентир, не обязательство и не метрика приёмки.

## Границы

Не входит:

- повторная правка `model:` reviewer и security: строки уже изменены в
  незакоммиченном diff, задача только проверяет их;
- orchestrator, planner, coder, coder-deep, tester: постоянные модели,
  уровни, `steps`, `permissions` не трогаются; их значения совпадают с
  матрицей; конфиг orchestrator остаётся `opencode-go/qwen4-max#high`,
  `.opencode/agents/orchestrator.md` не меняется ни на строку;
- переключение provider и правка конфига orchestrator: фактические
  действия выполняет владелец сам; агент provider не переключает и конфиг
  не меняет — ни в этой задаче, ни в правилах fallback;
- OpenRouter для orchestrator: вариант не утверждён; не настраивается и не
  включается без отдельного будущего решения владельца; в документах —
  только платный запасной вариант по явной команде владельца на конкретное
  переключение, временно и с возвратом на OpenCode Go; автоматический
  fallback запрещён;
- free-override orchestrator: только новая сессия; текущая primary-сессия
  не переключается; конфиг не меняется; это запуск/сессия, не fallback;
- ключ, адрес прокси и переменные окружения OpenRouter не описываются;
  точные ID платной модели и цены не указываются без подтверждения;
- tester: файл `.opencode/agents/tester.md` не меняется ни на строку;
- штатный provider OpenRouter planner и ключ планировщика не меняются;
  новые роли и провайдеры не добавляются;
- `steps` и `permissions` reviewer и security: меняется только `model:`
  (уже изменено);
- статусы этапов 3.1–3.6 и их DoD; пункты P2 кроме этой задачи;
- шаги planner в ростере: известное расхождение 25 в `docs/agents.md` и 40
  в конфиге — отдельный пункт P2, в эту задачу не входит;
- код C#, тесты, схема БД, промпты GigaChat;
- точные цифры экономии и обещания по цене.

## Файлы

| Файл | Что меняется |
|---|---|
| [`../../../.opencode/agents/reviewer.md`](../../../.opencode/agents/reviewer.md) | `model` уже `opencode-go/claude-haiku-5-5#high`; повторно не менять; проверить `steps: 20` и `permissions` |
| [`../../../.opencode/agents/security.md`](../../../.opencode/agents/security.md) | `model` уже `opencode-go/qwen3.8-flash#xhigh`; повторно не менять; проверить `steps: 25` и `permissions` |
| [`../../../.opencode/agents/tester.md`](../../../.opencode/agents/tester.md) | не меняется: `opencode-go/gpt-6-luna#high`, `steps: 30` |
| [`../../../.opencode/agents/orchestrator.md`](../../../.opencode/agents/orchestrator.md) | не меняется: `opencode-go/qwen4-max#high`, `steps: 40` |
| [`../../../.opencode/agents/planner.md`](../../../.opencode/agents/planner.md) | не меняется: `openrouter/deepseek/deepseek-v4.1-flash-1017#max` |
| [`../../../.opencode/agents/coder.md`](../../../.opencode/agents/coder.md) | не меняется: `opencode-go/glm-5.3-flash#high` |
| [`../../../.opencode/agents/coder-deep.md`](../../../.opencode/agents/coder-deep.md) | не меняется: `opencode-go/glm-5.3-flash#max` |
| [`../../agents.md`](../../agents.md) | ростер семи ролей совпадает с матрицей; F2: в абзаце о ключе OpenRouter — вариант пока не утверждён и не используется без отдельного будущего решения владельца; free-override не fallback |
| [`../../decisions.md`](../../decisions.md) | F1: у записи 2026-11-30 о переводе reviewer и security статус `сделано после коммита`; F3: новый append-факт — срок free-overrides только текущее продолжение P2, planner текущего запуска на штатной модели; прежнюю запись о free-overrides не переписывать; F4: у записи 2026-11-30 о временных free-overrides точечно заменить `Статус: сделано.` на `Статус: сделано после коммита.`; текст записи, перечисленные ID моделей и append-only факты не менять |
| [`../../../CHANGELOG.md`](../../../CHANGELOG.md) | N1: в `[Unreleased]`/`Изменено` добавить, что OpenRouter-вариант orchestrator пока не утверждён и не используется до отдельного решения владельца |
| [`../../roadmap.md`](../../roadmap.md) | P2 `in progress`; правок нет |

Журналы `qa.md` (якоря после сдвига строк) правит tester, `review.md` —
reviewer: это файлы роль-владельцев, в дельту coder они не входят. Для F4
coder обновляет вместе с `docs/decisions.md` только свой отчёт
[`coder.md`](coder.md); остальные файлы ролей не меняются.

`docs/agents.md` — не больше 200 строк; сейчас 115, запас есть.
Формат — [`../../documentation.md`](../../documentation.md).

## Трассировка

| Пункт DoD P2 (`roadmap.md`) | Задачи |
|---|---|
| расхождения устранены, изменения зафиксированы в docs и `docs/decisions.md` — в части сверки матрицы семи ролей, конфигов reviewer/security и записи о временных overrides | `P2-1-1-1` |

Остальные пункты DoD P2 в этот запуск не входят и этой карточкой не
покрываются. Границы этапов 3.1–3.6 не затрагиваются.

## DoD

1. `reviewer.md`: `model: opencode-go/claude-haiku-5-5#high` уже в
   незакоммиченном diff; `steps: 20`, `permissions` и тело промпта
   побайтно прежние; повторная правка не выполняется, только проверка.
2. `security.md`: `model: opencode-go/qwen3.8-flash#xhigh` уже в diff;
   `steps: 25`, `permissions` и тело промпта побайтно прежние; повторная
   правка не выполняется, только проверка.
3. `tester.md` не изменён: `model: opencode-go/gpt-6-luna#high`,
   `steps: 30`; `git diff` по файлу пуст.
4. `orchestrator.md` не изменён: `model: opencode-go/qwen4-max#high`,
   `steps: 40`; `git diff` по файлу пуст; provider не переключается.
5. `planner.md`, `coder.md`, `coder-deep.md` не изменены: модели
   `openrouter/deepseek/deepseek-v4.1-flash-1017#max`,
   `opencode-go/glm-5.3-flash#high`, `opencode-go/glm-5.3-flash#max`;
   `git diff` по файлам пуст.
6. `docs/agents.md`: модели и уровни всех семи ролей в ростере совпадают с
   матрицей и конфигами; строки reviewer/security уже обновлены,
   orchestrator и planner — без изменений; шаги planner не сверяются (вне
   объёма).
7. `docs/agents.md`, «Эскалация и fallback»: orchestrator по умолчанию —
   `opencode-go/qwen4-max#high`; OpenRouter-вариант не утверждён и без
   отдельного будущего решения владельца не используется; допустим только
   платный запасной вариант по явной команде владельца на конкретное
   переключение, временно и с возвратом; переключение и настройку выполняет
   владелец, агент provider и конфиг не меняет; автоматического fallback
   нет, free-override не является fallback. Адрес прокси, ключи, точные ID
   платной модели и цены не добавляются.
8. `docs/decisions.md`: append-факт 2026-11-30: владелец утвердил матрицу
   семи ролей; reviewer и security уже переведены, остальные постоянные
   конфиги совпадают и не меняются; статус `сделано после коммита`.
9. `docs/decisions.md`: append-факт 2026-11-30: free-override orchestrator
   `opencode/tidepool-alpha-free#high` — только новая сессия; текущая
   primary-сессия не переключается, конфиг не меняется; free-overrides —
   только запуск/сессия при блокировке Go, не fallback; недоступный
   override — остановка и вопрос владельцу.
10. `CHANGELOG.md`: запись в `[Unreleased]`/`Изменено` уже есть и покрывает
    смену моделей reviewer/security и политику OpenRouter; coder дополняет
    её фразой о неутверждённом OpenRouter-варианте (DoD 18); метки
    `Документация:` нет.
11. `bash scripts/check-docs.sh` — без WARNING; ссылки и якоря целы.
12. Diff ограничен таблицей «Файлы»; в конфигах ровно две изменённые
    строки `model:` (reviewer/security), других правок конфигов нет.
13. `docs/roadmap.md`: P2 — `in progress`, правок нет; статусы 3.1–3.6 и
    их DoD не меняются.
14. Нет безусловного, автоматического или молчаливого fallback;
    free-overrides — только запуск/сессия; orchestrator free — только новая
    сессия; постоянная модель orchestrator — `opencode-go/qwen4-max#high`
    во всех документах; неподтверждённых платных ID и цен нет.
15. `docs/agents.md`, абзац, начинающийся с правила о ключе OpenRouter: нет
    оборота «может временно перейти» как уже утверждённой возможности;
    сказано, что вариант пока не утверждён и не используется без
    отдельного будущего решения владельца, со ссылкой на раздел
    «Эскалация и fallback». Правило ключа, прокси и роль planner не
    меняются.
16. `docs/decisions.md`: у прежней записи 2026-11-30 о переводе reviewer на
    `opencode-go/claude-haiku-5-5#high` и security на
    `opencode-go/qwen3.8-flash#xhigh` статус `сделано после коммита`; до
    коммита `сделано` не ставится по терминологии `AGENTS.md`.
17. `docs/decisions.md`: новый append-факт 2026-11-30 явно отменяет
    широкое «срок — до снятия лимита» и имеет приоритет как более поздняя
    запись: разрешение free-overrides действует только на текущее
    продолжение P2; текущий запуск planner идёт на штатной
    `openrouter/deepseek/deepseek-v4.1-flash-1017#max`, free-override
    planner не применялся. Прежняя запись о free-overrides не
    переписывается: append-only.
18. `CHANGELOG.md`: в `[Unreleased]`/`Изменено` есть фраза, что
    OpenRouter-вариант orchestrator пока не утверждён и не используется до
    отдельного решения владельца; постоянная модель и границы не меняются.
19. `docs/decisions.md`: у записи 2026-11-30 о временных free-overrides на
    запуск (перечень free-моделей воркеров со ссылкой на карточку
    `P2-1-1-1`) статус `сделано после коммита` вместо `сделано`; до
    коммита `сделано` не ставится по терминологии `AGENTS.md`. Меняется
    только хвост статуса: текст записи, перечисленные ID моделей и границы
    «только запуск» побайтно прежние; append-only факты (запись о сроке и
    запись о reviewer/security) не переписываются; другие
    `Статус: сделано.` в журнале не трогаются.

## Проверки модели и варианта

- Строки совпадают с утверждением посимвольно: провайдер и имя модели,
  суффикс уровня; reviewer/security уже стоят в конфигах.
- Доступность `claude-haiku-5-5#high` и `qwen3.8-flash#xhigh` подтверждена
  оркестратором в каталоге OpenCode Go; повторная проверка не требуется.
- Уровни по ролям: orchestrator high, planner max, coder high, coder-deep
  max, tester high, reviewer high, security xhigh; менять нельзя.
- Три проверяющих — три семейства: gpt-6-luna, claude-haiku-5-5,
  qwen3.8-flash.
- Права, `steps` и режим `subagent` не меняются: смена модели не расширяет
  доступ.
- Free-override orchestrator проверяется отдельно: только новая сессия;
  текущая primary-сессия не переключается; конфиг не меняется.
- Smoke постоянных моделей — за оркестратором при запуске; ошибка
  провайдера — blocking.
- Экономия не проверяется: цены каталога — ориентир, фактический расход
  OpenCode Go измеряет владелец по итогам пилота.

## Временный режим моделей

Владелец разрешил временно, только при блокировке OpenCode Go, запускать
воркеров и новую сессию оркестратора на бесплатных моделях вне подписки.
Это override на запуск/сессию, а не смена постоянных конфигов:
утверждённые модели остаются штатными, free-модели их не заменяют.
Проверки модели и варианта выше относятся к постоянным конфигам.

| Роль | Временный override |
|---|---|
| orchestrator, только новая сессия | `opencode/tidepool-alpha-free#high` |
| planner | `opencode/deepseek-v4.1-flash-free#max` |
| coder | `opencode/deepseek-v4.1-flash-free#high` |
| coder-deep | `opencode/deepseek-v4.1-flash-free#max` |
| tester | `opencode/beam-free#high` |
| reviewer | `opencode/seaglass-alpha-free#high` |
| security | `opencode/nemotron-3.5-super-vl-free#high` |

- Активная primary-сессия оркестратора не переключается; конфиг
  orchestrator не меняется; provider-switch выполняет только владелец и
  только для новой сессии.
- Free-overrides не являются fallback: автоматического переключения нет;
  недоступность конкретного override — остановка и вопрос владельцу, без
  тихой подмены модели или провайдера.
- Текущий запуск planner выполняется на primary-модели
  `openrouter/deepseek/deepseek-v4.1-flash-1017#max`; free-override
  planner в этом запуске не применяется.
- Постоянные конфиги не меняются; reviewer и security уже переведены на
  штатные модели, остальные совпадают с матрицей.
- После снятия Go-лимитов — возврат к штатным моделям; free-сессия
  orchestrator закрывается, конфиг не меняется.
- Разрешение временное и действует только на текущее продолжение P2.

## Уточнение владельца 2026-11-30: матрица и границы

Зафиксировано владельцем через оркестратора. Матрица постоянных моделей —
в разделе «Цель»; здесь правила, которые нельзя трактовать иначе.

- Матрица утверждена для всех семи ролей. В репозитории совпадают все
  постоянные конфиги, кроме reviewer и security: эти две строки `model:`
  переведены в незакоммиченном diff. Повторно их не менять.
- orchestrator остаётся на OpenCode Go с `opencode-go/qwen4-max#high`; это
  постоянная модель по умолчанию.
- OpenRouter-вариант orchestrator пока не утверждён. Без отдельного
  будущего решения владельца он не используется; конкретный платный ID и
  цена не выбираются.
- Если владелец позже отдельно разрешит provider-switch, фактические
  переключение и возврат выполняет он сам. Агент provider и конфиг не
  меняет. Автоматического fallback нет.
- Free-overrides — только запуск/сессия и только при блокировке OpenCode
  Go; это не смена постоянных конфигов и не fallback.
- Free-override orchestrator `opencode/tidepool-alpha-free#high` — только
  новая сессия. Текущую primary-сессию переключить нельзя, и она не
  переключается; конфиг не меняется.
- Недоступность конкретного override — остановка и вопрос владельцу, без
  тихой подмены модели или провайдера.
- Текущий запуск planner выполняется на primary-модели
  `openrouter/deepseek/deepseek-v4.1-flash-1017#max`; free-override
  planner в этом запуске не применяется.
- Planner — штатный пользователь OpenRouter; его provider и ключ не
  меняются. Owner-only exception относится к orchestrator.
- В документах не указываются адрес прокси, ключи и неподтверждённые ID
  платной модели OpenRouter и её цены.

## Приёмка

- `git diff --stat` — только файлы из таблицы «Файлы».
- `git diff -U0 -- .opencode/agents/reviewer.md .opencode/agents/security.md`
  — ровно по одной замене `model:` на файл; повторных правок нет.
- `git diff -- .opencode/agents/` — только `reviewer.md` и `security.md`;
  остальные конфиги не изменены.
- `grep -n '^model:' .opencode/agents/*.md` — совпадает с матрицей и
  ростером [`../../agents.md`](../../agents.md).
- `git diff -- .opencode/agents/orchestrator.md` — пусто; model —
  `opencode-go/qwen4-max#high`.
- `docs/decisions.md`: есть все append-факты (матрица, orchestrator free,
  срок free-overrides); orchestrator free — только новая сессия; постоянные
  конфиги не переведены на free.
- `docs/decisions.md`: у записи о reviewer/security статус `сделано после
  коммита`; `Статус: сделано.` в ней нет.
- `docs/decisions.md`: у записи о временных free-overrides статус
  `сделано после коммита`; текст записи, перечисленные ID моделей и границы
  «только запуск» не изменены; остальные `Статус: сделано.` не тронуты.
- `docs/decisions.md`: новый append-факт о сроке free-overrides есть;
  прежняя запись о free-overrides не изменена; planner текущего запуска —
  на `openrouter/deepseek/deepseek-v4.1-flash-1017#max`.
- `docs/agents.md`: `grep -n 'может временно перейти'` — пусто; есть
  «не утверждён» и ссылка на «Эскалация и fallback».
- `CHANGELOG.md`: `[Unreleased]` содержит фразу о неутверждённом
  OpenRouter-варианте; метки `Документация:` нет.
- tester перепроверяет якоря своего `qa.md` на карточку после правки.
- `bash scripts/check-docs.sh` — PASS, без WARNING.
- Сборка и тесты C# не входят: код не меняется. Если исполнитель всё же
  запускает их, результат не должен ухудшиться.
- tester проверяет механические пункты DoD; reviewer — diff,
  согласованность docs, отсутствие лишних правок и противоречий про
  fallback; security — аудит дельты.

## Риски и смягчение

| Риск | Смягчение |
|---|---|
| security на qwen flash пропускает неочевидную утечку или даёт ложные critical | уровень xhigh; первый аудит сверить с прежним `security.md` на том же diff; пропуск critical/high или шум — возврат |
| reviewer на haiku мельче разбирает diff | уровень high; первый `review.md` сверить с ожидаемым объёмом findings; пропуск blocking — возврат |
| модель или суффикс уровня недоступны на OpenCode Go | проверка до старта; недоступность — остановка и вопрос владельцу, без замены |
| экономия Go usage окажется меньше цены каталога | не обещать цифры; измеряет владелец по пилоту, решение о судьбе — отдельное |
| случайно изменены `steps`, `permissions` или чужая роль | точечная правка одной строки; diff-проверки приёмки |
| повторно перезаписаны строки reviewer/security | только проверка; `git diff -U0` — одна замена на файл |
| free-override orchestrator принят за fallback или за смену конфига | в карточке и docs — launch/session; конфиг не меняется; только новая сессия |
| текущая primary-сессия переключена на free | запрет в карточке; переключение — только владелец и только новая сессия |
| недоступный override подменён молча | остановка и вопрос владельцу; без тихой замены |
| шаги planner 25/40 остались незамеченными | вне объёма; отдельный пункт P2 |
| смена security без security-аудита (профиль standard) | права не меняются, конфиг read-only; риск принят профилем, при желании оркестратор повышает профиль |
| правка F4 задела текст записи или append-only факты | менять только хвост статуса; текст, ID моделей и прежние записи сверить в приёмке |

## Возврат на прежние модели

Возврат — новое решение владельца, а не молчаливая правка.

Триггеры: недоступность модели в двух запусках; пропуск critical/high в
аудите security; пропуск blocking в ревью; устойчивое падение качества по
сравнению с прежним артефактом; решение владельца.

Действия: вернуть `opencode-go/kimi-k3.1-pro#high` в `reviewer.md` и
`opencode-go/grok-4.7#xhigh` в `security.md`; откатить строки в
`docs/agents.md`; добавить в `docs/decisions.md` запись о возврате с датой,
причиной и ссылкой на эту карточку; запись в `CHANGELOG.md`; прогнать
`check-docs.sh`. Free-overrides снимаются по истечении разрешения; для
orchestrator возврат — primary-сессия на `opencode-go/qwen4-max#high`,
free-сессия закрывается, конфиг не меняется. Tester и остальные роли не
затрагиваются.

## Blocking

Нет blocking. F1–F4, N1, N3, N4, N5 и N9 закрыты; should-fix открытых
нет; reviewer раунд 4 — APPROVE. Остаются только nits N2, N6, N7, N8:
не blocking, DoD и объём не меняют. N9 закрыт этой правкой статуса
карточки. Полный `bash scripts/check-docs.sh` выполнен оркестратором —
PASS без WARNING; planner его не запускал. Вне объёма и не blocking: в
`docs/agents.md` шаги planner указаны 25, в `planner.md` — 40;
отдельный пункт P2 по решению оркестратора.

## История планирования

- 2026-11-30 — проверены точные ID и варианты моделей в каталоге
  opencode-go (подтверждено оркестратором); P2 признан начатым этой
  задачей, статус `planned` → `in progress` добавлен в файлы и DoD;
  прежние blocking-пункты сняты. Затронут ID `P2-1-1-1`.
- 2026-11-30 — владелец временно разрешил free-overrides на запуск для
  вызываемых воркеров (planner, coder/coder-deep, tester, reviewer,
  security); постоянные конфиги, кроме reviewer/security, не меняются,
  orchestrator не переключается; возврат после снятия Go-лимитов.
  Затронут ID `P2-1-1-1`.
- 2026-11-30 — уточнение владельца: orchestrator остаётся на OpenCode Go
  (`opencode-go/qwen4-max#high`), конфиг не меняется; OpenRouter для него —
  только платный запасной вариант по отдельной явной команде владельца на
  конкретное переключение, временно и с возвратом; автоматического и
  бесплатного fallback нет. Добавлены раздел «Уточнение владельца
  2026-11-30: orchestrator и OpenRouter», пункты DoD 4–7, 9, 12,
  проверки приёмки и строки `docs/agents.md`, `docs/decisions.md`,
  `CHANGELOG.md` в объём задачи. Затронут ID `P2-1-1-1`.
- 2026-11-30 — уточнение владельца: фактические действия по переключению
  orchestrator на другой provider и правку конфига выполняет владелец сам;
  агент provider не переключает и конфиг не меняет. Исправлено
  противоречие в цели («OpenRouter только за planner»): planner — штатный
  пользователь OpenRouter, у orchestrator только описанный owner-only
  платный exception; основное значение — `opencode-go/qwen4-max#high`.
  Правки внесены в цель, границы, DoD 5, 6, 12, режим free-overrides,
  раздел уточнения и таблицу файлов. Объём не менялся; новых ID нет.
  Сверено: roadmap P2 уже `in progress`, поэтому строка `roadmap.md` и
  DoD 10 приведены к этому факту. Затронут ID `P2-1-1-1`.
- 2026-11-30 — владелец утвердил матрицу постоянных моделей всех семи
  ролей и временные free-overrides; reviewer и security уже переведены в
  незакоммиченном diff, tester и остальные постоянные конфиги не меняются;
  orchestrator free-override — только новая сессия, текущая primary-сессия
  не переключается. Карточка переписана под факт: цель, границы, DoD,
  режим overrides, уточнение владельца и статус передачи coder; новых ID
  нет. Затронут ID `P2-1-1-1`.
- 2026-11-30 — финальный проход reviewer: APPROVE, blocking нет, открыто
  3 should-fix (F1–F3) и 6 nit. Принято в карточку: F1 — статус записи
  reviewer/security `сделано после коммита` (DoD 16); F2 — формулировка
  про OpenRouter у orchestrator без «может» как утверждённой возможности
  (DoD 15); F3 — отдельный append-факт (старую запись не переписывать),
  срок только текущее продолжение P2, planner текущего запуска на штатной
  модели (DoD 17); N1 — дополнение `[Unreleased]` (DoD 18). N3 — tester,
  N4 — reviewer, N5 (устаревший статус карточки) закрыт этой правкой, N6
  и N2 без правок. Порядок: coder → tester → reviewer → security.
  Обновлены файлы, DoD, приёмка, blocking; матрица моделей, конфиги и
  конфиг orchestrator не менялись. Новых ID нет. Затронут ID
  `P2-1-1-1`.
- 2026-11-30 — раунд 3 reviewer: APPROVE, blocking нет; F1–F3 и N1
  закрыты, открыт новый should-fix F4 — у записи 2026-11-30 о временных
  free-overrides в `docs/decisions.md` стоит `Статус: сделано.` до коммита.
  F4 внесён в таблицу файлов, DoD 19, приёмку, риски и blocking; правка —
  только хвост статуса, текст записи и append-only факты не меняются. Из
  журналов coder вместе с `docs/decisions.md` обновляет только свой
  `coder.md`; остальные файлы ролей не меняются. Порядок: coder → tester →
  reviewer → security. Объём не расширен, новых ID нет. Затронут ID
  `P2-1-1-1`.
- 2026-11-30 — раунд 4: coder закрыл F4 (хвост статуса записи о временных
  free-overrides), tester — PASS и закрыл N3 с якорями `qa.md`; reviewer —
  APPROVE, blocking 0, should-fix 0; закрыты F1–F4, N1, N3, N4, N5. Полный
  `bash scripts/check-docs.sh` оркестратора — PASS без WARNING. Этой
  правкой закрыт N9: статус и next приведены к «security audit pending →
  коммит владельца»; DoD, матрица, требования и границы не меняются.
  Оставшиеся nits N2, N6, N7, N8 — non-blocking; новых ID нет. Затронут ID
  `P2-1-1-1`.
- 2026-11-30 — финал цепочки: security — PASS по полному diff,
  critical/high/medium/low = 0/0/0/0, blocking нет; полный
  `check-docs.sh` до security PASS — без WARNING, после финального append
  оркестратор повторит прогон. Статус и next приведены к факту: DoD 1–19
  закрыты, карточка готова к коммиту владельцем. Открыты только
  non-blocking nits N2, N6, N7, N8; DoD, матрица, объём и границы не
  менялись, новых ID нет. Затронут ID `P2-1-1-1`.
  Загружены: `task-decomposition`, `docs-quality`.
  `task-decomposition` — PASS: ID `P2-1-1-1`, DoD 1–19 закрыты,
  трассировка не менялась, объём не расширен, история append-only.
  `docs-quality` — PASS: один H1, текст до 80, ссылки не добавлялись,
  таблицы не переносились; check-docs не запускался (shell недоступен).
