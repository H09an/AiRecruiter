using System.Collections.Generic;
using System.Globalization;
using AiRecruiter.Analyzers;
using AiRecruiter.Configuration;
using AiRecruiter.Filters;
using AiRecruiter.Models;
using AiRecruiter.Notifiers;
using AiRecruiter.Parsers;
using AiRecruiter.Storage;
using Microsoft.Extensions.Configuration;

namespace AiRecruiter;

public sealed class Program
{
    public static async Task Main(string[] args)
    {
        // Офлайн-проверка парсера на локальных HTML из samples/
        if (args.Length >= 2 && args[0] == "--parse-samples")
        {
            var dir = args[1];
            if (!Directory.Exists(dir))
            {
                Console.WriteLine($"Папка не найдена: {dir}");
                return;
            }

            foreach (var file in Directory.GetFiles(dir, "*.html").OrderBy(f => f))
            {
                var html = await File.ReadAllTextAsync(file);
                var vacancy = await HhParser.ParseVacancyHtmlAsync(html, Path.GetFileName(file));

                Console.WriteLine($"=== {Path.GetFileName(file)} ===");
                Console.WriteLine($"Title: {vacancy.Title}");
                Console.WriteLine($"Company: {vacancy.Company}");
                Console.WriteLine($"EmployerId: {vacancy.EmployerId}");
                Console.WriteLine($"Salary: {vacancy.Salary}");
                Console.WriteLine($"Experience: {vacancy.Experience}");
                Console.WriteLine($"WorkFormat: {vacancy.WorkFormat}");
                Console.WriteLine($"Schedule: {vacancy.Schedule}");
                Console.WriteLine($"Employment: {vacancy.Employment}");
                Console.WriteLine($"Location: {vacancy.Location}");
                Console.WriteLine($"HiringFormats: {vacancy.HiringFormats}");
                Console.WriteLine($"PublishedAt: {vacancy.PublishedAt}");
                Console.WriteLine($"KeySkills ({vacancy.KeySkills.Count}): {string.Join(", ", vacancy.KeySkills)}");
                Console.WriteLine($"Requirements: {vacancy.Requirements.Length} симв.");
                Console.WriteLine($"Responsibilities: {vacancy.Responsibilities.Length} симв.");
                Console.WriteLine($"Conditions: {vacancy.Conditions.Length} симв.");
                Console.WriteLine($"Description: {vacancy.Description.Length} симв.");
                Console.WriteLine($"TechStack ({vacancy.TechStack.Length}): {vacancy.TechStack}");
                Console.WriteLine();
            }

            return;
        }

        // Режим replay для детерминированной проверки парсинга ответов GigaChat
        if (args.Length >= 2 && args[0] == "--replay-failed")
        {
            var dir = args[1];
            if (!Directory.Exists(dir))
            {
                Console.WriteLine($"Папка не найдена: {dir}");
                return;
            }

            foreach (var file in Directory.GetFiles(dir, "*.txt").OrderBy(f => f))
            {
                var raw = await File.ReadAllTextAsync(file);
                if (JobAnalyzer.TryParseAndValidateDto(raw, out var dto, out var reason) && dto is not null)
                {
                    Console.WriteLine($"OK score={dto.Score} | {Path.GetFileName(file)}");
                }
                else
                {
                    Console.WriteLine($"FAIL {reason} | {Path.GetFileName(file)}");
                }
            }

            return;
        }

        Logger.Log("=== Запуск программы ===");

        // Первый Ctrl+C — дообработать текущую вакансию и выйти (иначе kill между отправкой
        // в Telegram и записью статуса в SQLite даёт дубль уведомления). Второй — жёсткий выход.
        // Без using: обработчик живёт до конца процесса и может сработать после выхода из Main.
        var stopCts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            if (!stopCts.IsCancellationRequested)
            {
                e.Cancel = true;
                stopCts.Cancel();
                Logger.Log("Получен Ctrl+C: остановка после текущей вакансии (повторный Ctrl+C — немедленный выход).");
            }
        };

        try
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var authKey = Environment.GetEnvironmentVariable("GIGACHAT_AUTH_KEY");
            var botToken = Environment.GetEnvironmentVariable("TELEGRAM_BOT_TOKEN");
            var chatIdStr = Environment.GetEnvironmentVariable("TELEGRAM_CHAT_ID");
            var searchQuery = config["Search:Query"];
            var areaCode = config["Search:AreaCode"];

