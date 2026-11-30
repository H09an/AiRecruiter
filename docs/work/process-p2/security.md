# P2-1-1-1 — аудит безопасности (security)

ID: `P2-1-1-1`  
Вердикт: **PASS**  
Блокировка: нет  
Единственный мой файл: `security.md` (чтение + свой артефакт;  
код, тесты, чужие журналы не меняю).

## Проверено из карточки `breakdown.md`

| Пункт | Результат | Улика |
|---|---|---|
| reviewer: только строка `model` изменена на `opencode-go/claude-haiku-5-5#high` | PASS | [`../.opencode/agents/reviewer.md`](../../../.opencode/agents/reviewer.md#L4) |
| reviewer: `steps: 20`, `mode`, блок `permissions`, тело промпта без изменений | PASS | [`../.opencode/agents/reviewer.md`](../../../.opencode/agents/reviewer.md#L5-L43) |
| security: только строка `model` изменена на `opencode-go/qwen3.8-flash#xhigh` | PASS | [`../.opencode/agents/security.md`](../../../.opencode/agents/security.md#L4) |
| security: `steps: 25`, `mode`, блок `permissions`, тело промпта без изменений | PASS | [`../.opencode/agents/security.md`](../../../.opencode/agents/security.md#L5-L40) |
| tester не изменён; модель `opencode-go/gpt-6-luna#high`, `steps: 30` | PASS | [`../.opencode/agents/tester.md`](../../../.opencode/agents/tester.md#L4-L5); diff пуст (по отчёту `qa.md`) |
| `docs/agents.md`: ростер reviewer/security/tester совпадает с конфигами | PASS | [`../agents.md`](../../agents.md#L18-L19) |
| `docs/agents.md`: обоснование сжато, без обещания экономии | PASS | [`../agents.md`](../../agents.md#L39-L41) |
| `docs/decisions.md`: запись 2026-11-30 о моделях, причине, условии возврата, free-overrides; findings low 1–2 закрыты | PASS | [`../decisions.md`](../../decisions.md#L99-L119) |
| Постоянные Go-модели reviewer/security отличаются от временных free-моделей; provider временных — `opencode`, не `opencode-go` | PASS | `breakdown.md#L111-L136`; `decisions.md#L108-L118` |
| Нет секретов/PII; права доступа не расширены (permissions прежние) | PASS | frontmatter `permissions` reviewer/security без изменений |

## Findings

Уровни: critical / high / medium / low. Улика — имя файла, строка, тип  
данных; значения PII/токена/прокси не выводятся.

- **critical: 0** — утечек PII/токенов, инъекций с исполнением, потери  
данных не выявлено (задача docs/config-only, код не менялся).
- **high: 0** — обходов границ роли/этапа, секретов в репозитории,  
SQL-инъекций нет.
- **medium: 0** — недостающих проверок и небезопасных дефолтов не найдено.
- **low: 0** — прежние два low-findings (`decisions.md#L103` сравнение  
стоимости, `decisions.md#L104` неполные ID возврата) закрыты coder-правками;  
по текущему diff гигиена чиста.

## Не проверено (явно)

- Качество постоянных Go-моделей reviewer/security не доказано запуском на  
временных free-моделях: successful smoke-start reviewer на  
`opencode/seaglass-alpha-free#high` и текущий запуск security на  
`opencode/nemotron-3.5-super-vl-free#high` подтверждают только доступность  
provider `opencode` и variants на запуск (подтверждено оркестратором,  
нулевые цены), а не поведение `opencode-go/claude-haiku-5-5#high` и  
`opencode-go/qwen3.8-flash#xhigh` в реальном аудите.
- `bash scripts/check-docs.sh` — не заявляю: роль security может быть  
ограничена в shell; оркестратор запустит общий прогон.
- Статус `сделано` в `docs/decisions.md` — фиксируется владельцем после  
коммита (DoD 5).

## Вывод

Задача config/docs-only: изменены только постоянные `model:` reviewer и  
security на утверждённые OpenCode Go модели; `steps`, `permissions`,  
системный промпт, tester и остальные роли без изменений; временные  
free-модели (provider `opencode`) упомянуты только как временные launch  
overrides, в постоянные конфиги не записаны; секретов/PII/адреса прокси  
нет; прав доступа не расширено; `docs/decisions.md` и карточка согласованы;  
отсутствие измерения экономии оговорено в карточке.

Загружены: `security-audit` — модель угроз, уровни, формат findings,  
проверки пройдены.

## Финальный аудит полного diff

Дата: 2026-11-30. Точка отсчёта: после F1–F4/N1 coder, tester PASS,
reviewer раунд 4 APPROVE, N4 закрыт.

- ID: `P2-1-1-1`; профиль: standard + security-аудит дельты; read-only.
- Вердикт: **PASS**. Critical 0, high 0, medium 0, low 0. Blocking нет.
- Preflight: `git` недоступен этой сессии (shell отказан, permission
  denied) — состояние файлов сверено чтением; утверждения о побайтовости
  diff опираются на проверки tester
  ([`qa.md`](qa.md#L64-L67), [`qa.md`](qa.md#L219)) и
  [`review.md`](review.md#L68-L71).

### Сверка модели/конфигов (независимое чтение)

| Роль | `model:` | Итог |
|---|---|---|
| orchestrator | `opencode-go/qwen4-max#high`, `steps: 40` | PASS, [orchestrator.md:4-5](../../../.opencode/agents/orchestrator.md#L4-L5); diff пуст по [`qa.md`](qa.md#L68) |
| planner | `openrouter/deepseek/deepseek-v4.1-flash-1017#max` | PASS, [planner.md:4](../../../.opencode/agents/planner.md#L4); совпадает с матрицей |
| coder | `opencode-go/glm-5.3-flash#high` | PASS, [coder.md:4](../../../.opencode/agents/coder.md#L4) |
| coder-deep | `opencode-go/glm-5.3-flash#max` | PASS, [coder-deep.md:4](../../../.opencode/agents/coder-deep.md#L4) |
| tester | `opencode-go/gpt-6-luna#high`, `steps: 30` | PASS, [tester.md:4-5](../../../.opencode/agents/tester.md#L4-L5) |
| reviewer | `opencode-go/claude-haiku-5-5#high`, `steps: 20` | PASS, [reviewer.md:4-5](../../../.opencode/agents/reviewer.md#L4-L5) |
| security | `opencode-go/qwen3.8-flash#xhigh`, `steps: 25` | PASS, [security.md:4-5](../../../.opencode/agents/security.md#L4-L5) |

- В конфигах изменены ровно две строки `model:` (reviewer/security);
  `mode`, `steps`, `permissions`, тело промпта — по чтению прежние:
  [reviewer.md:6-42](../../../.opencode/agents/reviewer.md#L6-L42),
  [security.md:6-39](../../../.opencode/agents/security.md#L6-L39); правки
  повторно не вносились (граница
  [карточки](breakdown.md#L65-L66)).
- Ростер [`agents.md:11-19`](../../agents.md#L11-L19) совпадает с семью
  конфигами; расхождение шагов planner (25/40) — известный вне-объёма
  пункт P2 ([`breakdown.md`](breakdown.md#L89-L90)), не finding.

### Политика fallback / provider / overrides

- OpenRouter-вариант orchestrator: пока не утверждён, без отдельного
  будущего решения владельца не используется; допустим только платный
  запасной вариант по явной команде, временно и с возвратом —
  [`agents.md:105-113`](../../agents.md#L105-L113),
  [`decisions.md:121-130`](../../decisions.md#L121-L130),
  [`CHANGELOG.md:79-85`](../../../CHANGELOG.md#L79-L85).
- Switch/return выполняет владелец сам; агент provider и конфиг не
  меняет: [`agents.md:110-111`](../../agents.md#L110-L111),
  [`decisions.md:139-142`](../../decisions.md#L139-L142).
- Автоматического/молчаливого fallback нет; недоступная модель —
  остановка и вопрос владельцу:
  [`agents.md:102-104`](../../agents.md#L102-L104),
  [`decisions.md:147-148`](../../decisions.md#L147-L148).
- `opencode/tidepool-alpha-free#high` — только новая сессия при
  блокировке Go; текущая primary-сессия и конфиг не переключаются; это
  override, не fallback: [`decisions.md:143-151`](../../decisions.md#L143-L151),
  [`breakdown.md:234-244`](breakdown.md#L234-L244); в `.opencode/agents/`
  free-ID не встречается (grep пуст).
- Остальные free-overrides точны и только запуск:
  [`decisions.md:109-120`](../../decisions.md#L109-L120) ↔ таблица
  [`breakdown.md:232-240`](breakdown.md#L232-L240); срок — текущее
  продолжение P2, прежняя запись не переписана (append-only):
  [`decisions.md:152-159`](../../decisions.md#L152-L159).

### Секреты, PII, цены

- Адрес прокси, ключи, значения env в diff-файлах отсутствуют; в
  [`agents.md:53-56`](../../agents.md#L53-L56) только имена переменных и
  правило невывода; глобальный read-deny PII-файлов цел:
  [`agents.md:72-74`](../../agents.md#L72-L74), `.opencode/opencode.jsonc`.
- Неподтверждённых платных ID OpenRouter и цен нет; цены каталога Go в
  карточке — ориентир ([`breakdown.md:58-59`](breakdown.md#L58-L59)),
  nit N6 reviewer — вне моих уровней.
- PII/содержимое `samples/`, `failed_responses/` не читалось и не
  выводилось (presence-only по [`qa.md`](qa.md#L238-L239)).

### Статусы и согласованность

- F1/F4: `сделано после коммита` в записях
  [`decisions.md:107-108`](../../decisions.md#L107-L108) и
  [`decisions.md:120`](../../decisions.md#L120); запись о первых
  запусках free-моделей ([`decisions.md:90-94`](../../decisions.md#L90-L94))
  — `сделано` как завершившееся событие запуска, nit N7 (решение
  владельца), не finding.
- P2 `in progress` ([`roadmap.md:1270`](../../roadmap.md#L1270)); статусы
  3.1–3.6 не менялись ([`roadmap.md:84-92`](../../roadmap.md#L84-L92));
  финальный `check-docs.sh` — PASS без WARNING
  ([`qa.md:263-265`](qa.md#L263-L265)).

### Не проверено (вне scope)

- Terms/data handling провайдеров free-моделей (`opencode/*-free`,
  tidepool/seaglass/beam/nemotron) не исследовались: запросы таких
  сессий могут содержать код и документы репозитория; PII-файлы закрыты
  глобальным read-deny. Разрешение владельца на overrides это не
  отменяет — вопрос оркестратору/владельцу, отдельное решение, не
  finding этой дельты.
- Runtime-факты (какая модель реально активна в primary-сессии,
  availability free-каталога) не проверялись — нет сети/shell; по
  карточке — ответственность оркестратора.

## Итог финального аудита

Полный актуальный diff соответствует границам `P2-1-1-1` и утверждённой
матрице: изменения — две строки `model:` и документация; прав не
расширено; fallback/override-политика зафиксирована однозначно без
тихой подмены; секретов, PII и неподтверждённых ID/цен нет.
**PASS**, critical/high/medium/low = 0/0/0/0, blocking нет.
Next: коммит владельца (по [`breakdown.md`](breakdown.md#L31)).

Загружены: `security-audit` — модель угроз (PII, токены, прокси,
границы роли/этапа, секреты в конфиге) сверена по финальному diff;
уровни и формат findings применены; проверки границ задачи соблюдены,
работы вне этапа не предлагались.

## Закрытие doc-link WARNINGs (2026-11-30)

По механической проверке оркестратора в этом файле исправлены только
подписи девяти ссылок: вместо обобщающих ярлыков названы целевые конфиги
ролей — семь подписей на строки frontmatter у orchestrator, planner, coder,
coder-deep, tester, reviewer и security и две подписи на секции frontmatter
у reviewer и security. Относительные пути к `.opencode/agents/` и якоря
`#L…` остались прежними, как и выводы аудита; порядок строк сверен вручную
чтением конфигов: `model:` — четвёртая строка, `steps:` — пятая.
Checker в роли security не запускался (shell недоступен); оркестратор
повторит общий прогон. Вывод аудита прежний: **PASS**, blocking нет.
