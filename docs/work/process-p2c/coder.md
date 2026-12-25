# Coder: P2-3-1-1 — хвост P2 (роли v1 в скиллах → ростер v2, числа приёмки)

ID: `P2-3-1-1`. Роль: coder. Дата выполнения правок: 2026-12-25
(карточка создана planner 2026-12-01, запуск возобновлён; в записи
`docs/decisions.md` указаны обе даты). Preflight: HEAD `dd19acb`,
дерево чистое, только untracked `docs/work/process-p2c/` — совпало.

Загружены: stage-runbook, docs-quality, dotnet-acceptance — PASS
(stage-runbook: preflight сверен, правки по таблице «Файлы», границы не
расширены; docs-quality: один H1 в каждом файле, добавленные строки ≤80
символов, append-only в decisions/CHANGELOG, ссылки целы; dotnet-acceptance:
полный набор не запускался по A04 — направленные проверки, команды и
результаты ниже, включая один WARNING check-docs, который был найден и
исправлен до отчёта).

## Файлы и правки

| Файл | Правка |
|---|---|
| `.opencode/skills/stage-runbook/SKILL.md` | §3 (39–53) — роли v2 (оркестратор, планировщик, coder/coder-deep, tester/reviewer/security), карточка, `Скиллы:`/`Загружены:`, возврат на доработку, ссылки на `docs/process.md` и `docs/agents.md`, git — владелец или явная команда, команды готовит оркестратор; список чтения 22–26 — добавлены `docs/agents.md` и `docs/process.md`; §5 (77–78) — тег «если он предусмотрен» |
| `.opencode/skills/git-workflow/SKILL.md` | строка 18 → 2 строки: роли и права — `docs/agents.md`, git выполняет владелец или агент по явной команде |
| `.opencode/skills/docs-quality/SKILL.md` | 8–10 — источник прав `docs/documentation.md` (стандарт, реестр, лимиты); 14–16 — «Роли» на v2 со ссылками на `docs/process.md` и `docs/agents.md`; 20–25 — «Владение фактом» ссылается на реестр `docs/documentation.md`, пункт «AGENTS — роли, документация» убран |
| `.opencode/skills/code-review/SKILL.md` | строка 8: «после отчёта coder» |
| `.opencode/skills/dotnet-acceptance/SKILL.md` | строка 81: базовое число 92 → 198; строка 84: «9 фикстур» |
| `.opencode/skills/qa-verification/SKILL.md` | 30–32: числа убраны, критерий — скилл `dotnet-acceptance`, раздел «Tester» |
| `docs/agents.md` | строка 14: шаги planner 25 → 40 (одна ячейка) |
| `docs/roadmap.md` | строка 1277: ячейка статуса P2 `in progress` → `done` (менялась последней) |
| `docs/decisions.md` | append-запись 2026-12-25 (карточка от 2026-12-01), статус «сделано (после коммита)» |
| `CHANGELOG.md` | одна запись в `[Unreleased]`/`Изменено`, без метки `Документация:` |

Число строк сохранено: stage-runbook 91, docs-quality 95, qa-verification 67,
dotnet-acceptance 112; `## 4. Приёмка` — на строке 55; §3 — ровно 15 строк
(39–53); список чтения — те же 5 строк (22–26).

## DoD 1–15 — факты проверок

1–3. stage-runbook: §3 (39–53) без v1-ролей, ссылки на `docs/process.md` и
   `docs/agents.md`, git-правило по карточке; §3 — 15 строк, §4 на 55, файл
   91 строк; 22–26 — те же 5 строк с `docs/agents.md`/`docs/process.md`;
   77–78 — «тег — если он предусмотрен», 79–81 не менялись.
4. git-workflow: строка 18 заменена на 2 строки (не длиннее 2), v1-ролей
   нет, ссылка на `docs/agents.md`.
5. docs-quality: 8–10 — источник `docs/documentation.md`; 14–16 — v2;
   «AGENTS — роли, документация» нет, список заменён ссылкой на реестр;
   файл 95 строк, новые строки ≤80.
6. code-review: строка 8 — «после отчёта coder».
7. dotnet-acceptance: 112 строк; 198 на строке 81, «9 фикстур» на 84
   (в `tests/Fixtures` — 9 файлов `*.html`, сверено `ls | wc -l`); diff
   по блокам «Владелец (вне агентной сессии)» (59–66) и «Владелец,
   real-data» (87–95) пуст.
