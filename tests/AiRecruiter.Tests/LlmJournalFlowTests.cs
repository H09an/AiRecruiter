using System.Net;
using AiRecruiter.Analyzers;
using AiRecruiter.Models;
using AiRecruiter.Storage;
using Dapper;
using Microsoft.Data.Sqlite;

namespace AiRecruiter.Tests;

/// <summary>
/// Поток записи журнала через sink Program (ADR-0014, шаг 7 этапа 3.2a):
/// запись на всех путях логического вызова — успех, ошибка валидации,
/// repair, сетевая остановка прогона; отсутствие описания — вызова не было
/// и строк нет; уникальный ключ без дублей; повторный прогон после сетевой
/// остановки не теряет вызовы (вариант B); сумма токенов за прогон, NULL в
/// токен-колонках её не ломает. Сеть не используется, данные синтетические.
/// </summary>
public sealed class LlmJournalFlowTests : IDisposable
{
    private static readonly string[] DatabaseFileSuffixes = { string.Empty, "-wal", "-shm", "-journal" };

    private const string Link = "https://hh.ru/vacancy/1";
    private const string Summary = "Синтетическая сводка кандидата: SQL, REST API, опыт 6 лет.";

    // Версии, которые анализатор вычислил бы для реальных промптов: sink
    // записывает в prompt_versions хэш того же текста, поэтому ссылка
    // llm_calls.prompt_version разрешается строкой prompt_versions.
    private static readonly string AnalysisPromptVersion =
        JournalHashes.PromptVersion(JobAnalyzer.BuildSystemPrompt());

