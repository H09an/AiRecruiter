using AiRecruiter.Analyzers;
using AiRecruiter.Models;
using AiRecruiter.Notifiers;

namespace AiRecruiter.Tests;

/// <summary>
/// Чистые функции телеграм-сообщения: порядок строк, пропуск пустых
/// полей, экранирование HTML и разбивка по лимиту 4096.
/// Синтетические данные, без сети.
/// </summary>
public sealed class TelegramMessageTests
{
    private static Vacancy MakeVacancy() => new()
    {
        Title = "Младший разработчик",
        Company = "Acme",
        Salary = "100 000 руб.",
        Link = "https://hh.ru/vacancy/1",
        TechStack = "C#, SQL",
        Experience = "От 1 года",
        Employment = "Полная занятость",
        WorkFormat = "Удалённо",
        PublishedAt = "28.12.2026",
    };

    [Fact]
    public void Build_OrderAndLabels_AllFields()
    {
        var result = new AnalysisResult
        {
            Score = 7,
            Comment = "Подходит по стеку",
            CoverLetter = "Готов к обсуждению",
        };

        var message = TelegramMessage.Build(MakeVacancy(), result, "Отклик: высокий приоритет");

        var expected = """
            Отклик: высокий приоритет

            Оценка: 7/10
            Комментарий: Подходит по стеку

            Вакансия: Младший разработчик
            Стек: C#, SQL
            Компания: Acme
            Зарплата: 100 000 руб.
            Опыт: От 1 года
            Занятость: Полная занятость
            Формат работы: Удалённо
            Дата публикации: 28.12.2026

            Ссылка: https://hh.ru/vacancy/1

            <blockquote expandable>Сопроводительное письмо:
            Готов к обсуждению</blockquote>
            """;

        Assert.Equal(expected, message);
    }

    [Fact]
    public void Build_EmptyFields_Omitted()
    {
        var vacancy = new Vacancy
        {
            Title = "Младший разработчик",
            Link = "https://hh.ru/vacancy/1",
            Company = "   ",
            Salary = "\t",
            TechStack = string.Empty,
            Experience = string.Empty,
            Employment = "  ",
            WorkFormat = "\n",
            PublishedAt = " ",
        };
        var result = new AnalysisResult { Score = 5, Comment = "  ", CoverLetter = string.Empty };

        var message = TelegramMessage.Build(vacancy, result, string.Empty);

        var expected = """
            Найдена вакансия!

            Оценка: 5/10

            Вакансия: Младший разработчик

            Ссылка: https://hh.ru/vacancy/1
            """;

        Assert.Equal(expected, message);
        Assert.DoesNotContain("\n\n\n", message, StringComparison.Ordinal);
        Assert.False(message.EndsWith('\n'), "Хвостовая пустая строка.");
    }