8. qa-verification: 67 строк; чисел 92/6 нет; критерий отсылает к
   `dotnet-acceptance`, раздел «Tester»; якоря `#L12-L29`, `#L12-L45`
   целы.
9. `docs/agents.md` 11–19: 40, 40, 40, 60, 30, 20, 25 — совпадает с
   `steps:` конфигов (см. команды); diff по `docs/agents.md` — одна
   ячейка.
10. `docs/roadmap.md`: diff — одна ячейка (строка 1277, `done`); P3 —
   `planned`, P0/P1 — `done`, статусы 3.1–3.6 не менялись.
11. `docs/decisions.md`: diff — только 10 добавленных строк (одна запись);
    прежние записи не тронуты.
12. `CHANGELOG.md`: diff — 8 добавленных строк, одна запись, метки
    `Документация:` в новой записи нет; существующая запись «40 шагов
    вместо 25» не дублируется (в новой записи числа 40 нет) и не
    переписана.
13. Механические проверки — все зелёные (команды ниже).
14. `bash scripts/check-docs.sh` — 0 WARNING, exit=0. Один H1 в каждом
    изменённом файле; добавленные строки ≤80 символов. Замечание: первый
    прогон дал 1 WARNING — после правки «Роли» docs-quality потерял
    строку и якорь `#L18-L28` из breakdown указывал на пустую строку;
    исправлено восстановлением числа строк (см. «Инцидент»).
15. Diff ограничен таблицей «Файлы»: `git diff --stat` — 10 файлов
    таблицы; `git diff -- .opencode/agents/ src/ tests/ scripts/
    .opencode/opencode.jsonc` — пусто; `samples/` и `failed_responses/`
    не читались и не создавались; PII, токены, прокси не выводились.
16. Приёмка A04: полный набор (build/test/format) не запускался — за
    tester. Учёт Q5: данные о времени и лимитах не переданы — «не
    передано / не измерено».

## Точные команды и результаты

```sh
git rev-parse --short HEAD; git status --short
# dd19acb; только ?? docs/work/process-p2c/ — совпало

awk 'END{print NR}' .opencode/skills/dotnet-acceptance/SKILL.md   # 112
awk 'END{print NR}' .opencode/skills/qa-verification/SKILL.md     # 67
awk 'END{print NR}' .opencode/skills/stage-runbook/SKILL.md       # 91
awk 'NR==55' .opencode/skills/stage-runbook/SKILL.md              # ## 4. Приёмка

grep -rn "Координатор\|Архитектор\|Кодер" .opencode/skills
# пусто (exit=1)

grep -n "92\|6 фикстур" .opencode/skills/dotnet-acceptance/SKILL.md \
  .opencode/skills/qa-verification/SKILL.md
# пусто (exit=1)

grep -n "198" .opencode/skills/dotnet-acceptance/SKILL.md     # строка 81
grep -n "9 фикстур" .opencode/skills/dotnet-acceptance/SKILL.md  # строка 84

sed -n '11,19p' docs/agents.md  # 40, 40, 40, 60, 30, 20, 25
grep -H "^steps:" .opencode/agents/*.md
# coder-deep 60, coder 40, orchestrator 40, planner 40, reviewer 20,
# security 25, tester 30 — совпадает в порядке ролей

grep -n "| P2 |" docs/roadmap.md   # строка 1277, ячейка `done`
git diff docs/roadmap.md           # одна ячейка
git diff docs/decisions.md         # только добавленные строки (10)
git diff CHANGELOG.md              # +8 строк, одна запись
git diff -- .opencode/agents/ src/ tests/ scripts/ .opencode/opencode.jsonc
# пусто

git diff -U0 -- .opencode/skills | grep '^+' | python3 -c '…len(s)>80…'
# over80: 0 (по символам, не по байтам)

git diff --check                    # чисто
bash scripts/check-docs.sh          # 0 WARNING, exit=0
```

## Инцидент в ходе работы

