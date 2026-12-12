using System.Drawing.Drawing2D;

namespace SnippingToolPlus;

internal sealed class RecentsPanel : Panel
{
    private readonly RecentSnips? store;
    private readonly TextBox search = new() { BorderStyle = BorderStyle.None, Bounds = new(38, 9, 422, 24),
        PlaceholderText = "Search text, capture type, time or size", AccessibleName = "Search recent snips" };
    private readonly ActionButton clear = new() { Text = "Clear all", Bounds = new(490, 0, 118, 38) };
    private readonly Label message = new() { Bounds = new(4, 41, 604, 26), Tag = "muted", TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label empty = new() { Bounds = new(4, 139, 604, 94), TextAlign = ContentAlignment.MiddleCenter, Tag = "muted" };
    private readonly ActionButton previous = new() { Text = "‹", AccessibleName = "Previous page", Bounds = new(442, 344, 40, 34) };
    private readonly ActionButton next = new() { Text = "›", AccessibleName = "Next page", Bounds = new(568, 344, 40, 34) };
    private readonly Label pageLabel = new() { Bounds = new(483, 344, 84, 34), TextAlign = ContentAlignment.MiddleCenter };
    private readonly RecentCard[] cards = new RecentCard[6];
    private readonly ToolTip hints = new();
    private readonly Dictionary<string, string> recognized = [];
    private readonly List<RecentSnip> matches = [];
    private CancellationTokenSource? filtering, loading;
    private int page;
    private bool copying;

    internal RecentsPanel(RecentSnips? store)
    {
        this.store = store;
        var field = new FieldFrame { Bounds = new Rectangle(4, 0, 474, 38), Tag = "input" };
        field.Paint += (_, e) =>
        {
            var g = e.Graphics;
            float scale = field.DeviceDpi / 96f;
            using var pen = new Pen(Theme.Muted, 1.7f * scale) { EndCap = LineCap.Round };
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawEllipse(pen, 12 * scale, 11 * scale, 12 * scale, 12 * scale);
            g.DrawLine(pen, 22 * scale, 21 * scale, 28 * scale, 27 * scale);
        };
        field.Click += (_, _) => search.Focus();
        field.Controls.Add(search);
        Controls.AddRange([field, clear, message, empty, previous, pageLabel, next]);
        search.TextChanged += (_, _) => { if (Visible) Filter(); };
        previous.Click += (_, _) => { page--; ShowResults(); };
        next.Click += (_, _) => { page++; ShowResults(); };
        clear.Click += (_, _) =>
        {
            if (MessageBox.Show(this, "Remove all snips from Recents? Your saved screenshots will stay in their folders.",
                "Clear Recents", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                store?.Remove();
        };
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i] = new RecentCard { Bounds = new Rectangle(4 + i % 3 * 205, 70 + i / 3 * 136, 194, 126), Visible = false };
            card.Click += (_, _) => Copy(card);
            var menu = new ContextMenuStrip { Renderer = new ThemeMenuRenderer() };
            menu.Items.Add("Copy image", null, (_, _) => { if (menu.Tag is RecentSnip item && item == card.Item) Copy(card); });
            menu.Items.Add("Remove from Recents", null, (_, _) => { if (menu.Tag is RecentSnip item) store?.Remove(item); });
            menu.Opening += (_, _) => { menu.Tag = card.Item; menu.BackColor = Theme.Surface; };
            card.ContextMenuStrip = menu;
            Controls.Add(card);
        }
        if (store != null) store.Changed += OnHistoryChanged;
    }

    internal bool HandleShortcut(Keys key)
    {
        if (key == (Keys.Control | Keys.F)) { search.Focus(); search.SelectAll(); return true; }
        if (!search.Focused) return false;
        if (key == Keys.Escape && search.TextLength > 0) { search.Clear(); return true; }
        if (key != Keys.Enter) return false;
        if (cards[0].Visible) cards[0].PerformClick();
        return true;
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
        {
            store?.Refresh();
            Filter();
        }
        else
        {
            filtering?.Cancel();
            loading?.Cancel();
            foreach (var card in cards) card.Reset(null);
        }
    }

    private void OnHistoryChanged()
    {
        if (store == null) return;
        var live = store.Items.Select(i => i.Name).ToHashSet();
        foreach (var name in recognized.Keys.Where(k => !live.Contains(k)).ToArray()) recognized.Remove(name);
        if (Visible) Filter();
    }

    private async void Filter()
    {
        filtering?.Cancel();
        filtering?.Dispose();
        filtering = new();
        var token = filtering.Token;
        var items = store?.Items ?? [];
        clear.Enabled = items.Count > 0;
        string query = search.Text.Trim();
        page = 0;
        void Update(bool searching)
        {
            matches.Clear();
            foreach (var row in items)
                if (query.Length == 0 || row.Matches(query) ||
                    (recognized.TryGetValue(row.Name, out var text) && text.Contains(query, StringComparison.OrdinalIgnoreCase)))
                    matches.Add(row);
            message.Text = store?.Error ?? (searching ? "Searching text in snips on this PC…" :
                matches.Count == 0 ? "" : $"{matches.Count} {(matches.Count == 1 ? "snip" : "snips")}");
            empty.Text = items.Count == 0 ? "No recent snips\nSnips from the last 24 hours appear here." :
                searching ? "Looking for matching snips…" : "No matches. Try another search.";
            ShowResults();
        }
        var unread = query.Length == 0 ? [] : items.Where(i => !i.Matches(query) && !recognized.ContainsKey(i.Name)).ToArray();
        Update(unread.Length > 0);
        if (unread.Length == 0 || store == null) return;
        bool failed = false;
        try
        {
            await Task.Delay(350, token);
            foreach (var item in unread)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    using var image = await Task.Run(() => store.Read(item), token);
                    var result = await TextRecognition.RecognizeAsync(image, token);
                    token.ThrowIfCancellationRequested();
                    recognized[item.Name] = result.Text;
                    if (result.Text.Contains(query, StringComparison.OrdinalIgnoreCase)) Update(true);
                }
                catch (Exception error) when (error is not OperationCanceledException) { failed = true; }
            }
            token.ThrowIfCancellationRequested();
            Update(false);
            if (failed) message.Text = "Some snips couldn’t be searched. You can still search by type, time or size.";
        }
        catch (OperationCanceledException) { }
    }

    private async void ShowResults()
    {
        loading?.Cancel();
        loading?.Dispose();
        loading = new();
        var token = loading.Token;
        int pages = Math.Max(1, (matches.Count + cards.Length - 1) / cards.Length);
        page = Math.Clamp(page, 0, pages - 1);
        pageLabel.Text = $"{page + 1} / {pages}";
        previous.Visible = next.Visible = pageLabel.Visible = pages > 1;
        previous.Enabled = page > 0;
        next.Enabled = page < pages - 1;
        empty.Visible = matches.Count == 0;
        for (int i = 0; i < cards.Length; i++)
        {
            var item = matches.ElementAtOrDefault(page * cards.Length + i);
            cards[i].Reset(item);
            hints.SetToolTip(cards[i], item == null ? "" : $"{item.Kind} ({item.Dimensions} px)\n{item.Created.LocalDateTime:g}");
        }
        if (store == null) return;
        foreach (var card in cards)
        {
            if (card.Item is not { } item || card.Preview != null) continue;
            try
            {
                var preview = await Task.Run(() => store.Read(item, thumbnail: true), token);
                if (token.IsCancellationRequested) { preview.Dispose(); return; }
                card.Preview = preview;
                card.Invalidate();
            }
            catch (OperationCanceledException) { return; }
            catch (Exception)
            {
                if (token.IsCancellationRequested) return;
                card.Unavailable = true;
                card.Invalidate();
            }
        }
    }

    private async void Copy(RecentCard card)
    {
        if (store == null || copying || card.Item is not { } item) return;
        copying = true;
        try
        {
            using var image = await Task.Run(() => store.Read(item));
            if (IsDisposed || !store.Items.Contains(item)) return;
            var result = await CaptureService.DeliverAsync(image, CaptureMode.Copy, "");
            if (!IsDisposed) message.Text = result.Copied ? "Copied" : "The clipboard is busy. Try again.";
        }
        catch (Exception)
        {
            if (!IsDisposed) { store.Refresh(); message.Text = "Couldn’t copy this snip. It may have expired."; }
        }
        finally { copying = false; }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (store != null) store.Changed -= OnHistoryChanged;
            filtering?.Cancel(); filtering?.Dispose(); filtering = null;
            loading?.Cancel(); loading?.Dispose(); loading = null;
            hints.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal sealed class RecentCard : Button
{
    internal RecentSnip? Item { get; private set; }
    internal Bitmap? Preview;
    internal bool Unavailable;

    internal RecentCard()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
    }

    internal void Reset(RecentSnip? item)
    {
        if (Item == item) return;
        Preview?.Dispose();
        Preview = null;
        Unavailable = false;
        Item = item;
        Visible = item != null;
        AccessibleName = item == null ? "" : $"Copy {item.Kind} snip, {item.Timestamp}, {item.Dimensions} pixels";
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Item == null) return;
        var g = e.Graphics;
        float scale = DeviceDpi / 96f;
        int S(int n) => (int)Math.Round(n * scale);
        bool active = ClientRectangle.Contains(PointToClient(Cursor.Position)) || (Focused && ShowFocusCues);
        g.Clear(Theme.Background);
        CaptureChrome.DrawSurface(g, new Rectangle(0, 0, Width - 1, Height - 1), S(8),
            active ? CaptureChrome.Hover : Theme.Surface, active ? Theme.Ink : Theme.Border);
        var area = new Rectangle(S(5), S(5), Width - S(10), Height - S(38));
        CaptureChrome.DrawSurface(g, area, S(5), Theme.Field);
        if (Preview != null)
        {
            double fit = Math.Min((double)area.Width / Preview.Width, (double)area.Height / Preview.Height);
            int w = Math.Max(1, (int)Math.Round(fit * Preview.Width)), h = Math.Max(1, (int)Math.Round(fit * Preview.Height));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            using var clip = Theme.RoundedRectangle(area, S(5));
            var state = g.Save();
            g.SetClip(clip);
            g.DrawImage(Preview, area.Left + (area.Width - w) / 2, area.Top + (area.Height - h) / 2, w, h);
            g.Restore(state);
        }
        else TextRenderer.DrawText(g, Unavailable ? "Unavailable" : "…", Font, area, Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, Item.Timestamp, Font, new Rectangle(S(10), area.Bottom, Width - S(42), Height - area.Bottom),
            Theme.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        ToolbarGlyphs.Draw(g, ToolbarGlyph.Copy, new RectangleF(Width - S(27), Height - S(25), S(17), S(17)), active ? Theme.Ink : Theme.Muted);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { Preview?.Dispose(); Preview = null; ContextMenuStrip?.Dispose(); }
        base.Dispose(disposing);
    }
}
