using System.Text;
using AiRecruiter.Storage;
using Dapper;
using Microsoft.Data.Sqlite;

namespace AiRecruiter.Tests;

/// <summary>
/// Журнал llm_calls и таблицы prompt_versions / candidate_profiles: схема с
/// нуля, идемпотентность Initialize, уникальный ключ логического вызова,
/// журнальный attempt_no, лимит raw_response, неизменность версий промпта
/// и одна строка на hash сводки (ADR-0014).
/// </summary>
public sealed class LlmJournalTests : IDisposable
{
    private static readonly string[] DatabaseFileSuffixes = { string.Empty, "-wal", "-shm", "-journal" };

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"llm_journal_test_{Guid.NewGuid():N}.db");
    private readonly VacancyRepository _repository;

    public LlmJournalTests()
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

    private static LlmCallRecord Call(
        string link = "https://hh.ru/vacancy/1",
        int callNo = 1,
        string purpose = LlmCallPurpose.Analysis,
        string? responseModel = "GigaChat-Max",
        string? promptText = "СИНТЕТИЧЕСКИЙ ПРОМПТ",
        string? rawResponse = null,
        long? promptTokens = 100,
        long? completionTokens = 50,
        long? totalTokens = 150,
        int httpAttempts = 1,
        string? mainTextSource = MainTextSource.Description,
        string promptVersion = "sha256-1111111111111111",
        string candidateHash = "sha256-2222222222222222") => new(
            Link: link,
            CallNo: callNo,
            Purpose: purpose,
            PromptVersion: promptVersion,
            CandidateHash: candidateHash,
            RequestModel: "GigaChat",
            ResponseModel: responseModel,
            PromptText: promptText,
            RawResponse: rawResponse,
            PromptTokens: promptTokens,
            CompletionTokens: completionTokens,
            TotalTokens: totalTokens,
            HttpAttempts: httpAttempts,
            MainTextSource: mainTextSource);

    private long ScalarLong(string sql, object? param = null)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        return connection.ExecuteScalar<long?>(sql, param) ?? 0;
    }

    private long? ScalarLongOrNull(string sql, object? param = null)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        return connection.ExecuteScalar<long?>(sql, param);
    }

    private string? ScalarString(string sql, object? param = null)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        return connection.ExecuteScalar<string?>(sql, param);
    }

    private static string? ScalarStringFor(string databasePath, string sql, object? param = null)
    {
        using var connection = new SqliteConnection($"Data Source={databasePath}");
        connection.Open();
        return connection.ExecuteScalar<string?>(sql, param);
    }

    private static long ScalarLongFor(string databasePath, string sql, object? param = null)
    {
        using var connection = new SqliteConnection($"Data Source={databasePath}");
        connection.Open();
        return connection.ExecuteScalar<long?>(sql, param) ?? 0;
    }

    private void Execute(string sql, object? param = null)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        connection.Execute(sql, param);
    }

    [Fact]
    public void Initialize_CreatesJournalTables_WithAllColumns()
    {
        Assert.Equal(17, ScalarLong("SELECT COUNT(*) FROM pragma_table_info('llm_calls')"));
        Assert.Equal(4, ScalarLong("SELECT COUNT(*) FROM pragma_table_info('prompt_versions')"));
        Assert.Equal(3, ScalarLong("SELECT COUNT(*) FROM pragma_table_info('candidate_profiles')"));

        foreach (var column in new[]
                 {
                     "id", "link", "attempt_no", "call_no", "purpose", "prompt_version",
                     "candidate_hash", "request_model", "response_model", "prompt_text",
                     "raw_response", "prompt_tokens", "completion_tokens", "total_tokens",
                     "http_attempts", "main_text_source", "created_at",
                 })
        {
            Assert.Equal(
                column,
                ScalarString(
                    "SELECT name FROM pragma_table_info('llm_calls') WHERE name = @column",
                    new { column }));
        }
    }

    [Fact]
    public void Initialize_CreatesIndexes_AndUniqueKeyOnLogicalCall()
    {
        foreach (var index in new[] { "idx_llm_calls_link", "idx_llm_calls_created_at" })
        {
            Assert.Equal(
                "llm_calls",
                ScalarString(
                    "SELECT tbl_name FROM sqlite_master WHERE type = 'index' AND name = @index",
                    new { index }));
        }

        Assert.Equal(
            "vacancies",
            ScalarString(
                "SELECT tbl_name FROM sqlite_master WHERE type = 'index' AND name = 'idx_vacancies_status_analyzed_at'"));

        var tableSql = ScalarString("SELECT sql FROM sqlite_master WHERE type = 'table' AND name = 'llm_calls'");

        Assert.Contains("UNIQUE(link, purpose, attempt_no, call_no)", tableSql ?? string.Empty);
    }

    [Fact]
    public void SaveLlmCall_StoresAllColumns()
    {
        var attemptNo = _repository.SaveLlmCall(Call());

        Assert.Equal(1, attemptNo);
        Assert.Equal("analysis", ScalarString("SELECT purpose FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT attempt_no FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT call_no FROM llm_calls"));
        Assert.Equal("sha256-1111111111111111", ScalarString("SELECT prompt_version FROM llm_calls"));
        Assert.Equal("sha256-2222222222222222", ScalarString("SELECT candidate_hash FROM llm_calls"));
        Assert.Equal("GigaChat", ScalarString("SELECT request_model FROM llm_calls"));
        Assert.Equal("GigaChat-Max", ScalarString("SELECT response_model FROM llm_calls"));
        Assert.Equal("СИНТЕТИЧЕСКИЙ ПРОМПТ", ScalarString("SELECT prompt_text FROM llm_calls"));
        Assert.Null(ScalarString("SELECT raw_response FROM llm_calls"));
        Assert.Equal(100, ScalarLong("SELECT prompt_tokens FROM llm_calls"));
        Assert.Equal(50, ScalarLong("SELECT completion_tokens FROM llm_calls"));
        Assert.Equal(150, ScalarLong("SELECT total_tokens FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT http_attempts FROM llm_calls"));
        Assert.Equal("description", ScalarString("SELECT main_text_source FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT id FROM llm_calls"));
        Assert.NotNull(ScalarString("SELECT created_at FROM llm_calls"));

        _repository.SaveLlmCall(Call(
            purpose: LlmCallPurpose.Repair,
            callNo: 2,
            responseModel: null,
            promptText: null,
            rawResponse: "сырой ответ вызова",
            promptTokens: null,
            completionTokens: null,
            totalTokens: null,
            mainTextSource: null), attemptNo: 1);

        // attempt_no repair — номер попытки связанного analysis (ADR-0014):
        // repair переиспользует его, а не считает по своему purpose.
        Assert.Equal(1, ScalarLong("SELECT attempt_no FROM llm_calls WHERE call_no = 2"));
        Assert.Equal(LlmCallPurpose.Repair, ScalarString("SELECT purpose FROM llm_calls WHERE call_no = 2"));
        Assert.Null(ScalarString("SELECT response_model FROM llm_calls WHERE call_no = 2"));
        Assert.Null(ScalarString("SELECT prompt_text FROM llm_calls WHERE call_no = 2"));
        Assert.Equal(
            "сырой ответ вызова",
            ScalarString("SELECT raw_response FROM llm_calls WHERE call_no = 2"));
        Assert.Null(ScalarLongOrNull("SELECT prompt_tokens FROM llm_calls WHERE call_no = 2"));
        Assert.Null(ScalarLongOrNull("SELECT completion_tokens FROM llm_calls WHERE call_no = 2"));
        Assert.Null(ScalarLongOrNull("SELECT total_tokens FROM llm_calls WHERE call_no = 2"));
        Assert.Null(ScalarString("SELECT main_text_source FROM llm_calls WHERE call_no = 2"));
    }

    [Fact]
    public void SaveLlmCall_DuplicateLogicalCall_UniqueKeyRejected()
    {
        _repository.SaveLlmCall(Call());

        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var exception = Assert.Throws<SqliteException>(() => connection.Execute(
            """
            INSERT INTO llm_calls
                (link, attempt_no, call_no, purpose, prompt_version, candidate_hash, request_model, http_attempts, created_at)
            VALUES
                (@link, 1, 1, @purpose, 'sha256-x', 'sha256-y', 'GigaChat', 1, '2026-01-01T00:00:00.0000000Z')
            """,
            new
            {
                link = "https://hh.ru/vacancy/1",
                purpose = LlmCallPurpose.Analysis,
            }));

        Assert.Contains("UNIQUE constraint failed", exception.Message);
    }

    [Fact]
    public void SaveLlmCall_SameAttemptAndCallNo_DifferentPurpose_NoConflict()
    {
        _repository.SaveLlmCall(Call());

        var attemptNo = _repository.SaveLlmCall(Call(purpose: LlmCallPurpose.Letter, callNo: 1));

        Assert.Equal(1, attemptNo);
        Assert.Equal(2, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
    }

    [Fact]
    public void SaveLlmCall_AssignsAttemptNo_PerLinkAndPurpose()
    {
        Assert.Equal(1, _repository.SaveLlmCall(Call()));
        Assert.Equal(2, _repository.SaveLlmCall(Call()));

        // Repair не считает по своему purpose: номер передаётся явно —
        // номер попытки связанного analysis (ADR-0014).
        Assert.Equal(
            2,
            _repository.SaveLlmCall(Call(purpose: LlmCallPurpose.Repair, callNo: 2), attemptNo: 2));
        Assert.Equal(1, _repository.SaveLlmCall(Call(link: "https://hh.ru/vacancy/2")));

        Assert.Equal(3, _repository.GetNextAttemptNo("https://hh.ru/vacancy/1", LlmCallPurpose.Analysis));
        Assert.Equal(1, _repository.GetNextAttemptNo("https://hh.ru/vacancy/1", LlmCallPurpose.Letter));
        Assert.Equal(1, _repository.GetNextAttemptNo("https://hh.ru/vacancy/3", LlmCallPurpose.Analysis));
    }

    [Fact]
    public void SaveLlmCall_RepairWithoutAttemptNo_RejectedWithClearError()
    {
        // Контракт ADR-0014: repair переиспользует номер попытки своего
        // analysis, независимый MAX+1 по (link, repair) недопустим.
        var exception = Assert.Throws<ArgumentException>(() => _repository.SaveLlmCall(
            Call(purpose: LlmCallPurpose.Repair, callNo: 2)));

        Assert.Contains("repair", exception.Message);
        Assert.Contains("attemptNo", exception.Message);
        Assert.Equal(0, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
    }

    [Fact]
    public void SaveLlmCall_IgnoresVacanciesAttempts()
    {
        _repository.Upsert(new VacancyRecord(
            Link: "https://hh.ru/vacancy/1",
            EmployerId: null,
            Title: null,
            Company: null,
            Salary: null,
            Score: null,
            Status: VacancyStatus.New,
            FirstSeen: "2026-01-01T00:00:00.0000000Z",
            AnalyzedAt: null,
            FailReason: null));

        Execute("UPDATE vacancies SET attempts = 7 WHERE link = 'https://hh.ru/vacancy/1'");
        Assert.Equal(
            7,
            ScalarLong("SELECT attempts FROM vacancies WHERE link = 'https://hh.ru/vacancy/1'"));

        Assert.Equal(1, _repository.SaveLlmCall(Call()));
        Assert.Equal(2, _repository.SaveLlmCall(Call()));

        Assert.Equal(
            7,
            ScalarLong("SELECT attempts FROM vacancies WHERE link = 'https://hh.ru/vacancy/1'"));
    }

    [Fact]
    public void SaveLlmCall_RawResponseOverLimit_TrimsAtSymbolBoundary()
    {
        // Кириллица: 40 000 символов 'ы' — 80 000 байт UTF-8, выше лимита 65 536.
        _repository.SaveLlmCall(Call(rawResponse: new string('ы', 40000)));

        var stored = ScalarString("SELECT raw_response FROM llm_calls WHERE attempt_no = 1");
        Assert.NotNull(stored);
        var trimmed = stored ?? string.Empty;
        Assert.Equal(new string('ы', 32768), trimmed);
        Assert.Equal(65536, Encoding.UTF8.GetByteCount(trimmed));

        // Смешанная строка: 65 534 байта 'ы' плюс эмодзи (4 байта) — обрезка
        // не разрывает четырёхбайтовый символ.
        _repository.SaveLlmCall(Call(rawResponse: new string('ы', 32767) + "🙂"));

        var storedMixed = ScalarString("SELECT raw_response FROM llm_calls WHERE attempt_no = 2");
        Assert.NotNull(storedMixed);
        var trimmedMixed = storedMixed ?? string.Empty;
        Assert.Equal(new string('ы', 32767), trimmedMixed);
        Assert.Equal(65534, Encoding.UTF8.GetByteCount(trimmedMixed));
    }

    [Fact]
    public void SaveLlmCall_RawResponseAtLimit_KeptAsIs_NullStaysNull()
    {
        _repository.SaveLlmCall(Call(rawResponse: new string('ы', 32768)));

        Assert.Equal(
            new string('ы', 32768),
            ScalarString("SELECT raw_response FROM llm_calls WHERE attempt_no = 1"));

        _repository.SaveLlmCall(Call(rawResponse: null));

        Assert.Null(ScalarString("SELECT raw_response FROM llm_calls WHERE attempt_no = 2"));
    }

    [Fact]
    public void SavePromptVersion_InsertOrIgnore_KeepsOldVersionImmutable()
    {
        Assert.True(_repository.SavePromptVersion(new PromptVersionRecord(
            "sha256-1111111111111111", PromptVersionKind.System, "первая версия промпта")));

        Assert.False(_repository.SavePromptVersion(new PromptVersionRecord(
            "sha256-1111111111111111", PromptVersionKind.Repair, "вторая версия промпта")));

        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM prompt_versions"));
        Assert.Equal("system", ScalarString("SELECT kind FROM prompt_versions"));
        Assert.Equal("первая версия промпта", ScalarString("SELECT system_prompt FROM prompt_versions"));
        Assert.NotNull(ScalarString("SELECT created_at FROM prompt_versions"));
    }

    [Fact]
    public void SaveCandidateProfile_KeepsFirstRowPerHash()
    {
        Assert.True(_repository.SaveCandidateProfile(new CandidateProfileRecord(
            "sha256-3333333333333333", "Синтетическая сводка кандидата")));

        Assert.False(_repository.SaveCandidateProfile(new CandidateProfileRecord(
            "sha256-3333333333333333", "Другая синтетическая сводка")));

        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM candidate_profiles"));
        Assert.Equal(
            "Синтетическая сводка кандидата",
            ScalarString("SELECT text FROM candidate_profiles"));

        Assert.True(_repository.SaveCandidateProfile(new CandidateProfileRecord(
            "sha256-4444444444444444", "Вторая синтетическая сводка")));

        Assert.Equal(2, ScalarLong("SELECT COUNT(*) FROM candidate_profiles"));
    }

    [Fact]
    public void Initialize_SecondRun_IsIdempotentForJournal()
    {
        _repository.SaveLlmCall(Call());
        _repository.SavePromptVersion(new PromptVersionRecord(
            "sha256-1111111111111111", PromptVersionKind.System, "текст промпта"));
        _repository.SaveCandidateProfile(new CandidateProfileRecord(
            "sha256-2222222222222222", "Синтетическая сводка"));

        _repository.Initialize();
        _repository.Initialize();

        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM llm_calls"));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM prompt_versions"));
        Assert.Equal(1, ScalarLong("SELECT COUNT(*) FROM candidate_profiles"));
        Assert.Equal("Синтетическая сводка", ScalarString("SELECT text FROM candidate_profiles"));
        Assert.Equal(17, ScalarLong("SELECT COUNT(*) FROM pragma_table_info('llm_calls')"));
        Assert.Equal(3, ScalarLong("SELECT COUNT(*) FROM pragma_index_list('llm_calls')"));
        Assert.Equal(
            1,
            ScalarLong(
                "SELECT COUNT(*) FROM pragma_index_list('vacancies') WHERE name = 'idx_vacancies_status_analyzed_at'"));
    }

    [Fact]
    public void Initialize_LegacyDatabase_AddsJournalTablesWithoutRowLoss()
    {
        var legacyPath = Path.Combine(Path.GetTempPath(), $"llm_journal_test_{Guid.NewGuid():N}.db");
        try
        {
            using (var connection = new SqliteConnection($"Data Source={legacyPath}"))
            {
                connection.Open();
                connection.Execute("""
                    CREATE TABLE vacancies (
                        link TEXT PRIMARY KEY,
                        employer_id TEXT,
                        title TEXT,
                        company TEXT,
                        salary TEXT,
                        score INTEGER,
                        status TEXT NOT NULL,
                        first_seen TEXT NOT NULL,
                        analyzed_at TEXT,
                        fail_reason TEXT
                    );
                    INSERT INTO vacancies (link, status, first_seen) VALUES
                        ('https://hh.ru/vacancy/1', 'seen', '2026-01-01T00:00:00.0000000Z'),
                        ('https://hh.ru/vacancy/2', 'analyzed_low', '2026-01-01T00:00:00.0000000Z');
                    """);
            }

            var repository = new VacancyRepository(legacyPath);
            repository.Initialize();

            foreach (var table in new[] { "llm_calls", "prompt_versions", "candidate_profiles" })
            {
                Assert.Equal(
                    table,
                    ScalarStringFor(
                        legacyPath,
                        "SELECT name FROM sqlite_master WHERE type = 'table' AND name = @table",
                        new { table }));
            }

            Assert.Equal(2, ScalarLongFor(legacyPath, "SELECT COUNT(*) FROM vacancies"));
            Assert.Equal(
                "https://hh.ru/vacancy/1",
                ScalarStringFor(
                    legacyPath,
                    "SELECT link FROM vacancies WHERE link = 'https://hh.ru/vacancy/1'"));
        }
        finally
        {
            foreach (var suffix in DatabaseFileSuffixes)
            {
                var path = legacyPath + suffix;
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}