Первый прогон `check-docs.sh` дал 1 WARNING: `docs-quality/SKILL.md#L18-L28`
(якорь из этого же breakdown) указывал на пустую строку — правка раздела
«Роли» сократила файл на одну строку и сдвинула «Владение фактом» с 18 на 17.
Исправление: раздел «Роли» восстановлен до исходного числа строк (3 строки
вместо 2), docs-quality снова 95 строк, второй прогон — 0 WARNING. Причину
исправил, проверку не обходил.

## Границы

Не тронуто: C#-код, тесты, схема, промпты, `scripts/`, `opencode.jsonc`,
`.opencode/agents/*.md`; `samples/`, `failed_responses/`; статусы 3.1–3.6 и
P3; блоки «Владелец» в dotnet-acceptance; строчные «кодеру/кодера»
(qa-verification:57,65, orchestration:19 — остаются); git commit/tag/push не
выполнялись, тег не ставится.

## Риски

- Числа 198/9 живут в двух скиллах; владелец чисел — `dotnet-acceptance`,
  при следующем изменении тестов править оба (записано в decisions).
- Якоря чужих журналов на эти скиллы (`#L41-L53`, `#L22-L26`, `#L77-L78`,
  `#L18-L28`, `#L63-L64`, `#L89-L91`) целы — числа строк сохранены,
  но при будущих правках этих файлов сдвиги проверять в первую очередь.
- Статус P2 = `done` поставлен по карточке до полного набора tester;
  финальное подтверждение — за tester (DoD 16) и reviewer.

## Next

Tester — полный набор один раз (build 0/0, тесты 198/0/0, format, check-docs;
Fixtures и real-data не требуются, причина в `qa.md`); затем reviewer;
коммит, push — владелец; тег не ставится.

## Раунд 1 — доработка по qa.md (B1, B3)

ID: `P2-3-1-1`, раунд 1. Дата: 2026-12-25. B2 (NU1903, System.Text.Json)
не тронут — вне границ задачи, решение владельца ожидается; пакет, код,
тесты, конфиги, `scripts/` не менялись. Прежние секции этого файла не
переписывались.

Preflight раунда: HEAD `dd19acb`; дерево совпало с ожидаемым (10 файлов
задачи + untracked `docs/work/process-p2c/`). После отката B3
`docs/roadmap.md` вернулся к состоянию HEAD и выпал из `git status` —
это следствие правки B3, а не расхождение (см. ниже).

### B1 — stage-runbook, строка 41 (DoD 1)

Заменена v1-формулировка «Канал — по `AGENTS.md`: только через владельца;
субагент — по его разрешению» на выжимку графа v2 (строки 41–42):

    Канал — процесс v2: владелец — только с оркестратором; субагентам — по
      карточке; handoff — артефакты `docs/work/<этап>/` (см. `docs/process.md`).

Отступление от «предпочтительно одна строка»: все четыре элемента выжимки
(владелец — только с оркестратором; делегирование по карточке; handoff —
артефакты `docs/work/<этап>/`; ссылка на `docs/process.md`) в одну строку
≤80 символов не помещаются (минимум ~90). Приоритет — жёсткие ограничения
карточки: §3 = 15 строк, файл = 91, `## 4. Приёмка` = 55. Поэтому блок
канала занял 2 строки, и для сохранения числа строк список
tester/reviewer/security (48–50) сжат 3 → 2:

    - Tester / reviewer / security: проверки и ревью — свои журналы в
      `docs/work/<этап>/`; процесс — `docs/process.md`, роли — `docs/agents.md`.

Потери при сжатии: связка «и канал» (канал теперь задан строкой 41,
дублирование убрано) и слово «шаги» (указатель на `docs/agents.md`
сохранён, шаги живут в конфигах `.opencode/agents/`). Ссылка на
`docs/process.md` — backtick-упоминание, как в остальном §3 (маркетдаун-ссылка
с якорем не требуется: `check-docs.sh` проверяет якоря только у ссылок с
`#L`; стиль §3 — backtick). Все якоря чужих журналов на этот файл
(`#L39-L53`, `#L41-L49`, `#L55-L61`, `#L55-L62`, `#L55-L67`, `#L22-L26`,
`#L77-L78`) остаются в границах файла (91 строка) и указывают на непустые
строки.

### B3 — roadmap, строка 1277 (DoD 10)