            var fio = config["Contacts:Fio"];
            var tg = config["Contacts:Tg"];
            var phone = config["Contacts:Phone"];
            var email = config["Contacts:Email"];

            var missingContacts = new List<string>();
            if (string.IsNullOrWhiteSpace(fio))
            {
                missingContacts.Add("Contacts:Fio");
            }

            if (string.IsNullOrWhiteSpace(tg))
            {
                missingContacts.Add("Contacts:Tg");
            }

            if (string.IsNullOrWhiteSpace(phone))
            {
                missingContacts.Add("Contacts:Phone");
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                missingContacts.Add("Contacts:Email");
            }

            if (missingContacts.Count > 0)
            {
                Logger.Log($"Ошибка: не заданы контакты: {string.Join(", ", missingContacts)}. Укажите их в appsettings.json или через переменные окружения Contacts__Fio, Contacts__Tg, Contacts__Phone, Contacts__Email.");
                return;
            }

            // Сводка кандидата читается один раз и обязательна: без неё
            // парсинга, анализа и отправки нет (контакты идут в письмо в 3.3,
            // ADR-0011).
            string? candidateSummary = File.Exists("candidate_summary.md")
                ? await File.ReadAllTextAsync("candidate_summary.md")
                : null;

            var validSummary = CandidateSummaryValidator.Validate(candidateSummary, out var summaryError);
            if (validSummary is null)
            {
                Logger.Log(summaryError);
                return;
            }

            candidateSummary = validSummary;
            if (string.IsNullOrEmpty(authKey))
            {
                Console.WriteLine("Ошибка: переменная окружения GIGACHAT_AUTH_KEY не установлена.");
                return;
            }
            if (string.IsNullOrEmpty(botToken) || string.IsNullOrEmpty(chatIdStr))
            {
                Console.WriteLine("Ошибка: переменные TELEGRAM_BOT_TOKEN или TELEGRAM_CHAT_ID не установлены.");
                return;
            }
            if (!long.TryParse(chatIdStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var chatId))
            {
                Console.WriteLine($"Ошибка: TELEGRAM_CHAT_ID должен быть целым числом, получено '{chatIdStr}'.");
                return;
            }

            if (string.IsNullOrEmpty(searchQuery) || string.IsNullOrEmpty(areaCode))
            {
                Logger.Log("Ошибка: не заданы все необходимые значения конфигурации.");
                Logger.Log("Пожалуйста, укажите Search:Query и Search:AreaCode.");
                return;
            }

            string workFormat;
            if (areaCode == "113") // Russia
            {
                workFormat = "REMOTE"; // Only remote for all of Russia
            }
            else if (areaCode == "4") // Novosibirsk
            {
                workFormat = ""; // Any format (remote + office + hybrid) for Novosibirsk
            }
            else
            {
                workFormat = "REMOTE"; // Default fallback for other regions
            }

            // Состояние вакансий в SQLite.
            var repository = new VacancyRepository("vacancies.db");
            repository.Initialize();

            int minScore = IntConfigReader.Read(config, "Analyzer:MinScore", 3);

            var skipLinks = new HashSet<string>(repository.GetLinksToSkip(), StringComparer.Ordinal);

            var vacancies = await HhParser.ParseVacanciesAsync(searchQuery, areaCode, workFormat, skipLinks, 10);

            Logger.Log($"Found {vacancies.Count} new vacancies.");

            var summary = HhParser.ParserRunSummary.BuildRunSummary(vacancies);
            Logger.Log(summary.ToLogLine());

            // Читаем пороги из конфигурации с значениями по умолчанию.
            int minVacanciesForAlert = IntConfigReader.Read(config, "HhParser:Thresholds:MinVacanciesForAlert", 5);
            int requirementsPercent = IntConfigReader.Read(config, "HhParser:Thresholds:RequirementsPercent", 80);
            int descriptionPercent = IntConfigReader.Read(config, "HhParser:Thresholds:DescriptionPercent", 80);
            int responsibilitiesPercent = IntConfigReader.Read(config, "HhParser:Thresholds:ResponsibilitiesPercent", 10);
            int keySkillsPercent = IntConfigReader.Read(config, "HhParser:Thresholds:KeySkillsPercent", 10);
            int conditionsPercent = IntConfigReader.Read(config, "HhParser:Thresholds:ConditionsPercent", 10);
            int minSalary = IntConfigReader.Read(config, "Filters:MinSalary", 0);
            var excludeTitleWords = StringListConfigReader.Read(config, "Filters:ExcludeTitleWords");

