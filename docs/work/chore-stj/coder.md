# Отчёт coder — chore-stj-1-1-1

Дата: 2026-12-25. HEAD до работ: `dd19acb`. Preflight: состояние дерева
совпало с ожидаемым (9 изменённых файлов параллельной задачи P2-3-1-1,
untracked `docs/work/process-p2c/`) — расхождений нет.

## Задача

Устранить B2 приёмки P2-3-1-1: транзитивный пакет `System.Text.Json`
11.0.0 с двумя high-advisory (NU1903 при restore, сборка с
`TreatWarningsAsErrors=true` — 4 ошибки). Обновить пакет до патченной
версии. Код и тесты не менять.

## Файлы и правки

1. `Directory.Packages.props` — bump
   `Microsoft.Extensions.Configuration.Json` 11.0.0 → 11.0.1 (одна
   строка). Прямой `PackageReference` на `System.Text.Json` в csproj не
   добавлялся.
2. `CHANGELOG.md` — одна запись в `[Unreleased]`, категория
   `### Безопасность` (добавлена после `### Исправлено`, перед
   `## [3.1]`, порядок категорий Keep a Changelog). Записи параллельной
   задачи P2-3-1-1 не тронуты.
3. `docs/decisions.md` — append-запись 2026-12-25 (решение владельца об
   отдельной chore-задаче, причина NU1903, выбранный фикс, статус
   «сделано (после коммита)»). Прежние записи, включая запись P2-3-1-1,
   не переписаны.

## Установленный источник транзитивной зависимости

```
dotnet list src/AiRecruiter/AiRecruiter.csproj package --include-transitive
```

`System.Text.Json` 11.0.0 — транзитивный; родитель подтверждён:

```
dotnet nuget why src/AiRecruiter/AiRecruiter.csproj System.Text.Json
  [net10.0]
  └── Microsoft.Extensions.Configuration.Json (v11.0.0)
      └── System.Text.Json (v11.0.0)
```

## Обоснование версии

Оба advisory (`GHSA-jhxf-6qff-p2jg` / CVE-2026-128145, DoS по CPU при
разборе JSON; `GHSA-mr7c-36pq-2g89` / CVE-2026-136570, неограниченное
кэширование имён свойств, DoS по памяти) для ветки 11.0 задают диапазон
поражения `= 11.0.0` и патченную версию `11.0.1` — обе закрыты одной
 servicing-версией.

Выбран bump родительского `Microsoft.Extensions.Configuration.Json` до
11.0.1, а не standalone-ссылка на `System.Text.Json`, потому что:

- это минимальная правка — одна строка в `Directory.Packages.props`,
  без добавления новой прямой зависимости, которую приложение не
  использует напрямую;
- патченная servicing-версия родителя 11.0.1 существует на NuGet
  (restore прошёл без ошибок) и сама тянет `System.Text.Json` 11.0.1;
- при direct-reference на транзитивный пакет пришлось бы отдельно
  отслеживать синхронизацию двух версий при будущих bump родителя.

Побочный эффект bump: `System.Text.Encodings.Web` тоже поднялся
11.0.0 → 11.0.1 (транзитивный от `System.Text.Json`), уязвимости на нём
нет, но версия остаётся в ветке 11.0.x — согласованно с родителем.

## Направленные проверки (точные команды и результаты)

Полный набор приёмки не запускался (по карточке — задача tester).

1. Restore без уязвимостей:
   ```
   dotnet restore AiRecruiter.slnx --force
   ```
   Восстановлен без предупреждений NU1903 (раньше — 2 предупреждения
   `System.Text.Json` 11.0.0, high).

2. Уязвимые пакеты по решению:
   ```
   dotnet list AiRecruiter.slnx package --vulnerable
   ```
   «Проект "AiRecruiter" не содержит уязвимых пакетов для текущих
   источников»; «Проект "AiRecruiter.Tests" не содержит уязвимых
   пакетов». High/critical — нет.

3. Разрешённая версия:
   ```
   dotnet list src/AiRecruiter/AiRecruiter.csproj package --include-transitive
   ```
   `System.Text.Json 11.0.1`, `System.Text.Encodings.Web 11.0.1`.

4. Сборка:
   ```
   dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true
   ```
   «Сборка успешно завершена. Предупреждений: 0, Ошибок: 0».

5. Документы:
   ```
   bash scripts/check-docs.sh        # exit=0, без WARNING
   git diff --check                  # exit=0
   ```

6. README.md и docs/architecture.md проверены grep'ом по
   `System.Text.Json`, `11.0.0`, `NuGet`, `NU1903`: упоминаний версий
   пакетов нет (в README только нейтральная строка про назначение
   `Directory.Packages.props`), правки не потребовались.

Код C#, тесты, схему, промпты не менял; тесты не запускал — по карточке
ожидается 198 пройденных без изменений, полный прогон у tester.

## Границы

Соблюдены: изменены только `Directory.Packages.props`, `CHANGELOG.md`,
`docs/decisions.md`. Не трогал: файлы P2-3-1-1 (скиллы, `docs/agents.md`,
`docs/roadmap.md`, `docs/work/process-p2c/`), код, тесты, схему,
промпты, `scripts/`, конфиги агентов. NU1903 не подавлялся (NoWarn,
`#pragma`, `!` не применялись). Git commit/tag/push не выполнял.
`samples/` и `failed_responses/` не читались и не создавались; PII,
токены, прокси не выводились.

## Риски

- При следующем bump `Microsoft.Extensions.Configuration.Json` выше
  11.0.x патченный статус `System.Text.Json` нужно перепроверить
  (`dotnet list package --vulnerable`) — вынесено в практику приёмки,
  отдельной записи не требует.
- Ветка 11.0.x servicing: если выйдет 11.0.2 с новым advisory, фикс
  повторяется тем же bump'ом.

## Учёт Q5

Задача 4 из 5–10 в параллельном наборе; время и лимиты не переданы —
в отчёте не угадываются.

## Загружены:

stage-runbook — preflight сверен (HEAD `dd19acb`, состояние дерева как
ожидалось), границы этапа соблюдены, отчёт по форме; docs-quality —
CHANGELOG в [Unreleased] по категориям Keep a Changelog, строки ≤80,
записи чужих задач не тронуты, `check-docs.sh` exit=0 без WARNING,
`git diff --check` чисто; dotnet-acceptance — направленные проверки по
карточке выполнены (restore без NU1903, `--vulnerable` чисто, build
0/0), полный набор coder не запускал и не выдаёт за выполненный.