Ячейка статуса P2 возвращена с `done` на `in progress`. Текст строки, DoD
P2, P3 (`planned`) и статусы 3.1–3.6 не менялись. Следствие: diff
`docs/roadmap.md` против HEAD теперь пуст — единственное изменение файла
в раунде 0 была эта ячейка, и её откат вернул файл к HEAD. Статус `done`
будет выставлен только после успешной повторной приёмки tester, отдельным
финальным шагом по команде оркестратора; до этого P2 — `in progress`.

Пометка о риске (без правок, вне границ раунда): append-записи раунда 0
говорят о закрытии хвоста P2 — `CHANGELOG.md` («P2 закрыт») и
`docs/decisions.md` («в roadmap переведён в `done`»). Записи исторические
(append-only, не переписываются) и описывают действия задачи; временное
несоответствие снимается финальной установкой `done` после PASS. Если
reviewer сочтёт формулировку преждевременной — решение за оркестратором.

### Точные команды и результаты раунда 1

```sh
git rev-parse --short HEAD; git status --short
# dd19acb; совпало (до правки), после B3 roadmap вернулся к HEAD

awk 'END{print NR}' .opencode/skills/stage-runbook/SKILL.md      # 91
awk 'NR==55' .opencode/skills/stage-runbook/SKILL.md             # ## 4. Приёмка
sed -n '39,53p' .opencode/skills/stage-runbook/SKILL.md | wc -l  # 15
sed -n '22,26p' .opencode/skills/stage-runbook/SKILL.md | wc -l  # 5

grep -n 'только через владельца' .opencode/skills/stage-runbook/SKILL.md
# пусто (exit=1) — v1-канала нет

grep -rn 'Координатор\|Архитектор\|Кодер' .opencode/skills
# пусто (exit=1)

grep -n '| P2 |' docs/roadmap.md   # строка 1277, ячейка `in progress`
git diff docs/roadmap.md           # пусто: файл совпадает с HEAD после отката

git diff -U0 -- .opencode/skills docs/roadmap.md | grep '^+' | grep -v '^+++' \
  | python3 -c '…len(s)>80…'
# over80: 0 (по символам)

git diff --check                    # чисто
bash scripts/check-docs.sh          # без вывода, 0 WARNING, exit=0
```

Полный набор (build/test/format) в раунде 1 не запускался — повторная
приёмка отдельным решением оркестратора после разбора B2.

### Границы раунда 1

Тронуты только `.opencode/skills/stage-runbook/SKILL.md` (новые строки
41–42 — канал; 49–50 — сжатый список tester/reviewer/security) и
`docs/roadmap.md` (ячейка 1277, после чего файл совпадает с HEAD).
Не тронуто: B2 (пакет `System.Text.Json`, csproj, код, тесты, конфиги,
`scripts/`), чужие журналы, append-записи `decisions.md`/`CHANGELOG.md`,
статусы 3.1–3.6 и P3. Git commit/tag/push не выполнялись, тег не ставился.
PII, токены, прокси не выводились.

### Next (раунд 1)

Оркестратор: разбор B2 (решение владельца по `System.Text.Json`), затем
отдельная повторная приёмка tester; после PASS — финальная установка
`done` в строке 1277 отдельным шагом. Reviewer — обычный порядок после
повторной приёмки.

## Финальный статус после PASS

Дата: 2026-12-25. HEAD: `dd19acb`.

Основание: повторная приёмка tester — PASS
(`docs/work/process-p2c/qa.md`, секция повторной приёмки): B1–B3 закрыты,
новых багов нет. Порядок закрытия соблюдён: DoD P2 закрыты приёмкой,
статус ставится последним шагом.

Правки (ровно две):

1. `docs/roadmap.md` — ячейка статуса P2 (строка 1277) изменена с
   `in progress` на `done`. Текст строки, DoD P2 и P3 (`planned`),
   статусы P0/P1 и 3.1–3.6 не менялись.
2. `docs/work/process-p2c/coder.md` — эта append-секция.

### Направленные проверки

```sh
bash scripts/check-docs.sh
# без вывода, 0 WARNING, exit=0

git diff --check
# без вывода (чисто), exit=0

git diff docs/roadmap.md
# ровно один hunk: одна ячейка, `in progress` -> `done`, строка 1277

grep -n '| P2 |' docs/roadmap.md
# 1277: | P2 | … | `done` |
```

