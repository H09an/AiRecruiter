using System.Data;
using System.Globalization;
using System.Text;
using Dapper;
using Microsoft.Data.Sqlite;

namespace AiRecruiter.Storage;

/// <summary>
/// Запись о вакансии в SQLite. Status — одна из строк статуса жизненного цикла
/// (см. VacancyStatus). Comment/CoverLetter/TechStack — сохранённый результат
/// анализа, необходимый для повторной отправки без GigaChat. Счётчик попыток
/// attempts в записи не передаётся: его меняет только SaveAnalysis.
/// </summary>
internal sealed record VacancyRecord(
    string Link,
    string? EmployerId,
    string? Title,
    string? Company,
    string? Salary,
    int? Score,
    string Status,
    string FirstSeen,
    string? AnalyzedAt,
    string? FailReason,
    string? Comment = null,
    string? CoverLetter = null,
    string? TechStack = null,
    string? Experience = null,
    string? Employment = null,
    string? WorkFormat = null,
    string? PublishedAt = null,
    string? Description = null);

/// <summary>
/// Строка журнала llm_calls: один логический вызов GigaChat (см. ADR-0014).
/// AttemptNo в записи не передаётся: для analysis и иных purpose журнальный
/// номер MAX(attempt_no)+1 по (link, purpose) вычисляет SaveLlmCall в одной
/// транзакции со вставкой; для repair номер попытки анализа передаётся
/// вторым аргументом SaveLlmCall. vacancies.attempts не читается и не
/// меняется. CreatedAt проставляется в момент записи.
/// </summary>
internal sealed record LlmCallRecord(
    string Link,
    int CallNo,
    string Purpose,
    string PromptVersion,
    string CandidateHash,
    string RequestModel,
    string? ResponseModel,
    string? PromptText,
    string? RawResponse,
    long? PromptTokens,
    long? CompletionTokens,
    long? TotalTokens,
    int HttpAttempts,
    string? MainTextSource);

/// <summary>
/// Версия system-промпта для prompt_versions. Version — sha256-<16 hex> от
/// текста; вставка INSERT OR IGNORE, существующие версии не перезаписываются.
/// </summary>
internal sealed record PromptVersionRecord(
    string Version,
    string Kind,
    string SystemPrompt);

/// <summary>
/// Сводка кандидата для candidate_profiles. Hash — sha256 от полного текста
/// candidate_summary.md; вставка INSERT OR IGNORE, одна строка на hash.
/// </summary>
internal sealed record CandidateProfileRecord(
    string Hash,
    string Text);

/// <summary>Константы значений purpose таблицы llm_calls.</summary>
internal static class LlmCallPurpose
{
    /// <summary>Основной анализ вакансии.</summary>
    public const string Analysis = "analysis";

    /// <summary>Повторный вызов с инструкцией ремонта JSON.</summary>
    public const string Repair = "repair";

    /// <summary>Сопроводительное письмо; запись появляется с шага 3.3.</summary>
    public const string Letter = "letter";
}

/// <summary>Константы значений kind таблицы prompt_versions.</summary>
internal static class PromptVersionKind
{
    /// <summary>Базовый system-промпт анализа.</summary>
    public const string System = "system";

    /// <summary>System-промпт с инструкцией ремонта JSON.</summary>
    public const string Repair = "repair";

    /// <summary>System-промпт письма; появляется с шага 3.3.</summary>
    public const string Letter = "letter";
}

/// <summary>Константы значений main_text_source таблицы llm_calls (ADR-0012).</summary>
internal static class MainTextSource
{
    /// <summary>Блок ПОЛНОЕ ОПИСАНИЕ собран из description.</summary>
    public const string Description = "description";

    /// <summary>Блоки собраны из секций requirements.</summary>
    public const string Requirements = "requirements";
}

/// <summary>
/// Хранилище состояния вакансий в SQLite (vacancies.db). Соединение открывается
/// на каждую операцию; повторная обработка существующей ссылки запрещена —
/// GetAllLinks возвращает ВСЕ строки, включая filtered_*.
/// </summary>
internal sealed class VacancyRepository
{
    /// <summary>Лимит длины fail_reason.</summary>
    internal const int FailReasonMaxLength = 500;

