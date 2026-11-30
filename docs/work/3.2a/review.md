# Ревью шага 7 этапа 3.2a — повтор после фикса

- ID: `3.2a-E1`, шаг 7; профиль: risky.
- База: HEAD `e1dab70`; повторно проверен diff и текущий код фикса.
- Вердикт: **APPROVE**.
- Активные findings: blocking: 0; should-fix: 0; nit: 0.
- Загружены: `code-review` — перепроверены исключения, повторы, SQLite,
  контекст попытки и регрессии; `docs-quality` — перепроверены ссылки,
  статусы findings и прогресс roadmap.

## Закрытые findings

### B1 — blocking, закрыт: сетевое исключение пишется в журнал

- `HttpRequestException` от chat POST перехватывается после инкремента
  `attempts`; `ReportFailedCall` вызывается с фактическим числом POST перед
  повторным выбросом — [JobAnalyzer.cs:662-685](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L662-L685),
  формирование результата — [JobAnalyzer.cs:783-808](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L783-L808).
- Сбой повторного OAuth после уже сделанного POST обрабатывается так же:
  отчёт вызывается при `attempts > 0`, исключение пробрасывается —
  [JobAnalyzer.cs:623-633](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L623-L633).
- Политика повторов не расширена: таймауты повторяются по-прежнему, а новый
  перехват `HttpRequestException` сразу завершает вызов; обработка статусов
  сохранена — [JobAnalyzer.cs:669-677](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L669-L677),
  [JobAnalyzer.cs:734-774](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L734-L774).
- Offline-регрессии проходят именно ветки исключений через `StubHandler` и
  проверяют строку до остановки — [LlmJournalFlowTests.cs:126-145](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L126-L145),
  [LlmJournalFlowTests.cs:338-402](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L338-L402).
  Прежний тест sink с готовым результатом сохранён —
  [LlmJournalFlowTests.cs:305-334](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L305-L334).

### S1 — should-fix, закрыт: repair требует номер analysis

- `SaveLlmCall` отклоняет `repair` без `attemptNo` через
  `ArgumentException`; автоматический `MAX+1` применяется только при
  отсутствии явного номера у остальных purpose —
  [VacancyRepository.cs:540-554](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L540-L554).
- Тест записи всех колонок передаёт repair номер связанного analysis —
  [LlmJournalTests.cs:155-202](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L155-L202).
  Нумерация analysis/letter и отказ repair без номера покрыты —
  [LlmJournalTests.cs:227-267](../../../tests/AiRecruiter.Tests/LlmJournalTests.cs#L227-L267).

### S2 — should-fix, закрыт: контекст неудачного analysis инвалидируется

- Repair без зафиксированного analysis текущей попытки возвращается без
  записи — [Program.cs:698-704](../../../src/AiRecruiter/Program.cs#L698-L704).
  Номер появляется в контексте только после успешной записи analysis —
  [Program.cs:713-729](../../../src/AiRecruiter/Program.cs#L713-L729).
- Любой отказ записи analysis удаляет контекст ссылки, поэтому прежний номер
  не может быть использован repair —
  [Program.cs:738-745](../../../src/AiRecruiter/Program.cs#L738-L745).
- Регрессия моделирует отказ SQLite, проверяет отсутствие repair со старым
  номером и правильный номер следующей успешной пары analysis/repair —
  [LlmJournalFlowTests.cs:407-463](../../../tests/AiRecruiter.Tests/LlmJournalFlowTests.cs#L407-L463).

### S3 — should-fix, закрыт: прогресс roadmap согласован

- Коммит 7 отмечен сделанным, следующим назван коммит 8, не начатыми
  оставлены только коммиты 8–9 —
  [roadmap.md:155-158](../../roadmap.md#L155-L158).

### N1 — nit, закрыт: тест не заявляет сквозную проверку

- Тест переименован в `CallRecord_SameCandidateHash_KeepsPurposeAndCallNo`;
  комментарий прямо ограничивает его проверкой записи результата —
  [JobAnalyzerCallTests.cs:201-218](../../../tests/AiRecruiter.Tests/JobAnalyzerCallTests.cs#L201-L218).
- Общий hash в production-пути подтверждён чтением: он вычисляется один раз
  и передаётся analysis и repair —
  [JobAnalyzer.cs:288-300](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L288-L300),
  [JobAnalyzer.cs:1124-1132](../../../src/AiRecruiter/Analyzers/JobAnalyzer.cs#L1124-L1132).

## Активные findings

Нет. Остаток: blocking: 0; should-fix: 0; nit: 0.

## Проверки и ограничения

- `git diff --check e1dab70` — без ошибок.
- Все ссылки этого отчёта вручную сверены с текущими строками; устаревший
  якорь OAuth заменён фактическим диапазоном `623-633`.
- `bash scripts/check-docs.sh "" docs/work/3.2a/review.md` — **не запущен**:
  разрешения роли reviewer допускают shell только для Git. Ручная проверка
  по правилам скрипта предупреждений не выявила; механический результат не
  подтверждён.
- Сборка и тесты ревьюером не перезапускались по тому же ограничению;
  закрытие findings основано на чтении текущего кода и регрессионных тестов.
- PII-файлы не читались; код, тесты и чужие журналы не изменялись.
