using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AiRecruiter.Analyzers;
using AiRecruiter.Models;

namespace AiRecruiter.Notifiers;

public sealed class TelegramNotifier : IDisposable
{
    private readonly string _botToken;
    private readonly long _chatId;
    private readonly HttpClient _httpClient;

    public TelegramNotifier(string botToken, long chatId)
    {
        _botToken = botToken;
        _chatId = chatId;

        var proxyUrl = Environment.GetEnvironmentVariable("TELEGRAM_PROXY_URL");
        var proxyUser = Environment.GetEnvironmentVariable("TELEGRAM_PROXY_USER");
        var proxyPassword = Environment.GetEnvironmentVariable("TELEGRAM_PROXY_PASSWORD");

        HttpClientHandler handler;

        if (string.IsNullOrWhiteSpace(proxyUrl))
        {
            Logger.Log("[Telegram] Прокси не используется.");
            handler = new HttpClientHandler();
        }
        else
        {
            try
            {
                var uri = new Uri(proxyUrl);
                var proxy = new WebProxy(uri);

                if (!string.IsNullOrWhiteSpace(proxyUser))
                {
                    proxy.Credentials = new NetworkCredential(proxyUser, proxyPassword ?? string.Empty);
                    Logger.Log($"[Telegram] Прокси: {uri.Host}:{uri.Port} (с авторизацией)");
                }
                else
                {
                    Logger.Log($"[Telegram] Прокси: {uri.Host}:{uri.Port} (без авторизации)");
                }

                handler = new HttpClientHandler { Proxy = proxy, UseProxy = true };
            }
            catch (Exception ex)
            {
                Logger.Log($"[Telegram] ОШИБКА прокси: {ex.Message}");
                handler = new HttpClientHandler();
            }
        }

        _httpClient = new HttpClient(handler, disposeHandler: true);
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<bool> SendVacancyAsync(Vacancy vacancy, AnalysisResult result, string priorityLabel)
    {
        var message = TelegramMessage.Build(vacancy, result, priorityLabel);
        var parts = TelegramMessage.Split(message);

        Logger.Log(
            $"[Telegram] Отправка: score={result.Score} | label={priorityLabel} | частей={parts.Count} | длины=[{string.Join(", ", parts.Select(p => p.Length))}] | письмо={result.CoverLetter.Length} | techStack={vacancy.TechStack.Length}");

        return await SendPartsAsync(
            parts,
            part => SendSingleMessageAsync(part, false, $"{vacancy.Title} | {vacancy.Link}"));
    }

    public async Task<bool> SendParserAlertAsync(string message)
    {
        var preview = message.Length > 100 ? message[..100] : message;
        Logger.Log($"[Telegram] ALERT отправка: {preview}");

        return await SendSingleMessageAsync(message, disableWebPagePreview: true, "ALERT");
    }

    /// <summary>
    /// Единый транспорт отправки сообщения для вакансии и алерта:
    /// payload chat_id/text/parse_mode/disable_web_page_preview; не-2xx —
    /// лог ошибки и false; отмена пробрасывается; прочие исключения — лог
    /// и false. Тело сообщения и токен в лог не пишутся.
    /// </summary>
    private async Task<bool> SendSingleMessageAsync(string text, bool disableWebPagePreview, string logContext)
    {
        var payload = new
        {
            chat_id = _chatId,
            text,
            parse_mode = "HTML",
            disable_web_page_preview = disableWebPagePreview
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                $"https://api.telegram.org/bot{_botToken}/sendMessage",
                payload);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                Logger.Log($"[Telegram] ОШИБКА {response.StatusCode}: {errorBody} | {logContext}");
                return false;
            }

            Logger.Log($"[Telegram] OK: {logContext}");
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.Log($"[Telegram] ИСКЛЮЧЕНИЕ: {ex.Message} | {logContext}");
            return false;
        }
    }

    /// <summary>
    /// Последовательная отправка частей: пустой список — false без вызова
    /// делегата; первый false прекращает отправку оставшихся частей; все
    /// true — true; исключения делегата, включая отмену, пробрасываются.
    /// Состояние продолжения не хранится: повтор после частичного сбоя
    /// снова начинает с первой части.
    /// </summary>
    internal static async Task<bool> SendPartsAsync(IReadOnlyList<string> parts, Func<string, Task<bool>> sendPart)
    {
        if (parts.Count == 0)
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (!await sendPart(part))
            {
                return false;
            }
        }

        return true;
    }

    public void Dispose() => _httpClient.Dispose();
}