    /// <summary>Число неудачных попыток анализа, после которых ставится analysis_abandoned.</summary>
    internal const int MaxAnalysisAttempts = 3;

    /// <summary>Лимит raw_response в llm_calls, байты UTF-8 (64 КБ).</summary>
    internal const int RawResponseMaxBytes = 65536;

    private readonly string _connectionString;

    public VacancyRepository(string databasePath)
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
        }.ToString();
    }

    public void Initialize()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        connection.Execute("""
            CREATE TABLE IF NOT EXISTS vacancies (
                link TEXT PRIMARY KEY,
                employer_id TEXT,
                title TEXT,
                company TEXT,
                salary TEXT,
                score INTEGER,
                status TEXT NOT NULL,
                first_seen TEXT NOT NULL,
                analyzed_at TEXT,
                fail_reason TEXT,
                comment TEXT,
                cover_letter TEXT,
                tech_stack TEXT,
                experience TEXT,
                employment TEXT,
                work_format TEXT,
                published_at TEXT,
                description TEXT,
                attempts INTEGER NOT NULL DEFAULT 0
            );
            """, transaction: transaction);

        // Устаревшая таблица ключ-значение больше не используется: удаляем её.
        connection.Execute("DROP TABLE IF EXISTS meta", transaction: transaction);

        // Миграция legacy-схемы: добавляем отсутствующие колонки анализа.
        var existingColumns = connection
            .Query<string>("SELECT name FROM pragma_table_info('vacancies')", transaction: transaction)
            .AsList();

        foreach (var column in new[]
                 {
                     "comment", "cover_letter", "tech_stack",
                     "experience", "employment", "work_format", "published_at",
                     "description", "attempts",
                 })
        {
            if (existingColumns.Contains(column, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            var alterSql = column switch
            {
                "comment" => "ALTER TABLE vacancies ADD COLUMN comment TEXT",
                "cover_letter" => "ALTER TABLE vacancies ADD COLUMN cover_letter TEXT",
                "tech_stack" => "ALTER TABLE vacancies ADD COLUMN tech_stack TEXT",
                "experience" => "ALTER TABLE vacancies ADD COLUMN experience TEXT",
                "employment" => "ALTER TABLE vacancies ADD COLUMN employment TEXT",
                "work_format" => "ALTER TABLE vacancies ADD COLUMN work_format TEXT",
                "published_at" => "ALTER TABLE vacancies ADD COLUMN published_at TEXT",
                "description" => "ALTER TABLE vacancies ADD COLUMN description TEXT",
                "attempts" => "ALTER TABLE vacancies ADD COLUMN attempts INTEGER NOT NULL DEFAULT 0",
                _ => throw new InvalidOperationException($"Нет ветки миграции для колонки {column}"),
            };

            connection.Execute(alterSql, transaction: transaction);
        }

        // Legacy-записи, готовые к повторной отправке, но без сохранённого анализа:
        // повторная отправка невозможна, переводим в analysis_failed для переанализа.
        // Литералы статусов здесь — история миграции; тест на legacy-схеме сохраняется.
        connection.Execute(
            """
            UPDATE vacancies
            SET status = 'analysis_failed',
                fail_reason = 'migrated: no saved analysis'
            WHERE status IN ('send_failed','analyzed_ok')
              AND (score IS NULL OR comment IS NULL OR TRIM(comment) = '')
            """, transaction: transaction);

        // Sweep на старте прогона: analysis_failed с исчерпанным лимитом попыток
        // переводится в analysis_abandoned. fail_reason и description сохраняются.
        connection.Execute(
            $"""
            UPDATE vacancies
            SET status = @{nameof(VacancyStatus.AnalysisAbandoned)}
            WHERE status = @{nameof(VacancyStatus.AnalysisFailed)}
              AND attempts >= 3
            """,
            new
            {
                AnalysisAbandoned = VacancyStatus.AnalysisAbandoned,
                AnalysisFailed = VacancyStatus.AnalysisFailed,
            },
            transaction: transaction);

        // Журнал вызовов GigaChat и справочные таблицы (ADR-0014): DDL в той же
        // транзакции, что и схема vacancies; повторный вызов ничего не меняет.
        connection.Execute("""
            CREATE TABLE IF NOT EXISTS llm_calls (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                link TEXT NOT NULL,
                attempt_no INTEGER NOT NULL,
                call_no INTEGER NOT NULL,
                purpose TEXT NOT NULL,
                prompt_version TEXT NOT NULL,
                candidate_hash TEXT NOT NULL,
                request_model TEXT NOT NULL,
                response_model TEXT,
                prompt_text TEXT,
                raw_response TEXT,
                prompt_tokens INTEGER,
                completion_tokens INTEGER,
                total_tokens INTEGER,
                http_attempts INTEGER NOT NULL,
                main_text_source TEXT,
                created_at TEXT NOT NULL,
                UNIQUE(link, purpose, attempt_no, call_no)
            );
            CREATE INDEX IF NOT EXISTS idx_llm_calls_link ON llm_calls(link);
            CREATE INDEX IF NOT EXISTS idx_llm_calls_created_at ON llm_calls(created_at);
            CREATE TABLE IF NOT EXISTS prompt_versions (
                version TEXT PRIMARY KEY,
                kind TEXT NOT NULL,
                system_prompt TEXT NOT NULL,
                created_at TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS candidate_profiles (
                hash TEXT PRIMARY KEY,
                text TEXT NOT NULL,
                created_at TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS idx_vacancies_status_analyzed_at
                ON vacancies(status, analyzed_at);
            """, transaction: transaction);

        transaction.Commit();
    }

    public IReadOnlyCollection<string> GetAllLinks()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection.Query<string>("SELECT link FROM vacancies").AsList();
    }

    public void Upsert(VacancyRecord record)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        connection.Execute("""
            INSERT INTO vacancies (link, employer_id, title, company, salary, score, status, first_seen, analyzed_at, fail_reason, comment, cover_letter, tech_stack, experience, employment, work_format, published_at, description)
            VALUES (@Link, @EmployerId, @Title, @Company, @Salary, @Score, @Status, @FirstSeen, @AnalyzedAt, @FailReason, @Comment, @CoverLetter, @TechStack, @Experience, @Employment, @WorkFormat, @PublishedAt, @Description)
            ON CONFLICT(link) DO UPDATE SET
                employer_id = @EmployerId,
                title = @Title,
                company = @Company,
                salary = @Salary,
                score = @Score,
                status = @Status,
                analyzed_at = @AnalyzedAt,
                fail_reason = @FailReason,
                comment = @Comment,
                cover_letter = @CoverLetter,
                tech_stack = @TechStack,
                experience = @Experience,
                employment = @Employment,
                work_format = @WorkFormat,
                published_at = @PublishedAt,
                description = @Description
            """, record);
    }

    /// <summary>
    /// Сохраняет запись до анализа или отфильтрованную: статусы new,
    /// filtered_stopword, filtered_salary. Счётчик attempts сохраняет (в INSERT
    /// колонка не входит — работает DEFAULT 0, при конфликте не обновляется);
    /// description, analyzed_at, fail_reason, score, comment, cover_letter
    /// обнуляются значениями записи.
    /// </summary>
    public void SaveFiltered(VacancyRecord record)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        connection.Execute("""
            INSERT INTO vacancies (link, employer_id, title, company, salary, score, status, first_seen, analyzed_at, fail_reason, comment, cover_letter, tech_stack, experience, employment, work_format, published_at, description)
            VALUES (@Link, @EmployerId, @Title, @Company, @Salary, @Score, @Status, @FirstSeen, @AnalyzedAt, @FailReason, @Comment, @CoverLetter, @TechStack, @Experience, @Employment, @WorkFormat, @PublishedAt, @Description)
            ON CONFLICT(link) DO UPDATE SET
                employer_id = @EmployerId,
                title = @Title,
                company = @Company,
                salary = @Salary,
                score = @Score,
                status = @Status,
                analyzed_at = @AnalyzedAt,
                fail_reason = @FailReason,
                comment = @Comment,
                cover_letter = @CoverLetter,
                tech_stack = @TechStack,
                experience = @Experience,
                employment = @Employment,
                work_format = @WorkFormat,
                published_at = @PublishedAt,
                description = @Description
            """, record);
    }

    /// <summary>
    /// Сохраняет результат анализа (analysis_failed, analyzed_low, analyzed_ok)
    /// и увеличивает attempts на 1 в той же транзакции. Причины обрезаются до
    /// 500 символов. Если после увеличения attempts >= 3, а анализ не удался
    /// (status = analysis_failed), в той же транзакции ставится
    /// analysis_abandoned; fail_reason и description сохраняются.
    /// Возвращает итоговый статус и число попыток.
    /// </summary>
    public (string Status, int Attempts) SaveAnalysis(VacancyRecord record)
    {
        var failReason = record.FailReason is null
            ? null
            : record.FailReason.Length <= FailReasonMaxLength
                ? record.FailReason
                : record.FailReason[..FailReasonMaxLength];

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        connection.Execute("""
            INSERT INTO vacancies (link, employer_id, title, company, salary, score, status, first_seen, analyzed_at, fail_reason, comment, cover_letter, tech_stack, experience, employment, work_format, published_at, description, attempts)
            VALUES (@Link, @EmployerId, @Title, @Company, @Salary, @Score, @Status, @FirstSeen, @AnalyzedAt, @FailReason, @Comment, @CoverLetter, @TechStack, @Experience, @Employment, @WorkFormat, @PublishedAt, @Description, 1)
            ON CONFLICT(link) DO UPDATE SET
                employer_id = @EmployerId,
                title = @Title,
                company = @Company,
                salary = @Salary,
                score = @Score,
                status = @Status,
                analyzed_at = @AnalyzedAt,
                fail_reason = @FailReason,
                comment = @Comment,
                cover_letter = @CoverLetter,
                tech_stack = @TechStack,
                experience = @Experience,
                employment = @Employment,
                work_format = @WorkFormat,
                published_at = @PublishedAt,
                description = @Description,
                attempts = attempts + 1
            """,
            new
            {
                record.Link,
                record.EmployerId,
                record.Title,
                record.Company,
                record.Salary,
                record.Score,
                record.Status,
                record.FirstSeen,
                record.AnalyzedAt,
                FailReason = failReason,
                record.Comment,
                record.CoverLetter,
                record.TechStack,
                record.Experience,
                record.Employment,
                record.WorkFormat,
                record.PublishedAt,
                record.Description,
            },
            transaction);

        connection.Execute(
            $"""
            UPDATE vacancies
            SET status = @{nameof(VacancyStatus.AnalysisAbandoned)}
            WHERE link = @link
              AND status = @{nameof(VacancyStatus.AnalysisFailed)}
              AND attempts >= @maxAttempts
            """,
            new
            {
                link = record.Link,
                AnalysisAbandoned = VacancyStatus.AnalysisAbandoned,
                AnalysisFailed = VacancyStatus.AnalysisFailed,
                maxAttempts = MaxAnalysisAttempts,
            },
            transaction);

        var row = connection.QuerySingle<(string Status, int Attempts)>(
            "SELECT status, attempts FROM vacancies WHERE link = @link",
            new { link = record.Link },
            transaction);

        transaction.Commit();
        return row;
    }

    public void SetStatus(string link, string status, int? score = null, string? failReason = null)
    {
        // analyzed_at обновляется только для статусов, связанных с анализом и отправкой.
        var now = status is VacancyStatus.AnalyzedLow
            or VacancyStatus.AnalyzedOk
            or VacancyStatus.Sent
            or VacancyStatus.SendFailed
            or VacancyStatus.AnalysisFailed
            ? DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            : null;

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        connection.Execute(
            $"""
            UPDATE vacancies
            SET status = @status,
                score = COALESCE(@score, score),
                fail_reason = @failReason,
                analyzed_at = COALESCE(@now, analyzed_at)
            WHERE link = @link
            """,
            new { link, status, score, failReason, now });
    }

    public IReadOnlyDictionary<int, int> GetScoreDistribution()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        var rows = connection.Query<(int Score, int Count)>(
            "SELECT score AS Item1, COUNT(*) AS Item2 FROM vacancies WHERE score BETWEEN 1 AND 10 GROUP BY score").AsList();

        return rows.ToDictionary(row => row.Score, row => row.Count);
    }

    /// <summary>
    /// Ссылки, которые не анализируют и не отправляют повторно. Строится по
    /// исключению: пропускается всё, кроме new и analysis_failed (он подлежит
    /// переанализу); analysis_abandoned, seen и остальные терминальные статусы
    /// входят.
    /// </summary>
    public IReadOnlyCollection<string> GetLinksToSkip()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection
            .Query<string>(
                "SELECT link FROM vacancies WHERE status NOT IN (@New, @AnalysisFailed)",
                new
                {
                    New = VacancyStatus.New,
                    AnalysisFailed = VacancyStatus.AnalysisFailed,
                })
            .AsList();
    }

    /// <summary>
    /// Запись для повторной отправки без GigaChat: поля сообщения и анализа
    /// из vacancies. Link не-nullable; Score объявлен int? и не null — SQL
    /// фильтрует score IS NOT NULL; retry-поля EmployerId,
    /// Status, FirstSeen, AnalyzedAt, FailReason в запись не входят.
    /// </summary>
    internal sealed record PendingSend(
        string Link,
        string? Title,
        string? Company,
        string? Salary,
        int? Score,
        string? Comment,
        string? CoverLetter,
        string? TechStack,
        string? Experience,
        string? Employment,
        string? WorkFormat,
        string? PublishedAt);

    /// <summary>
    /// Записи, готовые к повторной отправке без GigaChat: send_failed/analyzed_ok
    /// с сохранёнными score и comment. analysis_failed не входит. NULL в
    /// колонках experience, employment, work_format, published_at возвращается
    /// как null; подстановку пустых строк делает отправитель.
    /// </summary>
    public IReadOnlyList<PendingSend> GetPendingSendRetries()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        var rows = connection.Query(
            """
            SELECT link,title,company,salary,score,comment,cover_letter,tech_stack,
                   experience,employment,work_format,published_at
            FROM vacancies
            WHERE status IN (@SendFailed, @AnalyzedOk)
              AND score IS NOT NULL
              AND comment IS NOT NULL AND TRIM(comment) <> ''
            ORDER BY analyzed_at, link
            """,
            new
            {
                SendFailed = VacancyStatus.SendFailed,
                AnalyzedOk = VacancyStatus.AnalyzedOk,
            }).AsList();

        return rows.Select(row => new PendingSend(
            Link: (string)row.link,
            Title: (string?)row.title,
            Company: (string?)row.company,
            Salary: (string?)row.salary,
            Score: (int?)row.score,
            Comment: (string?)row.comment,
            CoverLetter: (string?)row.cover_letter,
            TechStack: (string?)row.tech_stack,
            Experience: (string?)row.experience,
            Employment: (string?)row.employment,
            WorkFormat: (string?)row.work_format,
            PublishedAt: (string?)row.published_at)).AsList();
    }

    /// <summary>
    /// Единственная точка записи вызова в llm_calls. Для analysis и иных
    /// purpose журнальный attempt_no вычисляется как MAX(attempt_no)+1 по
    /// (link, purpose) (ADR-0014, вариант B) в той же транзакции со вставкой:
    /// vacancies.attempts не читается и не меняется. Для repair attemptNo
    /// обязателен: это номер попытки анализа, к которой относится repair
    /// (ADR-0014); repair переиспользует номер своего analysis, независимый
    /// MAX+1 по (link, purpose = repair) недопустим — отсутствие номера даёт
    /// ArgumentException. raw_response обрезается до RawResponseMaxBytes байт
    /// UTF-8 без разрыва символа. Возвращает attempt_no записанной строки.
    /// </summary>
    public int SaveLlmCall(LlmCallRecord record, int? attemptNo = null)
    {
        if (attemptNo is null && record.Purpose == LlmCallPurpose.Repair)
        {
            throw new ArgumentException(
                "Для purpose = repair attemptNo обязателен: repair переиспользует номер попытки своего analysis (ADR-0014).",
                nameof(attemptNo));
        }

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var stored = attemptNo
            ?? NextAttemptNo(connection, transaction, record.Link, record.Purpose) + 1;

        connection.Execute(
            """
            INSERT INTO llm_calls
                (link, attempt_no, call_no, purpose, prompt_version, candidate_hash,
                 request_model, response_model, prompt_text, raw_response,
                 prompt_tokens, completion_tokens, total_tokens, http_attempts,
                 main_text_source, created_at)
            VALUES
                (@Link, @AttemptNo, @CallNo, @Purpose, @PromptVersion, @CandidateHash,
                 @RequestModel, @ResponseModel, @PromptText, @RawResponse,
                 @PromptTokens, @CompletionTokens, @TotalTokens, @HttpAttempts,
                 @MainTextSource, @CreatedAt)
            """,
            new
            {
                record.Link,
                AttemptNo = stored,
                record.CallNo,
                record.Purpose,
                record.PromptVersion,
                record.CandidateHash,
                record.RequestModel,
                record.ResponseModel,
                record.PromptText,
                RawResponse = TruncateUtf8Bytes(record.RawResponse, RawResponseMaxBytes),
                record.PromptTokens,
                record.CompletionTokens,
                record.TotalTokens,
                record.HttpAttempts,
                record.MainTextSource,
                CreatedAt = UtcNow(),
            },
            transaction);

        transaction.Commit();
        return (int)stored;
    }

    /// <summary>
    /// Счётчик попыток по (link, purpose) из llm_calls: MAX(attempt_no)+1
    /// (ADR-0014, вариант B); по purpose = analysis определяет номер
    /// следующей попытки анализа, vacancies.attempts не используется. Номер
    /// repair-строки этим методом не вычисляется: repair переиспользует
    /// номер попытки своего анализа. Для ссылок и purpose, которых ещё нет
    /// в журнале, возвращает 1.
    /// </summary>
    public int GetNextAttemptNo(string link, string purpose)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return (int)NextAttemptNo(connection, null, link, purpose) + 1;
    }

    /// <summary>
    /// Записывает версию system-промпта в prompt_versions через INSERT OR
    /// IGNORE: существующая версия (по version) не перезаписывается — текст
    /// и kind старой версии неизменны. Возвращает true, если строка вставлена.
    /// </summary>
    public bool SavePromptVersion(PromptVersionRecord record)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        var inserted = connection.Execute(
            """
            INSERT OR IGNORE INTO prompt_versions (version, kind, system_prompt, created_at)
            VALUES (@Version, @Kind, @SystemPrompt, @CreatedAt)
            """,
            new
            {
                record.Version,
                record.Kind,
                record.SystemPrompt,
                CreatedAt = UtcNow(),
            });

        return inserted > 0;
    }

    /// <summary>
    /// Записывает сводку кандидата в candidate_profiles через INSERT OR IGNORE:
    /// одна строка на hash; при сводке с уже известным hash текст не
    /// обновляется. Возвращает true, если строка вставлена.
    /// </summary>
    public bool SaveCandidateProfile(CandidateProfileRecord record)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        var inserted = connection.Execute(
            """
            INSERT OR IGNORE INTO candidate_profiles (hash, text, created_at)
            VALUES (@Hash, @Text, @CreatedAt)
            """,
            new
            {
                record.Hash,
                record.Text,
                CreatedAt = UtcNow(),
            });

        return inserted > 0;
    }

    /// <summary>
    /// MAX(attempt_no) по (link, purpose) из llm_calls; без строк — 0.
    /// Внутри SaveLlmCall вызывается в транзакции со вставкой, чтобы номер
    /// был согласован с уже записанными строками.
    /// </summary>
    private static long NextAttemptNo(
        SqliteConnection connection,
        IDbTransaction? transaction,
        string link,
        string purpose)
    {
        return connection.ExecuteScalar<long?>(
            "SELECT MAX(attempt_no) FROM llm_calls WHERE link = @link AND purpose = @purpose",
            new { link, purpose },
            transaction) ?? 0;
    }

    /// <summary>
    /// Обрезает строку до maxBytes байт UTF-8 без разрыва символа: граница
    /// сдвигается назад до байта, не являющегося продолжением (10xxxxxx), —
    /// декодируемый префикс остаётся валидным UTF-8.
    /// </summary>
    private static string? TruncateUtf8Bytes(string? text, int maxBytes)
    {
        if (text is null)
        {
            return null;
        }

        if (Encoding.UTF8.GetByteCount(text) <= maxBytes)
        {
            return text;
        }

        var bytes = Encoding.UTF8.GetBytes(text);
        var cut = maxBytes;
        while (cut > 0 && (bytes[cut] & 0xC0) == 0x80)
        {
            cut--;
        }

        return Encoding.UTF8.GetString(bytes, 0, cut);
    }

    private static string UtcNow() => DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
}