            var warnings = new List<string>();

            if (summary.Total == 0)
            {
                Logger.Log("[HhParser] ВНИМАНИЕ: за прогон не собрано ни одной вакансии — проверьте селекторы.");
            }
            else if (summary.Total >= minVacanciesForAlert)
            {
                // Обязательные поля: Requirements, Description
                int reqPercent = summary.Percent(summary.WithRequirements);
                if (reqPercent < requirementsPercent)
                {
                    var w = $"Requirements={reqPercent}% (порог {requirementsPercent}%)";
                    warnings.Add(w);
                    Logger.Log($"[HhParser] ВНИМАНИЕ: Requirements заполнено в {reqPercent}% вакансий (порог {requirementsPercent}%). Возможна смена вёрстки hh.ru.");
                }

                int fallbackPercent = summary.Percent(summary.DescriptionFallback);
                int descriptionPresentPercent = 100 - fallbackPercent;
                if (descriptionPresentPercent < descriptionPercent)
                {
                    var w = $"Description={descriptionPresentPercent}% (порог {descriptionPercent}%), fallback={fallbackPercent}%";
                    warnings.Add(w);
                    Logger.Log($"[HhParser] ВНИМАНИЕ: Description загружено в {descriptionPresentPercent}% вакансий (порог {descriptionPercent}%), descriptionFallback=True: {fallbackPercent}%. Возможна смена вёрстки hh.ru.");
                }

                // Вариативные поля: Responsibilities, KeySkills, Conditions
                int respPercent = summary.Percent(summary.WithResponsibilities);
                if (respPercent <= responsibilitiesPercent)
                {
                    var w = $"Responsibilities={respPercent}% (порог {responsibilitiesPercent}%)";
                    warnings.Add(w);
                    Logger.Log($"[HhParser] ВНИМАНИЕ: Responsibilities заполнено в {respPercent}% вакансий (порог {responsibilitiesPercent}%). Возможна смена вёрстки hh.ru.");
                }

                int skillsPercent = summary.Percent(summary.WithKeySkills);
                if (skillsPercent <= keySkillsPercent)
                {
                    var w = $"KeySkills={skillsPercent}% (порог {keySkillsPercent}%)";
                    warnings.Add(w);
                    Logger.Log($"[HhParser] ВНИМАНИЕ: KeySkills заполнено в {skillsPercent}% вакансий (порог {keySkillsPercent}%). Возможна смена вёрстки hh.ru.");
                }

                int condPercent = summary.Percent(summary.WithConditions);
                if (condPercent <= conditionsPercent)
                {
                    var w = $"Conditions={condPercent}% (порог {conditionsPercent}%)";
                    warnings.Add(w);
                    Logger.Log($"[HhParser] ВНИМАНИЕ: Conditions заполнено в {condPercent}% вакансий (порог {conditionsPercent}%). Возможна смена вёрстки hh.ru.");
                }
            }

            var analyzer = new JobAnalyzer(authKey, candidateSummary, config);

            // Sink журнала llm_calls (ADR-0014): каждый логический вызов
            // анализатора записывается в БД сразу после его завершения,
            // поэтому строка есть и при сетевой остановке прогона.
            var llmJournal = new LlmCallJournal(repository, candidateSummary);

            using var notifier = new TelegramNotifier(botToken, chatId);

            if (warnings.Count > 0)
            {
                var alertText = "⚠️ HhParser: подозрение на смену вёрстки.\n" + string.Join("\n", warnings) + "\nПроверьте селекторы.";
                await notifier.SendParserAlertAsync(alertText);
                Logger.Log("[HhParser] ALERT отправлен в Telegram.");
            }

            // Повторная отправка из сохранённого результата — без GigaChat.
            await RetryPendingSendsAsync(repository, notifier.SendVacancyAsync, minScore);

            int salaryFiltered = 0;
            var scoreCounts = new int[11];
            int sentCount = 0;
            int belowThresholdCount = 0;
            var abandonedVacancies = new List<(string Link, string? FailReason)>();
            bool runStopped = false;

