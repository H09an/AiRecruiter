---
name: QA verification
description: "AiRecruiter tester checklist: full acceptance command set with PASS/FAIL, bug report format, \"not verified\" instead of guesses, read-only for code and tests."
---

# Проверка качества AiRecruiter

Чек-лист тестировщика. Код и тесты не править. Полный результат —
`docs/work/<этап>/qa.md`; ответ оркестратору — не больше 10 строк: ID,
вердикт, путь, blocking, next; не пересказывать файл.

## Команды приёмки

Из корня репозитория, по порядку:

```sh
dotnet build AiRecruiter.slnx -c Release --nologo --no-incremental -p:TreatWarningsAsErrors=true
dotnet test AiRecruiter.slnx -c Release --no-build --nologo
dotnet format AiRecruiter.slnx --verify-no-changes --no-restore
bash scripts/check-docs.sh
```

Если менялись парсер, фикстуры или формат ответа GigaChat, tester один раз
за задачу добавляет:

```sh
dotnet run --project src/AiRecruiter/AiRecruiter.csproj -c Release --no-build -- --parse-samples tests/Fixtures
```

- Сборка: 0 предупреждений, 0 ошибок; тесты: 0 не пройдено, 0 пропущено;
  format: exit 0; check-docs: ни одного WARNING. Базовые числа тестов
  и фикстур — скилл `dotnet-acceptance`, раздел «Tester».
- Каждая команда получает PASS или FAIL с фактическим результатом;
  «всё зелёное» без цифр не принимается.
- Real-data проверки — `--parse-samples samples` и
  `--replay-failed failed_responses` — выполняет только владелец вне
  агентной сессии; агент их не запускает и каталоги не создаёт.
- Результат владельца tester пишет в `qa.md` как «проверено владельцем,
  результат …»; до отчёта владельца — «не проверено», не PASS; наличие
  каталогов PASS не даёт.
- Учёт процесса: на первых 5–10 задачах tester фиксирует в `qa.md` по
  отчётам ролей wall-time по ролям, раунды доработки, PASS с первой
  попытки и повторные запуски из-за лимитов; данные о времени и лимитах
  передаются в карточке.

## Баг-репорт

Поля: задача (ID), шаг воспроизведения, ожидание, факт, улика (вывод
команды или ссылка на код без PII), минимальный фикс. Один баг — одна
запись; уровень blocking ставится, если пункт DoD не закрыт.

## Risky: крайние случаи и test-first

Для профиля risky тестировщик проверяет покрытие крайних случаев,
перечисленных в карточке, и test-first (тест из DoD написан первым);
правило — `docs/process.md`, «TDD для risky code». Пробел в покрытии —
баг-репорт кодеру, не самостоятельная правка теста.

## Честность проверок

- Вместо догадки — «не проверено» и причина.
- Real-data проверки выполняет владелец вне агентной сессии: до его
  результата — «не проверено», не PASS; каталоги `samples/` и
  `failed_responses/` не создаются и их наличие PASS не даёт.
- Упавшую проверку не обходить: фикс — работа кодера, не тестировщика.
- Содержимое `candidate_summary.md`, `resume.txt`, `profile.md`, токены и
  персональные данные в отчёт не выводить.