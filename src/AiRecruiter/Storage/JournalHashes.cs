using System.Security.Cryptography;
using System.Text;

namespace AiRecruiter.Storage;

/// <summary>
/// Короткие хэши журнала (ADR-0014): версия system/repair-промпта для
/// prompt_versions и хэш сводки кандидата для candidate_profiles. Формат
/// sha256-&lt;16 hex&gt; — первые 16 hex-символов SHA-256 от UTF-8 текста;
/// одинаковый текст даёт одинаковый хэш, вставка INSERT OR IGNORE не
/// перезаписывает существующую строку.
/// </summary>
internal static class JournalHashes
{
    /// <summary>Версия промпта по полному тексту system-промпта.</summary>
    public static string PromptVersion(string systemPromptText) => ShortSha256(systemPromptText);

    /// <summary>Хэш полного текста сводки кандидата (candidate_summary.md).</summary>
    public static string CandidateHash(string candidateSummaryText) => ShortSha256(candidateSummaryText);

    private static string ShortSha256(string text) =>
        "sha256-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant()[..16];
}