    private static readonly string RepairPromptVersion =
        JournalHashes.PromptVersion(JobAnalyzer.BuildRepairMessages(string.Empty).System);

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"llm_journal_flow_{Guid.NewGuid():N}.db");
    private readonly VacancyRepository _repository;

    public LlmJournalFlowTests()
    {
        _repository = new VacancyRepository(_dbPath);
        _repository.Initialize();
    }

    public void Dispose()
    {
        foreach (var suffix in DatabaseFileSuffixes)
        {
            var path = _dbPath + suffix;
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>
    /// Синтетический результат логического вызова, каким его отдаёт
    /// JobAnalyzer: успешный вызов несёт токены и модель ответа, неудачный —
    /// NULL (сетевая остановка) или сырое содержимое (ошибка валидации).
    /// </summary>
    private static GigaChatCallResult Result(
        string purpose = LlmCallPurpose.Analysis,
        int callNo = 1,
        bool success = true,
        string? content = "синтетический ответ модели",
        int httpAttempts = 1,
        string? mainTextSource = MainTextSource.Description,
        string? promptVersion = null) => new(
            Purpose: purpose,
            CallNo: callNo,
            Success: success,
            RequestModel: "GigaChat-2-Pro",
            ResponseModel: success ? "GigaChat-2-Pro" : null,
            Content: content,
            PromptTokens: success ? 100 : null,
            CompletionTokens: success ? 50 : null,
            TotalTokens: success ? 150 : null,
            HttpAttempts: httpAttempts,
            PromptText: "СИНТЕТИЧЕСКИЙ ПРОМПТ",
            MainTextSource: mainTextSource,
            PromptVersion: promptVersion ?? AnalysisPromptVersion,
            CandidateHash: "sha256-2222222222222222");

    private LlmCallJournal NewJournal() => new(_repository, Summary);

    private long ScalarLong(string sql, object? param = null)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        return connection.ExecuteScalar<long?>(sql, param) ?? 0;
    }

    private string? ScalarString(string sql, object? param = null)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        return connection.ExecuteScalar<string?>(sql, param);
    }

    private void Execute(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        connection.Execute(sql);
    }

    private static Vacancy VacancyForAnalysis() => new()
    {
        Title = "Тестировщик",
        Company = "Компания",
        Link = Link,
        Description = "Синтетическое описание вакансии: ручное тестирование API.",
    };

    private static bool IsTokenRequest(HttpRequestMessage request) =>
        request.RequestUri?.AbsolutePath.Contains("/oauth") == true;

    private static HttpResponseMessage TokenResponse() => new(HttpStatusCode.OK)
    {
        Content = new StringContent("""{"access_token":"synthetic-token"}"""),
    };

    /// <summary>
    /// Подмена сети для offline-регрессий сетевых веток: ответ задаёт
    /// функция, исключение уходит вызывающему как HttpRequestException.
    /// </summary>
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            try
            {
                return Task.FromResult(_respond(request));
            }
            catch (Exception ex)
            {
                return Task.FromException<HttpResponseMessage>(ex);
            }
        }
    }

    private static object Purposes() => new
    {
        Analysis = LlmCallPurpose.Analysis,
        Repair = LlmCallPurpose.Repair,
    };

    /// <summary>
    /// Строка для прямых вызовов SaveLlmCall: проверка явного номера попытки
    /// repair (ADR-0014) вне потока анализатора.
    /// </summary>
    private static LlmCallRecord RepoCall(
        string purpose = LlmCallPurpose.Analysis,
        int callNo = 1) => new(
            Link: Link,
            CallNo: callNo,
            Purpose: purpose,
            PromptVersion: AnalysisPromptVersion,
            CandidateHash: "sha256-2222222222222222",
            RequestModel: "GigaChat-2-Pro",
            ResponseModel: null,
            PromptText: "СИНТЕТИЧЕСКИЙ ПРОМПТ",
            RawResponse: "сырой ответ вызова",
            PromptTokens: null,
            CompletionTokens: null,
            TotalTokens: null,
            HttpAttempts: 1,
            MainTextSource: null);

    // --- Успешный анализ: все поля заполнены, справочные строки записаны ---

    [Fact]
    public void Record_SuccessfulAnalysis_WritesJournalRows()
    {
        var journal = NewJournal();

        journal.Record(Link, Result());

        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
        Assert.Equal(Link, ScalarString("SELECT link FROM llm_calls"));
        Assert.Equal(LlmCallPurpose.Analysis, ScalarString("SELECT purpose FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT attempt_no FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT call_no FROM llm_calls"));
        Assert.Equal(AnalysisPromptVersion, ScalarString("SELECT prompt_version FROM llm_calls"));
        Assert.Equal("sha256-2222222222222222", ScalarString("SELECT candidate_hash FROM llm_calls"));
        Assert.Equal("GigaChat-2-Pro", ScalarString("SELECT request_model FROM llm_calls"));
        Assert.Equal("GigaChat-2-Pro", ScalarString("SELECT response_model FROM llm_calls"));
        Assert.Equal("СИНТЕТИЧЕСКИЙ ПРОМПТ", ScalarString("SELECT prompt_text FROM llm_calls"));
        Assert.Null(ScalarString("SELECT raw_response FROM llm_calls"));
        Assert.Equal(100, ScalarLong("SELECT prompt_tokens FROM llm_calls"));
        Assert.Equal(50, ScalarLong("SELECT completion_tokens FROM llm_calls"));
        Assert.Equal(150, ScalarLong("SELECT total_tokens FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT http_attempts FROM llm_calls"));
        Assert.Equal(MainTextSource.Description, ScalarString("SELECT main_text_source FROM llm_calls"));
        Assert.NotNull(ScalarString("SELECT created_at FROM llm_calls"));

        // Справочные строки: версия анализа в prompt_versions, сводка в
        // candidate_profiles; ссылки из llm_calls разрешаются.
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM prompt_versions"));
        Assert.Equal(
            PromptVersionKind.System,
            ScalarString(
                "SELECT kind FROM prompt_versions WHERE version = @version",
                new { version = AnalysisPromptVersion }));
        Assert.Equal(
            JobAnalyzer.BuildSystemPrompt(),
            ScalarString(
                "SELECT system_prompt FROM prompt_versions WHERE version = @version",
                new { version = AnalysisPromptVersion }));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM candidate_profiles"));
        Assert.Equal(
            Summary,
            ScalarString(
                "SELECT text FROM candidate_profiles WHERE hash = @hash",
                new { hash = "sha256-2222222222222222" }));

        Assert.Equal(100, journal.PromptTokenSum);
        Assert.Equal(50, journal.CompletionTokenSum);
        Assert.Equal(150, journal.TotalTokenSum);
        Assert.Equal(1, journal.LoggedCalls);
    }

    // --- Ошибка валидации и repair одной попытки ---

    [Fact]
    public void Record_FailedValidationThenRepair_WritesBothRowsOfAttempt()
    {
        var journal = NewJournal();
        var purposes = Purposes();

        // Анализатор отдаёт результат анализа с Success = false до repair.
        journal.Record(Link, Result(success: false, content: "сырой ответ модели"));

        // Repair-вызов той же попытки: purpose = repair, call_no = 2.
        journal.Record(Link, Result(
            LlmCallPurpose.Repair,
            callNo: 2,
            success: true,
            content: "исправленный JSON",
            mainTextSource: null,
            promptVersion: RepairPromptVersion));

        Assert.Equal(2, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
        Assert.Equal(
            1,
            ScalarLong(
                "SELECT attempt_no FROM llm_calls WHERE purpose = @Analysis", purposes));
        Assert.Equal(
            1,
            ScalarLong(
                "SELECT attempt_no FROM llm_calls WHERE purpose = @Repair", purposes));
        Assert.Equal(
            1,
            ScalarLong("SELECT call_no FROM llm_calls WHERE purpose = @Analysis", purposes));
        Assert.Equal(
            2,
            ScalarLong("SELECT call_no FROM llm_calls WHERE purpose = @Repair", purposes));

        // raw_response: неудачный вызов и repair пишутся даже при успехе
        // repair (политика ADR-0014).
        Assert.Equal(
            "сырой ответ модели",
            ScalarString(
                "SELECT raw_response FROM llm_calls WHERE purpose = @Analysis", purposes));
        Assert.Equal(
            "исправленный JSON",
            ScalarString(
                "SELECT raw_response FROM llm_calls WHERE purpose = @Repair", purposes));
        Assert.Null(ScalarString(
            "SELECT main_text_source FROM llm_calls WHERE purpose = @Repair", purposes));
        Assert.Null(ScalarString(
            "SELECT response_model FROM llm_calls WHERE purpose = @Analysis", purposes));

        // Версии обоих промптов записаны, ссылки из llm_calls разрешаются.
        Assert.Equal(2, ScalarLong("SELECT COUNT(*) FROM prompt_versions"));
        Assert.Equal(
            PromptVersionKind.Repair,
            ScalarString(
                "SELECT kind FROM prompt_versions WHERE version = @version",
                new { version = RepairPromptVersion }));
        Assert.Equal(
            AnalysisPromptVersion,
            ScalarString(
                "SELECT prompt_version FROM llm_calls WHERE purpose = @Analysis", purposes));
        Assert.Equal(
            RepairPromptVersion,
            ScalarString(
                "SELECT prompt_version FROM llm_calls WHERE purpose = @Repair", purposes));

        // Токены repair-вызова вошли в сумму, NULL токены неудачного
        // анализа — нет.
        Assert.Equal(100, journal.PromptTokenSum);
        Assert.Equal(50, journal.CompletionTokenSum);
        Assert.Equal(150, journal.TotalTokenSum);
        Assert.Equal(2, journal.LoggedCalls);
    }

    // --- Сетевая остановка: строка пишется до исключения ---

    [Fact]
    public void Record_NetworkStop_CallReportedBeforeException_WritesRow()
    {
        var journal = NewJournal();

        // JobAnalyzer фиксирует результат вызова через onCall до выброса
        // исключения (CallGigaChatAsync): без содержимого, модели и токенов,
        // http_attempts = 3 — все POST /chat/completions.
        journal.Record(Link, Result(success: false, content: null, httpAttempts: 3));

        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
        Assert.Equal(LlmCallPurpose.Analysis, ScalarString("SELECT purpose FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT attempt_no FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT call_no FROM llm_calls"));
        Assert.Null(ScalarString("SELECT response_model FROM llm_calls"));
        Assert.Null(ScalarString("SELECT raw_response FROM llm_calls"));
        Assert.Null(ScalarString("SELECT prompt_tokens FROM llm_calls"));
        Assert.Null(ScalarString("SELECT total_tokens FROM llm_calls"));
        Assert.Equal(3, ScalarLong("SELECT http_attempts FROM llm_calls"));

        // Вызов был: версии промпта и сводка записаны.
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM prompt_versions"));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM candidate_profiles"));

        // NULL токены не дают суммы.
        Assert.Equal(0, journal.PromptTokenSum);
        Assert.Equal(0, journal.CompletionTokenSum);
        Assert.Equal(0, journal.TotalTokenSum);
        Assert.Equal(1, journal.LoggedCalls);
    }

    // --- Сетевая ошибка POST и повторного OAuth: строка до исключения ---

    [Fact]
    public async Task Record_ChatPostNetworkFailure_WritesRowBeforeRunStop()
    {
        var journal = NewJournal();
        using var handler = new StubHandler(request =>
            IsTokenRequest(request)
                ? TokenResponse()
                : throw new HttpRequestException("синтетический обрыв соединения"));
        using var http = new HttpClient(handler);
        var analyzer = new JobAnalyzer("key", Summary, config: null, http);
        var vacancy = VacancyForAnalysis();

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() =>
            analyzer.AnalyzeVacancyAsync(vacancy, call => journal.Record(vacancy.Link, call)));

        // Логический вызов был: POST /chat/completions сделан один раз, строка
        // журнала записана до остановки прогона (ADR-0014).
        Assert.Contains("синтетический обрыв соединения", exception.Message);
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
        Assert.Equal(LlmCallPurpose.Analysis, ScalarString("SELECT purpose FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT attempt_no FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT call_no FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT http_attempts FROM llm_calls"));
        Assert.Null(ScalarString("SELECT response_model FROM llm_calls"));
        Assert.Null(ScalarString("SELECT raw_response FROM llm_calls"));
        Assert.Null(ScalarString("SELECT total_tokens FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM prompt_versions"));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM candidate_profiles"));
        Assert.Equal(1, journal.LoggedCalls);
    }

    [Fact]
    public async Task Record_OAuthFailureAfterUnauthorizedRetry_WritesRowBeforeRunStop()
    {
        var journal = NewJournal();
        var tokenRequests = 0;
        using var handler = new StubHandler(request =>
        {
            if (IsTokenRequest(request))
            {
                tokenRequests++;
                if (tokenRequests > 1)
                {
                    throw new HttpRequestException("синтетический отказ повторного OAuth");
                }
                return TokenResponse();
            }
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        });
        using var http = new HttpClient(handler);
        var analyzer = new JobAnalyzer("key", Summary, config: null, http);
        var vacancy = VacancyForAnalysis();

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() =>
            analyzer.AnalyzeVacancyAsync(vacancy, call => journal.Record(vacancy.Link, call)));

        // POST уже выполнялся (401), затем упал повторный OAuth: вызов был,
        // строка журнала фиксирует сделанный POST до остановки прогона.
        Assert.Contains("синтетический отказ повторного OAuth", exception.Message);
        Assert.Equal(2, tokenRequests);
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT http_attempts FROM llm_calls"));
        Assert.Equal(LlmCallPurpose.Analysis, ScalarString("SELECT purpose FROM llm_calls"));
        Assert.Equal(1, journal.LoggedCalls);
    }

    // --- Неудача записи analysis: repair без зафиксированной попытки ---

    [Fact]
    public void Record_AnalysisWriteFailure_RepairNotWrittenWithStaleAttempt()
    {
        var journal = NewJournal();
        var purposes = Purposes();

        // Попытка 1 записана: контекст repair для link — номер 1.
        journal.Record(Link, Result());

        // Временный отказ записи analysis: триггер отвергает строку analysis,
        // справочные таблицы пишутся как обычно.
        Execute("""
            CREATE TRIGGER fail_analysis BEFORE INSERT ON llm_calls
            WHEN NEW.purpose = 'analysis'
            BEGIN
                SELECT RAISE(ABORT, 'synthetic journal failure');
            END;
            """);
        journal.Record(Link, Result(success: false, content: "сырой ответ модели"));
        Execute("DROP TRIGGER fail_analysis");

        // Repair той же попытки: строка analysis не зафиксирована, поэтому
        // repair не присоединяется к прежней попытке 1 и не пишется вовсе.
        journal.Record(Link, Result(
            LlmCallPurpose.Repair,
            callNo: 2,
            success: true,
            content: "исправленный JSON",
            mainTextSource: null,
            promptVersion: RepairPromptVersion));

        Assert.Equal(0, ScalarLong("SELECT COUNT(*) FROM llm_calls WHERE purpose = @Repair", purposes));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
        Assert.Equal(
            1,
            ScalarLong("SELECT attempt_no FROM llm_calls WHERE purpose = @Analysis", purposes));

        // Следующая попытка после восстановления записи получает номер 2;
        // её repair переиспользует именно этот номер.
        journal.Record(Link, Result(success: false, content: "сырой ответ модели"));
        journal.Record(Link, Result(
            LlmCallPurpose.Repair,
            callNo: 2,
            success: true,
            content: "исправленный JSON",
            mainTextSource: null,
            promptVersion: RepairPromptVersion));

        Assert.Equal(
            2,
            ScalarLong(
                "SELECT attempt_no FROM llm_calls WHERE purpose = @Analysis AND attempt_no > 1",
                purposes));
        Assert.Equal(
            2,
            ScalarLong("SELECT attempt_no FROM llm_calls WHERE purpose = @Repair", purposes));
        Assert.Equal(3, journal.LoggedCalls);
    }

    // --- Сумма токенов за прогон ---

    [Fact]
    public void Record_TokenSums_NullTokensDoNotBreakSum()
    {
        var journal = NewJournal();

        journal.Record(Link, Result());
        journal.Record(Link, Result(success: false, content: null));
        journal.Record(Link, Result());

        Assert.Equal(200, journal.PromptTokenSum);
        Assert.Equal(100, journal.CompletionTokenSum);
        Assert.Equal(300, journal.TotalTokenSum);
        Assert.Equal(3, journal.LoggedCalls);
        Assert.Equal(3, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
    }

    // --- Уникальный ключ не даёт дублей ---

    [Fact]
    public void Record_DuplicateReport_AdvancesAttemptNoWithoutDuplicates()
    {
        var journal = NewJournal();

        // Повторный отчёт того же вызова (защита потока от дублей):
        // attempt_no продолжается, идентичной строки не возникает, sink
        // не падает.
        var call = Result();
        journal.Record(Link, call);
        journal.Record(Link, call);

        Assert.Equal(2, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM llm_calls WHERE attempt_no = 1"));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM llm_calls WHERE attempt_no = 2"));
        Assert.Equal(
            0,
            ScalarLong(
                """
                SELECT COUNT(*) FROM (
                    SELECT link, purpose, attempt_no, call_no
                    FROM llm_calls
                    GROUP BY link, purpose, attempt_no, call_no
                    HAVING COUNT(*) > 1
                )
                """));

        // Справочные строки не дублируются: INSERT OR IGNORE.
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM prompt_versions"));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM candidate_profiles"));

        // Сумма — по записанным вызовам (оба прошли).
        Assert.Equal(200, journal.PromptTokenSum);
        Assert.Equal(100, journal.CompletionTokenSum);
        Assert.Equal(300, journal.TotalTokenSum);
        Assert.Equal(2, journal.LoggedCalls);
    }

    // --- Повторный прогон после сетевой остановки (вариант B) ---

    [Fact]
    public void Record_RepeatedRunAfterNetworkStop_KeepsCallsWithoutLoss()
    {
        // Прогон 1: анализ остановлен сетевой ошибкой — строка записана,
        // попытка не списана (ADR-0013), вакансия остаётся new.
        var firstRun = NewJournal();
        firstRun.Record(Link, Result(success: false, content: null, httpAttempts: 3));

        // Прогон 2: тот же поток записи, новый журнал с новыми суммами.
        var secondRun = NewJournal();
        secondRun.Record(Link, Result());

        // Оба вызова в журнале: attempt_no продолжился (MAX+1 по (link,
        // purpose)), дублей нет, вызовы не потеряны.
        Assert.Equal(
            2,
            ScalarLong(
                "SELECT COUNT(*) FROM llm_calls WHERE link = @link",
                new { link = Link }));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM llm_calls WHERE attempt_no = 1 AND call_no = 1"));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM llm_calls WHERE attempt_no = 2 AND call_no = 1"));

        // Повторный успешный вызов: raw_response пишется по правилу
        // attempt_no > 1 (политика ADR-0014).
        Assert.Equal(
            "синтетический ответ модели",
            ScalarString("SELECT raw_response FROM llm_calls WHERE attempt_no = 2"));
        Assert.Equal(
            150,
            ScalarLong("SELECT total_tokens FROM llm_calls WHERE attempt_no = 2"));

        // Суммы за прогон — у каждого прогона свои.
        Assert.Equal(0, firstRun.TotalTokenSum);
        Assert.Equal(1, firstRun.LoggedCalls);
        Assert.Equal(150, secondRun.TotalTokenSum);
        Assert.Equal(1, secondRun.LoggedCalls);
    }

    // --- Номер попытки: repair переиспользует номер своего анализа ---

    [Fact]
    public void Record_RepairAfterSuccessWithoutRepair_ReusesAnalysisAttemptNo()
    {
        var journal = NewJournal();
        var purposes = Purposes();

        // Попытка 1: анализ успешен, repair не потребовался.
        journal.Record(Link, Result());

        // Попытка 2: анализ не прошёл валидацию, repair исправил.
        journal.Record(Link, Result(success: false, content: "сырой ответ модели"));
        journal.Record(Link, Result(
            LlmCallPurpose.Repair,
            callNo: 2,
            success: true,
            content: "исправленный JSON",
            mainTextSource: null,
            promptVersion: RepairPromptVersion));

        // Номера попыток анализа: 1 (успех) и 2 (repair-попытка).
        Assert.Equal(
            1,
            ScalarLong(
                "SELECT MIN(attempt_no) FROM llm_calls WHERE purpose = @Analysis",
                purposes));
        Assert.Equal(
            2,
            ScalarLong(
                "SELECT MAX(attempt_no) FROM llm_calls WHERE purpose = @Analysis",
                purposes));

        // attempt_no repair равен номеру попытки своего анализа (2), а не
        // независимому счётчику repair (тем было бы 1).
        Assert.Equal(
            2,
            ScalarLong(
                "SELECT attempt_no FROM llm_calls WHERE purpose = @Repair",
                purposes));
        Assert.Equal(
            0,
            ScalarLong(
                "SELECT COUNT(*) FROM llm_calls WHERE purpose = @Repair AND attempt_no = 1",
                purposes));

        // Join анализ↔repair для калибровки держится: пара строк с общим
        // номером попытки.
        Assert.Equal(
            1,
            ScalarLong(
                """
                SELECT COUNT(*)
                FROM llm_calls a
                JOIN llm_calls r
                  ON r.link = a.link AND r.attempt_no = a.attempt_no
                WHERE a.purpose = @Analysis AND a.call_no = 1
                  AND r.purpose = @Repair AND r.call_no = 2
                """,
                purposes));
    }

    [Fact]
    public void SaveLlmCall_ExplicitAttemptNo_IsUsedForRepairRow()
    {
        // Явный номер попытки для repair (ADR-0014): repair переиспользует
        // номер попытки своего анализа; вычисление по (link, purpose) для
        // него не применяется.
        var attemptNo = _repository.SaveLlmCall(
            RepoCall(LlmCallPurpose.Repair, callNo: 2),
            attemptNo: 3);

        Assert.Equal(3, attemptNo);
        Assert.Equal(
            3,
            ScalarLong(
                "SELECT attempt_no FROM llm_calls WHERE purpose = @Repair",
                new { Repair = LlmCallPurpose.Repair }));

        // UNIQUE(link, purpose, attempt_no, call_no) охраняет и явный номер:
        // повтор той же пары (repair, 3, 2) отвергается ключом.
        var exception = Assert.Throws<SqliteException>(() => _repository.SaveLlmCall(
            RepoCall(LlmCallPurpose.Repair, callNo: 2),
            attemptNo: 3));

        Assert.Contains("UNIQUE constraint failed", exception.Message);
    }

    // --- Отсутствие описания: вызова не было, строк нет ---

    [Fact]
    public async Task AnalyzeVacancyAsync_WithoutDescription_SinkGetsNoCalls()
    {
        var journal = NewJournal();
        var analyzer = new JobAnalyzer("key", Summary);
        var vacancy = new Vacancy
        {
            Title = "Тестировщик",
            Company = "Компания",
            Link = Link,
            Description = "",
        };

        var result = await analyzer.AnalyzeVacancyAsync(
            vacancy,
            call => journal.Record(vacancy.Link, call));

        // Анализ завершился ранним выходом без вызова GigaChat.
        Assert.Equal(0, result.Score);
        Assert.NotNull(result.FailReason);

        Assert.Equal(0, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
        Assert.Equal(0, ScalarLong("SELECT COUNT(*) FROM prompt_versions"));
        Assert.Equal(0, ScalarLong("SELECT COUNT(*) FROM candidate_profiles"));
        Assert.Equal(0, journal.LoggedCalls);
    }

    // --- Строка [ИТОГ] о токенах за прогон ---

    [Fact]
    public void BuildTokenSummaryLine_SingleLineWithSums()
    {
        var line = Program.BuildTokenSummaryLine(1200, 600, 1800, 12);

        Assert.StartsWith("[ИТОГ]", line);
        Assert.Contains("prompt=1200", line);
        Assert.Contains("completion=600", line);
        Assert.Contains("total=1800", line);
        Assert.Contains("(вызовов: 12)", line);
        Assert.DoesNotContain("\n", line);
    }

    [Fact]
    public void BuildTokenSummaryLine_ZeroCalls_AllZero()
    {
        var line = Program.BuildTokenSummaryLine(0, 0, 0, 0);

        Assert.Equal(
            "[ИТОГ] Токены GigaChat за прогон: prompt=0, completion=0, total=0 (вызовов: 0)",
            line);
    }
}