            foreach (var vacancy in vacancies)
            {
                if (stopCts.IsCancellationRequested)
                {
                    Logger.Log("[Остановка] Прогон прерван пользователем.");
                    break;
                }

                if (skipLinks.Contains(vacancy.Link))
                {
                    Logger.Log($"[Пропущено] Уже видели: {vacancy.Link}");
                    continue;
                }

                var nowIso = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

                var excludedWord = TitleFilter.FindExcludedWord(vacancy.Title, excludeTitleWords);
                if (excludedWord is not null)
                {
                    Logger.Log($"[Пропущено] Стоп-слово '{excludedWord}': {vacancy.Title} | {vacancy.Link}");
                    repository.SaveFiltered(BuildFilteredRecord(
                        vacancy,
                        VacancyStatus.FilteredStopword,
                        nowIso));
                    skipLinks.Add(vacancy.Link);
                    continue;
                }

                int? salaryLowerBound = SalaryFilter.TryParseLowerBoundRub(vacancy.Salary);
                if (salaryLowerBound is int lowerBound && SalaryFilter.ShouldSkip(vacancy.Salary, minSalary))
                {
                    Logger.Log($"[Пропущено] Зарплата ниже порога ({lowerBound} < {minSalary}): {vacancy.Title} | {vacancy.Link}");
                    repository.SaveFiltered(BuildFilteredRecord(
                        vacancy,
                        VacancyStatus.FilteredSalary,
                        nowIso));
                    skipLinks.Add(vacancy.Link);
                    salaryFiltered++;
                    continue;
                }

                // Строка создаётся до анализа со статусом new; при сетевой ошибке
                // остаётся new без списания попытки (ADR-0013).
                repository.SaveFiltered(BuildFilteredRecord(vacancy, VacancyStatus.New, nowIso));

                try
                {
                    AnalysisResult result = await analyzer.AnalyzeVacancyAsync(
                        vacancy,
                        call => llmJournal.Record(vacancy.Link, call));

                    if (result.Score == 0)
                    {
                        Logger.Log($"[Пропущено] {vacancy.Title} | {vacancy.Link} | {result.Comment}");
                        var failReason = string.IsNullOrEmpty(result.FailReason)
                            ? result.Comment
                            : result.FailReason;
                        var (finalStatus, _) = repository.SaveAnalysis(BuildAnalysisRecord(
                            vacancy,
                            VacancyStatus.AnalysisFailed,
                            nowIso,
                            score: null,
                            failReason: failReason,
                            comment: null,
                            coverLetter: null,
                            description: vacancy.HasDescription ? vacancy.Description : null));
                        RecordAbandoned(finalStatus, vacancy.Link, failReason, abandonedVacancies);
                        skipLinks.Add(vacancy.Link);
                    }
                    else if (result.Score < minScore)
                    {
                        Logger.Log($"[Оценка: {result.Score}/10] {vacancy} - {result.Comment}");
                        Logger.Log($"[Оценка ниже порога] score={result.Score} < {minScore}: {vacancy.Title} | {vacancy.Link}");
                        repository.SaveAnalysis(BuildAnalysisRecord(
                            vacancy,
                            VacancyStatus.AnalyzedLow,
                            nowIso,
                            result.Score,
                            failReason: null,
                            comment: result.Comment,
                            coverLetter: result.CoverLetter,
                            description: null));
                        skipLinks.Add(vacancy.Link);
                        scoreCounts[result.Score]++;
                        belowThresholdCount++;
                    }
                    else
                    {
                        Logger.Log($"[Оценка: {result.Score}/10] {vacancy} - {result.Comment}");
                        repository.SaveAnalysis(BuildAnalysisRecord(
                            vacancy,
                            VacancyStatus.AnalyzedOk,
                            nowIso,
                            result.Score,
                            failReason: null,
                            comment: result.Comment,
                            coverLetter: result.CoverLetter,
                            description: null));

                        // Политика отправки: score >= minScore — в Telegram
                        // (ветка else ниже порога); метку и запись статуса
                        // делает SendAndRecordAsync.
                        bool sent = await SendAndRecordAsync(
                            repository,
                            notifier.SendVacancyAsync,
                            vacancy,
                            result);
                        if (sent)
                        {
                            sentCount++;
                        }

                        skipLinks.Add(vacancy.Link);
                        scoreCounts[result.Score]++;
                    }
                }
                catch (Exception ex) when (JobAnalyzer.IsRunStoppingException(ex))
                {
                    // Сетевая ошибка или 401 после внутренних повторов: прогон
                    // останавливается, строка остаётся new, попытка не списывается
                    // (ADR-0013). Итог и завершение Program выполняются как обычно.
                    runStopped = true;
                    Logger.Log($"[Остановка] Сетевая ошибка GigaChat, прогон остановлен: {ex.Message} | {vacancy.Title} | {vacancy.Link}");
                    break;
                }
                catch (OperationCanceledException)
                {
                    // Отмена процесса (Ctrl+C): пробрасываем, попытка не списывается.
                    throw;
                }
                catch (Exception ex)
                {
                    // Остальные исключения анализа: analysis_failed с причиной,
                    // attempts + 1 (лимит попыток работает, ADR-0013).
                    Logger.Log($"[Ошибка анализа] {vacancy.Title} | {vacancy.Link}: {ex.Message}");
                    var failReason = ex.Message;
                    var (finalStatus, _) = repository.SaveAnalysis(BuildAnalysisRecord(
                        vacancy,
                        VacancyStatus.AnalysisFailed,
                        nowIso,
                        score: null,
                        failReason: failReason,
                        comment: null,
                        coverLetter: null,
                        description: vacancy.HasDescription ? vacancy.Description : null));
                    RecordAbandoned(finalStatus, vacancy.Link, failReason, abandonedVacancies);
                    skipLinks.Add(vacancy.Link);
                }
            }

