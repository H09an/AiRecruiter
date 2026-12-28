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

## Шаг 8, ревью (3.2a-E2)

- ID: `3.2a-E2` (шаг 8 этапа 3.2a); профиль: risky.
- База: HEAD `66d0cc5` (совпал с карточкой); проверен полный diff рабочего
  дерева (`git diff HEAD`) и untracked-файлы шага 8.
- Вердикт: **REQUEST_CHANGES**.
- Активные findings: blocking: 1; should-fix: 1; nit: 1.
- Загружены: `code-review` — проверены контракты S1–S5, `Split`, поток
  отправки и статусов, retry, логи, офлайн-тесты и границы этапа;
  `docs-quality` — проверены ADR-0017 (59 строк, разделы по канону),
  architecture (содержимое якорей), CHANGELOG, decisions, ADR-0002/0007/
  0009 и ровно 2 строки roadmap.

### B1 — blocking: `Split` даёт пустую часть на тексте ровно `maxLength + 1` с завершающим `\n`

- Код:
  [TelegramMessage.cs:110-121](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L110-L121),
  [TelegramMessage.cs:194-198](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L194-L198).
  Контракт DoD «завершающий перевод строки не даёт пустой последней части;
  пустых частей в результате нет» —
  [breakdown.md:488-489](breakdown.md#L488-L489).
- Воспроизведение на чтении кода: для `text = new string('a', 4096) + "\n"`
  (`Length = 4097`, `maxLength = 4096`) `FindSplitEnd` пропускает `\n` на
  индексе 4096 из-за условия `i < text.Length - 1`, цикл не находит других
  `\n` и возвращает принудительный `cut = 4096`. В `Split` ветка
  `text[end] == '\n'` ставит `start = end + 1 = 4097`, остаток `tail`
  становится пустой строкой `""`, а проверка `if (tail != "\n")` её
  пропускает: результат — `["aaa…a" (4096), ""]`.
- Почему дефект: нарушен явный DoD `Split` (запрет пустых частей). В
  реальной отправке часть 1 доставляется, часть 2 с пустым `text` получает
  от Telegram 400 и `false` —
  [TelegramNotifier.cs:108-113](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L108-L113);
  строка уходит в `send_failed`, следующий прогон повторяет уже доставленную
  часть 1 и снова падает на пустой части 2 (бесконечные дубли без `sent`).
- Минимальный фикс: в `Split` добавлять `tail` только при
  `tail.Length > 0 && tail != "\n"`; добавить регрессионный тест
  `Split(new string('a', 4096) + "\n")` с проверкой отсутствия пустых частей
  (`parts` — одна часть из 4096 символов).

### S1 — should-fix: разрыв `<blockquote expandable>` между частями при `parse_mode = "HTML"`

- Код: блок письма открывает `<blockquote expandable>` на первой строке и
  закрывает `</blockquote>` только в конце письма —
  [TelegramMessage.cs:62-67](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L62-L67);
  `Split` режет по любому `\n` без учёта тегов —
  [TelegramMessage.cs:186-190](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L186-L190);
  транспорт шлёт `parse_mode = "HTML"` —
  [TelegramNotifier.cs:94-100](../../../src/AiRecruiter/Notifiers/TelegramNotifier.cs#L94-L100).
- Риск: при длинном письме (несколько строк, сообщение > 4096) граница части
  попадает внутрь письма: одна часть уходит с незакрытым
  `<blockquote expandable>`, следующая — с одиноким `</blockquote>`.
  Telegram HTML-парсер отклоняет несбалансированные теги (400), что даёт
  частичный сбой и повтор с первой части. Тест худшего случая использует
  короткое письмо, помещающееся в последнюю часть —
  [TelegramMessageTests.cs:246-279](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L246-L279).
- Минимальный фикс: контракт S1 закреплял чистую разбивку по строкам, поэтому
  без самовольного расширения кода — вынести вопрос через оркестратор
  владельцу: либо закрывать/переоткрывать `blockquote` на границе частей
  (чистая функция + офлайн-тест баланса тегов), либо явно зафиксировать этот
  принятый риск в ADR-0017.

### N1 — nit: XML-комментарий `PendingSend` расходится с типом `Score`

- Код:
  [VacancyRepository.cs:490-507](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L490-L507):
  комментарий говорит «Только Link и Score не-nullable», но поле объявлено
  `int? Score` (и в карточке S3 —
  [breakdown.md:632-633](breakdown.md#L632-L633) — указан не-nullable
  `Score`). В рантайме безопасно: SQL содержит `AND score IS NOT NULL`.
- Минимальный фикс: поправить формулировку комментария («Link не-nullable,
  Score не null из-за `score IS NOT NULL`») либо сделать `int Score` с
  `(int)row.score`.

### Что проверено и подтверждено (замечаний нет)

- `Build` — порядок/подписи полей, fallback метки, пропуск пустых/пробельных
  значений, `HtmlEncode` всех значений (включая ссылку и письмо), замена
  `\n` и фильтр заглушки письма, `blockquote expandable`, отсутствие обрезки.
- `SendPartsAsync` — пустой список → `false` без вызова, первый `false`
  останавливает отправку, исключения пробрасываются, состояние продолжения
  не хранится (повтор с первой части). Единый транспорт: один `sendMessage`
  POST-путь, `disable_web_page_preview` (`false` вакансии / `true` алерта),
  алерт не режется; в логах нет тела сообщения, письма и токена.
- Решение владельца 4096 (`sent` только все части, сбой → `send_failed`)
  отражено в `SendAndRecordAsync` (`VacancyStatus` константами, правило
  метки `>= 7` единое) и в ADR-0017 (включая принятый риск дубля).
- `PendingSend` (12 полей), SELECT с 4 новыми колонками, прежние `WHERE` и
  `ORDER BY analyzed_at, link`, `NULL` → `null` в записи и `string.Empty`
  в retry `Vacancy`. Схема БД, миграции, промпт, правило 10–800, троттлинг,
  DI, `[ИТОГ]` и счётчики не тронуты.
- Тесты новые/офлайн (fake-делегаты, временная БД с очисткой файлов);
  `VacancyRepositoryTests.cs` — только 87 добавленных строк, существующие
  тесты не редактировались. `README.md` и `AGENTS.md` не менялись.
- Документы: architecture соответствует коду, расхождение 4096 снято;
  выборочно и по сдвигам сверены якоря `Program.cs`, `VacancyRepository.cs`,
  `TelegramMessage.cs`, `TelegramNotifier.cs` в architecture, ADR-0017 и
  ADR-0002/0007/0009 — номера и содержимое совпадают. CHANGELOG в
  `[Unreleased]` без метки «Документация:»; decisions — только указатель.
- `roadmap.md` — ровно 2 изменённые строки (`done` шага 8 и `[x]` DoD
  Telegram), DoD 602–606 не тронуты. Порядок по артефактам соблюдён:
  PASS приёмки в `qa.md` зафиксирован раньше обновления статуса
  (`coder.md`, «Финальный статус шага 8 после PASS»). Приёмка принята по
  фактам `qa.md` (build 0/0, 233 теста, format и check-docs PASS).

### Проверки и ограничения ревью

- Выполнены только git-команды (`rev-parse`, `status`, `diff`, `show`,
  `grep`, `ls-files`, `log`) и read-only чтение/grep файлов; сборка, тесты
  и `check-docs.sh` ревьюером не запускались (по ограничению роли, факты —
  из `qa.md`).
- Объём `git diff HEAD --name-only` + untracked совпадает со списком карточки
  (плюс сам `review.md` от этой роли). PII-файлы, `samples/` и
  `failed_responses/` не читались; код, тесты, документы и чужие журналы не
  изменялись.

## Шаг 8, повторное ревью (раунд 1)

- ID: `3.2a-E2` (шаг 8, повторное ревью раунда 1); профиль: risky.
- База: HEAD `66d0cc5` (совпал с карточкой); проверены diff рабочего дерева
  и untracked-файлы шага 8 после раунда 1.
- Вердикт: **APPROVE**. Findings первичного ревью B1, S1, N1 закрыты.
- Активные findings: blocking: 0; should-fix: 0; nit: 1 (N2 — некритичный
  край потери одного пустого разделителя перед блоком, вынесен ниже).
- Загружены: `code-review` — перепроверены фиксы B1/S1/N1, алгоритм
  `Split`/`SplitLines`/`SplitBlockContent`, тесты, границы и логи раунда;
  `docs-quality` — перепроверены ADR-0017 (60 строк, канон, якоря),
  architecture, CHANGELOG, длина строк и обновлённые якоря review.md.

### Закрытые findings первичного ревью

#### B1 — blocking, закрыт: пустая часть при 4096 + `\n` устранена

- Хвост добавляется только при `tail.Length > 0 && tail != "\n"` в
  `SplitLines` — [TelegramMessage.cs:182-200](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L182-L200)
  (проверка [TelegramMessage.cs:194-198](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L194-L198)).
  Вне блока `Split` делегирует `SplitLines` ([TelegramMessage.cs:120-123](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L120-L123)),
  пустых частей `""` ни на одной ветке нет.
- Регрессионный тест `Split_ExactLimitTrailingNewline_NoEmptyPart` берёт
  ровно 4096 `a` + `\n` и требует одну часть из 4096 символов и отсутствие
  пустых частей — [TelegramMessageTests.cs:366-375](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L366-L375).
  По `qa.md` (приёмка раунда 1) все 19 методов `TelegramMessageTests` и
  полный прогон 238 тестов зелёные; red до фикса воспроизводил `["aaa…", ""]`
  ([coder.md:1600-1610](coder.md#L1600-L1610)).

#### S1 — should-fix, закрыт: блок письма атомарен, переполнение — re-wrap

- Решение владельца 2026-12-29 реализовано в [TelegramMessage.cs:101-161](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L101-L161):
  - блок `<blockquote expandable>…</blockquote>` не помещается в текущую
    часть → целиком переносится в следующую (`MoveToNextPart` снимает один
    стыковой `\n`, [TelegramMessage.cs:168-174](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L168-L174));
    помещается в текущую → присоединяется целиком ([TelegramMessage.cs:147-157](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L147-L157));
  - блок длиннее `maxLength` → содержимое режется `SplitBlockContent` по
    бюджету `maxLength − длина обёртки` (4096 − 36 = 4060, обёртка 23 + 13
    символов) с защитой суррогатной пары, каждый сегмент получает собственную
    пару тегов ([TelegramMessage.cs:137-147](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L137-L147),
    [TelegramMessage.cs:211-278](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L211-L278));
  - вне блока (и при незакрытом теге) — прежняя разбивка по строкам
    `SplitLines`; письмо в `Build` идёт последним блоком, хвост после
    `</blockquote>` пуст ([TelegramMessage.cs:65-70](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L65-L70)).
- Тесты покрывают три сценария, сохранность полей карточки и текста письма,
  лимит длины, отсутствие пустых частей, баланс и единственность тегов в
  каждой части и целостность суррогатов:
  `Split_BlockquoteFits_JoinedToCurrentPart`, `Split_Blockquote_MovedToNextPart_WhenNotFit`,
  `Split_LetterOverLimit_Rewrap_BalancedTags`,
  `Split_BlockOverflow_SingleLineHardSplit_SurrogateSafe` —
  [TelegramMessageTests.cs:378-504](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L378-L504).
  Во всех четырёх тестах каждая часть содержит 0 или 1 сбалансированный
  блок, разрыва тегов между частями нет.

#### N1 — nit, закрыт: XML-комментарий `PendingSend` соответствует `int? Score`

- Комментарий гласит «Link не-nullable; Score объявлен int? и не null — SQL
  фильтрует score IS NOT NULL» — [VacancyRepository.cs:490-495](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L490-L495).
- Сам record и тип `int? Score` не менялись — [VacancyRepository.cs:496-508](../../../src/AiRecruiter/Storage/VacancyRepository.cs#L496-L508).

### Проверка прежних тестов и границ раунда

- Прежние 14 методов `TelegramMessageTests` стоят на прежних позициях и
  соответствуют DoD TDD карточки S1-T1 ([breakdown.md:491-520](breakdown.md#L491-L520)):
  Build ×6 занимают строки 28–199, Split ×8 — строки 202–363, ровно как в
  якорях первичной приёмки `qa.md` (`TelegramMessageTests.cs#L27-L199` и
  `#L201-L363` в [qa.md:546-551](qa.md#L546-L551)) и отчёта coder S1 (`#L13-L364`).
  Тела проверены чтением: все пункты контракта `Build`/`Split` (порядок,
  подписи, пустые поля, HtmlEncode, заглушка, метка, лимит, строки,
  худший случай, hard split, суррогаты, ≥3 части, завершающий `\n`, пустой
  текст) проверяются прежними утверждениями, ослаблений нет. Пять новых
  тестов и хелпер `CountOccurrences` — чистое добавление после строки 363
  ([TelegramMessageTests.cs:366-517](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L366-L517)).
  Ограничение: отдельного Git-базиса untracked-файла до раунда нет, сверка
  выполнена по контракту DoD, содержанию и границам диапазонов из первичных
  журналов.
- Существующие тесты других файлов не редактировались: `git diff --numstat
  HEAD -- tests/` показывает только +87/−0 в `VacancyRepositoryTests.cs`,
  остальные три тестовых файла новые (untracked).
- Раундом 1 не менялись `TelegramNotifier.cs`, `Program.cs`, схема БД,
  промпт, статусы (`VacancyStatus` константами, правило `>= 7` единое):
  по журналам раунда 1 `coder.md` и `qa.md` правки касались только
  `TelegramMessage.cs`, `TelegramMessageTests.cs`, комментария
  `VacancyRepository.cs` и документов; их diff относительно HEAD содержит
  только реализацию шага 8. Объём раунда — заявленный, посторонних файлов
  и новых подсистем нет.

### Документы

- ADR-0017 — 60 строк (лимит ≤ 60), один H1, разделы `Статус`, `Дата`,
  `Контекст`, `Решение`, `Рассмотренные варианты`, `Последствия` —
  [0017-telegram-message-split.md:1-60](../../adr/0017-telegram-message-split.md#L1-L60).
  Атомарность блока, re-wrap в собственных обёртках без потери текста и
  отклонённая альтернатива зафиксированы. Все ссылки соответствуют строкам
  кода: `Build` 34–73, `Split` 101–161, `SendPartsAsync` 136–152,
  `SendAndRecordAsync` 606–616, `RetryPendingSendsAsync` 627–672,
  `GetPendingSendRetries` 516–549. Строки >80 — только с markdown-ссылками
  (по правилу не переносятся), голых `путь:строка` нет.
- `architecture.md` описывает `Split` согласно коду (разбивка по строкам,
  атомарный блок, сегменты в собственных обёртках) — [architecture.md:105](../../architecture.md#L105);
  якоря `#L` на `TelegramMessage.cs` в architecture нет (ссылка на файл).
  Сдвинутые на +1/+22 якоря `VacancyRepository.cs` обновлены по факту
  (562–613, 622–627, 634–652, 659–676, 684–694, 701–721 сверены).
- `CHANGELOG.md` в `[Unreleased]` без метки «Документация:»: запись ADR-0017
  в «Добавлено» и запись лимита в «Изменено» уточнены про атомарный блок и
  отсутствие пустых частей ([CHANGELOG.md:11-16](../../../CHANGELOG.md#L11-L16),
  [CHANGELOG.md:93-98](../../../CHANGELOG.md#L93-L98)), дублей нет.

### Новый nit раунда 1 (не блокирует APPROVE)

- **N2 (nit)** — редкий край восстановления разделителя перед блоком:
  [TelegramMessage.cs:133](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L133),
  [TelegramMessage.cs:194-198](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L194-L198),
  [TelegramMessage.cs:168-174](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L168-L174).
  Если префикс до блока длиннее `maxLength` и после последнего разреза по
  первому из двух стыковых `\n` остаток `tail` равен ровно `"\n"`, `SplitLines`
  его пропускает, а `MoveToNextPart` не находит завершающего `\n`. В итоге
  `string.Join("\n", parts)` даёт один `\n` между последней строкой поля и
  `<blockquote expandable>` вместо двух (`\n\n`). Теги сбалансированы, блок
  целиком в отдельной части, лимит и текст письма не нарушены; отклонение —
  только от документированного равенства `string.Join` для такой длины
  префикса. Минимальный фикс (опционально, по решению оркестратора/владельца,
  не расширяя этап): в `Split` перед ветвлениями присоединения гарантировать
  стыковой разделитель из исходного префикса (например, не отбрасывать
  единственный `\n` префикса в части блока, а переносить его в конец
  `parts[^1]` с проверкой длины) и добавить офлайн-тест на эту длину.
  Повторный круг доработки из-за этого nit не требуется.

### Правка якорей первичного ревью, проверки и ограничения

- В секции «Шаг 8, ревью (3.2a-E2)» исправлены ровно два устаревших якоря
  `TelegramMessage.cs`, дававшие WARNING: `#L131-L140` →
  [TelegramMessage.cs:194-198](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L194-L198)
  (проверка хвоста B1) и `#L112-L114` →
  [TelegramMessage.cs:186-190](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L186-L190)
  (разрез по строкам S1). Содержание findings и остальные строки секции не
  менялись, история первичного ревью сохранена; остальные ссылки секции
  ведут на непустые строки.
- Приёмка взята из [qa.md:617-719](qa.md#L617-L719) (не запускалась ролью):
  Release build 0 предупреждений / 0 ошибок, 238/238 тестов, format exit 0,
  `git diff --check` чисто. `check-docs.sh` у tester дал ровно 2 WARNING в
  `review.md` на якоря `#L131-L140` и `#L112-L114` (проверено чтением
  [check-docs.sh:124-130](../../../scripts/check-docs.sh#L124-L130): WARNING
  ставится на пустую первую строку диапазона); после правки двух якорей на
  непустые строки 193 и 186 предупреждений в `review.md` быть не должно
  (механический прогон после правки — за оркестратором/tester, сам не
  запускался). `git diff --check HEAD` — exit 0, замечаний нет.
- PII-файлы, `samples/`, `failed_responses/` не читались; токены и прокси не
  выводились. Код, тесты, документы и чужие журналы не изменялись — только
  `review.md` по карточке.

## Шаг 8, ревью раунда 2 (SEC-8-01)

- ID: `3.2a-E2` (шаг 8 этапа 3.2a, ревью раунда 2); профиль: risky.
- База: HEAD `66d0cc5` (совпал с карточкой); дерево шага 8 + раундов 1–2,
  изменения файлов соответствуют журналам.
- Вердикт: **APPROVE**.
- Активные findings: blocking: 0; should-fix: 0; новых nit: 0 (N2 раунда 1
  остаётся некритичным краем без требования повторного круга).
- Загружены: `code-review` — проверены `AdjustCutToEntity` и оба пути
  hard-split, порядок защит, лимит, тесты раунда 2, неизменность прежних
  тестов и границы; `docs-quality` — проверены ADR-0017 (60 строк, канон,
  якоря), architecture, CHANGELOG, 6 правок якорей в этом файле.

### Неизменность 19 прежних методов — подтверждена (снятие BLOCKED tester)

- Прежние 14 методов S1 стоят на тех же позициях и границах, что в первичной
  приёмке ([qa.md:545-551](qa.md#L545-L551)) и раунде 1:
  - Build ×6 — строки 28–199
    ([TelegramMessageTests.cs:27-199](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L27-L199)):
    `Build_OrderAndLabels_AllFields` (28), `Build_EmptyFields_Omitted` (64),
    `Build_EncodesHtml` (98), `Build_CoverLetterStub_Omitted` (145),
    `Build_CoverLetterBlockquote_Expandable_Escaped` (168),
    `Build_EmptyPriorityLabel_Fallback` (187);
  - Split ×8 — строки 202–363
    ([TelegramMessageTests.cs:201-363](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L201-L363)):
    с `Split_ExactLimit_SinglePart` (202) по `Split_Empty_EmptyList` (360–363).
  - Тела всех 14 прочитаны и сверены с DoD и списком TDD карточки S1
    ([breakdown.md:456-520](breakdown.md#L456-L520)): порядок/подписи, пустые
    поля, `HtmlEncode`, заглушка и литеральные `\n`, fallback метки, точный
    лимит, `string.Join`, худший случай, hard split 5000, суррогаты,
    ≥ 3 частей, завершающий `\n` и пустой текст проверяются прежними
    утверждениями; ослаблений, пропусков и удалений нет.
- Прежние 5 методов раунда 1 стоят на строках 366–504: точный диапазон B1
  366–375 совпадает с якорем раунда 1 ([qa.md:659](qa.md#L659) и прежний
  review.md), общий диапазон 378–504 совпадает с якорями раунда 1
  ([qa.md:669](qa.md#L669)). Имена, порядок и тела соответствуют описанию
  раунда 1: регрессия 4096 + `\n` (`Assert.Single`, отсутствие пустых частей),
  атомарность `Fits`/`Moved` с равенством `string.Join("\n", parts)`,
  re-wrap с посегментным восстановлением и сбалансированными тегами и
  hard-split по бюджету с проверкой суррогатов и фиксированного `\n` на
  границе. Помощник `CountOccurrences` неизменен по телу и лишь сдвинут вниз
  ([TelegramMessageTests.cs:646-657](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L646-L657)).
- 7 новых методов раунда 2 — чистое добавление после 504-й строки
  ([TelegramMessageTests.cs:506-638](../../../tests/AiRecruiter.Tests/TelegramMessageTests.cs#L506-L638))
  плюс новый приватный помощник `HasOpenEntityTail` (640–644); существующие
  методы не переписаны и не переставлены. В файле 26 методов, прирост к
  полному прогону раунда 1 ровно +7 (238 → 245 по [qa.md:745-746](qa.md#L745-L746)).
- Другие тестовые файлы раундом 2 не редактировались:
  `git diff --numstat HEAD -- tests/` даёт только `+87/−0` в
  `VacancyRepositoryTests.cs` (известное добавление шага 8), три файла
  шага 8 untracked; их числа тестов (6 и 12) в отчётах раундов не менялись.
- Вывод для оркестратора: ограничение BLOCKED в
  [qa.md:782-796](qa.md#L782-L796) и [qa.md:825-827](qa.md#L825-L827)
  снято содержательной проверкой по контракту S1, якорям и позициям журналов
  (прецедент раунда 1). Git-базиса между раундами по-прежнему нет, поэтому
  подтверждение является содержательным, а не побайтовым diff; требований
  повторной приёмки из-за этого нет.

### Фикс SEC-8-01 и тесты раунда 2 — подтверждены

- Хелпер `AdjustCutToEntity`
  ([TelegramMessage.cs:348-371](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L348-L371))
  вызывается в обоих путях принудительного разреза строго после защиты
  суррогатной пары: одиночная строка в `FindSplitEnd`
  ([TelegramMessage.cs:337-345](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L337-L345))
  и сегмент переполненного блока в `SplitBlockContent`
  ([TelegramMessage.cs:237-247](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L237-L247)).
- Логика верна: `LastIndexOf` ищет последний `&` в `[start, cut-1]` (при
  обоих вызовах `cut > start`, границы диапазона валидны). При `amp <= start`
  (нет `&` либо `&` стоит на `start`) и при `;` до границы разрез не меняется;
  иначе возвращается `amp > start`. Сдвиг только назад, поэтому длина части
  ≤ `maxLength` (сегмента ≤ бюджета, с обёрткой ≤ 4096), новая часть непустая
  и цикл гарантированно сдвигается вперёд.
- Порядок «суррогат → сущность» корректен: `&` и символы сущности — ASCII,
  перенос границы на `&` не может разорвать суррогатную пару (символом перед
  `&` не может быть низкий суррогат от этой пары); незакрытая сущность после
  укорочения пары всё равно целиком уходит в следующую часть.
- Остаточный случай `&` в начале окна без `;` во всём окне задокументирован в
  XML-комментарии и в ADR-0017 «Последствия»
  ([0017-telegram-message-split.md:56-60](../../adr/0017-telegram-message-split.md#L56-L60));
  это вход с заведомо незакрытой сущностью, завершение подтверждено тестом.
- 7 новых тестов офлайн и покрывают границу (`&lt;` и числовую `&#x27;`),
  сущность в середине части/сегмента без сдвига (проверка длины 4096 и бюджета),
  пару эмодзи перед сущностью, `&` в начале окна (конкатенация равна входу,
  нет пустых частей и превышений лимита), re-wrap границы и середины. Хелпер
  `HasOpenEntityTail` проверяет отсутствие незакрытого `&` на конце каждой
  части. По `qa.md` раунда 2 полный прогон — 245/245.

### Документы и границы раунда 2

- ADR-0017 — 60 строк (лимит ≤ 60), один H1, обязательные разделы на месте;
  entity-safe правило в «Решении», отклонённый сдвиг вперёд за `;` в
  «Рассмотренных вариантах», остаточный случай в «Последствиях»
  ([0017-telegram-message-split.md:21-60](../../adr/0017-telegram-message-split.md#L21-L60)).
  Якоря `Build` (34–73), `Split` (102–163), хелпер сущности (348–371) и
  отправки/статусов/выборки соответствуют строкам кода. Строки длиннее 80 —
  только с markdown-ссылками, голых `путь:строка` нет.
- [architecture.md:105](../../architecture.md#L105) и
  [CHANGELOG.md:93-99](../../../CHANGELOG.md#L93-L99) содержат защиту «без
  расщепления HTML-сущности» согласованно с кодом; запись CHANGELOG в
  `[Unreleased]` без метки «Документация:», дублей нет.
- Границы соблюдены: `TelegramNotifier.cs` (`SendPartsAsync` 136–152),
  `Program.cs` (606–616 и 627–672) и `VacancyRepository.cs` (516–549, тот же
  SQL и `WHERE`/`ORDER BY`) находятся на строках и с телами раунда 1,
  записанными в прежних секциях review.md и ADR-0017. `JobAnalyzer.cs` (промпт) отсутствует
  в `git status`, DDL/схема и `VacancyStatus` не тронуты.

### Правка шести якорей и проверки

- Исправлены ровно 6 ссылок `TelegramMessage.cs` в прежних секциях, дававшие
  WARNING на пустой первой строке (по правилу
  [check-docs.sh:124-130](../../../scripts/check-docs.sh#L124-L130)), текст
  label синхронизирован с якорем, содержание findings не менялось:
  - `#L193-L197` → [TelegramMessage.cs:194-198](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L194-L198)
    — 4 вхождения (проверка `tail` в `SplitLines`);
  - `#L118-L122` → [TelegramMessage.cs:120-123](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L120-L123)
    — 1 вхождение (делегирование `SplitLines` при отсутствии блока);
  - `#L136-L146` → [TelegramMessage.cs:137-147](../../../src/AiRecruiter/Notifiers/TelegramMessage.cs#L137-L147)
    — 1 вхождение (ветка переполненного блока re-wrap).
  - Все новые первые строки (194, 120, 137) непустые, label совпадает с
    якорем. Исторические записи вида `` `#L193-L197` `` в прозе раунда 1
    оставлены как летопись прошлых сдвигов (не markdown-ссылки, WARNING не
    дают). Механический прогон `check-docs.sh` после правки — за
    оркестратором/tester (ожидается 0 WARNING в `review.md`).
- Факты приёмки из [qa.md:734-743](qa.md#L734-L743) (сам build/test/format/
  `check-docs.sh` по ограничению роли не запускал): Release build 0/0,
  тесты 245/245, format exit 0, до правки review.md оставалось 6 WARNING
  только в этом файле. Выполненный `git diff --check HEAD` — exit 0.
- PII-файлы, `samples/`, `failed_responses/` не читались; токены, адрес
  прокси и контакты не выводились. Изменён только `review.md` по карточке.