    [Fact]
    public void Build_EncodesHtml()
    {
        const string poison = "<b>&\"'</b>";
        var vacancy = new Vacancy
        {
            Title = poison + "t",
            Company = poison + "c",
            Salary = poison + "s",
            TechStack = poison + "st",
            Experience = poison + "e",
            Employment = poison + "emp",
            WorkFormat = poison + "wf",
            PublishedAt = poison + "d",
            Link = "https://hh.ru/v?a=1&b=2<c>",
        };
        var result = new AnalysisResult { Score = 3, Comment = poison + "cm", CoverLetter = poison + "cl" };

        var message = TelegramMessage.Build(vacancy, result, "Метка");
        const string encoded = "&lt;b&gt;&amp;&quot;&#39;";

        Assert.DoesNotContain("<b>", message, StringComparison.Ordinal);
        Assert.EndsWith("</blockquote>", message, StringComparison.Ordinal);
        Assert.Contains(
            "<blockquote expandable>Сопроводительное письмо:\n" + encoded,
            message,
            StringComparison.Ordinal);

        var lines = new[]
        {
            "Комментарий: " + encoded,
            "Вакансия: " + encoded,
            "Стек: " + encoded,
            "Компания: " + encoded,
            "Зарплата: " + encoded,
            "Опыт: " + encoded,
            "Занятость: " + encoded,
            "Формат работы: " + encoded,
            "Дата публикации: " + encoded,
            "Ссылка: https://hh.ru/v?a=1&amp;b=2&lt;c&gt;",
        };
        foreach (var line in lines)
        {
            Assert.Contains(line, message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Build_CoverLetterStub_Omitted()
    {
        var vacancy = MakeVacancy();
        var letters = new[]
        {
            "Cover letter not requested yet",
            "  cover LETTER not requested yet  ",
            string.Empty,
            "   ",
        };

        foreach (var letter in letters)
        {
            var result = new AnalysisResult { Score = 6, Comment = "ок", CoverLetter = letter };
            var message = TelegramMessage.Build(vacancy, result, "Метка");

            Assert.DoesNotContain("blockquote", message, StringComparison.Ordinal);
            Assert.DoesNotContain("Сопроводительное письмо", message, StringComparison.Ordinal);
            Assert.DoesNotContain("\n\n\n", message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Build_CoverLetterBlockquote_Expandable_Escaped()
    {
        var result = new AnalysisResult
        {
            Score = 8,
            Comment = "ок",
            CoverLetter = "Привет!\\nГотов <b>&обсудить</b>",
        };

        var message = TelegramMessage.Build(MakeVacancy(), result, "Метка");

        Assert.EndsWith(
            "\n\n<blockquote expandable>Сопроводительное письмо:\nПривет!\nГотов &lt;b&gt;&amp;обсудить&lt;/b&gt;</blockquote>",
            message,
            StringComparison.Ordinal);
        Assert.DoesNotContain("<b>", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_EmptyPriorityLabel_Fallback()
    {
        var vacancy = MakeVacancy();
        var result = new AnalysisResult { Score = 7, Comment = "ок", CoverLetter = string.Empty };

        foreach (var label in new[] { string.Empty, "   " })
        {
            var message = TelegramMessage.Build(vacancy, result, label);

            Assert.StartsWith("Найдена вакансия!", message, StringComparison.Ordinal);
            Assert.DoesNotContain("\n\n\n", message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Split_ExactLimit_SinglePart()
    {
        var text = new string('a', TelegramMessage.MaxLength);

        var parts = TelegramMessage.Split(text);

        Assert.Equal(text, Assert.Single(parts));
    }

    [Fact]
    public void Split_OverLimit_SplitsByLines()
    {
        var line = new string('l', 400);
        var text = string.Join("\n\n", Enumerable.Repeat(line, 12));

        Assert.True(text.Length > TelegramMessage.MaxLength, "Фикстура должна превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.True(parts.Count >= 2, "Текст больше лимита — минимум две части.");
        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.Equal(text, string.Join("\n", parts));
        Assert.All(parts, p => Assert.False(p.StartsWith('\n'), "Часть начинается с пустой строки."));
        Assert.All(parts, p => Assert.True(p.Length > 0, "Пустая часть в результате."));
    }

    [Fact]
    public void Split_WorstCase_Comment800_Stack2000_Title200()
    {
        var title = new string('T', 200);
        var stack = new string('S', 2000);
        var comment = new string('C', 800);
        var vacancy = new Vacancy
        {
            Title = title,
            TechStack = stack,
            Company = "Acme",
            Salary = "100 000 – 150 000 руб.",
            Experience = "От 3 лет",
            Employment = "Полная занятость",
            WorkFormat = "Удалённо",
            PublishedAt = "28.12.2026",
            Link = "https://hh.ru/vacancy/123456",
        };
        var result = new AnalysisResult
        {
            Score = 9,
            Comment = comment,
            CoverLetter = "Привет!\\nСпасибо.",
        };
        const string label = "Отклик: высокий приоритет";

        var message = TelegramMessage.Build(vacancy, result, label);
        var parts = TelegramMessage.Split(message);

        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        if (message.Length > TelegramMessage.MaxLength)
        {
            Assert.True(parts.Count >= 2, "Сообщение не поместилось — минимум две части.");
        }
        else
        {
            Assert.Single(parts);
        }

        Assert.StartsWith(label, parts[0], StringComparison.Ordinal);
        Assert.True(
            parts.Any(p => p.Contains("Вакансия: " + title, StringComparison.Ordinal)),
            "Заголовок не сохранён полностью.");
        Assert.True(
            parts.Any(p => p.Contains("Комментарий: " + comment, StringComparison.Ordinal)),
            "Комментарий не сохранён полностью.");
        Assert.True(
            parts.Any(p => p.Contains("Стек: " + stack, StringComparison.Ordinal)),
            "Стек не сохранён полностью.");
        Assert.Contains("Ссылка: https://hh.ru/vacancy/123456", parts[^1], StringComparison.Ordinal);
        Assert.Contains("<blockquote expandable>Сопроводительное письмо:", parts[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void Split_SingleLineOverLimit_HardSplit()
    {
        var text = new string('x', 5000);

        var parts = TelegramMessage.Split(text);

        Assert.Equal(2, parts.Count);
        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.Equal(text, string.Concat(parts));
        Assert.Equal(TelegramMessage.MaxLength, parts[0].Length);
    }

    [Fact]
    public void Split_SurrogatePair_NotBroken()
    {
        const string emoji = "\uD83D\uDE00";
        var text = new string('a', TelegramMessage.MaxLength - 1) + emoji + new string('b', 10);

        Assert.True(text.Length > TelegramMessage.MaxLength, "Фикстура должна превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.True(parts.Count >= 2, "Ожидается минимум две части.");
        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.Equal(text, string.Concat(parts));
        Assert.All(parts, p =>
        {
            for (var i = 0; i < p.Length; i++)
            {
                if (char.IsHighSurrogate(p[i]))
                {
                    Assert.True(
                        i + 1 < p.Length && char.IsLowSurrogate(p[i + 1]),
                        "Высокий суррогат без пары внутри части.");
                }

                Assert.False(
                    char.IsLowSurrogate(p[i]) && (i == 0 || !char.IsHighSurrogate(p[i - 1])),
                    "Непарный низкий суррогат.");
            }
        });
    }

    [Fact]
    public void Split_ManyLines_ThreeParts()
    {
        var line = new string('m', 200);
        var text = string.Join("\n", Enumerable.Repeat(line, 100));

        Assert.True(text.Length > 2 * TelegramMessage.MaxLength, "Фикстура должна превышать два лимита.");

        var parts = TelegramMessage.Split(text);

        Assert.True(parts.Count >= 3, "Ожидается минимум три части.");
        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.Equal(text, string.Join("\n", parts));
        Assert.All(parts, p => Assert.True(p.Length > 0, "Пустая часть в результате."));
    }

    [Fact]
    public void Split_TrailingNewline_NoEmptyPart()
    {
        var line = new string('t', 1500);
        var text = line + "\n" + line + "\n" + line + "\n";

        Assert.True(text.Length > TelegramMessage.MaxLength, "Фикстура должна превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.All(parts, p => Assert.True(p.Length > 0, "Пустая часть в результате."));
        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.Equal(text, string.Join("\n", parts));

        var shortParts = TelegramMessage.Split("ab\n");
        Assert.Equal("ab\n", Assert.Single(shortParts));
    }

    [Fact]
    public void Split_Empty_EmptyList()
    {
        Assert.Empty(TelegramMessage.Split(string.Empty));
    }

    [Fact]
    public void Split_ExactLimitTrailingNewline_NoEmptyPart()
    {
        var text = new string('a', TelegramMessage.MaxLength) + "\n";

        var parts = TelegramMessage.Split(text);

        var part = Assert.Single(parts);
        Assert.Equal(text[..^1], part);
        Assert.All(parts, p => Assert.True(p.Length > 0, "Пустая часть в результате."));
    }

    [Fact]
    public void Split_BlockquoteFits_JoinedToCurrentPart()
    {
        const string open = "<blockquote expandable>";
        const string close = "</blockquote>";
        var line = new string('l', 1500);
        var block = open + "Сопроводительное письмо:\n" + new string('w', 860) + close;
        var text = line + "\n" + line + "\n" + line + "\n\n" + block;

        Assert.True(text.Length > TelegramMessage.MaxLength, "Фикстура должна превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.Equal(text, string.Join("\n", parts));
        Assert.All(parts, p => Assert.True(p.Length > 0, "Пустая часть в результате."));
        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.Equal(1, CountOccurrences(parts[1], open));
        Assert.Equal(1, CountOccurrences(parts[1], close));
        Assert.Contains(block, parts[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Split_Blockquote_MovedToNextPart_WhenNotFit()
    {
        const string open = "<blockquote expandable>";
        const string close = "</blockquote>";
        var line = new string('l', 2000);
        var block = open + "Сопроводительное письмо:\n" + new string('w', 3960) + close;
        var text = line + "\n\n" + line + "\n\n" + block;

        Assert.True(text.Length > TelegramMessage.MaxLength, "Фикстура должна превышать лимит.");
        Assert.True(block.Length <= TelegramMessage.MaxLength, "Блок должен помещаться в часть целиком.");

        var parts = TelegramMessage.Split(text);

        Assert.Equal(text, string.Join("\n", parts));
        Assert.All(parts, p => Assert.True(p.Length > 0, "Пустая часть в результате."));
        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.DoesNotContain(open, parts[0], StringComparison.Ordinal);
        Assert.Equal(block, parts[1]);
        Assert.Equal(1, CountOccurrences(parts[1], open));
        Assert.Equal(1, CountOccurrences(parts[1], close));
    }

    [Fact]
    public void Split_LetterOverLimit_Rewrap_BalancedTags()
    {
        const string open = "<blockquote expandable>";
        const string close = "</blockquote>";
        const string header = "Сопроводительное письмо:";
        var letter = string.Join("\n", Enumerable.Repeat(new string('w', 150), 30));
        var content = header + "\n" + letter;
        var block = open + content + close;
        var text = "Найдена вакансия!\n\nОценка: 9/10\n\nСсылка: https://hh.ru/vacancy/1\n\n" + block;

        Assert.True(block.Length > TelegramMessage.MaxLength, "Блок должен превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.All(parts, p => Assert.True(p.Length > 0, "Пустая часть в результате."));
        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.True(parts.Count >= 3, "Ожидается префикс и минимум две части с блоком.");
        Assert.Equal(0, CountOccurrences(parts[0], open));
        Assert.Contains("Найдена вакансия!", parts[0], StringComparison.Ordinal);
        Assert.Contains("Оценка: 9/10", parts[0], StringComparison.Ordinal);
        Assert.Contains("Ссылка: https://hh.ru/vacancy/1", parts[0], StringComparison.Ordinal);

        var inner = new List<string>();
        foreach (var part in parts.Skip(1))
        {
            Assert.StartsWith(open, part, StringComparison.Ordinal);
            Assert.EndsWith(close, part, StringComparison.Ordinal);
            Assert.Equal(1, CountOccurrences(part, open));
            Assert.Equal(1, CountOccurrences(part, close));
            inner.Add(part[open.Length..^close.Length]);
        }

        Assert.Equal(content, string.Join("\n", inner));
    }

    [Fact]
    public void Split_BlockOverflow_SingleLineHardSplit_SurrogateSafe()
    {
        const string open = "<blockquote expandable>";
        const string close = "</blockquote>";
        const string header = "Сопроводительное письмо:";
        const string emoji = "\uD83D\uDE00";
        var longLine = new string('x', 4059) + emoji + new string('y', 939);
        var content = header + "\n" + longLine;
        var block = open + content + close;
        var text = "Метка\n\nСсылка: https://hh.ru/vacancy/1\n\n" + block;

        Assert.True(block.Length > TelegramMessage.MaxLength, "Блок должен превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.All(parts, p => Assert.True(p.Length > 0, "Пустая часть в результате."));
        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.Equal(0, CountOccurrences(parts[0], open));
        Assert.StartsWith("Метка", parts[0], StringComparison.Ordinal);

        var inner = new List<string>();
        foreach (var part in parts.Skip(1))
        {
            Assert.StartsWith(open, part, StringComparison.Ordinal);
            Assert.EndsWith(close, part, StringComparison.Ordinal);
            Assert.Equal(1, CountOccurrences(part, open));
            Assert.Equal(1, CountOccurrences(part, close));
            inner.Add(part[open.Length..^close.Length]);

            for (var i = 0; i < part.Length; i++)
            {
                if (char.IsHighSurrogate(part[i]))
                {
                    Assert.True(
                        i + 1 < part.Length && char.IsLowSurrogate(part[i + 1]),
                        "Высокий суррогат без пары внутри части.");
                }

                Assert.False(
                    char.IsLowSurrogate(part[i]) && (i == 0 || !char.IsHighSurrogate(part[i - 1])),
                    "Непарный низкий суррогат.");
            }
        }

        var budget = TelegramMessage.MaxLength - open.Length - close.Length;
        Assert.Equal(content.Insert(header.Length + 1 + budget - 1, "\n"), string.Join("\n", inner));
    }

    [Fact]
    public void Split_SingleLine_EntityAtCut_MovedToNextPart()
    {
        var text = new string('a', TelegramMessage.MaxLength - 2) + "&lt;" + new string('b', 20);

        Assert.True(text.Length > TelegramMessage.MaxLength, "Фикстура должна превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.Equal(text, string.Concat(parts));
        Assert.All(parts, p => Assert.False(HasOpenEntityTail(p), "Незакрытая сущность в конце части."));
        Assert.Equal(new string('a', TelegramMessage.MaxLength - 2), parts[0]);
        Assert.StartsWith("&lt;", parts[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Split_SingleLine_NumericEntityAtCut_MovedToNextPart()
    {
        var text = new string('a', TelegramMessage.MaxLength - 4) + "&#x27;" + new string('b', 20);

        Assert.True(text.Length > TelegramMessage.MaxLength, "Фикстура должна превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.Equal(text, string.Concat(parts));
        Assert.All(parts, p => Assert.False(HasOpenEntityTail(p), "Незакрытая сущность в конце части."));
        Assert.StartsWith("&#x27;", parts[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Split_SingleLine_EntityInsidePart_KeepsHardSplit()
    {
        var text = new string('a', 4000) + "&lt;" + new string('b', 300);

        var parts = TelegramMessage.Split(text);

        Assert.Equal(2, parts.Count);
        Assert.Equal(TelegramMessage.MaxLength, parts[0].Length);
        Assert.Equal(text, string.Concat(parts));
        Assert.All(parts, p => Assert.False(HasOpenEntityTail(p), "Незакрытая сущность в конце части."));
    }

    [Fact]
    public void Split_SingleLine_SurrogateBeforeEntityAtCut_PairIntact()
    {
        const string emoji = "\uD83D\uDE00";
        var text = new string('a', TelegramMessage.MaxLength - 4) + emoji + "&lt;" + new string('b', 20);

        Assert.True(text.Length > TelegramMessage.MaxLength, "Фикстура должна превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.Equal(text, string.Concat(parts));
        Assert.All(parts, p => Assert.False(HasOpenEntityTail(p), "Незакрытая сущность в конце части."));
        Assert.Equal(new string('a', TelegramMessage.MaxLength - 4) + emoji, parts[0]);
        Assert.StartsWith("&lt;", parts[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Split_SingleLine_AmpersandAtStart_NoSemicolon_Terminates()
    {
        var text = "&" + new string('a', 5000);

        var parts = TelegramMessage.Split(text);

        Assert.Equal(text, string.Concat(parts));
        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.All(parts, p => Assert.True(p.Length > 0, "Пустая часть в результате."));
    }

    [Fact]
    public void Split_LetterRewrap_EntityAtCut_MovedToNextSegment()
    {
        const string open = "<blockquote expandable>";
        const string close = "</blockquote>";
        const string header = "Сопроводительное письмо:";
        var budget = TelegramMessage.MaxLength - open.Length - close.Length;
        var longLine = new string('w', budget - 4) + "&amp;" + new string('z', 50);
        var content = header + "\n" + longLine;
        var block = open + content + close;
        var text = "Метка\n\nСсылка: https://hh.ru/vacancy/1\n\n" + block;

        Assert.True(block.Length > TelegramMessage.MaxLength, "Блок должен превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.All(parts, p => Assert.False(HasOpenEntityTail(p), "Незакрытая сущность в конце части."));

        var inner = new List<string>();
        foreach (var part in parts.Skip(1))
        {
            Assert.StartsWith(open, part, StringComparison.Ordinal);
            Assert.EndsWith(close, part, StringComparison.Ordinal);
            inner.Add(part[open.Length..^close.Length]);
        }

        var expectedInner = header + "\n" + new string('w', budget - 4) + "\n" + "&amp;" + new string('z', 50);
        Assert.Equal(expectedInner, string.Join("\n", inner));
    }

    [Fact]
    public void Split_LetterRewrap_EntityInsideSegment_KeepsHardSplit()
    {
        const string open = "<blockquote expandable>";
        const string close = "</blockquote>";
        const string header = "Сопроводительное письмо:";
        var budget = TelegramMessage.MaxLength - open.Length - close.Length;
        var longLine = new string('w', 3000) + "&amp;" + new string('w', budget - 3005) + new string('z', 60);
        var content = header + "\n" + longLine;
        var block = open + content + close;
        var text = "Метка\n\nСсылка: https://hh.ru/vacancy/1\n\n" + block;

        Assert.True(block.Length > TelegramMessage.MaxLength, "Блок должен превышать лимит.");

        var parts = TelegramMessage.Split(text);

        Assert.All(parts, p => Assert.True(p.Length <= TelegramMessage.MaxLength, "Часть длиннее лимита."));
        Assert.All(parts, p => Assert.False(HasOpenEntityTail(p), "Незакрытая сущность в конце части."));

        var inner = new List<string>();
        foreach (var part in parts.Skip(1))
        {
            Assert.StartsWith(open, part, StringComparison.Ordinal);
            Assert.EndsWith(close, part, StringComparison.Ordinal);
            inner.Add(part[open.Length..^close.Length]);
        }

        Assert.Equal(content.Insert(header.Length + 1 + budget, "\n"), string.Join("\n", inner));
    }

    private static bool HasOpenEntityTail(string part)
    {
        var amp = part.LastIndexOf('&');
        return amp >= 0 && part.IndexOf(';', amp) < 0;
    }

    private static int CountOccurrences(string text, string token)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(token, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += token.Length;
        }

        return count;
    }
}