            if (runStopped)
            {
                Logger.Log("[Остановка] Прогон остановлен на сетевой ошибке; оставшиеся вакансии не обработаны. Строки остались new, попытки не списаны.");
            }

            if (salaryFiltered > 0)
            {
                Logger.Log($"[ИТОГ] Отфильтровано по зарплате: {salaryFiltered}");
            }

            var abandonedLines = BuildAbandonedLines(abandonedVacancies);
            if (abandonedLines.Count > 0)
            {
                Logger.Log($"[ИТОГ] Брошено после 3 неудач (analysis_abandoned) за прогон: {abandonedLines.Count}");
                foreach (var line in abandonedLines)
                {
                    Logger.Log(line);
                }
            }

            var distribution = string.Join(" ", Enumerable.Range(1, 10).Select(i => $"{i}:{scoreCounts[i]}"));
            Logger.Log($"[ИТОГ] Распределение оценок: {distribution} | отправлено: {sentCount} | ниже порога: {belowThresholdCount}");

            var jsonFailures = JobAnalyzer.GetJsonFailureCount();
            if (jsonFailures > 0)
            {
                Logger.Log($"[ИТОГ] Неудач парсинга JSON за прогон: {jsonFailures}");
            }

            Logger.Log(BuildTokenSummaryLine(
                llmJournal.PromptTokenSum,
                llmJournal.CompletionTokenSum,
                llmJournal.TotalTokenSum,
                llmJournal.LoggedCalls));

