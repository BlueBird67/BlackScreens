namespace BlackScreensWPF;

/// <summary>Gives each monitor a number that stays the same after sleep or unplugging.</summary>
public static class MonitorNumbering
{
    /// <param name="connectedIds">Connected monitors, in Windows order.</param>
    /// <param name="known">Remembered monitors. Updated with the new numbers.</param>
    public static Dictionary<string, int> Assign(IReadOnlyList<string> connectedIds, List<KnownMonitor> known)
    {
        var numbers = new Dictionary<string, int>();
        var used = new HashSet<int>();

        // Remembered monitors first. If two want the same number, the oldest one keeps it.
        foreach (var monitor in known)
        {
            if (monitor.Number > 0 && connectedIds.Contains(monitor.Id) && !numbers.ContainsKey(monitor.Id) && used.Add(monitor.Number))
                numbers[monitor.Id] = monitor.Number;
        }

        foreach (string id in connectedIds)
        {
            if (numbers.ContainsKey(id))
                continue;
            int number = 1;
            while (!used.Add(number))
                number++;
            numbers[id] = number;

            var monitor = known.Find(k => k.Id == id);
            if (monitor == null)
                known.Add(new KnownMonitor { Id = id, Number = number });
            else
                monitor.Number = number;
        }
        return numbers;
    }
}
