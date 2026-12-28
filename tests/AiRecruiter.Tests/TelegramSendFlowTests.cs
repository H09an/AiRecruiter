using AiRecruiter;
using AiRecruiter.Analyzers;
using AiRecruiter.Models;
using AiRecruiter.Notifiers;
using AiRecruiter.Storage;
using Dapper;
using Microsoft.Data.Sqlite;

namespace AiRecruiter.Tests;

/// <summary>
/// SendAndRecordAsync и RetryPendingSendsAsync (шаг 8, S4): единая точка
/// «метка → отправка → запись статуса» для основного потока и retry,
/// сборка Vacancy из PendingSend с новыми полями и опускание пустых.
/// Временная БД, fake-делегат отправки; сеть и GigaChat не вызываются.
/// </summary>
public sealed class TelegramSendFlowTests : IDisposable
{
    private const string HotLabel = "🔥 откликаться";
    private const string ThinkLabel = "💭 на подумать";
    private const string SendableLink = "https://hh.ru/vacancy/1";

    private static readonly string[] DatabaseFileSuffixes =
        { string.Empty, "-wal", "-shm", "-journal" };

    private static readonly string[] TwoCallsSameLink = { SendableLink, SendableLink };

    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"vacancies_test_{Guid.NewGuid():N}.db");
    private readonly VacancyRepository _repository;

    public TelegramSendFlowTests()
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

    [Fact]
    public async Task SendAndRecord_Success_WritesSent()
    {
        _repository.Upsert(SendableRecord());
        var spy = new SendSpy(true);

        var sent = await Program.SendAndRecordAsync(
            _repository,
            spy.Next,
            MakeVacancy(),
            MakeResult(score: 8));

        Assert.True(sent);
        Assert.Equal(VacancyStatus.Sent, QueryStatus(SendableLink));
        Assert.Equal(8, QueryScore(SendableLink));
    }

    [Fact]
    public async Task SendAndRecord_Failure_WritesSendFailed()
    {
        _repository.Upsert(SendableRecord());
        var spy = new SendSpy(false);

        var sent = await Program.SendAndRecordAsync(
            _repository,
            spy.Next,
            MakeVacancy(),
            MakeResult(score: 8));

        Assert.False(sent);
        Assert.Equal(VacancyStatus.SendFailed, QueryStatus(SendableLink));
    }

    [Theory]
    [InlineData(10, HotLabel)]
    [InlineData(7, HotLabel)]
    [InlineData(6, ThinkLabel)]
    [InlineData(3, ThinkLabel)]
    public async Task SendAndRecord_LabelRule(int score, string expectedLabel)
    {
        var link = $"https://hh.ru/vacancy/{score}";
        _repository.Upsert(SendableRecord(link: link, score: score));
        var spy = new SendSpy(true);

        await Program.SendAndRecordAsync(
            _repository,
            spy.Next,
            MakeVacancy(link),
            MakeResult(score: score));

        var call = Assert.Single(spy.Calls);
        Assert.Equal(expectedLabel, call.Label);
    }

    [Fact]
    public async Task Retry_NewFieldsPopulated_MappedToVacancyAndMessage()
    {
        _repository.Upsert(SendableRecord());
        var spy = new SendSpy(true);

        await Program.RetryPendingSendsAsync(_repository, spy.Next, minScore: 7);

        var call = Assert.Single(spy.Calls);
        Assert.Equal("От 3 до 6 лет", call.Vacancy.Experience);
        Assert.Equal("Полная занятость", call.Vacancy.Employment);
        Assert.Equal("Удалённая работа", call.Vacancy.WorkFormat);
        Assert.Equal("2026-01-05T00:00:00+03:00", call.Vacancy.PublishedAt);
        Assert.Equal("QA engineer", call.Vacancy.Title);
        Assert.Equal(8, call.Result.Score);
        var message = TelegramMessage.Build(call.Vacancy, call.Result, call.Label);
        Assert.Contains("Опыт: От 3 до 6 лет", message);
        Assert.Contains("Занятость: Полная занятость", message);
        Assert.Contains("Формат работы: Удалённая работа", message);
        Assert.Contains("Дата публикации: 2026-01-05T00:00:00+03:00", message);
        Assert.Equal(VacancyStatus.Sent, QueryStatus(SendableLink));
    }

    [Fact]
    public async Task Retry_LegacyNullFields_EmptyNotShown()
    {
        _repository.Upsert(SendableRecord(
            link: "https://hh.ru/vacancy/legacy",
            experience: null,
            employment: null,
            workFormat: null,
            publishedAt: null));
        var spy = new SendSpy(true);

        await Program.RetryPendingSendsAsync(_repository, spy.Next, minScore: 7);

        var call = Assert.Single(spy.Calls);
        Assert.Equal(string.Empty, call.Vacancy.Experience);
        Assert.Equal(string.Empty, call.Vacancy.Employment);
        Assert.Equal(string.Empty, call.Vacancy.WorkFormat);
        Assert.Equal(string.Empty, call.Vacancy.PublishedAt);
        var message = TelegramMessage.Build(call.Vacancy, call.Result, call.Label);
        Assert.DoesNotContain("Опыт:", message);
        Assert.DoesNotContain("Занятость:", message);
        Assert.DoesNotContain("Формат работы:", message);
        Assert.DoesNotContain("Дата публикации:", message);
        Assert.Equal(VacancyStatus.Sent, QueryStatus("https://hh.ru/vacancy/legacy"));
    }

    [Fact]
    public async Task Retry_BelowThreshold_AnalyzedLow_NoSend()
    {
        _repository.Upsert(SendableRecord(score: 5));
        var spy = new SendSpy(true);

        await Program.RetryPendingSendsAsync(_repository, spy.Next, minScore: 7);

        Assert.Empty(spy.Calls);
        Assert.Equal(VacancyStatus.AnalyzedLow, QueryStatus(SendableLink));
        Assert.Equal(5, QueryScore(SendableLink));
    }

    [Fact]
    public async Task Retry_AfterFailure_ResendsOnNextRun()
    {
        _repository.Upsert(SendableRecord(score: 8));
        var spy = new SendSpy(false, true);

        await Program.RetryPendingSendsAsync(_repository, spy.Next, minScore: 7);

        Assert.Equal(VacancyStatus.SendFailed, QueryStatus(SendableLink));
        Assert.Equal(
            SendableLink,
            Assert.Single(_repository.GetPendingSendRetries()).Link);

        await Program.RetryPendingSendsAsync(_repository, spy.Next, minScore: 7);

        Assert.Equal(TwoCallsSameLink, spy.Calls.Select(call => call.Vacancy.Link).ToArray());
        Assert.Equal(VacancyStatus.Sent, QueryStatus(SendableLink));
    }

    [Theory]
    [InlineData(7, HotLabel)]
    [InlineData(6, ThinkLabel)]
    public async Task Retry_LabelRule(int score, string expectedLabel)
    {
        var link = $"https://hh.ru/vacancy/{score}";
        _repository.Upsert(SendableRecord(link: link, score: score));
        var spy = new SendSpy(true);

        await Program.RetryPendingSendsAsync(_repository, spy.Next, minScore: 6);

        var call = Assert.Single(spy.Calls);
        Assert.Equal(expectedLabel, call.Label);
        Assert.Equal(VacancyStatus.Sent, QueryStatus(link));
    }

    /// <summary>Строка send_failed/analyzed_ok с сохранённым анализом.</summary>
    private static VacancyRecord SendableRecord(
        string link = SendableLink,
        int? score = 8,
        string? comment = "Комментарий анализа",
        string? experience = "От 3 до 6 лет",
        string? employment = "Полная занятость",
        string? workFormat = "Удалённая работа",
        string? publishedAt = "2026-01-05T00:00:00+03:00") => new(
            Link: link,
            EmployerId: null,
            Title: "QA engineer",
            Company: "Company",
            Salary: "100 000 ₽",
            Score: score,
            Status: VacancyStatus.SendFailed,
            FirstSeen: "2026-01-01T00:00:00.0000000Z",
            AnalyzedAt: "2026-01-01T01:00:00.0000000Z",
            FailReason: null,
            Comment: comment,
            CoverLetter: "Сопроводительное письмо",
            TechStack: "Python, pytest",
            Experience: experience,
            Employment: employment,
            WorkFormat: workFormat,
            PublishedAt: publishedAt);

    private static Vacancy MakeVacancy(string? link = null) => new()
    {
        Link = link ?? SendableLink,
        Title = "QA engineer",
        Company = "Company",
        Salary = "100 000 ₽",
        TechStack = "Python, pytest",
    };

    private static AnalysisResult MakeResult(int score) => new()
    {
        Score = score,
        Comment = "Подходит по стеку",
        CoverLetter = "Готов к обсуждению",
    };

    private string? QueryStatus(string link)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        return connection.ExecuteScalar<string>(
            "SELECT status FROM vacancies WHERE link = @link",
            new { link });
    }

    private int? QueryScore(string link)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        return connection.ExecuteScalar<int?>(
            "SELECT score FROM vacancies WHERE link = @link",
            new { link });
    }

    /// <summary>
    /// Fake-делегат отправки: возвращает заготовленные результаты по порядку;
    /// лишний вызов даёт InvalidOperationException, что ловит лишнюю отправку.
    /// </summary>
    private sealed class SendSpy
    {
        public readonly List<(Vacancy Vacancy, AnalysisResult Result, string Label)> Calls = new();
        private readonly Queue<bool> _results;

        public SendSpy(params bool[] results) => _results = new Queue<bool>(results);

        public Task<bool> Next(Vacancy vacancy, AnalysisResult result, string label)
        {
            Calls.Add((vacancy, result, label));
            return Task.FromResult(_results.Dequeue());
        }
    }
}