            Console.WriteLine("Работа завершена. Нажмите Enter для выхода.");
            Console.ReadLine();
        }
        catch (Exception ex)
        {
            Logger.Log($"Ошибка: {ex}");
        }
        finally
        {
            Logger.Log("=== Завершение программы ===");
        }
    }

    /// <summary>Пустая строка в БД хранится как null.</summary>
    private static string? ToDbValue(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    /// <summary>
    /// Запись до анализа или отфильтрованная (new, filtered_stopword,
    /// filtered_salary) для SaveFiltered: результат анализа пуст, description
    /// не пишется, attempts сохраняет хранилище.
    /// </summary>
    private static VacancyRecord BuildFilteredRecord(
        Vacancy vacancy,
        string status,
        string nowIso) => new(
            Link: vacancy.Link,
            EmployerId: string.IsNullOrWhiteSpace(vacancy.EmployerId) ? null : vacancy.EmployerId,
            Title: vacancy.Title,
            Company: vacancy.Company,
            Salary: vacancy.Salary,
            Score: null,
            Status: status,
            FirstSeen: nowIso,
            AnalyzedAt: null,
            FailReason: null,
            Comment: null,
            CoverLetter: null,
            TechStack: vacancy.TechStack,
            Experience: ToDbValue(vacancy.Experience),
            Employment: ToDbValue(vacancy.Employment),
            WorkFormat: ToDbValue(vacancy.WorkFormat),
            PublishedAt: ToDbValue(vacancy.PublishedAt));

    /// <summary>
    /// Запись результата анализа (analysis_failed, analyzed_low, analyzed_ok)
    /// для SaveAnalysis: attempts увеличивает хранилище в одной транзакции.
    /// </summary>
    private static VacancyRecord BuildAnalysisRecord(
        Vacancy vacancy,
        string status,
        string nowIso,
        int? score,
        string? failReason,
        string? comment,
        string? coverLetter,
        string? description) => new(
            Link: vacancy.Link,
            EmployerId: string.IsNullOrWhiteSpace(vacancy.EmployerId) ? null : vacancy.EmployerId,
            Title: vacancy.Title,
            Company: vacancy.Company,
            Salary: vacancy.Salary,
            Score: score,
            Status: status,
            FirstSeen: nowIso,
            AnalyzedAt: DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            FailReason: failReason,
            Comment: comment,
            CoverLetter: coverLetter,
            TechStack: vacancy.TechStack,
            Experience: ToDbValue(vacancy.Experience),
            Employment: ToDbValue(vacancy.Employment),
            WorkFormat: ToDbValue(vacancy.WorkFormat),
            PublishedAt: ToDbValue(vacancy.PublishedAt),
            Description: description);

    /// <summary>
    /// Запоминает вакансию, переведённую в analysis_abandoned текущим прогоном,
    /// для строк [Abandoned] в [ИТОГ]. Sweep-переходы на старте сюда не входят.
    /// </summary>
    private static void RecordAbandoned(
        string finalStatus,
        string link,
        string? failReason,
        List<(string Link, string? FailReason)> abandoned)
    {
        if (finalStatus == VacancyStatus.AnalysisAbandoned)
        {
            abandoned.Add((link, failReason));
        }
    }

    /// <summary>
    /// Строки [Abandoned] для итогового отчёта: чистая функция входных данных,
    /// покрытие тестом. Формат: `[Abandoned] ссылка | fail_reason`.
    /// </summary>
    internal static IReadOnlyList<string> BuildAbandonedLines(
        IReadOnlyCollection<(string Link, string? FailReason)> abandoned) =>
        abandoned
            .Select(a => $"[Abandoned] {a.Link} | {(string.IsNullOrEmpty(a.FailReason) ? "причина не указана" : a.FailReason)}")
            .ToList();

    /// <summary>
    /// Строка [ИТОГ] о токенах GigaChat за прогон (ADR-0014): суммы по
    /// записанным вызовам; вызовы без usage (NULL в токен-колонках) не меняют
    /// сумму. Покрытие тестом.
    /// </summary>
    internal static string BuildTokenSummaryLine(
        long promptTokens,
        long completionTokens,
        long totalTokens,
        int loggedCalls) =>
        $"[ИТОГ] Токены GigaChat за прогон: prompt={promptTokens}, " +
        $"completion={completionTokens}, total={totalTokens} (вызовов: {loggedCalls})";

    /// <summary>
    /// Единая точка «метка → отправка → запись статуса» для основного потока
    /// и повторной отправки: правило метки (score >= 7 → 🔥 откликаться,
    /// иначе 💭 на подумать), вызов send и SetStatus с итоговым статусом
    /// sent/send_failed и score. Возвращает результат отправки.
    /// </summary>
    internal static async Task<bool> SendAndRecordAsync(
        VacancyRepository repository,
        Func<Vacancy, AnalysisResult, string, Task<bool>> send,
        Vacancy vacancy,
        AnalysisResult result)
    {
        var label = result.Score >= 7 ? "🔥 откликаться" : "💭 на подумать";
        bool sent = await send(vacancy, result, label);
        repository.SetStatus(vacancy.Link, sent ? VacancyStatus.Sent : VacancyStatus.SendFailed, result.Score);
        return sent;
    }

    /// <summary>
    /// Повторная отправка в Telegram из сохранённого результата анализа
    /// (статусы send_failed/analyzed_ok) — без вызова GigaChat. score ниже
    /// minScore → analyzed_low без отправки; иначе Vacancy собирается из
    /// PendingSend (новые поля входят, пустые значения — string.Empty) и
    /// уходит через SendAndRecordAsync. Состояние «с какой части
    /// продолжить» не вводится: после частичного сбоя строка остаётся в
    /// выборке и следующий прогон снова отправляет с первой части.
    /// </summary>
    internal static async Task RetryPendingSendsAsync(
        VacancyRepository repository,
        Func<Vacancy, AnalysisResult, string, Task<bool>> send,
        int minScore)
    {
        foreach (var record in repository.GetPendingSendRetries())
        {
            if (record.Score < minScore)
            {
                repository.SetStatus(record.Link, VacancyStatus.AnalyzedLow, record.Score);
                Logger.Log($"[Повтор] Ниже нового порога: score={record.Score} < {minScore} | {record.Title} | {record.Link}");
                continue;
            }

            var vacancy = new Vacancy
            {
                Link = record.Link,
                Title = record.Title ?? string.Empty,
                Company = record.Company ?? string.Empty,
                Salary = record.Salary ?? string.Empty,
                TechStack = record.TechStack ?? string.Empty,
                Experience = record.Experience ?? string.Empty,
                Employment = record.Employment ?? string.Empty,
                WorkFormat = record.WorkFormat ?? string.Empty,
                PublishedAt = record.PublishedAt ?? string.Empty,
            };

            var result = new AnalysisResult
            {
                Score = record.Score ?? 0,
                Comment = record.Comment ?? string.Empty,
                CoverLetter = record.CoverLetter ?? string.Empty,
            };

            bool sent = await SendAndRecordAsync(repository, send, vacancy, result);

            if (sent)
            {
                Logger.Log($"[Повтор] Отправлено: score={result.Score} | {vacancy.Title} | {vacancy.Link}");
            }
            else
            {
                Logger.Log($"[Повтор] Ошибка отправки: score={result.Score} | {vacancy.Title} | {vacancy.Link}");
            }
        }
    }
}