Полный набор (build/test/format/parse-samples) не запускался — он выполнен
tester при повторной приёмке, результат PASS; coder его не дублирует.

### Границы финального шага

Больше ничего не менялось: код, скиллы, конфиги, чужие журналы
(`breakdown.md`, `qa.md`, `review.md`, `security.md`), `CHANGELOG.md`,
`docs/decisions.md` не правились. Git commit/tag/push не выполнялись, тег
не ставился — операции за владельцем. PII, токены, прокси не выводились.

### Next

Оркестратор: проверка по DoD (строка `Загружены:`, две правки, проверки),
затем владелец — коммит и тег по `docs/roadmap.md` («Вехи и теги»).

## Фикс S1 по ревью

ID: `P2-3-1-1`, should-fix S1 из
`docs/work/process-p2c/review.md` (вердикт APPROVE). Дата: 2026-12-26.

Основание: в append-записи P2 `docs/decisions.md` формулировка
«(теги — только для продуктовых этапов)» приписывает канону общее правило,
которого нет в roadmap/AGENTS/process/documentation. По минимальному фиксу
ревьюера заменено на «(для P2 тег не предусмотрен, решение владельца
2026-12-01)».

Правки (ровно две):

1. `docs/decisions.md` — в собственной незакоммиченной append-записи P2
   заменён текст в скобках на формулировку ревьюера. Прежние записи
   (выше по файлу) не тронуты: diff против HEAD — только добавленные
   строки (18 вставок, 0 удалений), включая запись chore про
   `System.Text.Json` из той же незакоммиченной работы; ранее
   закоммиченные записи без изменений. Число строк файла сохранено:
   208 до правки → 208 после.
2. `docs/work/process-p2c/coder.md` — эта append-секция.

Отступление от «правка в той же строке»: строка с новым текстом получилась
89 символов (лимит docs-quality — 80, лимит строки файла `check-docs.sh`
не проверяет, проверка ручная). Разбивка перенесена внутри той же записи
P2 без изменения числа строк: строки 198–200 теперь

    не ставится (для P2 тег не предусмотрен, решение владельца
    2026-12-01). Скиллы остаются чек-листами: правила у владельцев,
    в скилле — выжимка со ссылкой (ADR-0016). Статус: сделано (после коммита).

Смысл текста не менялся, длина строк — 61/66/77 символов.

### Направленные проверки

```sh
awk 'END{print NR}' docs/decisions.md
# до правки: 208; после правки: 208

git diff --check
# без вывода (чисто), exit=0

git diff docs/decisions.md
# только добавленные строки хвоста файла (18 insertions, 0 deletions,
# один hunk @@ -188,3 +188,21 @@); запись P2 содержит новый текст
# «для P2 тег не предусмотрен, решение владельца 2026-12-01»;
# строк «-» нет — прежние записи без изменений

bash scripts/check-docs.sh ""
# exit=0, без вывода

for n in 198 199 200; do sed -n "${n}p" docs/decisions.md | wc -m; done
# 61, 66, 77 — все ≤80

bash scripts/check-docs.sh
# exit=0; 1 WARNING: docs/work/process-p2c/review.md — голая запись на
# README.md (строка 237, «Всего 198 тестов») без markdown-ссылки с
# якорем. WARNING существовал до этой правки (файл review.md —
# чужой журнал, этой задачей не менялся и не читался на предмет правок;
# в decisions.md предупреждений нет — см. прогон с ""). Исправить его
# в рамках задачи нельзя: чужие журналы не правятся; вынесено
# оркестратору.
```

Полный набор (build/test/format/parse-samples) не запускался — по A04 за
tester; менялись только документы, направленных проверок достаточно.

### Границы фикса S1

Не тронуто: ниты N1–N4 (приняты оркестратором как non-blocking), скиллы,
конфиги, код, тесты, `CHANGELOG.md`, чужие журналы (`breakdown.md`,
`qa.md`, `review.md`, `security.md`). Git commit/tag/push не выполнялись.
PII, токены, прокси не выводились.

### Next

Оркестратор: проверка фикса S1 и повторный прогон reviewer; владельцу
передать WARNING по `review.md` (голая запись на README, строка 237) —
правит владелец журнала после смены.
