using AiRecruiter.Storage;

namespace AiRecruiter.Models;

/// <summary>
/// Результат одного логического вызова GigaChat (ADR-0014): анализатор
/// отдаёт его после каждого вызова, sink пишет строку в llm_calls.
/// Content — сырое поле message.content; HttpAttempts — число POST
/// /chat/completions внутри вызова, 1..3, запрос токена не входит.
/// PromptVersion — версия system-промпта вызова (для repair — repair-промпта);
/// CandidateHash — хэш полного текста сводки, одинаков для всех вызовов прогона.
/// </summary>
public sealed record GigaChatCallResult(
    string Purpose,
    int CallNo,
    bool Success,
    string RequestModel,
    string? ResponseModel,
    string? Content,
    long? PromptTokens,
    long? CompletionTokens,
    long? TotalTokens,
    int HttpAttempts,
    string PromptText,
    string? MainTextSource,
    string PromptVersion,
    string CandidateHash)
{
    /// <summary>
    /// Политика raw_response (ADR-0014): сырой ответ пишется только для
    /// неудачного вызова, purpose = repair либо attempt_no &gt; 1; иначе NULL.
    /// AttemptNo — номер попытки записи: для analysis его вычисляет
    /// SaveLlmCall, для repair sink передаёт номер попытки анализа.
    /// </summary>
    public string? JournalRawResponse(int attemptNo) =>
        !Success || Purpose == LlmCallPurpose.Repair || attemptNo > 1 ? Content : null;
}