/// <summary>
/// Sink журнала llm_calls (ADR-0014): Program передаёт Record колбэком в
/// AnalyzeVacancyAsync, по каждому логическому вызову пишутся справочные
/// строки prompt_versions / candidate_profiles (INSERT OR IGNORE) и строка
/// llm_calls. Ошибка записи не меняет исход анализа: причина попадает в лог
/// приложения без prompt_text и содержимого ответов.
/// </summary>
internal sealed class LlmCallJournal
{
    private readonly VacancyRepository _repository;
    private readonly string _candidateSummary;

    /// <summary>
    /// Номера попыток анализа по link: записываются при успехе записи строки
    /// анализа и переиспользуются repair-строкой той же попытки (ADR-0014).
    /// При неудаче записи analysis ключ удаляется: repair не использует ни
    /// прежнее значение, ни MAX+1 без зафиксированной строки анализа.
    /// </summary>
    private readonly Dictionary<string, int> _analysisAttempts = new(StringComparer.Ordinal);

    public LlmCallJournal(VacancyRepository repository, string candidateSummary)
    {
        _repository = repository;
        _candidateSummary = candidateSummary;
    }

    /// <summary>Сумма prompt-токенов за прогон по записанным вызовам.</summary>
    public long PromptTokenSum { get; private set; }

    /// <summary>Сумма completion-токенов за прогон по записанным вызовам.</summary>
    public long CompletionTokenSum { get; private set; }

    /// <summary>Сумма total-токенов за прогон по записанным вызовам.</summary>
    public long TotalTokenSum { get; private set; }

    /// <summary>Число записанных логических вызовов за прогон.</summary>
    public int LoggedCalls { get; private set; }

