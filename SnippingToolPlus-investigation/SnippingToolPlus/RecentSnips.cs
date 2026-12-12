using System.Globalization;
using System.Text.RegularExpressions;

namespace SnippingToolPlus;

internal sealed record RecentSnip(string Name, DateTimeOffset Created, string Kind, int Width, int Height)
{
    internal string Timestamp => Created.LocalDateTime.ToString("ddd h:mm tt", CultureInfo.CurrentCulture);
    internal string Dimensions => $"{Width} × {Height}";
    internal bool Matches(string query) =>
        $"{Kind} {Timestamp} {Created.LocalDateTime:yyyy-MM-dd HH:mm} {Width}x{Height} {Dimensions}"
            .Contains(query, StringComparison.OrdinalIgnoreCase);
}

// The cache owns only its timestamped files. In particular it never points to saved screenshots.
internal sealed partial class RecentSnips(string directory, TimeProvider clock)
{
    [GeneratedRegex(@"^snip-([0-9]{18})-[a-f0-9]{32}-([A-Za-z]+)-([0-9]{1,6})x([0-9]{1,6})\.png(\.tmp)?$", RegexOptions.CultureInvariant)]
    private static partial Regex CacheFile();
    private readonly HashSet<string> pending = [];
    internal IReadOnlyList<RecentSnip> Items { get; private set; } = [];
    internal event Action? Changed;
    internal string? Error { get; private set; }
    private DateTimeOffset Cutoff => clock.GetUtcNow().AddHours(-24);

    internal async Task AddAsync(ReadOnlyMemory<byte> png, Size size, string kind)
    {
        string name = FormattableString.Invariant($"snip-{clock.GetUtcNow().UtcTicks:D18}-{Guid.NewGuid():N}-{kind}-{size.Width}x{size.Height}.png");
        string path = Path.Combine(directory, name);
        string temp = path + ".tmp";
        pending.Add(name);
        try
        {
            Directory.CreateDirectory(directory);
            await File.WriteAllBytesAsync(temp, png);
            if (pending.Contains(name)) File.Move(temp, path);
            else File.Delete(temp);
            Refresh();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            Error = "Couldn’t keep this snip in Recents.";
            Changed?.Invoke();
        }
        finally { pending.Remove(name); }
    }

    internal void Refresh()
    {
        var cutoff = Cutoff;
        var rows = new List<RecentSnip>();
        string? previousError = Error;
        Error = null;
        try
        {
            if (Directory.Exists(directory))
            foreach (string file in Directory.EnumerateFiles(directory, "snip-*.png*"))
            {
                string name = Path.GetFileName(file);
                var m = CacheFile().Match(name);
                if (!m.Success) continue;
                var created = new DateTimeOffset(long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), TimeSpan.Zero);
                if (m.Groups[5].Success || created <= cutoff)
                {
                    if (!pending.Contains(name.Replace(".tmp", ""))) TryDelete(file);
                    continue;
                }
                rows.Add(new(name, created, m.Groups[2].Value, int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture),
                    int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture)));
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { Error = "Couldn’t read Recents."; }
        rows.Sort((a, b) => string.CompareOrdinal(b.Name, a.Name));
        if (previousError == Error && Items.SequenceEqual(rows)) return;
        Items = rows;
        Changed?.Invoke();
    }

    private void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { Error = "Some snips couldn’t be removed."; }
    }

    internal void Remove(RecentSnip? item = null)
    {
        if (item == null) pending.Clear();
        foreach (var row in Items)
            if (item == null || row == item) TryDelete(Path.Combine(directory, row.Name));
        string? failure = Error;
        Refresh();
        if (failure != null) { Error = failure; Changed?.Invoke(); }
    }

    internal Bitmap Read(RecentSnip row, bool thumbnail = false)
    {
        if (row.Created <= Cutoff || !CacheFile().IsMatch(row.Name))
            throw new FileNotFoundException("This snip has expired.");
        using var file = new FileStream(Path.Combine(directory, row.Name), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        using var image = new Bitmap(file);
        if (!thumbnail) return (Bitmap)image.Clone();
        double ratio = Math.Min(1, Math.Min(420d / image.Width, 210d / image.Height));
        return new Bitmap(image, Math.Max(1, (int)Math.Round(image.Width * ratio)), Math.Max(1, (int)Math.Round(image.Height * ratio)));
    }
}
