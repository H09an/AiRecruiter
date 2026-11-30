using System.Text.RegularExpressions;
using AiRecruiter.Analyzers;
using AiRecruiter.Models;
using AiRecruiter.Storage;

namespace AiRecruiter.Tests;

/// <summary>
/// Результат логического вызова GigaChat (ADR-0014): разбор конверта ответа
/// (model и usage читаются, отсутствие usage даёт NULL, а не ошибку), версии
/// промпта и hash сводки (sha256-16 hex, стабильность), main_text_source по
/// границам ADR-0012, политика raw_response. Сеть не используется, данные
/// синтетические.
/// </summary>
public class JobAnalyzerCallTests
{
    private const string ChatContent = "синтетический ответ модели для проверки разбора конверта";

    private static readonly AiRecruiter.Analyzers.GigaChatResponsePayload EmptyPayload = new(null, null, null, null, null);

    private static Vacancy VacancyWith(string description, string requirements = "", string techStack = "") =>
        new()
        {
            Title = "Тестировщик",
            Company = "Компания",
            Link = "https://hh.ru/vacancy/1",
            Description = description,
            Requirements = requirements,
            TechStack = techStack,
        };

    private static GigaChatCallResult Call(
        string purpose = LlmCallPurpose.Analysis,
        int callNo = 1,
        bool success = true,
        string? content = ChatContent,
        string? mainTextSource = MainTextSource.Description) => new(
            Purpose: purpose,
            CallNo: callNo,
            Success: success,
            RequestModel: "GigaChat",
            ResponseModel: "GigaChat-2-Pro",
            Content: content,
            PromptTokens: 100,
            CompletionTokens: 50,
            TotalTokens: 150,
            HttpAttempts: 1,
            PromptText: "СИНТЕТИЧЕСКИЙ ПРОМПТ",
            MainTextSource: mainTextSource,
            PromptVersion: "sha256-1111111111111111",
            CandidateHash: "sha256-2222222222222222");

    // --- Разбор конверта ответа ---

    [Fact]
    public void TryParseChatResponse_WithModelAndUsage_ReadsAllFields()
    {
        var body = """
            {"model":"GigaChat-2-Pro","choices":[{"message":{"role":"assistant","content":"синтетический ответ"}}],"usage":{"prompt_tokens":120,"completion_tokens":45,"total_tokens":165}}
            """;

        var ok = JobAnalyzer.TryParseChatResponse(body, out var payload, out var reason);

        Assert.True(ok, reason);
        Assert.Equal("GigaChat-2-Pro", payload.Model);
        Assert.Equal("синтетический ответ", payload.Content);
        Assert.Equal(120, payload.PromptTokens);
        Assert.Equal(45, payload.CompletionTokens);
        Assert.Equal(165, payload.TotalTokens);
    }

    [Fact]
    public void TryParseChatResponse_WithoutUsage_TokensNullNotError()
    {
        var body = """
            {"model":"GigaChat-2-Pro","choices":[{"message":{"content":"синтетический ответ"}}]}
            """;

        var ok = JobAnalyzer.TryParseChatResponse(body, out var payload, out var reason);

        Assert.True(ok, reason);
        Assert.Equal("синтетический ответ", payload.Content);
        Assert.Null(payload.PromptTokens);
        Assert.Null(payload.CompletionTokens);
        Assert.Null(payload.TotalTokens);
    }

    [Fact]
    public void TryParseChatResponse_WithPartialUsage_MissingTokensNull()
    {
        var body = """
            {"choices":[{"message":{"content":"синтетический ответ"}}],"usage":{"prompt_tokens":120}}
            """;

        var ok = JobAnalyzer.TryParseChatResponse(body, out var payload, out var reason);

        Assert.True(ok, reason);
        Assert.Equal(120, payload.PromptTokens);
        Assert.Null(payload.CompletionTokens);
        Assert.Null(payload.TotalTokens);
    }

    [Fact]
    public void TryParseChatResponse_WithoutModel_ModelNullNotError()
    {
        var body = """
            {"choices":[{"message":{"content":"синтетический ответ"}}]}
            """;

        var ok = JobAnalyzer.TryParseChatResponse(body, out var payload, out var reason);

        Assert.True(ok, reason);
        Assert.Null(payload.Model);
    }