    /// <summary>
    /// Записывает один логический вызов (анализ, repair). Номер попытки
    /// (ADR-0014): у анализа — MAX(attempt_no)+1 по (link, purpose =
    /// analysis), вариант B, его вычисляет SaveLlmCall; repair переиспользует
    /// номер попытки своего анализа — он берётся только из контекста,
    /// записанного при успешной вставке analysis текущей попытки, и
    /// передаётся в SaveLlmCall явно, чтобы join анализ↔repair по
    /// (link, attempt_no) держался. Если analysis текущей попытки не
    /// зафиксирован (ошибка записи журнала), repair не пишется вовсе: старое
    /// значение или MAX+1 без строки analysis дали бы чужую попытку. Для
    /// политики raw_response номер нужен до вставки: у анализа он берётся из
    /// GetNextAttemptNo по тому же правилу, для repair — из контекста.
    /// </summary>
    public void Record(string link, GigaChatCallResult call)
    {
        if (call.Purpose == LlmCallPurpose.Repair && !_analysisAttempts.ContainsKey(link))
        {
            Logger.Log("[Журнал] Repair не записан в llm_calls: analysis текущей попытки не зафиксирован.");
            return;
        }

        try
        {
            SavePromptVersionRow(call);
            _repository.SaveCandidateProfile(new CandidateProfileRecord(
                Hash: call.CandidateHash,
                Text: _candidateSummary));

            int storedAttemptNo;
            if (call.Purpose == LlmCallPurpose.Repair)
            {
                var attemptNo = _analysisAttempts[link];
                storedAttemptNo = _repository.SaveLlmCall(
                    BuildLlmCallRecord(link, call, attemptNo),
                    attemptNo);
            }
            else
            {
                var attemptNo = _repository.GetNextAttemptNo(link, call.Purpose);
                storedAttemptNo = _repository.SaveLlmCall(
                    BuildLlmCallRecord(link, call, attemptNo));
                if (call.Purpose == LlmCallPurpose.Analysis)
                {
                    _analysisAttempts[link] = storedAttemptNo;
                }
            }

            // Сумма — по записанным вызовам: NULL в токен-колонках её не меняет.
            PromptTokenSum += call.PromptTokens ?? 0;
            CompletionTokenSum += call.CompletionTokens ?? 0;
            TotalTokenSum += call.TotalTokens ?? 0;
            LoggedCalls++;
        }
        catch (Exception ex)
        {
            if (call.Purpose == LlmCallPurpose.Analysis)
            {
                // Неудача записи analysis: контекст текущей попытки
                // инвалидируется, repair не возьмёт номер прежней попытки.
                _analysisAttempts.Remove(link);
            }
            Logger.Log($"[Журнал] Вызов GigaChat не записан в llm_calls: {ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>
    /// Строка llm_calls из результата вызова: raw_response по политике
    /// ADR-0014 требует номер попытки, поэтому он передаётся явно — у
    /// анализа это MAX+1, у repair номер связанного analysis.
    /// </summary>
    private static LlmCallRecord BuildLlmCallRecord(
        string link,
        GigaChatCallResult call,
        int attemptNo) => new(
            Link: link,
            CallNo: call.CallNo,
            Purpose: call.Purpose,
            PromptVersion: call.PromptVersion,
            CandidateHash: call.CandidateHash,
            RequestModel: call.RequestModel,
            ResponseModel: call.ResponseModel,
            PromptText: call.PromptText,
            RawResponse: call.JournalRawResponse(attemptNo),
            PromptTokens: call.PromptTokens,
            CompletionTokens: call.CompletionTokens,
            TotalTokens: call.TotalTokens,
            HttpAttempts: call.HttpAttempts,
            MainTextSource: call.MainTextSource);

    /// <summary>
    /// Версия system-промпта вызова: текст фиксирован для каждого purpose —
    /// статический промпт рубрики для анализа, статическая инструкция ремонта
    /// для repair (аргумент BuildRepairMessages влияет только на user-часть);
    /// иные purpose (letter — шаг 3.3) версии промпта пока не имеют. Версия —
    /// хэш текста; INSERT OR IGNORE не перезаписывает существующую версию.
    /// </summary>
    private void SavePromptVersionRow(GigaChatCallResult call)
    {
        if (call.Purpose == LlmCallPurpose.Analysis)
        {
            SavePromptVersionRow(PromptVersionKind.System, JobAnalyzer.BuildSystemPrompt());
        }
        else if (call.Purpose == LlmCallPurpose.Repair)
        {
            SavePromptVersionRow(
                PromptVersionKind.Repair,
                JobAnalyzer.BuildRepairMessages(string.Empty).System);
        }
    }

    private void SavePromptVersionRow(string kind, string systemPrompt) =>
        _repository.SavePromptVersion(new PromptVersionRecord(
            Version: JournalHashes.PromptVersion(systemPrompt),
            Kind: kind,
            SystemPrompt: systemPrompt));
}

