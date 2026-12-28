using System;
using System.Collections.Generic;
using System.Net;
using AiRecruiter.Analyzers;
using AiRecruiter.Models;

namespace AiRecruiter.Notifiers;

/// <summary>
/// Чистые функции телеграм-сообщения: сборка текста нового вида и
/// разбивка по лимиту Telegram (блок письма атомарен) без сети и
/// побочных эффектов. Отправка остаётся в TelegramNotifier, текст и
/// лимит — здесь.
/// </summary>
internal static class TelegramMessage
{
    /// <summary>Лимит длины одного сообщения Telegram в символах.</summary>
    internal const int MaxLength = 4096;

    private const string CoverLetterStub = "Cover letter not requested yet";
    private const string DefaultLabel = "Найдена вакансия!";
    private const string BlockOpen = "<blockquote expandable>";
    private const string BlockClose = "</blockquote>";

    /// <summary>
    /// Собирает текст сообщения: метка; оценка и комментарий; поля
    /// вакансии (вакансия, стек, компания, зарплата, опыт, занятость,
    /// формат работы, дата публикации); ссылка; письмо в blockquote
    /// expandable. Пустые и пробельные поля не выводятся целиком,
    /// значения экранируются HtmlEncode (разметка и метка — нет),
    /// блоки разделяются ровно одной пустой строкой, текст не
    /// обрезается.
    /// </summary>
    internal static string Build(Vacancy vacancy, AnalysisResult result, string priorityLabel)
    {
        var label = string.IsNullOrWhiteSpace(priorityLabel) ? DefaultLabel : priorityLabel;

        var scoreBlock = $"Оценка: {result.Score}/10";
        if (!string.IsNullOrWhiteSpace(result.Comment))
        {
            scoreBlock += $"\nКомментарий: {WebUtility.HtmlEncode(result.Comment)}";
        }

        var fields = new List<string>();
        AddField(fields, "Вакансия: ", vacancy.Title);
        AddField(fields, "Стек: ", vacancy.TechStack);
        AddField(fields, "Компания: ", vacancy.Company);
        AddField(fields, "Зарплата: ", vacancy.Salary);
        AddField(fields, "Опыт: ", vacancy.Experience);
        AddField(fields, "Занятость: ", vacancy.Employment);
        AddField(fields, "Формат работы: ", vacancy.WorkFormat);
        AddField(fields, "Дата публикации: ", vacancy.PublishedAt);

        var blocks = new List<string> { label, scoreBlock };
        if (fields.Count > 0)
        {
            blocks.Add(string.Join("\n", fields));
        }

        if (!string.IsNullOrWhiteSpace(vacancy.Link))
        {
            blocks.Add($"Ссылка: {WebUtility.HtmlEncode(vacancy.Link)}");
        }

        var coverLetter = result.CoverLetter.Replace("\\n", "\n");
        if (!string.IsNullOrWhiteSpace(coverLetter)
            && !string.Equals(coverLetter.Trim(), CoverLetterStub, StringComparison.OrdinalIgnoreCase))
        {
            blocks.Add($"<blockquote expandable>Сопроводительное письмо:\n{WebUtility.HtmlEncode(coverLetter)}</blockquote>");
        }

        return string.Join("\n\n", blocks);
    }

