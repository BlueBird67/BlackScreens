namespace BlackScreensWPF;

/// <summary>Limits how often a black window goes back on top, to avoid an endless fight with another application.</summary>
public sealed class RaiseLimiter(int maxRaises, TimeSpan period)
{
    private readonly Queue<DateTime> raises = new();

    public bool TryRaise(DateTime now)
    {
        while (raises.Count > 0 && now - raises.Peek() >= period)
            raises.Dequeue();
        if (raises.Count >= maxRaises)
            return false;
        raises.Enqueue(now);
        return true;
    }
}