    [Theory]
    [InlineData("не json")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{не закрыто")]
    public void TryParseChatResponse_MalformedBody_ReturnsFalse(string body)
    {
        var ok = JobAnalyzer.TryParseChatResponse(body, out var payload, out var reason);

        Assert.False(ok);
        Assert.Equal(EmptyPayload, payload);
        Assert.NotEmpty(reason);
    }

    [Fact]
    public void TryParseChatResponse_EmptyChoices_ReturnsFalse()
    {
        var body = """{"choices":[]}""";

        var ok = JobAnalyzer.TryParseChatResponse(body, out var payload, out var reason);

        Assert.False(ok);
        Assert.Equal(EmptyPayload, payload);
        Assert.NotEmpty(reason);
    }

    [Fact]
    public void TryParseChatResponse_ContentNull_ParsedAsEmptyString()
    {
        var body = """{"choices":[{"message":{"content":null}}]}""";

        var ok = JobAnalyzer.TryParseChatResponse(body, out var payload, out var reason);

        Assert.True(ok, reason);
        Assert.Equal(string.Empty, payload.Content);
    }

    [Fact]
    public void TryParseChatResponse_ContentNotString_ReturnsFalse()
    {
        var body = """{"choices":[{"message":{"content":{"nested": true}}}]}""";

        var ok = JobAnalyzer.TryParseChatResponse(body, out var payload, out var reason);

        Assert.False(ok);
        Assert.Equal(EmptyPayload, payload);
        Assert.NotEmpty(reason);
    }

    // --- Хэши журнала ---

    [Fact]
    public void PromptVersion_IsStableAndFormatted()
    {
        var systemPrompt = JobAnalyzer.BuildSystemPrompt();

        var first = JournalHashes.PromptVersion(systemPrompt);
        var second = JournalHashes.PromptVersion(systemPrompt);

        Assert.Equal(first, second);
        Assert.Matches("^sha256-[0-9a-f]{16}$", first);
    }

    [Fact]
    public void PromptVersion_RepairDiffersFromSystem()
    {
        var systemVersion = JournalHashes.PromptVersion(JobAnalyzer.BuildSystemPrompt());
        var (repairSystem, _) = JobAnalyzer.BuildRepairMessages("СИНТЕТИЧЕСКИЙ-ОТВЕТ");
        var repairVersion = JournalHashes.PromptVersion(repairSystem);

        Assert.NotEqual(systemVersion, repairVersion);
        Assert.Matches("^sha256-[0-9a-f]{16}$", repairVersion);
        Assert.Equal(repairVersion, JournalHashes.PromptVersion(repairSystem));
    }

    [Fact]
    public void CandidateHash_IsStableAndSensitive()
    {
        var summary = "Синтетическая сводка кандидата: SQL, REST API, опыт 6 лет.";
        var other = "Другая синтетическая сводка кандидата: C#, опыт 2 года.";

        Assert.Equal(JournalHashes.CandidateHash(summary), JournalHashes.CandidateHash(summary));
        Assert.NotEqual(JournalHashes.CandidateHash(summary), JournalHashes.CandidateHash(other));
        Assert.Matches("^sha256-[0-9a-f]{16}$", JournalHashes.CandidateHash(summary));
    }

    [Fact]
    public void CallRecord_SameCandidateHash_KeepsPurposeAndCallNo()
    {
        // Проверка записи результата, а не сквозного пути анализатора:
        // общий hash сводки у analysis- и repair-вызова задаётся здесь же.
        var candidateHash = JournalHashes.CandidateHash("Синтетическая сводка кандидата.");
        var analysis = Call(LlmCallPurpose.Analysis, callNo: 1, mainTextSource: MainTextSource.Description);
        var repair = Call(LlmCallPurpose.Repair, callNo: 2, mainTextSource: null);
        analysis = analysis with { CandidateHash = candidateHash };
        repair = repair with { CandidateHash = candidateHash };

        Assert.Equal(analysis.CandidateHash, repair.CandidateHash);
        Assert.Equal(LlmCallPurpose.Analysis, analysis.Purpose);
        Assert.Equal(1, analysis.CallNo);
        Assert.Equal(LlmCallPurpose.Repair, repair.Purpose);
        Assert.Equal(2, repair.CallNo);
        Assert.Null(repair.MainTextSource);
    }

    // --- main_text_source (ADR-0012) ---

    [Fact]
    public void MainTextSource_Description6000_SingleFullDescriptionBlock()
    {
        var analyzer = new JobAnalyzer("key", "сводка");
        var vacancy = VacancyWith(new string('a', 6000));

        var (prompt, source) = analyzer.BuildUserPromptWithSource(vacancy);

        Assert.Contains("=== ПОЛНОЕ ОПИСАНИЕ ===", prompt);
        Assert.Equal(MainTextSource.Description, source);
    }

    [Fact]
    public void MainTextSource_Description6001WithSections_Requirements()
    {
        var analyzer = new JobAnalyzer("key", "сводка");
        var vacancy = VacancyWith(new string('a', 6001), requirements: "Ручное тестирование");

        var (prompt, source) = analyzer.BuildUserPromptWithSource(vacancy);

        Assert.DoesNotContain("=== ПОЛНОЕ ОПИСАНИЕ ===", prompt);
        Assert.Contains("=== ТРЕБОВАНИЯ ===", prompt);
        Assert.Equal(MainTextSource.Requirements, source);
    }

    [Fact]
    public void MainTextSource_Description6001WithoutSections_Description()
    {
        var analyzer = new JobAnalyzer("key", "сводка");
        var description = new string('a', 6000) + "ENDMARK";
        var vacancy = VacancyWith(description);

        var (prompt, source) = analyzer.BuildUserPromptWithSource(vacancy);

        Assert.Contains("=== ПОЛНОЕ ОПИСАНИЕ ===", prompt);
        Assert.DoesNotContain("ENDMARK", prompt);
        Assert.Equal(MainTextSource.Description, source);
    }

    [Fact]
    public void MainTextSource_EmptyDescriptionWithSections_Requirements()
    {
        var analyzer = new JobAnalyzer("key", "сводка");
        var vacancy = VacancyWith("", requirements: "Ручное тестирование", techStack: "Docker");

        var (prompt, source) = analyzer.BuildUserPromptWithSource(vacancy);

        Assert.DoesNotContain("=== ПОЛНОЕ ОПИСАНИЕ ===", prompt);
        Assert.Contains("=== ТРЕБОВАНИЯ ===", prompt);
        Assert.Contains("=== СТЕК ПРОЕКТА ===", prompt);
        Assert.Equal(MainTextSource.Requirements, source);
    }

    [Fact]
    public void BuildUserPrompt_OverloadReturnsSamePrompt()
    {
        var analyzer = new JobAnalyzer("key", "сводка");
        var vacancy = VacancyWith("Описание вакансии для сверки перегрузок.", requirements: "SQL");

        var user = analyzer.BuildUserPrompt(vacancy);
        var (prompt, _) = analyzer.BuildUserPromptWithSource(vacancy);

        Assert.Equal(prompt, user);
    }

    // --- Политика raw_response (ADR-0014) ---

    [Fact]
    public void JournalRawResponse_SuccessAnalysisFirstAttempt_Null()
    {
        var result = Call(success: true, content: ChatContent);

        Assert.Null(result.JournalRawResponse(attemptNo: 1));
    }

    [Fact]
    public void JournalRawResponse_SuccessAnalysisRepeatedAttempt_Kept()
    {
        var result = Call(success: true, content: ChatContent);

        Assert.Equal(ChatContent, result.JournalRawResponse(attemptNo: 2));
    }

    [Fact]
    public void JournalRawResponse_FailedCall_KeptOnAnyAttempt()
    {
        var result = Call(success: false, content: ChatContent);

        Assert.Equal(ChatContent, result.JournalRawResponse(attemptNo: 1));
        Assert.Equal(ChatContent, result.JournalRawResponse(attemptNo: 2));
    }

    [Fact]
    public void JournalRawResponse_RepairPurpose_KeptEvenOnSuccess()
    {
        var result = Call(LlmCallPurpose.Repair, callNo: 2, success: true, content: ChatContent, mainTextSource: null);

        Assert.Equal(ChatContent, result.JournalRawResponse(attemptNo: 1));
        Assert.Null(result.MainTextSource);
    }

    [Fact]
    public void JournalRawResponse_NoContent_Null()
    {
        var failedWithoutContent = Call(success: false, content: null);
        var repairWithoutContent = Call(LlmCallPurpose.Repair, callNo: 2, success: true, content: null);

        Assert.Null(failedWithoutContent.JournalRawResponse(attemptNo: 2));
        Assert.Null(repairWithoutContent.JournalRawResponse(attemptNo: 3));
    }
}