    /// <summary>
    /// Добавляет поле «label + HtmlEncode(value)»; пустое или пробельное
    /// значение поле пропускает целиком.
    /// </summary>
    private static void AddField(List<string> fields, string label, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            fields.Add($"{label}{WebUtility.HtmlEncode(value)}");
        }
    }

    /// <summary>
    /// Разбивает текст на части не длиннее maxLength. Вне блока
    /// blockquote expandable — жадная разбивка по границам строк,
    /// одиночная строка длиннее лимита режется принудительно без
    /// разрыва суррогатных пар и без расщепления HTML-сущности
    /// (граница сдвигается на начало `&`). Блок письма атомарен: целиком остаётся
    /// в текущей части, если помещается, иначе целиком переносится в
    /// следующую; блок длиннее лимита режется на сегменты (лимит минус
    /// длина обёртки), каждый сегмент оборачивается в собственный
    /// блок — обёртки дублируются by design. Завершающий перевод
    /// строки не даёт пустой части, пустой текст даёт пустой список;
    /// длина считается по string.Length. string.Join("\n", parts)
    /// восстанавливает текст, пока не было принудительного разреза
    /// строки или переполненного блока.
    /// </summary>
    internal static IReadOnlyList<string> Split(string text, int maxLength = MaxLength)
    {
        if (maxLength < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxLength), maxLength, "Лимит должен быть положительным.");
        }

        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<string>();
        }

        if (text.Length <= maxLength)
        {
            return new[] { text };
        }

        var open = text.IndexOf(BlockOpen, StringComparison.Ordinal);
        if (open < 0)
        {
            return SplitLines(text, maxLength);
        }

        var innerStart = open + BlockOpen.Length;
        var close = text.IndexOf(BlockClose, innerStart, StringComparison.Ordinal);
        if (close < 0)
        {
            // Незакрытый тег — блок не выделяется, обычная разбивка.
            return SplitLines(text, maxLength);
        }

        var blockEnd = close + BlockClose.Length;
        var parts = new List<string>(SplitLines(text[..open], maxLength));
        var block = text[open..blockEnd];

        if (block.Length > maxLength)
        {
            // Блок длиннее лимита: содержимое режется на сегменты,
            // каждый сегмент — собственный блок в отдельной части.
            MoveToNextPart(parts);
            var budget = Math.Max(1, maxLength - BlockOpen.Length - BlockClose.Length);
            foreach (var segment in SplitBlockContent(text[innerStart..close], budget))
            {
                parts.Add(BlockOpen + segment + BlockClose);
            }
        }
        else if (parts.Count > 0 && parts[^1].Length + block.Length <= maxLength)
        {
            // Блок целиком в текущую часть: стыковые переводы строк
            // уже внутри последней части после разбивки префикса.
            parts[^1] += block;
        }
        else
        {
            MoveToNextPart(parts);
            parts.Add(block);
        }

        AppendAfterBlock(text[blockEnd..], parts, maxLength);
        return parts;
    }

    /// <summary>
    /// Граница частей перед блоком: один стыковой перевод строки
    /// добавит string.Join, поэтому с конца текущей части снимается
    /// ровно один '\n'.
    /// </summary>
    private static void MoveToNextPart(List<string> parts)
    {
        if (parts.Count > 0 && parts[^1].EndsWith('\n'))
        {
            parts[^1] = parts[^1][..^1];
        }
    }

    /// <summary>
    /// Разбивка по границам строк вне блока: последний перевод строки,
    /// помещающийся в лимит (и не завершающий текст), иначе
    /// принудительный разрез; хвост добавляется, только если в нём есть
    /// символы, кроме одного завершающего перевода строки.
    /// </summary>
    private static List<string> SplitLines(string text, int maxLength)
    {
        var parts = new List<string>();
        var start = 0;
        while (text.Length - start > maxLength)
        {
            var end = FindSplitEnd(text, start, maxLength);
            parts.Add(text[start..end]);
            start = text[end] == '\n' ? end + 1 : end;
        }

        var tail = text[start..];
        if (tail.Length > 0 && tail != "\n")
        {
            parts.Add(tail);
        }

        return parts;
    }

    /// <summary>
    /// Сегменты содержимого переполненного блока: бюджет сегмента —
    /// maxLength минус длина обёртки; жадная разбивка по границам
    /// строк, одиночная строка длиннее бюджета режется принудительно
    /// без разрыва суррогатной пары и без расщепления HTML-сущности.
    /// На границе сегментов один '\n'
    /// добавит string.Join, поэтому сегменты вместе с ним
    /// восстанавливают содержимое блока, если не было принудительного
    /// разреза.
    /// </summary>
    private static List<string> SplitBlockContent(string content, int budget)
    {
        var segments = new List<string>();
        var current = string.Empty;
        var start = 0;
        while (start <= content.Length)
        {
            var end = content.IndexOf('\n', start);
            if (end < 0)
            {
                end = content.Length;
            }

            if (end - start > budget)
            {
                if (current.Length > 0)
                {
                    segments.Add(current);
                    current = string.Empty;
                }

                var position = start;
                while (end - position > budget)
                {
                    var cut = position + budget;
                    if (cut - position > 1
                        && char.IsHighSurrogate(content[cut - 1])
                        && char.IsLowSurrogate(content[cut]))
                    {
                        cut--;
                    }

                    cut = AdjustCutToEntity(content, position, cut);
                    segments.Add(content[position..cut]);
                    position = cut;
                }

                current = content[position..end];
            }
            else
            {
                var line = content[start..end];
                var candidate = current.Length == 0 ? line : current + "\n" + line;
                if (candidate.Length <= budget)
                {
                    current = candidate;
                }
                else
                {
                    segments.Add(current);
                    current = line;
                }
            }

            if (end == content.Length)
            {
                break;
            }

            start = end + 1;
        }

        if (current.Length > 0)
        {
            segments.Add(current);
        }

        return segments;
    }

    /// <summary>
    /// Хвост после закрывающего тега: в сообщениях Build всегда пуст.
    /// Для произвольного текста содержимое после блока продолжается
    /// разбивкой по границам строк; стыковые переводы строки уходят в
    /// конец предыдущей части, если помещаются, иначе в начало первой
    /// части хвоста (один '\n' на границе добавит string.Join).
    /// </summary>
    private static void AppendAfterBlock(string tail, List<string> parts, int maxLength)
    {
        var content = tail.TrimStart('\n');
        if (content.Length == 0)
        {
            return;
        }

        var junction = tail.Length - content.Length;
        var tailParts = SplitLines(content, maxLength);

        if (parts[^1].Length + junction + tailParts[0].Length <= maxLength)
        {
            parts[^1] += new string('\n', junction) + tailParts[0];
        }
        else
        {
            if (junction > 1)
            {
                tailParts[0] = tailParts[0].Insert(0, new string('\n', junction - 1));
            }

            parts.Add(tailParts[0]);
        }

        for (var i = 1; i < tailParts.Count; i++)
        {
            parts.Add(tailParts[i]);
        }
    }

    /// <summary>
    /// Конец следующей части: последний перевод строки, помещающийся в
    /// лимит (и не завершающий текст), иначе принудительный разрез с
    /// защитой суррогатной пары и HTML-сущности.
    /// </summary>
    private static int FindSplitEnd(string text, int start, int maxLength)
    {
        var limit = start + maxLength;
        for (var i = limit; i > start; i--)
        {
            if (text[i] == '\n' && i < text.Length - 1)
            {
                return i;
            }
        }

        var cut = limit;
        if (cut - start > 1
            && char.IsHighSurrogate(text[cut - 1])
            && char.IsLowSurrogate(text[cut]))
        {
            cut--;
        }

        return AdjustCutToEntity(text, start, cut);
    }

    /// <summary>
    /// Сдвигает принудительную границу разреза из незакрытой HTML-сущности
    /// (SEC-8-01): если последний `&` до границы не закрыт `;` до границы,
    /// граница переносится на этот `&` — сущность целиком уходит в
    /// следующую часть, и часть не заканчивается осколком вида `&lt`.
    /// Вызывается после защиты суррогатной пары; порядок обоснован тем,
    /// что `&` и символы сущности — ASCII и не могут быть половиной
    /// суррогатной пары, поэтому перенос на `&` пару не разрывает, а
    /// незакрытая сущность после сдвига пары всё равно переносится
    /// целиком. Сдвиг назад только укорачивает часть — лимит сохраняется;
    /// если `&` стоит в начале окна разреза (сущность не закрыта во всём
    /// окне), сдвиг дал бы пустую часть и зацикливание — граница не
    /// меняется, такой вход сам содержит незакрытую сущность.
    /// </summary>
    private static int AdjustCutToEntity(string text, int start, int cut)
    {
        var amp = text.LastIndexOf('&', cut - 1, cut - start);
        if (amp <= start || text.IndexOf(';', amp, cut - amp) >= 0)
        {
            return cut;
        }

        return amp;
    }
}
