using AiRecruiter.Notifiers;

namespace AiRecruiter.Tests;

/// <summary>
/// SendPartsAsync: последовательная отправка частей, остановка при
/// первом сбое, пустой список, проброс отмены и повтор с первой части.
/// Fake-делегат вместо сети; TelegramNotifier не инстанцируется.
/// </summary>
public sealed class TelegramNotifierSendTests
{
    private static readonly string[] ThreeParts = { "p1", "p2", "p3" };
    private static readonly string[] TwoParts = { "p1", "p2" };
    private static readonly string[] OnePart = { "p1" };
    private static readonly string[] SinglePart = { "only" };
    private static readonly string[] RetrySequence = { "p1", "p2", "p1", "p2", "p3" };

    [Fact]
    public async Task SendPartsAsync_AllTrue_ReturnsTrue_InOrder()
    {
        var sent = new List<string>();

        var ok = await TelegramNotifier.SendPartsAsync(ThreeParts, part =>
        {
            sent.Add(part);
            return Task.FromResult(true);
        });

        Assert.True(ok);
        Assert.Equal(ThreeParts, sent);
    }

    [Fact]
    public async Task SendPartsAsync_FailsOnSecondPart_StopsAndReturnsFalse()
    {
        var sent = new List<string>();

        var ok = await TelegramNotifier.SendPartsAsync(ThreeParts, part =>
        {
            sent.Add(part);
            return Task.FromResult(part != "p2");
        });

        Assert.False(ok);
        Assert.Equal(TwoParts, sent);
    }

    [Fact]
    public async Task SendPartsAsync_Empty_ReturnsFalse()
    {
        var calls = 0;

        var ok = await TelegramNotifier.SendPartsAsync(
            Array.Empty<string>(),
            part =>
            {
                calls++;
                return Task.FromResult(true);
            });

        Assert.False(ok);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task SendPartsAsync_Canceled_Propagates()
    {
        var calls = 0;

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            TelegramNotifier.SendPartsAsync(
                OnePart,
                part =>
                {
                    calls++;
                    throw new OperationCanceledException();
                }));

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task SendPartsAsync_SinglePart_True()
    {
        var sent = new List<string>();

        var ok = await TelegramNotifier.SendPartsAsync(SinglePart, part =>
        {
            sent.Add(part);
            return Task.FromResult(true);
        });

        Assert.True(ok);
        Assert.Equal(SinglePart, sent);
    }

    [Fact]
    public async Task SendPartsAsync_FailureThenRetry_ResendsAllPartsFromFirst()
    {
        var sent = new List<string>();

        var firstRun = await TelegramNotifier.SendPartsAsync(ThreeParts, part =>
        {
            sent.Add(part);
            return Task.FromResult(part != "p2");
        });

        var afterFirstRun = sent.ToArray();

        var secondRun = await TelegramNotifier.SendPartsAsync(ThreeParts, part =>
        {
            sent.Add(part);
            return Task.FromResult(true);
        });

        Assert.False(firstRun);
        Assert.Equal(TwoParts, afterFirstRun);
        Assert.True(secondRun);
        Assert.Equal(RetrySequence, sent);
    }
}
