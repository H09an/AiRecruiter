# P2-1-1-1 — механическая приёмка

- ID: `P2-1-1-1`
- Карточка: [`breakdown.md`](breakdown.md)
- Отчёт кодера: [`coder.md`](coder.md)
- Вердикт: **PASS**
- Blocking: нет
- Next: reviewer — ревью diff по DoD

## Проверки

| # | Пункт | Результат | Улика / команда |
|---|---|---|---|
| 1 | `reviewer.md`: `model: opencode-go/claude-haiku-5-5#high`, `steps: 20`, `permissions`/system неизменны | PASS | `git diff -U0 -- .opencode/agents/reviewer.md` — ровно одна замена строки `model:`; [`reviewer.md:4`](../../../.opencode/agents/reviewer.md#L4), [`reviewer.md:5`](../../../.opencode/agents/reviewer.md#L5) |
| 2 | `security.md`: `model: opencode-go/qwen3.8-flash#xhigh`, `steps: 25`, `permissions`/system неизменны | PASS | `git diff -U0 -- .opencode/agents/security.md` — ровно одна замена строки `model:`; [`security.md:4`](../../../.opencode/agents/security.md#L4), [`security.md:5`](../../../.opencode/agents/security.md#L5) |
| 3 | `tester.md` diff пуст; модель `opencode-go/gpt-6-luna#high`, `steps: 30` | PASS | `git diff --stat -- .opencode/agents/tester.md` = 0 строк; [`tester.md:4`](../../../.opencode/agents/tester.md#L4), [`tester.md:5`](../../../.opencode/agents/tester.md#L5) |
| 4 | `docs/agents.md` ростер совпадает с agent-файлами; четыре изменяемых факта (модель reviewer, модель security, steps 20/25, блок permissions) не дублируются сверх ростера | PASS | [`docs/agents.md:18-19`](../../agents.md#L18-L19); diff только две строки ростера; permissions описаны только в конфигах |
| 5 | `docs/decisions.md` содержит запись 2026-11-30 о постоянных моделях и запись о временных free-overrides | PASS | [`docs/decisions.md:99-116`](../../decisions.md#L99-L116) |
| 6 | `CHANGELOG.md` `[Unreleased]` / `Изменено`: запись P2-1-1-1 без «Документация:» | PASS | [`CHANGELOG.md:79`](../../../CHANGELOG.md#L79); diff добавляет 5 строк, префикс «Документация:» отсутствует |
| 7 | `docs/roadmap.md`: P2 = `in progress`; этапы 3.1–3.6 не изменены | PASS | [`docs/roadmap.md:1270`](../../roadmap.md#L1270); `git diff -- docs/roadmap.md` меняет только строку P2 |
| 8 | `bash scripts/check-docs.sh` — без WARNING | PASS | команда: `bash scripts/check-docs.sh`; вывод пустой, exit code 0 |
| 9 | Бесплатные overrides: каталожные имена, отмечены только как временный launch override; штатные конфиги не переведены на free | PASS (документировано) / не проверено (каталог) | [`breakdown.md` «Временный режим моделей»](breakdown.md#L224-L255); [`docs/decisions.md:108-116`](../../decisions.md#L108-L116); постоянные конфиги содержат только утверждённые OpenCode Go модели. Доступность free-моделей в каталоге OpenCode Go в этой среде не проверялась (нет команды/сети каталога) — «не проверено» |

## Не применимо (docs/config-only, код C# не менялся)

| Команда | Статус | Причина |
|---|---|---|
| `dotnet build ... TreatWarningsAsErrors=true` | не проверено | карточка не требует сборки; код C# и тесты не менялись |
| `dotnet test ...` | не проверено | то же |
| `dotnet format ... --verify-no-changes` | не проверено | то же |
| `--parse-samples tests/Fixtures` | не проверено | каталог `tests/Fixtures` не затронут; парсер не менялся |
| `--replay-failed failed_responses` | не проверено | каталог `failed_responses/` не создавался и не менялся |

## Баг-репорты

Нет.

## Final policy check (после уточнения owner policy)

| # | Пункт | Результат | Улика |
|---|---|---|---|
| 10 | reviewer/security постоянные Go-модели неизменны; tester неизменен | PASS | [`reviewer.md:4`](../../../.opencode/agents/reviewer.md#L4) `claude-haiku-5-5#high`; [`security.md:4`](../../../.opencode/agents/security.md#L4) `qwen3.8-flash#xhigh`; [`tester.md:4`](../../../.opencode/agents/tester.md#L4) `gpt-6-luna#high` |
| 11 | `orchestrator.md` не изменён; default `opencode-go/qwen4-max#high` | PASS | `git diff -- .opencode/agents/orchestrator.md` пуст; [`orchestrator.md:4`](../../../.opencode/agents/orchestrator.md#L4) |
| 12 | `docs/agents.md`: planner штатно OpenRouter; orchestrator OpenRouter только платный, временный, по отдельной явной команде владельца; автоматический/бесплатный fallback запрещён; proxy/secret текст сохранён | PASS | [`docs/agents.md:50-53`](../../agents.md#L50-L53), [`docs/agents.md:100-108`](../../agents.md#L100-L108) |
| 13 | `docs/decisions.md` и `CHANGELOG.md` согласованы с policy; новых OpenRouter ID/цен не введено | PASS | [`docs/decisions.md:121-131`](../../decisions.md#L121-L131); [`CHANGELOG.md:79-84`](../../../CHANGELOG.md#L79-L84); конкретный платный ID не выбран |
| 14 | P2 = `in progress`; этапы 3.1–3.6 не изменены | PASS | [`docs/roadmap.md:1270`](../../roadmap.md#L1270); diff roadmap меняет только строку P2 |
| 15 | `bash scripts/check-docs.sh` — без WARNING | PASS | вывод пустой, exit code 0 |

### Итог final policy check

Все пункты закрыты; blocking-багов нет.
Build, test, format, parse и replay не запускались.
Free-overrides не проверялись в каталоге.

## Final acceptance — последняя дельта

Загружены: `qa-verification`, `dotnet-acceptance`.
Механически проверены документы и конфиги.
Код и тесты не менялись.
Конфигурация orchestrator не менялась.

| # | Пункт DoD / проверка | Фактический результат | Итог |
|---|---|---|---|
| 1 | reviewer: только утверждённая строка модели | `git diff -U0` показывает одну замену `model:` на `opencode-go/claude-haiku-5-5#high`; остальное неизменно. [`конфиг:4`](../../../.opencode/agents/reviewer.md#L4) | PASS |
| 2 | security: только утверждённая строка модели | `git diff -U0` показывает одну замену `model:` на `opencode-go/qwen3.8-flash#xhigh`; остальное неизменно. [`конфиг:4`](../../../.opencode/agents/security.md#L4) | PASS |
| 3 | tester и постоянная матрица из семи ролей | `grep -E '^model:|^steps:' .opencode/agents/*.md`: orchestrator `qwen4-max#high`, planner `deepseek-v4.1-flash-1017#max`, coder `glm-5.3-flash#high`, coder-deep `glm-5.3-flash#max`, tester `gpt-6-luna#high`, reviewer `claude-haiku-5-5#high`, security `qwen3.8-flash#xhigh`; docs roster совпадает. | PASS |
| 4 | Остальные постоянные конфиги неизменны | `git diff --exit-code -- .opencode/agents/{orchestrator,planner,coder,coder-deep,tester}.md` — `exit=0`; `git diff --name-only -- .opencode/agents` перечисляет только reviewer.md и security.md. | PASS |
| 5 | Orchestrator default и config diff | `orchestrator.md`: `model: opencode-go/qwen4-max#high`, `steps: 40`; `git diff -- .opencode/agents/orchestrator.md` пуст. | PASS |
| 6 | Ростер docs ↔ конфиги | `docs/agents.md` содержит все семь постоянных моделей и уровней; конфиги сверены через grep выше. [`ростер`](../../agents.md#L11-L19) | PASS |
| 7 | Orchestrator OpenRouter | Документировано: вариант пока не утверждён; будущий платный switch/return — только владельцем; агент provider/config не меняет. [`policy`](../../agents.md#L103-L113) | PASS |
| 8 | Решение по матрице | `docs/decisions.md` append-запись перечисляет матрицу, неизменяемые конфиги и owner-only switch/return. [`запись`](../../decisions.md#L130-L141) | PASS |
| 9 | Free-overrides | `tidepool-alpha-free#high` — только новая сессия при Go limit, не fallback; остальные worker overrides совпадают с карточкой и обозначены только для запуска. [`карточка`](breakdown.md#L224-L255), [`решения`](../../decisions.md#L108-L119) | PASS |
| 10 | CHANGELOG и карточка | `[Unreleased]` согласован по reviewer/security и политике OpenRouter; карточка задаёт полный объём и DoD. [`CHANGELOG`](../../../CHANGELOG.md#L78-L90), [`DoD`](breakdown.md#L127-L203) | PASS |
| 11 | Документы и конфиги — только разрешённая дельта | `git diff --name-only`: reviewer, security, CHANGELOG, docs/agents, docs/decisions, roadmap; в `.opencode/agents/` — только две строки `model:`. Артефакты задачи — в `docs/work/process-p2/`. | PASS |
| 12 | P2 и продуктовые этапы | `git diff -- docs/roadmap.md` меняет только статус P2 `planned` → `in progress`; статусы 3.1–3.6 неизменны. [`P2`](../../roadmap.md#L1270) | PASS |
| 13 | ID/цены OpenRouter и proxy/secrets | Неподтверждённые ID/цены orchestrator не добавлены; proxy/secrets policy сохранилась. [`policy`](../../agents.md#L49-L54), [`ограничения`](../../agents.md#L103-L113) | PASS |
| 14 | `bash scripts/check-docs.sh` | Exit 0; после исправления ссылки на непустой диапазон `breakdown.md#L224-L255` вывод без WARNING. | PASS |

### Не применимые проверки

| Команда | Результат | Причина |
|---|---|---|
| `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | не проверено | docs/config-only; сборка исключена карточкой и запросом |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | не проверено | C# и тесты не менялись; запуск исключён запросом |
| `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | не проверено | C# не менялся; формат не применим |
| `dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release --no-build -- --parse-samples tests/Fixtures` | не проверено | парсер и фикстуры не менялись; запуск исключён запросом |
| `dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release --no-build -- --replay-failed failed_responses` | не проверено | парсер не менялся; запуск исключён запросом, каталог не проверялся |

Сеть и GigaChat не использовались.
Free-каталог не проверяли; DoD этого не требует.

### Баг-репорты

Нет. Blocking: нет. Итог: **PASS**.

## Финальный раунд после F1–F3/N1

Загружены: `qa-verification`, `dotnet-acceptance`.
Проверка повторена после coder fixes.
Сеть/GigaChat не использовались; samples не читали.

1. **F1 — PASS.** В записи reviewer/security стоит статус
   `сделано после коммита`:
   [`docs/decisions.md`](../../decisions.md#L99-L108).

2. **F2 — PASS.** Grep не нашёл совпадений:
   `grep -nF 'может временно перейти'` для
   `docs/agents.md`. Вариант OpenRouter для orchestrator
   не утверждён. Без решения владельца его не используют:
   [`docs/agents.md`](../../agents.md#L49-L56).
   Это подтверждает и правило fallback:
   [`docs/agents.md`](../../agents.md#L103-L113).

3. **F3 — PASS.** `git diff -- docs/decisions.md` содержит
   только дополнения; прежние записи не переписаны.
   Срок новой записи — текущее продолжение P2.
   Указана штатная модель planner без free-override:
   [`docs/decisions.md`](../../decisions.md#L152-L159).

4. **N1 — PASS.** В `[Unreleased]` / `Изменено`:
   OpenRouter-вариант orchestrator не утверждён.
   До решения владельца он не используется:
   [`CHANGELOG.md`](../../../CHANGELOG.md#L78-L85).

5. **Матрица и конфиги — PASS.**
   Проверены модели
   и steps семи ролей:

   ```sh
   grep -nE '^(model|steps):' .opencode/agents/*.md
   ```

   Значения совпадают с матрицей
   [`breakdown.md`](breakdown.md#L47-L55).
   `git diff --unified=0` содержит две замены `model:`.
   Reviewer и security; остальные конфиги неизменны.

6. **Free tidepool — PASS по документам и конфигу.**
   Карточка и журнал ограничивают
   `opencode/tidepool-alpha-free#high` новой сессией;
   free override не fallback.
   `git diff -- .opencode/agents/orchestrator.md` пуст:
   [`breakdown.md`](breakdown.md#L224-L255),
   [`docs/decisions.md`](../../decisions.md#L143-L151).
   Primary-конфиг не менялся.
   Primary-сессия не проверена: runtime-данных нет.

7. **Будущий switch/return — PASS по документам.**
   Владелец делает switch и return.
   Агент не меняет provider или конфиг:
   [`docs/agents.md`](../../agents.md#L105-L113),
   [`docs/decisions.md`](../../decisions.md#L139-L142).

8. **P2 и статусы — PASS.** Diff roadmap меняет только
   статус P2 на `in progress`.
   Строки 3.1–3.6 не менялись:
   [`docs/roadmap.md`](../../roadmap.md#L84-L92),
   [`docs/roadmap.md`](../../roadmap.md#L1259-L1273).

9. **Ссылки и согласованность — PASS.**
    Оговорка ниже.
   Override: `breakdown.md#L224-L255`; DoD: `breakdown.md#L127-L203`.
   Agents, decisions и changelog согласованы с карточкой.

10. **N3 — PASS.** Проза отчёта не шире 80 колонок.
    Ссылки на `breakdown.md` обновлены и проверены.

11. **`bash scripts/check-docs.sh` — FAIL: остались WARNING.**
    Факт: exit code 0; ровно два WARNING в `review.md`
    (владелец файла — reviewer):

    - source: `docs/work/process-p2/review.md`; в тогдашней редакции
      карточки были две неверные ссылки на диапазоны 45–55 и 214–216.

    Для `qa.md` WARNING нет. `review.md` не менялся.

12. **Build/test/format/parse/replay — не проверено.**
    Команды не запускались: docs/config-only;
    код и тесты не менялись. Проверено только наличие
    каталогов `samples/`, `failed_responses/`,
    `tests/Fixtures`.
    Содержимое не читалось; parse/replay не PASS.

    Полные команды, не запускались по запросу:

    ```sh
    dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true
    dotnet test AiRecruiter.slnx -c Release --no-build --nologo
    dotnet format AiRecruiter.slnx --verify-no-changes --no-restore
    dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release --no-build -- --parse-samples tests/Fixtures
    dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release --no-build -- --replay-failed failed_responses
    ```

### Баг-репорт N4 (reviewer-owned)

- Задача: `P2-1-1-1`.
- Шаг: `bash scripts/check-docs.sh`.
- Ожидание: `check-docs.sh` завершается без WARNING.
- Факт: exit code 0; два WARNING в `review.md`.
- Улика: пункт 11 содержит ссылки и диапазоны.
- Минимальный фикс: reviewer обновляет ссылки.
- Blocking: N4 до фикса и повторного `check-docs.sh`.

Итог: **FAIL**. Blocking — N4 в артефакте reviewer;
проверенные пункты соответствуют карточке.

## Финальная механическая приёмка после F4

Загружены: `qa-verification`, `dotnet-acceptance`.
Проверка выполнена после F4; код и тесты не менялись.

| Пункт | Результат | Фактическая улика |
|---|---|---|
| F1 — статус решений reviewer/security | PASS | В `docs/decisions.md` стоит `сделано после коммита`: [строки 99–108](../../decisions.md#L99-L108). |
| F2 — OpenRouter orchestrator | PASS | `grep -nF 'может временно перейти' docs/agents.md` — совпадений нет; вариант не утверждён и не используется без будущего решения владельца: [строки 49–56](../../agents.md#L49-L56). |
| F3 — срок и planner | PASS по документам | Новая запись ограничивает override текущим продолжением P2, имеет приоритет; прежняя запись не переписана. Зафиксирован штатный planner без free-override: [строки 152–159](../../decisions.md#L152-L159). |
| F4 — статус free-overrides | PASS для текущего состояния | Запись о воркерах заканчивается `сделано после коммита`, ID моделей и текст присутствуют: [строки 109–120](../../decisions.md#L109-L120). В отчёте coder указано, что заменён только хвост статуса: [строки 189–199](coder.md#L189-L199). Предыдущая незакоммиченная версия недоступна для независимого побайтового сравнения. |
| N1 — CHANGELOG | PASS | `[Unreleased]` / `Изменено` содержит неутверждённый OpenRouter-вариант: [строки 78–85](../../../CHANGELOG.md#L78-L85). |
| Матрица ролей / постоянные конфиги | PASS | `grep -nE '^(model|steps):' .opencode/agents/*.md` совпадает с матрицей [карточки](breakdown.md#L47-L55). `git diff --unified=0` по конфигам — ровно две замены `model:`: reviewer и security; остальные пять конфигов не менялись. |
| Временные overrides / tidepool | PASS по документам и конфигу | Матрица free-моделей совпадает с [карточкой](breakdown.md#L224-L255). Tidepool — только новая сессия, не fallback; primary-конфиг не изменён. Поведение активной primary-сессии не проверялось: runtime-тест не проводился. |
| Будущие switch/return | PASS по документам | Switch и возврат выполняет владелец; агент не меняет provider или конфиг: [docs/agents.md](../../agents.md#L105-L113). |
| P2 / этапы 3.1–3.6 | PASS | Roadmap diff меняет только P2 на `in progress`; строки 3.1–3.6 прежние: [сводка](../../roadmap.md#L84-L92), [трек P2](../../roadmap.md#L1266-L1271). |
| Secrets / proxy | PASS | Формулировки об env-настройке и невыводе адреса/учётных данных сохранены: [docs/agents.md](../../agents.md#L49-L56). Значения секретов и адреса не читались и не выводились. |
| Все ссылки QA на breakdown | PASS | Проверяющий скрипт: 10 ссылок/диапазонов; начальные и конечные строки в пределах 422 строк карточки и непустые. |
| `git diff --check` | PASS | `git diff --check` — exit 0. |
| `bash scripts/check-docs.sh` | FAIL по DoD 11 | Фактически: `exit=0`; один WARNING — источник `docs/work/process-p2/review.md`, цель `breakdown.md`, диапазон 95–109, строка 95 пуста. |

### Не запускалось по запросу (docs/config-only)

| Команда | Результат |
|---|---|
| `dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true` | не проверено: код C# не менялся; запуск исключён запросом |
| `dotnet test AiRecruiter.slnx -c Release --no-build --nologo` | не проверено: код и тесты не менялись; запуск исключён запросом |
| `dotnet format AiRecruiter.slnx --verify-no-changes --no-restore` | не проверено: код C# не менялся; запуск исключён запросом |
| `dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release --no-build -- --parse-samples tests/Fixtures` | не проверено: парсер не менялся; запуск исключён запросом |
| `dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release --no-build -- --replay-failed failed_responses` | не проверено: парсер не менялся; запуск исключён запросом |

Presence-only: `samples/`, `failed_responses/` и `tests/Fixtures/` существуют;
содержимое не читалось. Сеть и GigaChat не использовались.

### Bug report N4 (reviewer-owned, остаётся)

- Задача: `P2-1-1-1`.
- Шаг: `bash scripts/check-docs.sh`.
- Ожидание: полный checker без WARNING.
- Факт: `bash scripts/check-docs.sh` завершился с `exit=0`; после исправления
  обоих QA-якорей остался один WARNING в
  `docs/work/process-p2/review.md`: target `breakdown.md`, диапазон 95–109;
  начальная строка 95 пуста.
- Улика: фактический вывод полного запуска `bash scripts/check-docs.sh`.
- Минимальный фикс: reviewer обновляет свой якорь; `review.md` тестировщик
  не менял.
- Blocking: DoD 11 не закрыт до исправления и повторного полного запуска.

Итог: **FAIL** из-за одного reviewer-owned WARNING; F1–F4 и N1
проверены по текущему состоянию. Blocking: N4. Next: reviewer обновляет
ссылку и повторяет полный `check-docs.sh`, затем security и коммит владельца.

## Финальное закрытие N4

Загружены: `qa-verification`, `dotnet-acceptance`.

- Полный checker `bash scripts/check-docs.sh` — **PASS**.
  Вывод пустой, `exit=0`, WARNING отсутствуют.
  Reviewer-owned N4 закрыт.
- Все ссылки и якоря этого `qa.md` — **PASS**.
  Read-only audit: `QA_LINKS=60; VALID=60; INVALID=0`;
  targets существуют, диапазоны и endpoints валидны.
- F4 — **PASS**. Статус в
  [решении, строки 109–120](../../decisions.md#L109-L120):
  `сделано после коммита`.
- Итог P2-1-1-1 — **PASS** после закрытия N4;
  blocking нет.
  Прежние FAIL выше сохранены как история.
  Остаются non-blocking nits N2, N6, N7, N8.
  Новых баг-репортов нет.

По `qa-verification`: полный checker, QA anchors, F4 и итог DoD
перепроверены; N4 закрыт, новых findings нет.
По `dotnet-acceptance`: `check-docs.sh` — PASS.
Build/test/format/parse/replay не запускались по запросу:
код, тесты и парсер не менялись.
`samples/` и `failed_responses/` не проверялись;
parse/replay — не проверено, не PASS.

Next: security audit pending → коммит владельца.
