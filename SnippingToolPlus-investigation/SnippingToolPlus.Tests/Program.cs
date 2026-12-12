using System.Drawing.Imaging;
using System.Text.Json;
using SnippingToolPlus;

internal static class Program
{
    private static int passed;
    private static bool windowsQuality;
    private static string root = "";

    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        root = Path.GetFullPath(args.Length > 0 ? args[0] : "test-results");
        Directory.CreateDirectory(root);
        try
        {
            if (args.Contains("--recents"))
            {
                Run("Recents retention, restart, image fidelity and removal", () => RunDesktopTest(TestRecents));
                Run("Recents layout, navigation, search and opt-out", () => RunDesktopTest(TestRecentsPage));
                return 0;
            }
            if (args.Contains("--recents-ocr"))
            {
                Run("Search text in a recent snip offline", () => RunDesktopTest(TestRecentsSearch));
                return 0;
            }
            if (args.Contains("--export-icon"))
            {
                ExportIcon(Path.Combine(root, "app.ico"));
                return 0;
            }
            if (args.Contains("--branding"))
            {
                Run("Settings wordmark and shortcut actions", TestActionButtons);
                Run("Light and dark settings", TestSettingsThemes);
                Run("Native icon sizes and upper-right accent", TestIcons);
                return 0;
            }
            if (Array.IndexOf(args, "--compare-ocr") is int compareIndex && compareIndex >= 0)
            {
                CompareOcr(args[compareIndex + 1]);
                return 0;
            }
            if (args.Contains("--fullscreen-shortcut") || args.Contains("--annotations"))
            {
                Run("Fullscreen shortcut preferences and legacy defaults", TestFullscreenSettings);
                Run("Annotation tools, crop, history and full resolution output", TestAnnotations);
                Run("Thumbnail click, modal confirmation and clipboard bitmap encoding", TestThumbnailEditing);
                Run("Pin edited snip, zoom, restore close button and expire after one second", () => RunDesktopTest(TestPin));
                if (args.Contains("--fullscreen-shortcut"))
                    Run("Direct capture, thumbnail lifetime and frozen-image edits", () => PreserveClipboard(() => RunDesktopTest(TestDirectFullscreen)));
                return 0;
            }
            if (args.Contains("--scan"))
            {
                Run("Offline QR and barcode decoding, rotation, inversion and empty selections", TestCodeScanning);
                Run("Web links offer the browser action", TestScannedLinks);
                Run("Scan toolbar selection and result preview", TestScanSelection);
                return 0;
            }
            if (args.Contains("--sections"))
            {
                Run("Section detection finds nested panels at a monitor offset", TestSectionDetection);
                Run("Split workspace toolbars stay aligned with their panes", TestSplitWorkspaceToolbars);
                Run("Server icons stay in one rail above a shared profile panel", TestServerRailAboveProfile);
                Run("Inset voice controls cap the server and channel lists", TestInsetVoicePanel);
                Run("Continuous dividers take precedence at header and sidebar junctions", TestSectionJunctions);
                Run("Section toggles, persistent highlights, rectangular fill, and confirmation", TestSectionCapture);
                return 0;
            }
            if (args.Contains("--scroll-window"))
            {
                Run("Manual scrolling area from the shortcut and menu", TestManualScrollArea);
                Run("Scrolling image joins, duplicate frames, and ambiguous overlap", TestScrollStitching);
                Run("Chat pane with fixed sidebar, composer, and blinking caret", TestScrollingChatPane);
                Run("Non-browser scrolling capture stitches a live document", () => RunDesktopTest(TestLiveScroll));
                Run("One click scrolls a detected pane inside a window", () => RunDesktopTest(TestLiveScrollSection));
                Run("Window hover, click, and on-screen bounds", TestWindowCapture);
                return 0;
            }
            if (args.Contains("--paddle-and-freeform"))
            {
                Run("Separated bullets retain their text line and reading order", TestPaddleFragments);
                Run("Offline Chinese, traditional Chinese, and mixed English recognition", TestMultilingualPaddle);
                Run("Freeform PNG and alpha-aware clipboard retain the drawn silhouette", TestFreeformClipboard);
                return 0;
            }
            if (args.Contains("--ocr-quality") || args.Contains("--windows-ocr-quality"))
            {
                windowsQuality = true;
                Console.WriteLine("Legacy Windows backend quality checks; PaddleOCR is covered by --paddle-and-freeform.");
                Run("Reported passage preserves version, arrow, durations, and copied punctuation", TestPassageRecognition);
                Run("DPI metadata does not resize OCR pixels; punctuation and non-Latin spacing survive selection", TestDpiAndFormatting);
                Run("Inline arrow recovery preserves letters and mathematical symbols", TestArrowSymbols);
                Run("Compact durations distinguish seconds from I/l and retain normal text", TestDurationRecognition);
                Run("Small let's text keeps its apostrophe and genuine O/C letters", TestSmallTextQuality);
                Run("Icon false positives are removed without damaging real text", TestIconFalsePositives);
                Run("Custom rounded toolbar glyphs at five display scales", TestRoundedToolbarGlyphs);
                return 0;
            }
            if (args.Contains("--ocr-overlay"))
            {
                Run("One highlight per line with continuous word selection", TestLineHighlights);
                Run("On-screen OCR stays aligned, selectable, and open until dismissed", TestScreenTextOverlay);
                Run("Resizing, stale recognition cancellation, back, and close", TestScreenTextResize);
                Run("Screen OCR is default; app editor is optional", TestTextCaptureThroughTray);
                return 0;
            }
            if (args.Contains("--ocr-ui"))
            {
                Run("OCR word selection, editable copy text, light/dark UI, and close during recognition", TestTextActionsUi);
                Run("Text toolbar mode and region selection", TestTextCaptureMode);
                Run("Shortcut actions and scrolling layout", TestActionButtons);
                Run("Light/dark settings and capture toolbar layout", TestLayout);
                Run("Text capture and last-snip actions leave files and clipboard untouched", TestTextCaptureThroughTray);
                return 0;
            }
            if (args.Contains("--ocr-tests"))
            {
                Run("Offline PaddleOCR recognizes text and maps original word positions", TestRecognition);
                Run("OCR scaling, selected text, and line break formatting", TestRecognitionFormatting);
                Run("OCR cancellation does not retain source images", TestRecognitionCancellation);
                return 0;
            }
            if (args.Contains("--investigation-core"))
            {
                Run("Shortcut validation and formatting", TestShortcuts);
                Run("Renamed startup command compatibility", TestStartupCommands);
                Run("Settings persistence and invalid-file handling", TestSettings);
                Run("Selection geometry", TestSelection);
                Run("PNG pixels and filename collisions", TestImages);
                Run("Region persistence", TestRegionMemory);
                Run("Placement and destination override", TestPlacement);
                Run("Native icon frames", TestIcons);
                return 0;
            }
            if (args.Contains("--overlay-baseline"))
            {
                Run("Actual overlay menu and 100 cancel cycles", TestOverlayBaseline);
                return 0;
            }
            if (args.Contains("--rapid-capture"))
            {
                Run("Second capture survives the previous confirmation timeout", TestRapidCapture);
                Run("Rapid captures dismiss old notices and stay open until cancelled", TestRapidCaptureThroughTray);
                return 0;
            }
            if (args.Contains("--ui-only"))
            {
                Run("HDR capture preserves the full SDR ramp at different monitor white levels", TestHdrEncoding);
                Run("Color names, formats, picker toolbar, zoom, and exact pixel selection", TestColorPicker);
                Run("Shortcut row action buttons", TestActionButtons);
                Run("Native-size icon frames and alpha edges", TestIcons);
                Run("Light/dark layout and capture menu", TestLayout);
                return 0;
            }
            if (args.Contains("--layout-only"))
            {
                Run("Settings wordmark and shortcut actions", TestActionButtons);
                Run("Settings layout at the desktop's display scale", TestLayout);
                return 0;
            }
            Run("Shortcut validation and formatting", TestShortcuts);
            Run("Renamed startup command compatibility", TestStartupCommands);
            Run("Settings persistence and invalid-file handling", TestSettings);
            Run("Selection geometry in all drag directions and at edges", TestSelection);
            Run("PNG pixel fidelity and filename collision handling", TestImages);
            Run("Freeform transparency and full-screen selection", TestCaptureShapes);
            Run("Copy-only writes no file; save mode writes and copies", TestDelivery);
            Run("Real desktop capture dimensions", TestDesktop);
            Run("Native hotkey conflicts preserve previous registrations", TestHotkeyRollback);
            Run("Last capture is retained once and saved lazily; file copy and path", TestCaptureMemory);
            Run("Monitor-specific regions survive restarts and reject changed sizes", TestRegionMemory);
            Run("Space reposition, arrow nudges, exact size, and Alt override", TestPlacement);
            Run("Optional shortcut registration and collision rollback", TestOptionalHotkeys);
            Run("Save closes settings on success; errors keep it open", TestSaveAndClose);
            Run("Capture confirmation is near the selection and dismisses itself", TestConfirmation);
            Run("Second capture survives the previous confirmation timeout", TestRapidCapture);
            Run("Rapid captures dismiss old notices and stay open until cancelled", TestRapidCaptureThroughTray);
            Run("Shortcut row buttons run each action independently of hotkey enablement", TestActionButtons);
            Run("Tray/taskbar icon contains native sizes and smooth alpha edges", TestIcons);
            Run("Settings layout at the desktop's display scale", TestLayout);
            Console.WriteLine($"PASS: {passed} checks");
            return 0;
        }
        catch (Exception exception) { Console.Error.WriteLine(exception); return 1; }
    }

    private static void Run(string name, Action test)
    {
        test();
        passed++;
        Console.WriteLine("PASS " + name);
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new Exception("Expected " + typeof(T).Name);
    }


    private static T Pump<T>(Task<T> task)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (!task.IsCompleted && DateTime.UtcNow < deadline) { Application.DoEvents(); Thread.Sleep(5); }
        Assert(task.IsCompleted, "The asynchronous operation did not finish");
        return task.GetAwaiter().GetResult();
    }

    // Start the async workflow inside the same STA message loop used by the tray app.
    // DoEvents can uninstall the Forms synchronization context between awaits.
    private static void RunDesktopTest(Func<Task<bool>> test)
    {
        using var loop = new ApplicationContext();
        using var start = new System.Windows.Forms.Timer { Interval = 1 };
        Exception? failure = null;
        start.Tick += async (_, _) =>
        {
            start.Stop();
            try { await test().WaitAsync(TimeSpan.FromSeconds(30)); }
            catch (Exception ex) { failure = ex; }
            finally { loop.ExitThread(); }
        };
        start.Start();
        Application.Run(loop);
        if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private static void TestScrollStitching()
    {
        using var page = new Bitmap(180, 600);
        using (var g = Graphics.FromImage(page))
        {
            var random = new Random(24);
            using var pen = new Pen(Color.Black);
            for (int y = 0; y < page.Height; y++)
            {
                pen.Color = Color.FromArgb(random.Next(256), random.Next(256), random.Next(256));
                g.DrawLine(pen, 0, y, page.Width, y);
            }
        }
        Bitmap Frame(int y) => CaptureService.Crop(page, new Rectangle(0, y, 180, 200));
        using var first = Frame(0);
        using var stitch = new ScrollStitcher(first);
        Assert(stitch.Append(first) == 0, "Duplicate frame added rows");
        foreach (int y in new[] { 92, 184, 276, 368, 400 })
        {
            using var frame = Frame(y);
            Assert(stitch.Append(frame) > 0, "Unique overlap rejected");
        }
        using var full = stitch.Render();
        Assert(full.Size == page.Size, "Wrong stitched dimensions");
        for (int y = 0; y < page.Height; y++)
            Assert(full.GetPixel(90, y) == page.GetPixel(90, y), "Missing or repeated row at " + y);
        Bitmap Pinned(int y)
        {
            var frame = Frame(y);
            using var g = Graphics.FromImage(frame);
            g.FillRectangle(Brushes.Black, 0, 0, 180, 25);
            g.FillRectangle(Brushes.White, 0, 176, 180, 24);
            return frame;
        }
        using var pinnedFirst = Pinned(0);
        using var pinned = new ScrollStitcher(pinnedFirst);
        foreach (int y in new[] { 85, 183, 268, 360, 400 })
        {
            using var frame = Pinned(y);
            Assert(pinned.Append(frame) > 0, "Sticky header or footer broke scroll matching");
        }
        using var result = pinned.Render();
        for (int y = 0; y < result.Height; y++)
        {
            var expected = y < 25 ? Color.Black : y >= 576 ? Color.White : page.GetPixel(90, y);
            Assert(result.GetPixel(90, y).ToArgb() == expected.ToArgb(), "Sticky page seam incorrect at " + y);
        }
        // These fixed bands cross the old midpoint seam. Use different row
        // patterns in each band so even a one-row duplicate or omission is visible.
        foreach (var (header, footer) in new[] { (89, 12), (11, 90), (65, 59), (105, 0), (0, 101) })
        {
            const int viewport = 200, bodyLength = 417;
            int bodyView = viewport - header - footer;
            Bitmap CaptureFrame(int offset)
            {
                var frame = new Bitmap(page.Width, viewport);
                using var g = Graphics.FromImage(frame);
                g.DrawImageUnscaled(page, 0, header - offset);
                if (header > 0)
                    g.DrawImage(page, new Rectangle(0, 0, page.Width, header),
                        new Rectangle(0, 450, page.Width, header), GraphicsUnit.Pixel);
                if (footer > 0)
                    g.DrawImage(page, new Rectangle(0, viewport - footer, page.Width, footer),
                        new Rectangle(0, 490, page.Width, footer), GraphicsUnit.Pixel);
                return frame;
            }
            using var head = CaptureFrame(0);
            using var scroll = new ScrollStitcher(head);
            for (int offset = 0; offset < bodyLength - bodyView;)
            {
                int next = Math.Min(bodyLength - bodyView, offset + (offset % 2 == 0 ? 47 : 36));
                using var frame = CaptureFrame(next);
                Assert(scroll.Append(frame) == next - offset, $"Lost body overlap between {header}px header and {footer}px footer");
                Assert(scroll.Append(frame) == 0, "An idle frame duplicated a fixed band");
                offset = next;
            }
            using var output = scroll.Render();
            Assert(output.Height == header + bodyLength + footer, "Fixed-band output has the wrong height");
            for (int y = 0; y < output.Height; y++)
            {
                int expectedRow = y < header ? 450 + y :
                    y < header + bodyLength ? y - header : 490 + y - header - bodyLength;
                Assert(output.GetPixel(90, y) == page.GetPixel(90, expectedRow),
                    $"Incorrect row {y} with {header}px header and {footer}px footer");
            }
        }
        uint[] pattern = Enumerable.Range(0, 140).Select(i => (uint)(i % 21)).ToArray();
        Assert(ScrollStitcher.MatchRows(pattern[..100], pattern[7..107]).Shift < 0, "Repeated pattern silently misjoined");
    }

    private static void TestScrollingChatPane()
    {
        const int width = 360, viewport = 240, header = 22, footer = 54;
        using var body = new Bitmap(width, 600);
        using (var g = Graphics.FromImage(body))
        {
            g.Clear(Color.FromArgb(26, 26, 26));
            var rng = new Random(43);
            for (int y = 5; y < body.Height; y += 22)
                for (int x = 66; x < 260; x += 8)
                    g.FillRectangle(Brushes.WhiteSmoke, x, y + rng.Next(4), rng.Next(2, 7), rng.Next(4, 14));
        }
        Bitmap Pane(int offset)
        {
            var frame = new Bitmap(width, viewport);
            using var g = Graphics.FromImage(frame);
            g.DrawImageUnscaled(body, 0, header - offset);
            g.FillRectangle(Brushes.Black, 0, 0, width, header);
            g.FillRectangle(Brushes.DarkSlateGray, 0, viewport - footer, width, footer);
            // Stationary details beside the moving text spoil whole-row hashes.
            for (int y = 0; y < viewport; y += 3)
                g.FillRectangle(Brushes.Gray, 280, y, 10 + y % 45, 1);
            return frame;
        }
        using var initial = Pane(0);
        using var stitch = new ScrollStitcher(initial);
        int offset = 0;
        foreach (int delta in new[] { 51, 48, 49, 11 })
        {
            offset += delta;
            using var next = Pane(offset);
            Assert(stitch.Append(next) == delta, "Lost the scroll distance beside a stationary sidebar");
        }
        using var idle = Pane(offset);
        using (var g = Graphics.FromImage(idle)) g.FillRectangle(Brushes.White, 160, viewport - 21, 2, 10);
        Assert(stitch.Append(idle) == 0, "Blinking caret at the bottom rejected a completed chat capture");
        using var result = stitch.Render();
        Assert(result.Height == viewport + offset, "Incorrect chat capture height");
        for (int y = 0; y < result.Height; y++)
            for (int x = 66; x < 260; x++)
            {
                int expected = y < header ? Color.Black.ToArgb() : y >= result.Height - footer ?
                    Color.DarkSlateGray.ToArgb() : body.GetPixel(x, y - header).ToArgb();
                Assert(result.GetPixel(x, y).ToArgb() == expected, $"Chat join changed a pixel at {x}, {y}");
            }
        using var unrelated = new Bitmap(width, viewport);
        using (var g = Graphics.FromImage(unrelated)) g.Clear(Color.Orange);
        Assert(stitch.Append(unrelated) < 0, "Unrelated content accepted as an idle or overlapping frame");
    }

    private static void TestSectionDetection()
    {
        using var image = new Bitmap(1010, 640, PixelFormat.Format32bppRgb);
        var monitor = new Rectangle(110, 40, 900, 600);
        using (var g = Graphics.FromImage(image))
        {
            g.Clear(Color.FromArgb(24, 24, 24));
            using var line = new Pen(Color.FromArgb(37, 37, 37));
            g.DrawLine(line, 340, 80, 1009, 80);
            g.DrawLine(line, 340, 80, 340, 597);
            g.DrawLine(line, 170, 87, 170, 597);
            g.DrawLine(line, 110, 598, 1009, 598);
            g.DrawString("Conversation", SystemFonts.MessageBoxFont!, Brushes.White, 180, 175);
        }
        Rectangle[] expected = [new(110, 40, 900, 40), new(110, 80, 60, 518), new(170, 80, 170, 518),
            new(340, 80, 670, 518), new(110, 598, 900, 42)];
        var sections = SectionDetector.Find(image, monitor);
        // Either edge of a one-pixel divider can be the longer continuous edge at a junction.
        bool Matches(Rectangle a, Rectangle b) => Math.Abs(a.Left - b.Left) <= 1 && Math.Abs(a.Top - b.Top) <= 1 &&
            Math.Abs(a.Right - b.Right) <= 1 && Math.Abs(a.Bottom - b.Bottom) <= 1;
        Assert(sections.Count == expected.Length && expected.All(want => sections.Any(found => Matches(want, found)))
            && sections.Sum(area => area.Width * area.Height) == monitor.Width * monitor.Height,
            "Unexpected panel boundaries: " + string.Join(", ", sections));
        var blank = new Rectangle(0, 0, 105, 600);
        Assert(SectionDetector.Find(image, blank).SequenceEqual([blank]), "A flat monitor should remain a single section");
    }

    private static void TestSectionJunctions()
    {
        var bounds = new Rectangle(0, 0, 900, 600);
        const int rail = 54, header = 36, taskbar = 558;
        foreach (bool fullHeightRail in new[] { true, false })
        {
            using var image = new Bitmap(bounds.Width, bounds.Height);
            using (var g = Graphics.FromImage(image))
            {
                g.Clear(Color.White);
                g.FillRectangle(Brushes.SlateGray, fullHeightRail ? rail : 0, 0,
                    fullHeightRail ? bounds.Width - rail : bounds.Width, header);
                int railTop = fullHeightRail ? 0 : header;
                g.FillRectangle(Brushes.Black, 0, railTop, rail, taskbar - railTop);
                g.FillRectangle(Brushes.DarkGray, 0, taskbar, bounds.Width, bounds.Height - taskbar);
            }
            var sections = SectionDetector.Find(image, bounds);
            var expectedRail = Rectangle.FromLTRB(0, fullHeightRail ? 0 : header, rail, taskbar);
            var expectedHeader = Rectangle.FromLTRB(fullHeightRail ? rail : 0, 0, bounds.Width, header);
            Assert(sections.Count == 4 && sections.Contains(expectedRail) && sections.Contains(expectedHeader) &&
                sections.Contains(Rectangle.FromLTRB(0, taskbar, bounds.Width, bounds.Height)),
                $"Divider crossed the junction: {string.Join(", ", sections)}");
        }
    }

    private static void TestSplitWorkspaceToolbars()
    {
        // The title and taskbar span the screen. Only the two workspace panes
        // have a toolbar. The tabs' divider can be offset from the body split.
        var monitor = new Rectangle(35, 17, 1200, 780);
        foreach (int tabOffset in new[] { -6, 0, 5 })
        {
            using var desktop = new Bitmap(monitor.Right, monitor.Bottom);
            using (var g = Graphics.FromImage(desktop))
            {
                g.Clear(Color.FromArgb(24, 24, 26));
                g.TranslateTransform(monitor.X, monitor.Y);
                using var line = new Pen(Color.FromArgb(48, 48, 50));
                g.DrawLine(line, 236, 32, 1199, 32);
                int drift = Math.Sign(tabOffset) * 2;
                g.DrawLine(line, 34 + drift, drift == 0 ? 44 : 67, 34 + drift, 83);
                g.DrawLine(line, 34, 84, 34, 732);
                g.DrawLine(line, 232 + drift, 38, 232 + drift, 83);
                g.DrawLine(line, 232, 84, 232, 733);
                g.DrawLine(line, 232, 84, 1199, 84);
                g.DrawLine(line, 745 + tabOffset, 33, 745 + tabOffset, 83);
                g.DrawLine(line, 745, 85, 745, 739);
                // A tab decoration that ends well above the boundary.
                g.DrawLine(line, 910, 39, 910, 70);
                g.DrawLine(line, 0, 740, 1199, 740);
            }
            var found = SectionDetector.Find(desktop, monitor);
            Rectangle Hit(int x, int y) => found.Single(r => r.Contains(monitor.X + x, monitor.Y + y));
            Assert(Hit(16, 57) == Hit(16, 250), "Home detached from the icon rail");
            Assert(Hit(80, 57) == Hit(80, 260) && Hit(80, 57) == Hit(80, 305), "ChatGPT heading detached from project list");
            Assert(Hit(80, 57) != Hit(16, 57) && Hit(80, 57) != Hit(400, 57), "Sidebar heading included in a neighboring section");
            Rectangle[] expected = [new(0, 0, 1200, 32), new(0, 32, 34, 708), new(34, 32, 198, 708),
                Rectangle.FromLTRB(232, 32, 745 + tabOffset, 84), Rectangle.FromLTRB(745 + tabOffset, 32, 1200, 84),
                Rectangle.FromLTRB(232, 84, 745, 740), Rectangle.FromLTRB(745, 84, 1200, 740),
                new(0, 740, 1200, 40)];
            Assert(found.Count == expected.Length && expected.All(r =>
            {
                r.Offset(monitor.Location);
                return found.Any(f => Math.Abs(f.Left - r.Left) <= 1 && Math.Abs(f.Right - r.Right) <= 1 &&
                    Math.Abs(f.Top - r.Top) <= 1 && Math.Abs(f.Bottom - r.Bottom) <= 1);
            }) && found.Sum(r => r.Width * r.Height) == monitor.Width * monitor.Height,
                $"Incorrect split workspace for tab offset {tabOffset}: {string.Join(", ", found)}");
            // A short strip in one pane must not hide its neighbors' dividers.
            // This used to produce a single toolbar from Home to the document tabs.
            using (var g = Graphics.FromImage(desktop))
            {
                g.TranslateTransform(monitor.X, monitor.Y);
                using var pen = new Pen(Color.FromArgb(60, 60, 60));
                g.DrawLine(pen, 35, 132, 231, 132);
            }
            var withStrip = SectionDetector.Find(desktop, monitor);
            Rectangle InStripLayout(int x, int y) => withStrip.Single(r => r.Contains(monitor.X + x, monitor.Y + y));
            Assert(InStripLayout(16, 57) == InStripLayout(16, 350) &&
                InStripLayout(80, 57) == InStripLayout(80, 111) &&
                InStripLayout(80, 57) == InStripLayout(80, 305) &&
                InStripLayout(80, 57) != InStripLayout(400, 57) &&
                InStripLayout(400, 57).Left >= monitor.X + 231, "Toolbar crossed a short neighboring pane");
        }
    }

    private static void TestServerRailAboveProfile()
    {
        using var screen = new Bitmap(2560, 1440);
        using (var g = Graphics.FromImage(screen))
        {
            using var divider = new Pen(Color.FromArgb(34, 34, 37));
            using var profileEdge = new SolidBrush(Color.FromArgb(37, 37, 41));
            g.Clear(Color.FromArgb(18, 18, 20));
            g.FillRectangle(Brushes.MidnightBlue, 648, 48, 1912, 1322);
            g.FillRectangle(Brushes.DimGray, 0, 1370, 2560, 70);
            g.DrawLine(divider, 121, 48, 647, 48);
            g.DrawLine(divider, 108, 64, 108, 1269);
            g.DrawLine(divider, 109, 122, 647, 122);
            // The second icon's flat top coincides with the channel header rule.
            for (int y = 50; y < 1250; y += 72)
                g.FillRectangle(Brushes.SteelBlue, 28, y, 52, 53);
            g.FillRectangle(profileEdge, 20, 1270, 608, 85);
            g.FillRectangle(profileEdge, 12, 1272, 624, 82);
            // Label strokes beyond the seam line up with the divider above it.
            for (int y = 1294; y <= 1342; y += 12)
                g.FillRectangle(Brushes.Silver, 108, y, 1, 2);
        }
        var sections = SectionDetector.Find(screen, new Rectangle(Point.Empty, screen.Size));
        Rectangle Hit(int x, int y) => sections.Single(r => r.Contains(x, y));
        var rail = Hit(52, 75);
        var footer = Hit(52, 1310);
        Assert(rail == Hit(52, 1245) && rail != Hit(300, 75) &&
            rail != Hit(300, 700) && rail != footer && footer == Hit(300, 1310) &&
            Hit(300, 75) != Hit(300, 700) && Hit(300, 700) != Hit(1700, 700),
            "Server rail, channel header/list or shared profile panel split incorrectly: " + string.Join(", ", sections));
    }

    private static void TestInsetVoicePanel()
    {
        using var screen = new Bitmap(1600, 940);
        using (var g = Graphics.FromImage(screen))
        {
            using var surface = new SolidBrush(Color.FromArgb(18, 18, 20));
            using var panel = new SolidBrush(Color.FromArgb(32, 32, 36));
            using var divider = new Pen(Color.FromArgb(38, 38, 41));
            g.Clear(surface.Color);
            g.FillRectangle(Brushes.Black, 500, 36, 1100, 860);
            g.FillRectangle(Brushes.DimGray, 0, 896, 1600, 44);
            g.DrawLine(divider, 83, 36, 499, 36);
            g.DrawLine(divider, 80, 43, 80, 699);
            g.DrawLine(divider, 80, 96, 499, 96);
            for (int y = 65; y < 650; y += 57)
                g.FillEllipse(Brushes.SteelBlue, 13, y, 50, 50);
            // A wide highlighted channel is inset too, but no pane ends there.
            g.FillRectangle(panel, 99, 390, 382, 53);
            g.FillRectangle(panel, 10, 708, 480, 178);
            g.FillRectangle(panel, 18, 700, 464, 9);
            g.DrawLine(divider, 10, 816, 489, 816);
            g.FillRectangle(Brushes.SaddleBrown, 512, 155, 530, 350);
            g.FillRectangle(Brushes.SlateGray, 1054, 155, 534, 350);
        }
        var sections = SectionDetector.Find(screen, new Rectangle(Point.Empty, screen.Size));
        Rectangle[] expected = [new(0, 0, 1600, 36), new(0, 36, 80, 664), new(80, 36, 420, 60),
            new(80, 96, 420, 604), new(0, 700, 500, 116), new(0, 816, 500, 80),
            new(500, 36, 1100, 860), new(0, 896, 1600, 44)];
        bool SamePane(Rectangle a, Rectangle b) =>
            Math.Abs(a.Left - b.Left) <= 1 && Math.Abs(a.Top - b.Top) <= 1 &&
            Math.Abs(a.Right - b.Right) <= 1 && Math.Abs(a.Bottom - b.Bottom) <= 1;
        Assert(sections.Count == expected.Length && expected.All(want => sections.Any(found => SamePane(found, want))),
            "Unexpected sections around inset voice controls: " + string.Join(", ", sections));
    }

    private static void TestSectionCapture()
    {
        var screen = Screen.FromPoint(Cursor.Position).Bounds;
        using var desktop = new Bitmap(screen.Width, screen.Height);
        int divider = screen.Width / 3;
        int row = screen.Height / 2;
        using (var g = Graphics.FromImage(desktop))
        {
            g.Clear(Color.SlateGray);
            g.FillRectangle(Brushes.MidnightBlue, divider, 0, desktop.Width - divider, desktop.Height);
            g.FillRectangle(Brushes.Gainsboro, 0, row, divider, desktop.Height - row);
            g.FillRectangle(Brushes.DarkGreen, divider, row, desktop.Width - divider, desktop.Height - row);
            g.FillRectangle(Brushes.Black, divider / 2 - 24, row / 2, 12, 12);
            g.FillRectangle(Brushes.White, divider / 2 + 12, row / 2, 12, 12);
        }
        using var overlay = new SelectionOverlay(desktop, screen, CaptureMode.Copy);
        overlay.Show();
        Application.DoEvents();
        var field = typeof(SelectionOverlay).GetField("shapePicker", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var picker = (ShapePicker)field.GetValue(overlay)!;
        Assert(picker.Popup.Items.Cast<ToolStripItem>().Select(item => item.Text).SequenceEqual(
            ["Rectangle", "Free-form", "Full screen", "Window", "Scrolling capture", "Section", "Scroll this section"]), "Unexpected capture labels");
        picker.Popup.Items[(int)CaptureShape.Section].PerformClick();
        var capture = overlay.Controls.OfType<OverlayToolbarButton>().Single(button => button.AccessibleName == "Capture selected sections");
        Assert(capture.Glyph == ToolbarGlyph.Check && capture.Text.Length == 0 && capture.Top == picker.Top &&
            capture.Right - capture.Left == picker.Height && capture.Height == picker.Height &&
            capture.Left - picker.Right == picker.Left - overlay.ModeToolbarBounds.Right, "Checkmark is misaligned with the selector");
        Point topLeft = new(divider / 2, row / 2), bottomLeft = new(divider / 2, row + row / 2);
        Point bottomRight = new(divider + divider / 2, row + row / 2);
        Rectangle first = new(0, 0, divider, row);
        void Click(Point p) => OverlayEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, p.X, p.Y, 0));
        void Hover(Point p) => OverlayEvent(overlay, "OnMouseMove", new MouseEventArgs(MouseButtons.None, 0, p.X, p.Y, 0));
        using var contrastFrame = new Bitmap(screen.Width, screen.Height);
        (int Dark, int Light) SamplePreview()
        {
            overlay.DrawToBitmap(contrastFrame, new Rectangle(Point.Empty, contrastFrame.Size));
            var b = capture.Bounds;
            foreach (int y in new[] { b.Top, b.Bottom - 1 })
            {
                foreach (int x in new[] { b.Left, b.Right - 1 })
                    Assert(contrastFrame.GetPixel(x, y) == contrastFrame.GetPixel(b.Right + 1, y),
                        "The checkmark painted a square corner over the section preview");
            }
            return (contrastFrame.GetPixel(topLeft.X - 18, topLeft.Y + 6).R,
                contrastFrame.GetPixel(topLeft.X + 18, topLeft.Y + 6).R);
        }
        Hover(bottomRight);
        var unselected = SamplePreview();
        Hover(topLeft);
        var hovering = SamplePreview();
        OverlayEvent(overlay, "OnKeyDown", new KeyEventArgs(Keys.Enter));
        Assert(overlay.Selection.IsEmpty && !capture.Enabled && overlay.DialogResult == DialogResult.None, "Hover committed an empty selection");
        Click(topLeft);
        Hover(bottomRight);
        Assert(overlay.Selection == first && capture.Enabled && overlay.DialogResult == DialogResult.None, "First pick did not persist");
        var selected = SamplePreview();
        Assert(selected == (0, 255) && hovering.Dark == 0 && unselected.Dark == 0 &&
            hovering.Light - unselected.Light >= 35 && selected.Light - hovering.Light >= 35,
            $"Unexpected section brightness: {unselected}, {hovering}, {selected}");
        Hover(topLeft);
        Assert(SamplePreview() == selected, "Hovering a selected pane changed its original colors");
        Click(bottomRight);
        Assert(overlay.Selection == new Rectangle(Point.Empty, desktop.Size), "Separated panes did not enclose the gap");
        using (var preview = new Bitmap(screen.Width, screen.Height))
        {
            overlay.DrawToBitmap(preview, new Rectangle(Point.Empty, preview.Size));
            Assert(preview.GetPixel(topLeft.X, topLeft.Y).ToArgb() == Color.SlateGray.ToArgb() &&
                preview.GetPixel(bottomLeft.X, bottomLeft.Y).R < Color.Gainsboro.R, "Preview lost the selected highlight or the gap shading");
        }
        Click(bottomLeft);
        Click(bottomRight);
        Assert(overlay.Selection == new Rectangle(0, 0, divider, screen.Height), "Removing a pane did not shrink the crop");
        Click(topLeft);
        Click(bottomLeft);
        Assert(overlay.Selection.IsEmpty && !capture.Enabled, "Removing the last pane did not clear the selection");
        Click(topLeft);
        Click(bottomRight);
        picker.Popup.Items[(int)CaptureShape.Rectangle].PerformClick();
        picker.Popup.Items[(int)CaptureShape.Section].PerformClick();
        Assert(overlay.Selection.IsEmpty && !capture.Enabled, "Old selection survived leaving Section");
        Click(topLeft);
        Click(bottomRight);
        capture.PerformClick();
        using var crop = overlay.CreateImage();
        Assert(overlay.DialogResult == DialogResult.OK && crop.Size == desktop.Size &&
            crop.GetPixel(bottomLeft.X, bottomLeft.Y).ToArgb() == Color.Gainsboro.ToArgb() &&
            crop.GetPixel(bottomRight.X, bottomRight.Y).ToArgb() == Color.DarkGreen.ToArgb() &&
            crop.GetPixel(topLeft.X - 18, topLeft.Y + 6).ToArgb() == Color.Black.ToArgb() &&
            crop.GetPixel(topLeft.X + 18, topLeft.Y + 6).ToArgb() == Color.White.ToArgb(), "The final image lost or shaded the enclosed content");

        using var single = new SelectionOverlay(desktop, screen, CaptureMode.Save, CaptureShape.Section);
        single.Show();
        OverlayEvent(single, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, topLeft.X, topLeft.Y, 0));
        OverlayEvent(single, "OnKeyDown", new KeyEventArgs(Keys.Enter));
        Assert(single.DialogResult == DialogResult.OK && single.Selection == first && single.DestinationMode == CaptureMode.Save,
            "Enter did not confirm a single pane for Save");
    }

    private static void TestManualScrollArea()
    {
        var bounds = SystemInformation.VirtualScreen;
        using var desktop = new Bitmap(bounds.Width, bounds.Height);
        using var owner = new HotkeyWindow("SnippingToolPlus.ManualScrollTest");
        foreach (var shape in new[] { CaptureShape.Scrolling, CaptureShape.Rectangle })
        {
            using var overlay = new SelectionOverlay(desktop, bounds, CaptureMode.Copy, shape);
            using var draw = new System.Windows.Forms.Timer { Interval = 100 };
            draw.Tick += (_, _) =>
            {
                draw.Stop();
                if (shape == CaptureShape.Rectangle)
                {
                    var field = typeof(SelectionOverlay).GetField("shapePicker", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                    var menu = ((ShapePicker)field.GetValue(overlay)!).Popup;
                    menu.Items[(int)CaptureShape.Scrolling].PerformClick();
                }
                if (overlay.DialogResult != DialogResult.None || !overlay.Selection.IsEmpty)
                {
                    overlay.DialogResult = DialogResult.Cancel;
                    return;
                }
                OverlayEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 100, 300, 0));
                OverlayEvent(overlay, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 450, 600, 0));
            };
            draw.Start();
            Assert(overlay.ShowDialog(owner) == DialogResult.OK && overlay.Shape == CaptureShape.Scrolling &&
                overlay.Selection == new Rectangle(100, 300, 350, 300), "Scrolling capture must use the manually drawn bounds");
        }
    }

    private static bool UnexpectedPartial(string message) => throw new InvalidOperationException(message);

    private static async Task<bool> TestLiveScroll()
    {
        using var content = new Bitmap(360, 790);
        using (var g = Graphics.FromImage(content))
        using (var pen = new Pen(Color.Black))
        {
            var random = new Random(41);
            for (int y = 0; y < content.Height; y++)
            {
                pen.Color = Color.FromArgb(random.Next(256), random.Next(256), random.Next(256));
                g.DrawLine(pen, 0, y, content.Width, y);
            }
        }
        using var window = new Form { Text = "Scrolling document fixture", ClientSize = new Size(content.Width, 300),
            TopMost = true, StartPosition = FormStartPosition.Manual, Location = new Point(110, 150),
            FormBorderStyle = FormBorderStyle.FixedSingle };
        int offset = 0;
        window.Paint += (_, e) => e.Graphics.DrawImageUnscaled(content, 0, -offset);
        window.MouseWheel += (_, e) =>
        {
            offset = Math.Clamp(offset - Math.Sign(e.Delta) * 87, 0, content.Height - window.ClientSize.Height);
            window.Invalidate();
        };
        window.Show();
        window.Hide();
        window.Show();
        window.TopMost = false;
        window.TopMost = true;
        window.Activate();
        await Task.Delay(350);
        var viewport = window.RectangleToScreen(window.ClientRectangle);
        var covering = DesktopWindows.List().TakeWhile(item => item.Handle != window.Handle).Where(item => item.Bounds.IntersectsWith(viewport)).ToList();
        if (covering.Count != 0) Console.WriteLine("Fixture is covered by " + string.Join(", ", covering));
        using var image = await ScrollingCapture.RunAsync(viewport, confirmPartial: UnexpectedPartial);
        Assert(offset > 0 && image?.Size == content.Size, "Non-browser window did not produce the full stitched image");
        return true;
    }

    private static async Task<bool> TestLiveScrollSection()
    {
        using var window = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(Screen.PrimaryScreen!.WorkingArea.Left + 70, Screen.PrimaryScreen.WorkingArea.Top + 150, 620, 350),
            TopMost = true, BackColor = Color.Black };
        using var header = new Panel { Bounds = new Rectangle(0, 0, 620, 62), BackColor = Color.Gray };
        using var pane = new Panel { Bounds = new Rectangle(160, 62, 460, 288), BackColor = Color.White };
        window.Controls.AddRange([header, pane]);
        using var content = new Bitmap(pane.Width, 795);
        using (var g = Graphics.FromImage(content))
        {
            g.Clear(Color.White);
            var random = new Random(84);
            for (int y = 0; y < content.Height; y += 7)
                g.FillRectangle(Brushes.Navy, 25, y, random.Next(40, 240), 3);
            g.FillRectangle(Brushes.Red, 10, 3, 12, 10);
            g.FillRectangle(Brushes.LimeGreen, 10, content.Height - 13, 12, 10);
        }
        int offset = 0;
        const int pinnedTop = 82, pinnedBottom = 35;
        int movingHeight = pane.Height - pinnedTop - pinnedBottom;
        pane.Paint += (_, e) =>
        {
            e.Graphics.Clear(Color.White);
            e.Graphics.DrawImage(content, new Rectangle(0, pinnedTop, pane.Width, movingHeight),
                new Rectangle(0, offset, pane.Width, movingHeight), GraphicsUnit.Pixel);
            e.Graphics.FillRectangle(Brushes.Orange, 4, 0, 45, pinnedTop);
            e.Graphics.FillRectangle(Brushes.Blue, 4, pane.Height - pinnedBottom, 45, pinnedBottom);
        };
        pane.MouseWheel += (_, e) =>
        {
            offset = Math.Clamp(offset - Math.Sign(e.Delta) * 80, 0, content.Height - movingHeight);
            pane.Invalidate();
        };
        window.Show();
        window.Hide();
        window.Show();
        window.TopMost = false;
        window.TopMost = true;
        window.Activate();
        await Task.Delay(350);
        var bounds = SystemInformation.VirtualScreen;
        var expected = pane.RectangleToScreen(pane.ClientRectangle);
        var click = pane.PointToScreen(new Point(85, 107));
        using var desktop = CaptureService.FreezeDesktop(bounds);
        using var overlay = new SelectionOverlay(desktop, bounds, CaptureMode.Copy);
        using var owner = new HotkeyWindow("SnippingToolPlus.ScrollSectionTest");
        overlay.Shown += (_, _) => overlay.BeginInvoke(() =>
        {
            var field = typeof(SelectionOverlay).GetField("shapePicker", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            ((ShapePicker)field.GetValue(overlay)!).Popup.Items[(int)CaptureShape.ScrollSection].PerformClick();
            var local = overlay.PointToClient(click);
            OverlayEvent(overlay, "OnMouseMove", new MouseEventArgs(MouseButtons.None, 0, local.X, local.Y, 0));
            OverlayEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, local.X, local.Y, 0));
            if (overlay.DialogResult == DialogResult.None) overlay.DialogResult = DialogResult.Cancel;
        });
        Assert(overlay.ShowDialog(owner) == DialogResult.OK && overlay.ScrollPoint == click, "Clicking the pane did not start capture");
        var selected = overlay.Selection;
        selected.Offset(bounds.Location);
        Assert(selected == expected, $"Pane detector returned {selected}, expected {expected}");
        using var result = await ScrollingCapture.RunAsync(selected, overlay.ScrollPoint, UnexpectedPartial);
        Assert(result != null && result.Size == new Size(content.Width, content.Height + pinnedTop + pinnedBottom) &&
            offset == content.Height - movingHeight,
            $"Pane stopped at {offset} with image {result?.Size}");
        var first = result!.GetPixel(15, pinnedTop + 7);
        var last = result.GetPixel(15, result.Height - pinnedBottom - 7);
        for (int y = 0; y < result.Height; y++)
        {
            var pixel = result.GetPixel(7, y);
            bool headerPixel = pixel.R > pixel.B + 100 && pixel.G > pixel.B + 40;
            bool footerPixel = pixel.B > pixel.R + 100;
            Assert(headerPixel == (y < pinnedTop) && footerPixel == (y >= result.Height - pinnedBottom),
                $"Pinned header or footer misplaced at row {y}");
        }
        Assert(first.R > first.G + 80 && last.G > last.R + 80, "Missing first or last pane content");
        return true;
    }

    private static void TestWindowCapture()
    {
        using var target = new Form { Text = "Window capture fixture", TopMost = true, StartPosition = FormStartPosition.CenterScreen,
            Size = new Size(480, 320), BackColor = Color.Teal };
        target.Show();
        // A test host started hidden can pass that initial show state to its
        // first top-level window. Present the fixture explicitly before hit testing.
        target.Hide();
        target.Show();
        target.TopMost = false;
        target.TopMost = true;
        target.Activate();
        Pump(Task.Delay(450).ContinueWith(_ => true));
        var bounds = SystemInformation.VirtualScreen;
        using var desktop = CaptureService.FreezeDesktop(bounds);
        using var overlay = new SelectionOverlay(desktop, bounds, CaptureMode.Copy, CaptureShape.Window);
        overlay.Show();
        Application.DoEvents();
        var item = target.PointToScreen(new Point(50, 100));
        var pointer = overlay.PointToClient(item);
        var click = new MouseEventArgs(MouseButtons.Left, 1, pointer.X, pointer.Y, 0);
        OverlayEvent(overlay, "OnMouseMove", click);
        Assert(overlay.SelectedWindow == target.Handle, $"Expected window {target.Handle} at {item}, got {overlay.SelectedWindow}, selection {overlay.Selection}, overlay {overlay.Bounds}");
        OverlayEvent(overlay, "OnMouseDown", click);
        Assert(overlay.DialogResult == DialogResult.OK, "Window selection did not finish");
        overlay.Hide();
        var visible = Pump(DesktopWindows.RevealAsync(target.Handle));
        Assert(visible.Contains(item) && visible.Size == overlay.Selection.Size, "Window capture disagrees with hover bounds");
        using var image = CaptureService.FreezeDesktop(visible);
        var pixel = image.GetPixel(item.X - visible.X, item.Y - visible.Y);
        Assert(pixel.G > pixel.R + 45 && pixel.B > pixel.R + 45, "Window content was missing");
    }

    private static void TestRecognition()
    {
        Task<TextRecognitionResult> pending;
        using (var image = new Bitmap(1024, 300))
        using (var graphics = Graphics.FromImage(image))
        using (var font = new Font("Segoe UI", 32))
        {
            graphics.Clear(Color.White);
            graphics.DrawString("SNIPPING TOOL PLUS", font, Brushes.Black, 32, 30);
            graphics.DrawString("Read text 12345", font, Brushes.Black, 32, 130);
            image.Save(Path.Combine(root, "ocr-fixture.png"), ImageFormat.Png);
            pending = Recognize(image);
        }
        var result = Pump(pending);
        Assert(result.Text.Contains("SNIPPING TOOL PLUS", StringComparison.OrdinalIgnoreCase), "Headline not recognized: " + result.Text);
        Assert(result.Text.Contains("12345"), "Digits not recognized: " + result.Text);
        Assert(result.Words.Count >= 6, "Word boxes missing");
        Assert(result.Words.All(word => word.Bounds.Width > 0 && word.Bounds.Height > 0
            && word.Bounds.Left >= 0 && word.Bounds.Top >= 0 && word.Bounds.Right <= 1025 && word.Bounds.Bottom <= 301), "Word bounds were not mapped to original pixels");
        Console.WriteLine("  OCR engine: " + result.Language);
        using var blank = new Bitmap(200, 100);
        using (var graphics = Graphics.FromImage(blank)) graphics.Clear(Color.White);
        Assert(Pump(Recognize(blank)).Words.Count == 0, "Blank image produced text");
    }

    private static void TestRecognitionFormatting()
    {
        Assert(TextRecognition.RecognitionSize(new Size(6000, 3000), 2600) == new Size(2600, 1300), "Large image scaling exceeded the engine limit");
        Assert(TextRecognition.RecognitionSize(new Size(100, 50), 2600) == new Size(400, 200), "Small text was not upscaled");
        Assert(TextRecognition.RecognitionSize(new Size(1, 6000), 2600).Width == 1, "Thin image collapsed");
        Assert(TextRecognitionResult.WithoutLineBreaks("First\r\n  second\nthird") == "First second third", "Line break removal failed");
        var result = new TextRecognitionResult("One two\nThree", [
            new("One", new RectangleF(1, 1, 10, 10), 0),
            new("two", new RectangleF(12, 1, 10, 10), 0),
            new("Three", new RectangleF(1, 14, 10, 10), 1)], "English");
        Assert(result.SelectedText([2, 0, 0, 1]) == "One two" + Environment.NewLine + "Three", "Selection order or line grouping was lost");
    }

    private static void TestRecognitionCancellation()
    {
        using var image = new Bitmap(50, 50);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Throws<OperationCanceledException>(() => Pump(Recognize(image, cancellation.Token)));
    }


    private static void CanvasEvent(TextRecognitionCanvas canvas, string method, MouseEventArgs args) =>
        typeof(TextRecognitionCanvas).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(canvas, [args]);

    private static void TestTextActionsUi()
    {
        using var image = new Bitmap(1024, 300);
        using (var graphics = Graphics.FromImage(image))
        using (var font = new Font("Segoe UI", 32))
        {
            graphics.Clear(Color.White);
            graphics.DrawString("SNIPPING TOOL PLUS", font, Brushes.Black, 32, 30);
            graphics.DrawString("Read text 12345", font, Brushes.Black, 32, 130);
        }
        var recognized = Pump(Recognize(image));
        foreach (bool dark in new[] { false, true })
        {
            Theme.TestDark = dark;
            using var form = new TextActionsForm(image, recognized);
            form.Show(); Application.DoEvents();
            Assert(form.Editor.Text.Contains("12345"), "Recognized text did not reach the editor");
            foreach (var control in Descendants(form).Where(c => c is ActionButton || c is Label))
                Assert(control.Parent!.ClientRectangle.Contains(control.Bounds), "Clipped OCR control: " + control.Text + " " + control.Bounds + " parent " + control.Parent.ClientSize);
            var first = form.Preview.WordBounds(0);
            var second = form.Preview.WordBounds(1);
            var start = Point.Round(new PointF(first.Left + first.Width / 2, first.Top + first.Height / 2));
            var end = Point.Round(new PointF(second.Left + second.Width / 2, second.Top + second.Height / 2));
            CanvasEvent(form.Preview, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, start.X, start.Y, 0));
            CanvasEvent(form.Preview, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, end.X, end.Y, 0));
            CanvasEvent(form.Preview, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, end.X, end.Y, 0));
            Assert(form.Preview.SelectedIndices.Count == 2, "Dragging did not select the first two words");
            Assert(form.CopyText(true) == recognized.SelectedText([0, 1]), "Selected image words did not reach the copy action");
            form.Editor.Select(0, 3);
            Assert(form.CopyText(true) == form.Editor.SelectedText, "Editable text selection was ignored");
            Descendants(form).OfType<CheckBox>().Single(c => c.Text == "Remove line breaks").Checked = true;
            Assert(!form.CopyText(false).Contains('\n') && !form.CopyText(false).Contains('\r'), "Copy all did not flatten line breaks");
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(200);
            while (DateTime.UtcNow < deadline) { Application.DoEvents(); Thread.Sleep(5); }
            using var rendered = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(rendered, new Rectangle(Point.Empty, rendered.Size));
            rendered.Save(Path.Combine(root, dark ? "text-actions-dark.png" : "text-actions-light.png"), ImageFormat.Png);
            form.Close(); form.Dispose();
        }
        Theme.TestDark = null;
        using var empty = new TextActionsForm(image, new TextRecognitionResult("", [], "English"));
        empty.Show(); Application.DoEvents();
        Assert(!Descendants(empty).OfType<ActionButton>().Any(b => b.Text.StartsWith("Copy") && b.Enabled), "Empty OCR result enabled copying");
        empty.Close();
        using var cancelled = new TextActionsForm(image);
        cancelled.Show(); cancelled.Close();
        for (int i = 0; i < 30; i++) { Application.DoEvents(); Thread.Sleep(5); }
    }

    private static void TestHdrEncoding()
    {
        foreach (uint white in new uint[] { 1000, 3500, 2000, 1000 })
        {
            byte[] map = HdrCapture.EncodingFor(white);
            for (int code = 0; code <= 255; code++)
            {
                double s = code / 255.0;
                double linear = s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
                ushort raw = BitConverter.HalfToUInt16Bits((Half)(linear * white / 1000));
                Assert(map[raw] == code, $"Unexpected SDR code for {code} at white level {white}");
            }
            Assert(map[BitConverter.HalfToUInt16Bits((Half)8)] == 255 &&
                map[BitConverter.HalfToUInt16Bits((Half)(-0.1))] == 0, "Out-of-gamut channels exceeded the SDR range");
        }
    }

    private static Bitmap CodeFixture(ZXing.BarcodeFormat format, string text, bool inverted = false)
    {
        int height = format == ZXing.BarcodeFormat.QR_CODE ? 240 : 100;
        var hints = new Dictionary<ZXing.EncodeHintType, object> { [ZXing.EncodeHintType.CHARACTER_SET] = "UTF-8" };
        var matrix = new ZXing.MultiFormatWriter().encode(text, format, 280, height, hints);
        var bitmap = new Bitmap(matrix.Width, matrix.Height);
        for (int y = 0; y < matrix.Height; y++)
            for (int x = 0; x < matrix.Width; x++)
                bitmap.SetPixel(x, y, matrix[x, y] != inverted ? Color.Black : Color.White);
        return bitmap;
    }

    private sealed class TestClock : TimeProvider
    {
        internal DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static async Task AddRecent(RecentSnips store, string kind, string text, int index)
    {
        using var bitmap = new Bitmap(640, 320);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            using var title = new Font("Segoe UI", 40, FontStyle.Bold, GraphicsUnit.Pixel);
            using var stripe = new SolidBrush(Color.FromArgb(22, 60 + 20 * index, 152));
            g.FillRectangle(stripe, 0, 0, 640, 42);
            g.DrawString(text, title, Brushes.Black, 36, 90);
            g.FillRectangle(Brushes.Gainsboro, 36, 178, 490, 14);
            g.FillRectangle(Brushes.Gainsboro, 36, 210, 370, 14);
        }
        bitmap.SetPixel(1, 1, Color.Transparent);
        using var png = new MemoryStream();
        bitmap.Save(png, ImageFormat.Png);
        await store.AddAsync(png.ToArray(), bitmap.Size, kind);
    }

    private static async Task<bool> TestRecents()
    {
        string dir = Directory.CreateDirectory(Path.Combine(root, Guid.NewGuid().ToString("N"))).FullName;
        var clock = new TestClock();
        var store = new RecentSnips(dir, clock);
        string unrelated = Path.Combine(dir, "Screenshot 2026.png");
        File.WriteAllText(unrelated, "keep");
        await AddRecent(store, "Freeform", "One", 0);
        var first = store.Items.Single();
        clock.Now = clock.Now.AddHours(24).AddTicks(-1);
        await AddRecent(store, "Fullscreen", "Two", 1);
        await AddRecent(store, "Edited", "Three", 2);
        store = new RecentSnips(dir, clock);
        store.Refresh();
        Assert(store.Items.Count == 3 && store.Items.Last() == first, "Restart or same-tick captures lost history");
        using (var restored = store.Read(first))
            Assert(restored.Size == new Size(640, 320) && restored.GetPixel(1, 1).A == 0 && restored.GetPixel(10, 10).B == 152,
                "History changed pixels");
        clock.Now = clock.Now.AddTicks(1);
        Throws<FileNotFoundException>(() => store.Read(first));
        store.Refresh();
        Assert(store.Items.Count == 2 && !File.Exists(Path.Combine(dir, first.Name)), "24-hour boundary not applied");
        var removed = store.Items[0];
        store.Remove(removed);
        Assert(store.Items.Count == 1 && !File.Exists(Path.Combine(dir, removed.Name)), "Remove failed");
        store.Remove();
        Assert(store.Items.Count == 0 && Directory.GetFiles(dir).Single() == unrelated, "Clear touched unrelated files");
        using var example = new Bitmap(640, 480);
        int attempts = 0;
        void Copy(Bitmap image, MemoryStream stream)
        {
            if (++attempts == 1) throw new System.Runtime.InteropServices.ExternalException("Busy");
            Assert(stream.Length > 0 && image.Size == example.Size, "Lost clipboard payload");
        }
        var result = await CaptureService.DeliverAsync(example, CaptureMode.Copy, dir, store, "Fullscreen", Copy);
        Assert(result.Copied && store.Items.Count == 1 && attempts == 2, "Retries lost or duplicated a snip");
        using (var full = store.Read(store.Items.Single()))
            await CaptureService.DeliverAsync(full, CaptureMode.Copy, "", setClipboard: Copy);
        Assert(store.Items.Count == 1, "Re-copy duplicated an item");
        var saved = await CaptureService.DeliverAsync(example, CaptureMode.Save, dir, store, "Window", Copy);
        Assert(store.Items.Count == 2 && File.Exists(saved.SavedPath), "Missing saved snip");
        store.Remove();
        Assert(File.Exists(saved.SavedPath), "Recents deleted a saved screenshot");
        var badStore = new RecentSnips(unrelated, clock);
        await AddRecent(badStore, "Rectangle", "Failed", 0);
        Assert(badStore.Error != null && badStore.Items.Count == 0, "History failure was silent");
        return true;
    }

    private static async Task<bool> TestRecentsPage()
    {
        var clock = new TestClock();
        var store = new RecentSnips(Path.Combine(root, Guid.NewGuid().ToString("N")), clock);
        AppSettings? saved = null;
        using var form = new SettingsForm(new AppSettings(), (value, _) => { saved = value; return null; }, null,
            startupEnabled: false, recents: store);
        form.Show();
        form.ShowRecents();
        var cards = Descendants(form).OfType<RecentCard>().ToArray();
        Assert(!cards.Any(c => c.Visible), "Empty history shows cards");
        foreach (var (i, title) in new[] { "Lecture notes", "Circuit design", "Office hours", "Exam review", "Lab report", "Project ideas", "Homework" }.Index())
        {
            clock.Now = clock.Now.AddMinutes(7);
            await AddRecent(store, i == 0 ? "Edited" : "Rectangle", title, i);
        }
        for (int i = 0; i < 100 && cards.Any(c => c.Preview == null); i++) await Task.Delay(20);
        Assert(cards.Length == 6 && cards.All(c => c.Visible && c.Preview != null), "Missing previews");
        var summary = Descendants(form).OfType<Label>().Single(c => c.Text == "7 snips");
        foreach (bool dark in new[] { true, false })
        {
            Theme.TestDark = dark;
            form.RefreshTheme();
            using var shot = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(shot, new Rectangle(Point.Empty, shot.Size));
            shot.Save(Path.Combine(root, dark ? "recents-dark.png" : "recents-light.png"), ImageFormat.Png);
        }
        Theme.TestDark = null;
        Descendants(form).OfType<ActionButton>().Single(c => c.AccessibleName == "Next page").PerformClick();
        Assert(cards.Count(c => c.Visible) == 1 && cards[0].Item == store.Items.Last(), "Pagination failed");
        Assert(summary.Text == "7 snips", "Recents should show only the total count across pages");
        var search = Descendants(form).OfType<TextBox>().Single(c => c.AccessibleName == "Search recent snips");
        search.Text = "Edited";
        Assert(cards.Count(c => c.Visible) == 1 && cards[0].Item?.Kind == "Edited", "Type filter failed");
        search.Text = "640x320";
        Assert(cards.Count(c => c.Visible) == 6, "Size filter failed");
        var menu = cards[0].ContextMenuStrip!;
        menu.Show(cards[0], Point.Empty);
        menu.Items[1].PerformClick();
        menu.Close();
        Assert(store.Items.Count == 6, "Remove via menu failed");
        Descendants(form).OfType<CheckBox>().Single(c => c.Text.Contains("24 hours")).Checked = false;
        form.SaveSettings();
        Assert(saved is { KeepRecents: false }, "Opt-out lost");
        store.Remove();
        return true;
    }

    private static async Task<bool> TestRecentsSearch()
    {
        var store = new RecentSnips(Path.Combine(root, Guid.NewGuid().ToString("N")), TimeProvider.System);
        await AddRecent(store, "Rectangle", "Electric circuits", 1);
        using var form = new SettingsForm(new AppSettings(), (_, _) => null, null, startupEnabled: false, recents: store);
        form.Show();
        form.ShowRecents();
        var search = Descendants(form).OfType<TextBox>().Single(c => c.AccessibleName == "Search recent snips");
        search.Text = "circuits";
        var cards = Descendants(form).OfType<RecentCard>().ToArray();
        for (int i = 0; i < 240 && !cards.Any(c => c.Visible); i++) await Task.Delay(100);
        Assert(cards.Count(c => c.Visible) == 1, "Offline text search failed");
        search.Text = "voltage";
        Assert(!cards.Any(c => c.Visible), "Stale search result");
        store.Remove();
        return true;
    }

    private static void TestFullscreenSettings()
    {
        var legacy = JsonSerializer.Deserialize<AppSettings>("{}")!;
        Assert(!legacy.SaveFullScreen && legacy.ShowFullScreenPreview &&
            !legacy.ExtraHotkeys.ContainsKey(AppAction.FullScreenSnip), "Unexpected legacy defaults");
        AppSettings? saved = null;
        using var form = new SettingsForm(legacy, (value, _) => { saved = value; return null; }, null, startupEnabled: false);
        form.Show(); Application.DoEvents();
        foreach (var check in Descendants(form).OfType<CheckBox>())
        {
            if (check.Text == "Fullscreen snip" || check.Text == "Save a PNG as well as copying") check.Checked = true;
            if (check.Text == "Show a two-second thumbnail to crop or annotate") check.Checked = false;
        }
        form.SaveSettings();
        Assert(saved is { SaveFullScreen: true, ShowFullScreenPreview: false } &&
            saved.ExtraHotkeys.ContainsKey(AppAction.FullScreenSnip), "Fullscreen settings did not save");
        saved!.Validate();
    }

    private static void TestAnnotations()
    {
        using var original = new Bitmap(1600, 900, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(original))
        {
            g.Clear(Color.White);
            g.FillRectangle(Brushes.Black, 1200, 550, 100, 80);
        }
        using var editor = new FullScreenCropEditor(original, Screen.PrimaryScreen!.WorkingArea);
        editor.Show();
        Application.DoEvents();
        var b = editor.ImageBounds;
        var tools = Descendants(editor).OfType<OverlayToolbarButton>().ToArray();
        void Select(ToolbarGlyph glyph) => tools.Single(button => button.Glyph == glyph).PerformClick();
        Point At(int x, int y) => new(b.Left + (int)Math.Round(b.Width * x / 1600d), b.Top + (int)Math.Round(b.Height * y / 900d));
        void Mouse(string name, Point at) => typeof(FullScreenCropEditor).GetMethod(name,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(editor, [new MouseEventArgs(MouseButtons.Left, 1, at.X, at.Y, 0)]);
        void Draw(ToolbarGlyph glyph, int x, int y, int right, int bottom)
        {
            Select(glyph);
            Mouse("OnMouseDown", At(x, y));
            Mouse("OnMouseMove", At(right, bottom));
            Mouse("OnMouseUp", At(right, bottom));
        }
        Draw(ToolbarGlyph.Pen, 200, 200, 500, 200);
        Draw(ToolbarGlyph.Arrow, 600, 200, 900, 400);
        Draw(ToolbarGlyph.Rectangle, 200, 400, 500, 700);
        Draw(ToolbarGlyph.Highlight, 600, 500, 950, 620);
        Draw(ToolbarGlyph.Blur, 1100, 450, 1400, 690);
        Draw(ToolbarGlyph.Text, 960, 200, 960, 200);
        var entry = editor.Controls.OfType<TextBox>().Single();
        Assert(entry.Visible, "Text entry did not appear");
        entry.Text = "Notes";
        Select(ToolbarGlyph.Crop);
        using (var result = editor.CreateImage())
        {
            Assert(result.Size == original.Size && result.GetPixel(300, 200).G < 150, "Missing pen mark");
            Assert(result.GetPixel(750, 300).G < 150, "Missing arrow");
            Assert(result.GetPixel(200, 520).G < 150 && result.GetPixel(350, 520).G == 255, "Bad box outline");
            Assert(result.GetPixel(700, 550).B is > 100 and < 240, "Highlight should be translucent");
            Assert(result.GetPixel(1200, 580).R is > 0 and < 255 && result.GetPixel(1450, 580).R == 255, "Blur region failed");
            Assert(Enumerable.Range(960, 155).Any(x => Enumerable.Range(200, 90).Any(y => result.GetPixel(x, y).G < 160)), "Missing label");
        }
        Draw(ToolbarGlyph.Crop, 100, 100, 1500, 800);
        var crop = editor.Selection;
        using (var result = editor.CreateImage())
            Assert(result.Size == crop.Size && result.GetPixel(300 - crop.Left, 200 - crop.Top).G < 150, "Mark moved during crop");
        Select(ToolbarGlyph.Undo);
        Assert(editor.Selection.Size == original.Size, "Undo did not restore crop");
        Select(ToolbarGlyph.Redo);
        Assert(editor.Selection == crop, "Redo did not restore crop");
        using (var preview = new Bitmap(editor.Width, editor.Height))
        {
            editor.DrawToBitmap(preview, new Rectangle(Point.Empty, preview.Size));
            preview.Save(Path.Combine(root, "editor.png"), ImageFormat.Png);
        }
        for (int i = 0; i < 7; i++) Select(ToolbarGlyph.Undo);
        Assert(!tools.Single(t => t.Glyph == ToolbarGlyph.Undo).Enabled, "An edit created extra undo entries");
        using (var result = editor.CreateImage())
            Assert(result.GetPixel(300, 200).G == 255 && result.GetPixel(1200, 580).R == 0, "Incomplete undo");
        Select(ToolbarGlyph.Redo);
        Draw(ToolbarGlyph.Pen, 300, 300, 300, 300);
        Assert(!tools.Single(t => t.Glyph == ToolbarGlyph.Redo).Enabled, "Redo survived new edit");
        Assert(original.GetPixel(300, 200).G == 255 && original.GetPixel(1200, 580).R == 0, "Modified original");
    }

    private static void TestThumbnailEditing()
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        using var source = new Bitmap(800, 450);
        using (var g = Graphics.FromImage(source)) g.Clear(Color.White);
        var area = Screen.PrimaryScreen!.WorkingArea;
        using var preview = new FullScreenThumbnail(source, area);
        using var editor = new FullScreenCropEditor(source, area);
        DialogResult result = DialogResult.None;
        preview.CropRequested += () =>
        {
            preview.Close();
            editor.Shown += (_, _) =>
            {
                Descendants(editor).OfType<OverlayToolbarButton>().Single(b => b.Glyph == ToolbarGlyph.Pen).PerformClick();
                var bounds = editor.ImageBounds;
                var click = new MouseEventArgs(MouseButtons.Left, 1, bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2, 0);
                typeof(FullScreenCropEditor).GetMethod("OnMouseDown", flags)!.Invoke(editor, [click]);
                typeof(FullScreenCropEditor).GetMethod("OnMouseUp", flags)!.Invoke(editor, [click]);
                editor.Controls.OfType<OverlayToolbarButton>().Single().PerformClick();
            };
            result = editor.ShowDialog();
        };
        preview.Show();
        typeof(FullScreenThumbnail).GetMethod("OnMouseClick", flags)!.Invoke(preview, [new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0)]);
        Assert(result == DialogResult.OK, "The checkmark did not accept edits");
        using var image = editor.CreateImage();
        using var dib = ImageClipboard.CreateDibV5(image);
        var bytes = dib.ToArray();
        int center = 124 + (225 * 800 + 400) * 4;
        Assert(bytes[center + 1] < 150 && bytes[center + 2] > 200 && source.GetPixel(400, 225).G == 255,
            "The edited bitmap did not reach the clipboard encoder intact");
    }

    private static async Task<bool> TestPin()
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var area = Screen.PrimaryScreen!.WorkingArea;
        using var source = new Bitmap(800, 450);
        using (var g = Graphics.FromImage(source))
        {
            g.Clear(Color.White);
            g.FillRectangle(Brushes.MidnightBlue, 420, 60, 280, 140);
            for (int x = 420; x < 700; x += 12)
                g.DrawLine(Pens.Turquoise, x, 60, x + 70, 200);
        }
        using var editor = new FullScreenCropEditor(source, area);
        editor.Shown += (_, _) =>
        {
            var b = editor.ImageBounds;
            void Mouse(string method, int x, int y) => typeof(FullScreenCropEditor).GetMethod(method, flags)!
                .Invoke(editor, [new MouseEventArgs(MouseButtons.Left, 1, b.Left + b.Width * x / 100, b.Top + b.Height * y / 100, 0)]);
            Mouse("OnMouseDown", 20, 20);
            Mouse("OnMouseUp", 80, 80);
            Descendants(editor).OfType<OverlayToolbarButton>().Single(x => x.Glyph == ToolbarGlyph.Pen).PerformClick();
            Mouse("OnMouseDown", 30, 50);
            Mouse("OnMouseUp", 70, 50);
            editor.Controls.OfType<ActionButton>().Single(x => x.Glyph == ToolbarGlyph.Pin).PerformClick();
        };
        Assert(editor.ShowDialog() == DialogResult.OK && editor.PinRequested, "Pin did not accept the edited image");
        using var pin = new PinnedSnip(editor.CreateImage(), area);
        editor.Dispose();
        source.Dispose();
        pin.Show();
        Assert(pin.TopMost && !pin.ShowInTaskbar && area.Contains(pin.Bounds) && pin.Width <= 485, "Unexpected pin size or placement");
        int before = pin.Width;
        typeof(PinnedSnip).GetMethod("OnMouseWheel", flags)!.Invoke(pin, [new MouseEventArgs(MouseButtons.None, 0, 20, 20, 120)]);
        Assert(pin.Width > before && area.Contains(pin.Bounds), "Zoom did not keep pin on screen");
        void Drag(string method, int x, int y) => typeof(PinnedSnip).GetMethod(method, flags)!
            .Invoke(pin, [new MouseEventArgs(MouseButtons.Left, 1, x, y, 0)]);
        var target = new Point(area.Left + 10, area.Top + 10);
        Drag("OnMouseDown", 30, 30);
        Drag("OnMouseMove", 30 + target.X - pin.Left, 30 + target.Y - pin.Top);
        Drag("OnMouseUp", 30, 30);
        Assert(pin.Location == target, "Drag lost pointer offset");
        var saved = pin.Bounds;
        var close = pin.Controls.OfType<Button>().Single(b => b.AccessibleName == "Close pinned snip");
        var undo = pin.Controls.OfType<Button>().Single(b => b.Text == "Undo");
        var closeBounds = close.Bounds;
        using var bare = new Bitmap(pin.Width, pin.Height);
        close.Hide();
        pin.DrawToBitmap(bare, pin.ClientRectangle);
        close.Show();
        int[]? initialPixels = null;
        void Snapshot(string name)
        {
            using var shot = new Bitmap(pin.Width, pin.Height);
            pin.DrawToBitmap(shot, pin.ClientRectangle);
            shot.Save(Path.Combine(root, name + ".png"), ImageFormat.Png);
            if (!close.Visible) return;
            Assert(shot.GetPixel(pin.Width / 2, pin.Height / 2).G < 150, "Pin lost the annotation");
            Assert(close.Bounds == closeBounds, "The X moved on restore");
            // Compare with the actual snip, since two identical renders can both contain a square.
            int radius = close.Width / 2;
            Assert(close.Region?.IsVisible(radius, radius) == true && !close.Region.IsVisible(0, 0)
                && !close.Region.IsVisible(close.Width - 1, close.Height - 1), "Close button still has square corners");
            for (int y = 0; y < close.Height; y++)
            for (int x = 0; x < close.Width; x++)
            {
                int dx = x - radius, dy = y - radius;
                if (dx * dx + dy * dy <= (radius + 1) * (radius + 1)) continue;
                Assert(!close.Region!.IsVisible(x, y), $"Close button extends outside the circle at {x}, {y}");
                Assert(shot.GetPixel(close.Left + x, close.Top + y) == bare.GetPixel(close.Left + x, close.Top + y),
                    $"Unexpected background outside the close circle at {x}, {y}");
            }
            var pixels = (from y in Enumerable.Range(close.Top, close.Height)
                          from x in Enumerable.Range(close.Left, close.Width)
                          select shot.GetPixel(x, y).ToArgb()).ToArray();
            initialPixels ??= pixels;
            Assert(initialPixels.SequenceEqual(pixels), "The X changed appearance on restore");
        }
        Snapshot("pinned");
        close.PerformClick();
        Assert(undo.Visible && !close.Visible && area.Contains(pin.Bounds), "Dismissal did not offer undo");
        Snapshot("undo-pin");
        await Task.Delay(400);
        undo.PerformClick();
        Assert(close.Visible && !undo.Visible && pin.Bounds == saved, "Undo did not restore the original pin");
        close.Focus();
        typeof(Button).GetMethod("OnMouseEnter", flags)!.Invoke(close, [EventArgs.Empty]);
        Snapshot("restored");
        using var other = new PinnedSnip(new Bitmap(5, 5), area);
        other.Show();
        close.PerformClick();
        await Task.Delay(800);
        Assert(undo.Visible && !pin.IsDisposed, "Undo expired too early");
        await Task.Delay(400);
        Assert(pin.IsDisposed && other.Visible, "Pin expiry failed or affected a second pin");
        return true;
    }

    private static async Task<bool> TestDirectFullscreen()
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var screen = Screen.FromPoint(Cursor.Position);
        using var fixture = new Form { Bounds = screen.Bounds, StartPosition = FormStartPosition.Manual,
            FormBorderStyle = FormBorderStyle.None, BackColor = Color.DarkRed, TopMost = true };
        fixture.Bounds = screen.Bounds;
        fixture.Paint += (_, args) => args.Graphics.FillRectangle(Brushes.White, fixture.ClientSize.Width / 2, 0,
            fixture.ClientSize.Width / 2, fixture.ClientSize.Height / 2);
        fixture.Show(); fixture.Refresh();
        using var app = new TrayApplication("FullscreenTest." + Guid.NewGuid().ToString("N"));
        typeof(TrayApplication).GetField("startupMessage", flags)!.SetValue(app, null);
        var shortcuts = (HotkeyWindow)typeof(TrayApplication).GetField("hotkeys", flags)!.GetValue(app)!;
        var memory = (CaptureMemory)typeof(TrayApplication).GetField("memory", flags)!.GetValue(app)!;
        var settingsField = typeof(TrayApplication).GetField("settings", flags)!;
        string directory = Path.Combine(root, "fullscreen-" + Guid.NewGuid().ToString("N"));
        var settings = new AppSettings { SaveFolder = directory, ShowConfirmation = false, ShowFullScreenPreview = false,
            CopyHotkey = new(Keys.F20, HotkeyModifiers.Control), SaveHotkey = new(Keys.F21, HotkeyModifiers.Control),
            ExtraHotkeys = new() { [AppAction.FullScreenSnip] = new(Keys.F23, HotkeyModifiers.Control) } };
        shortcuts.Apply(settings);
        settingsField.SetValue(app, settings);
        async Task Until(Func<bool> predicate)
        {
            var end = DateTime.UtcNow.AddSeconds(6);
            while (!predicate() && DateTime.UtcNow < end) await Task.Delay(20);
            Assert(predicate(), "Fullscreen capture timed out");
        }
        async Task Snap()
        {
            var previous = memory.Image;
            NativeMethods.PostMessage(shortcuts.Handle, 0x0312, (int)AppAction.FullScreenSnip + 1, 0);
            await Until(() => memory.Image != previous && !(bool)typeof(TrayApplication).GetField("busy", flags)!.GetValue(app)!);
        }
        FullScreenThumbnail? Preview() => Application.OpenForms.OfType<FullScreenThumbnail>().SingleOrDefault();
        void ClickPreview()
        {
            var handle = Preview()!.Handle;
            NativeMethods.PostMessage(handle, 0x0201, 1, 0x00050005);
            NativeMethods.PostMessage(handle, 0x0202, 0, 0x00050005);
        }
        await Snap();
        using (var clip = Clipboard.GetImage()) Assert(clip?.Size == screen.Bounds.Size, "Direct copy missed the monitor");
        Assert(Preview() == null && !Directory.Exists(directory), "Disabled thumbnail or copy-only output ignored");
        settingsField.SetValue(app, settings with { ShowFullScreenPreview = true });
        await Snap();
        await Task.Delay(400);
        var preview = Preview()!;
        Assert(screen.WorkingArea.Contains(preview.Bounds) && preview.Left > screen.WorkingArea.Left + screen.WorkingArea.Width / 2 &&
            preview.Top > screen.WorkingArea.Top + screen.WorkingArea.Height / 2 && GetForegroundWindow() != preview.Handle,
            $"Thumbnail {preview.Bounds}, work area {screen.WorkingArea}, activated={GetForegroundWindow() == preview.Handle}");
        // The corner occupied by the entering card is clear again after the slide.
        var exposed = new Rectangle(screen.WorkingArea.Right - 10, screen.WorkingArea.Bottom - 10, 6, 6);
        using (var afterSlide = CaptureService.FreezeDesktop(exposed))
        {
            var corner = new Point(exposed.X - screen.Bounds.X, exposed.Y - screen.Bounds.Y);
            Assert(afterSlide.GetPixel(2, 2) == memory.Image!.GetPixel(corner.X + 2, corner.Y + 2),
                "Thumbnail left an image at its previous position");
        }
        await Task.Delay(1250);
        Assert(Preview() == preview, "Thumbnail expired early");
        await Until(() => Preview() == null);
        settingsField.SetValue(app, settings with { ShowFullScreenPreview = true, SaveFullScreen = true });
        await Snap();
        string originalPath = memory.SavedPath!;
        var original = memory.Image!;
        await Task.Delay(200);
        ClickPreview();
        await Until(() => Application.OpenForms.OfType<FullScreenCropEditor>().Any());
        Application.OpenForms.OfType<FullScreenCropEditor>().Single().Close();
        Assert(original == memory.Image && Directory.GetFiles(directory).Length == 1, "Cancel changed the capture");
        await Snap();
        var frozen = memory.Image!;
        uint beforeEditing = GetClipboardSequenceNumber();
        fixture.BackColor = Color.Lime; fixture.Refresh();
        await Task.Delay(200);
        ClickPreview();
        await Until(() => Application.OpenForms.OfType<FullScreenCropEditor>().Any());
        var editor = Application.OpenForms.OfType<FullScreenCropEditor>().Single();
        Assert(Math.Abs(editor.Left + editor.Right - screen.WorkingArea.Left - screen.WorkingArea.Right) <= 2 &&
            Math.Abs(editor.Top + editor.Bottom - screen.WorkingArea.Top - screen.WorkingArea.Bottom) <= 2 &&
            editor.Width < screen.WorkingArea.Width, "Editor did not open in the center of the monitor");
        var b = editor.ImageBounds;
        Point start = new(b.Left + b.Width / 4, b.Top + b.Height / 4);
        Point end = new(b.Left + b.Width / 2, b.Top + b.Height / 2);
        void Drag(Point from, Point to)
        {
            void Mouse(string name, Point at) => typeof(FullScreenCropEditor).GetMethod(name, flags)!
                .Invoke(editor, [new MouseEventArgs(MouseButtons.Left, 1, at.X, at.Y, 0)]);
            Mouse("OnMouseDown", from);
            Mouse("OnMouseMove", to);
            Mouse("OnMouseUp", to);
        }
        Drag(start, end);
        var first = editor.Selection;
        Assert(first.Width < frozen.Width / 2 && first.Height < frozen.Height / 2, "Draw failed");
        Drag(end, new Point(end.X + 20, end.Y + 15));
        var resized = editor.Selection;
        Assert(resized.Width > first.Width && resized.Height > first.Height && resized.Location == first.Location, "Corner resize failed");
        Point inside = new(start.X + 30, start.Y + 30);
        Drag(inside, new Point(inside.X + 10, inside.Y + 12));
        var final = editor.Selection;
        Assert(final.Size == resized.Size && final.X > resized.X && final.Y > resized.Y, "Move failed");
        Assert(memory.Image == frozen && GetClipboardSequenceNumber() == beforeEditing, "Editing committed before confirmation");
        var expected = frozen.GetPixel(final.X + 4, final.Y + 4);
        Descendants(editor).OfType<OverlayToolbarButton>().Single(button => button.Glyph == ToolbarGlyph.Highlight).PerformClick();
        Point center = new(b.Left + (final.X + final.Width / 2) * b.Width / frozen.Width,
            b.Top + (final.Y + final.Height / 2) * b.Height / frozen.Height);
        Drag(new Point(center.X - 10, center.Y - 10), new Point(center.X + 10, center.Y + 10));
        using var edited = editor.CreateImage();
        var highlighted = edited.GetPixel(final.Width / 2, final.Height / 2);
        Assert(highlighted != frozen.GetPixel(final.X + final.Width / 2, final.Y + final.Height / 2)
            && GetClipboardSequenceNumber() == beforeEditing, "Highlight missing or copied early");
        editor.Controls.OfType<OverlayToolbarButton>().Single().PerformClick();
        await Until(() => memory.Image?.Size == final.Size);
        using var copied = Clipboard.GetImage();
        Assert(copied is Bitmap pasted && pasted.GetPixel(final.Width / 2, final.Height / 2).ToArgb() == highlighted.ToArgb(),
            "Clipboard lost annotations");
        Assert(copied?.Size == final.Size && memory.Image!.GetPixel(4, 4) == expected && memory.SavedPath == null &&
            File.Exists(originalPath) && Directory.GetFiles(directory).Length == 2, "Checkmark did not copy only the adjusted pixels");
        return true;
    }

    private static void TestCodeScanning()
    {
        foreach (var (format, text, inverted, rotate) in new[]
        {
            (ZXing.BarcodeFormat.QR_CODE, "https://example.org/你好", false, false),
            (ZXing.BarcodeFormat.QR_CODE, "Inverted code", true, false),
            (ZXing.BarcodeFormat.CODE_128, "SHIP-00127", false, true),
            (ZXing.BarcodeFormat.EAN_13, "5901234123457", false, false)
        })
        {
            using var bitmap = CodeFixture(format, text, inverted);
            if (rotate) bitmap.RotateFlip(RotateFlipType.Rotate90FlipNone);
            var result = CodeScanner.Read(bitmap);
            Assert(result?.BarcodeFormat == format && result.Text == text, $"Failed to decode {format}, inverted={inverted}, rotated={rotate}");
        }
        using var blank = new Bitmap(160, 80);
        Assert(CodeScanner.Read(blank) == null, "Empty snip produced a false positive");
    }

    private static void TestScannedLinks()
    {
        foreach (string address in new[] { "https://example.org/你好?q=a%20b#id", "http://example.org:8080/a" })
            Assert(CodeScanner.WebLink(address) == new Uri(address), "Web link lost its destination");
        Assert(CodeScanner.WebLink(" www.example.org/a ") == new Uri("https://www.example.org/a"), "Missing www address");
        foreach (string payload in new[] { "0123456789012", "WIFI:T:WPA;S:test;;", "file:///C:/data.txt",
            "mailto:user@example.org", "https://", "See https://example.org", "https://example.org\nnotes" })
            Assert(CodeScanner.WebLink(payload) == null, "Non-web content routed to browser");
        foreach (string text in new[] { "https://example.org", "Part A-0127" })
        {
            using var dialog = new ScanResultForm(new ZXing.Result(text, [], [], ZXing.BarcodeFormat.QR_CODE));
            Assert(dialog.Controls.OfType<Button>().Any(b => b.Text == "Open in browser") == text.StartsWith("https://"),
                "Incorrect browser action visibility");
        }
    }

    private static void TestScanSelection()
    {
        const string payload = "https://example.org/scan";
        using var qr = CodeFixture(ZXing.BarcodeFormat.QR_CODE, payload);
        Rectangle bounds = SystemInformation.VirtualScreen;
        using var desktop = new Bitmap(bounds.Width, bounds.Height);
        var crop = new Rectangle(40, 180, qr.Width + 20, qr.Height + 20);
        using (var g = Graphics.FromImage(desktop)) { g.Clear(Color.White); g.DrawImageUnscaled(qr, crop.X + 10, crop.Y + 10); }
        using var overlay = new SelectionOverlay(desktop, bounds, CaptureMode.Copy, CaptureShape.Scrolling,
            new AppSettings { ExactSize = true });
        overlay.Show(); Application.DoEvents();
        var scan = overlay.ModeButtonBounds((int)CaptureMode.Scan);
        OverlayEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, scan.Left + 5, scan.Top + 5, 0));
        OverlayEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, crop.Left, crop.Top, 0));
        OverlayEvent(overlay, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, crop.Right, crop.Bottom, 0));
        OverlayEvent(overlay, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, crop.Right, crop.Bottom, 0));
        Assert(overlay.Shape == CaptureShape.Rectangle && overlay.Selection == crop && overlay.DestinationMode == CaptureMode.Scan &&
            SelectionOverlay.ResolveMode(CaptureMode.Scan, true) == CaptureMode.Scan, "Scan did not use the drawn rectangle");
        using var image = overlay.CreateImage();
        var decoded = CodeScanner.Read(image) ?? throw new Exception("Selected code failed to decode");
        uint clipboardBefore = GetClipboardSequenceNumber();
        using var result = new ScanResultForm(decoded);
        result.Show(); Application.DoEvents();
        var preview = result.Controls.OfType<TextBox>().Single();
        Assert(preview.ReadOnly && preview.Text == payload && GetClipboardSequenceNumber() == clipboardBefore,
            "Scan preview changed the clipboard or displayed incorrect contents");
        result.Close();
    }

    private static void TestColorPicker()
    {
        Rectangle bounds = SystemInformation.VirtualScreen;
        using var desktop = new Bitmap(bounds.Width, bounds.Height);
        using (var g = Graphics.FromImage(desktop)) g.Clear(Color.SteelBlue);
        Point point = new(230, 220);
        desktop.SetPixel(point.X, point.Y, Color.Red);
        string red = ColorPicker.Name(Color.Red);
        Assert(red == "Red" && ColorPicker.Name(Color.Blue) == "Blue" && ColorPicker.Name(Color.FromArgb(254, 1, 0)) == "≈ Red",
            "Incorrect nearest color name");
        foreach (ColorFormat format in Enum.GetValues<ColorFormat>())
        {
            using var overlay = new SelectionOverlay(desktop, bounds, CaptureMode.Copy,
                preferences: new AppSettings { ExactSize = true });
            overlay.Show(); Application.DoEvents();
            void Click(int x, int y) => OverlayEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
            var tool = overlay.ModeButtonBounds(3);
            Click(tool.Left + 5, tool.Top + 5);
            var bar = overlay.PickerBounds;
            Click(bar.Left + (2 * (int)format + 1) * bar.Width / 6, bar.Top + bar.Height / 2);
            OverlayEvent(overlay, "OnMouseMove", new MouseEventArgs(MouseButtons.None, 0, point.X, point.Y, 0));
            OverlayEvent(overlay, "OnMouseWheel", new MouseEventArgs(MouseButtons.None, 0, point.X, point.Y, 120));
            if (format == ColorFormat.HEX)
            {
                using var rendered = new Bitmap(overlay.Width, overlay.Height);
                overlay.DrawToBitmap(rendered, new Rectangle(Point.Empty, rendered.Size));
                using var detail = rendered.Clone(new Rectangle(point.X - 16, point.Y - 16, 445, 215),
                    PixelFormat.Format32bppArgb);
                detail.Save(Path.Combine(root, "color-inspector.png"));
            }
            Click(point.X, point.Y);
            string expected = format switch { ColorFormat.HEX => "#FF0000", ColorFormat.RGB => "rgb(255, 0, 0)", _ => "hsl(0, 100%, 50%)" };
            Assert(overlay.PickedValue == expected && overlay.DialogResult == DialogResult.OK && overlay.Selection.IsEmpty,
                "Picker lost the original pixel or selected format");
            overlay.Close();
        }
        using var direct = new SelectionOverlay(desktop, bounds, CaptureMode.Color, CaptureShape.FullScreen);
        direct.Show(); Application.DoEvents();
        Assert(direct.DialogResult != DialogResult.OK && SelectionOverlay.ResolveMode(CaptureMode.Color, true) == CaptureMode.Color,
            "Shape preference or Alt intercepted color picking");
        direct.Close();
    }

    private static void TestTextCaptureMode()
    {
        Rectangle bounds = SystemInformation.VirtualScreen;
        using var desktop = new Bitmap(bounds.Width, bounds.Height);
        using var overlay = new SelectionOverlay(desktop, bounds, CaptureMode.Copy);
        var textButton = overlay.ModeButtonBounds(2);
        OverlayEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, textButton.Left + 5, textButton.Top + 5, 0));
        Assert(overlay.Selection.IsEmpty && overlay.DestinationMode == CaptureMode.Text, "Text mode click began a capture or kept the old mode");
        OverlayEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 100, 200, 0));
        OverlayEvent(overlay, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, 400, 400, 0));
        OverlayEvent(overlay, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 400, 400, 0));
        Assert(overlay.DestinationMode == CaptureMode.Text && overlay.DialogResult == DialogResult.OK, "Region completion lost text mode");
        Assert(SelectionOverlay.ResolveMode(CaptureMode.Text, true) == CaptureMode.Text, "Holding Alt changed OCR into image copying");
        using var image = overlay.CreateImage();
        Assert(image.Size == new Size(300, 200), "Text capture has incorrect region dimensions");
        overlay.Show(); Application.DoEvents();
        using var rendered = new Bitmap(overlay.Width, overlay.Height);
        overlay.DrawToBitmap(rendered, new Rectangle(Point.Empty, rendered.Size));
        using var toolbar = rendered.Clone(Rectangle.Inflate(overlay.ModeToolbarBounds, 12, 12), PixelFormat.Format32bppArgb);
        toolbar.Save(Path.Combine(root, "capture-toolbar-text.png"), ImageFormat.Png);
        overlay.Close();
    }


    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();

    private static void TestTextCaptureThroughTray()
    {
        // A real tray app keeps its UI synchronization context through closing its last visible form.
        Exception? failure = null;
        using var loop = new ApplicationContext();
        EventHandler? start = null;
        start = (_, _) =>
        {
            Application.Idle -= start;
            try { TestTextCaptureThroughTrayCore(); }
            catch (Exception error) { failure = error; }
            finally { loop.ExitThread(); }
        };
        Application.Idle += start;
        Application.Run(loop);
        if (failure != null) throw new Exception("Text capture integration failed", failure);
    }

    private static void TestTextCaptureThroughTrayCore()
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var execute = typeof(TrayApplication).GetMethod("Execute", flags)!;
        var busy = typeof(TrayApplication).GetField("busy", flags)!;
        string destination = Path.Combine(root, "ocr-must-not-save-" + Guid.NewGuid().ToString("N"));
        uint clipboardBefore = GetClipboardSequenceNumber();
        using var app = new TrayApplication("SnippingToolPlus.Tests.Ocr." + Guid.NewGuid().ToString("N"));
        typeof(TrayApplication).GetField("settings", flags)!.SetValue(app, new AppSettings { SaveFolder = destination });
        bool selected = false, opened = false;
        using var driver = new System.Windows.Forms.Timer { Interval = 25 };
        driver.Tick += (_, _) =>
        {
            var overlay = Application.OpenForms.OfType<SelectionOverlay>().FirstOrDefault();
            if (!selected && overlay is { Visible: true })
            {
                selected = true;
                OverlayEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 100, 300, 0));
                OverlayEvent(overlay, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, 420, 500, 0));
                OverlayEvent(overlay, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 420, 500, 0));
            }
        };
        driver.Start();
        try
        {
            execute.Invoke(app, [AppAction.ExtractText]);
            DateTime deadline = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                if (Application.OpenForms.OfType<ScreenTextOverlay>().Any() && !(bool)busy.GetValue(app)!) { opened = true; break; }
                Thread.Sleep(5);
            }
            Assert(selected && opened, "Text capture did not open the text actions UI");
            Assert(!(bool)busy.GetValue(app)!, "Text recognition left capture shortcuts blocked");
            Assert(!Directory.Exists(destination), "Text mode saved an unwanted screenshot");
            Assert(GetClipboardSequenceNumber() == clipboardBefore, "Text mode changed the clipboard before Copy was requested");
            Assert(!Application.OpenForms.OfType<TextActionsForm>().Any(), "Text capture opened the app editor by default");
            var window = Application.OpenForms.OfType<ScreenTextOverlay>().Single();
            selected = false;
            execute.Invoke(app, [AppAction.ExtractText]);
            deadline = DateTime.UtcNow.AddSeconds(5);
            while ((!Application.OpenForms.OfType<ScreenTextOverlay>().Any() || (bool)busy.GetValue(app)!) && DateTime.UtcNow < deadline)
            { Application.DoEvents(); Thread.Sleep(5); }
            Assert(window.IsDisposed && Application.OpenForms.OfType<ScreenTextOverlay>().Any(), "A repeated capture did not replace the existing screen OCR");
            Assert(!Application.OpenForms.OfType<TextActionsForm>().Any(), "Repeated capture opened the app editor");
            window = Application.OpenForms.OfType<ScreenTextOverlay>().Single();
            Assert(!(bool)busy.GetValue(app)!, "The repeated capture action did not finish");
            window.Options.Show(window, new Point(window.ToolbarBounds.X, window.ToolbarBounds.Bottom));
            Application.DoEvents();
            var openItem = (ToolStripMenuItem)window.Options.Items.Cast<ToolStripItem>().Single(i => i.Text == "Open in app");
            openItem.PerformClick();
            deadline = DateTime.UtcNow.AddSeconds(5);
            while ((!window.IsDisposed || !Application.OpenForms.OfType<TextActionsForm>().Any()) && DateTime.UtcNow < deadline)
            { Application.DoEvents(); Thread.Sleep(5); }
            Assert(window.IsDisposed && Application.OpenForms.OfType<TextActionsForm>().Any(), "Open in app did not hand off from the screen overlay");
            foreach (var editor in Application.OpenForms.OfType<TextActionsForm>().ToArray()) editor.Close();
            execute.Invoke(app, [AppAction.TextActions]);
            Assert(Application.OpenForms.OfType<TextActionsForm>().Any(), "Last-capture text actions did not reopen");
        }
        finally
        {
            driver.Stop();
            foreach (var window in Application.OpenForms.OfType<ScreenTextOverlay>().ToArray()) window.Close();
            foreach (var window in Application.OpenForms.OfType<TextActionsForm>().ToArray()) window.Close();
            foreach (var overlay in Application.OpenForms.OfType<SelectionOverlay>().ToArray()) overlay.Close();
        }
    }


    private static void ScreenEvent(ScreenTextOverlay overlay, string method, MouseEventArgs args) =>
        typeof(ScreenTextOverlay).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(overlay, [args]);

    private static void TestScreenTextOverlay()
    {
        Rectangle bounds = SystemInformation.VirtualScreen;
        using var desktop = new Bitmap(bounds.Width, bounds.Height);
        var region = new Rectangle(Math.Max(40, (bounds.Width - 1300) / 2), Math.Min(500, bounds.Height / 2), Math.Min(1300, bounds.Width - 80), 220);
        using (var graphics = Graphics.FromImage(desktop))
        using (var heading = new Font("Segoe UI", 23, FontStyle.Bold))
        using (var body = new Font("Segoe UI", 18))
        using (var card = new SolidBrush(Color.FromArgb(40, 48, 61)))
        {
            graphics.Clear(Color.FromArgb(24, 29, 38));
            graphics.FillRectangle(card, 32, 38, bounds.Width - 64, 90);
            graphics.DrawString("WORKSPACE     Library     Projects     Activity", heading, Brushes.White, 60, 60);
            graphics.FillRectangle(card, region);
            graphics.DrawString("PROJECT STATUS", heading, Brushes.White, region.X + 24, region.Y + 28);
            graphics.DrawString("Build ready     Version 0.4.1     Copy text directly from this region.", body, Brushes.White, region.X + 24, region.Y + 110);
            graphics.DrawString("Recent projects", heading, Brushes.White, 60, region.Bottom + 70);
        }
        using var crop = CaptureService.Crop(desktop, region);
        var recognized = Pump(Recognize(crop));
        using var owner = new HotkeyWindow("SnippingToolPlus.Tests.ScreenText");
        foreach (bool dark in new[] { false, true })
        {
            Theme.TestDark = dark;
            var screenRegion = new Rectangle(region.X + bounds.X, region.Y + bounds.Y, region.Width, region.Height);
            using var overlay = new ScreenTextOverlay(desktop, bounds, screenRegion, recognized);
            overlay.Show(owner); Application.DoEvents();
            Assert(overlay.SelectedScreenBounds == screenRegion, "OCR moved the selection");
            Assert(overlay.Preview.RectangleToScreen(overlay.Preview.ClientRectangle) == screenRegion, "OCR pixels are not aligned with the original screen");
            Assert(overlay.Preview.WordBounds(0) == recognized.Words[0].Bounds, "Native word coordinates were scaled");
            Assert(!overlay.ShowInTaskbar && overlay.FormBorderStyle == FormBorderStyle.None, "Default OCR opened a normal app window");
            var first = overlay.Preview.WordBounds(0); var second = overlay.Preview.WordBounds(1);
            Point a = Point.Round(new PointF(first.Left + first.Width / 2, first.Top + first.Height / 2));
            Point b = Point.Round(new PointF(second.Left + second.Width / 2, second.Top + second.Height / 2));
            CanvasEvent(overlay.Preview, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, a.X, a.Y, 0));
            CanvasEvent(overlay.Preview, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, b.X, b.Y, 0));
            CanvasEvent(overlay.Preview, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, b.X, b.Y, 0));
            Assert(overlay.CopyText(true) == recognized.SelectedText([0, 1]), "On-screen text selection did not copy the selected words");
            ((ToolStripMenuItem)overlay.Options.Items.Cast<ToolStripItem>().Single(i => i.Text == "Remove line breaks")).Checked = true;
            Assert(!overlay.CopyText(false).Contains('\n'), "On-screen copy options ignored line breaks");
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(dark ? 250 : 1300);
            while (DateTime.UtcNow < deadline) { Application.DoEvents(); Thread.Sleep(5); }
            Assert(overlay.Visible, "OCR result dismissed itself");
            using var rendered = new Bitmap(overlay.Width, overlay.Height);
            overlay.DrawToBitmap(rendered, new Rectangle(Point.Empty, rendered.Size));
            rendered.Save(Path.Combine(root, dark ? "screen-text-dark.png" : "screen-text-light.png"), ImageFormat.Png);
            Assert(!overlay.ToolbarBounds.IntersectsWith(region), "Toolbar covers the selected text");
            overlay.Options.Show(overlay, new Point(overlay.ToolbarBounds.Right - 250, overlay.ToolbarBounds.Bottom + 8));
            Application.DoEvents();
            using (var menuImage = new Bitmap(overlay.Options.Width, overlay.Options.Height))
            {
                overlay.Options.DrawToBitmap(menuImage, new Rectangle(Point.Empty, menuImage.Size));
                menuImage.Save(Path.Combine(root, dark ? "text-options-dark.png" : "text-options-light.png"), ImageFormat.Png);
            }
            overlay.Options.Close();
            TextActionsForm? editor = null;
            overlay.OpenInAppRequested += (snapshot, result) => { editor = new TextActionsForm(snapshot, result); editor.Show(); };
            overlay.OpenEditor(); Application.DoEvents();
            Assert(overlay.IsDisposed && editor != null && editor.Editor.Text.Contains("PROJECT"), "Optional app handoff lost the recognized text");
            editor!.Close(); editor.Dispose();
        }
        Theme.TestDark = null;
    }

    private static void TestScreenTextResize()
    {
        Rectangle bounds = SystemInformation.VirtualScreen;
        using var desktop = new Bitmap(bounds.Width, bounds.Height);
        using (var graphics = Graphics.FromImage(desktop))
        using (var font = new Font("Segoe UI", 30))
        {
            graphics.Clear(Color.White);
            graphics.DrawString("ALPHA FIRST", font, Brushes.Black, 90, 300);
            graphics.DrawString("BRAVO SECOND", font, Brushes.Black, 760, 600);
        }
        var initial = new Rectangle(60, 270, 520, 130);
        using var overlay = new ScreenTextOverlay(desktop, bounds, new Rectangle(bounds.X + initial.X, bounds.Y + initial.Y, initial.Width, initial.Height));
        overlay.Show(); Application.DoEvents();
        int changes = 0;
        overlay.ImageChanged += (_, _) => changes++;
        ScreenEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, initial.Right + 1, initial.Top + initial.Height / 2, 0));
        ScreenEvent(overlay, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, initial.Right + 81, initial.Top + initial.Height / 2, 0));
        ScreenEvent(overlay, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, initial.Right + 81, initial.Top + initial.Height / 2, 0));
        Assert(overlay.SelectionBounds.Width == initial.Width + 80 && changes == 1, "Dragging the region edge did not resize and re-recognize");
        overlay.ReplaceRegion(new Rectangle(60, 270, 520, 130));
        overlay.ReplaceRegion(new Rectangle(720, 560, 600, 150));
        DateTime deadline = DateTime.UtcNow.AddSeconds(20);
        while (overlay.RecognitionResult == null && DateTime.UtcNow < deadline) { Application.DoEvents(); Thread.Sleep(5); }
        Assert(overlay.RecognitionResult?.Text.Contains("BRAVO") == true && !overlay.RecognitionResult.Text.Contains("ALPHA"), "A stale recognition result replaced the resized region");
        Assert(overlay.Preview.Bounds == overlay.SelectionBounds, "Resizing detached the word highlights from the selection");
        var clipped = ScreenTextOverlay.ResizeRegion(initial, TextResizeEdges.Left | TextResizeEdges.Top, -5000, -5000, desktop.Size);
        Assert(clipped.Left == 0 && clipped.Top == 0, "Resizing escaped the captured desktop");
        int newRegions = 0;
        overlay.NewCaptureRequested += () => newRegions++;
        overlay.NewRegion();
        Assert(overlay.IsDisposed && newRegions == 1, "Back did not dismiss OCR and request another region");
        using var closing = new ScreenTextOverlay(desktop, bounds, new Rectangle(bounds.X + initial.X, bounds.Y + initial.Y, initial.Width, initial.Height));
        closing.Show(); closing.Close(); closing.Dispose();
        for (int i = 0; i < 25; i++) { Application.DoEvents(); Thread.Sleep(5); }
    }


    private static Task<TextRecognitionResult> Recognize(Bitmap image, CancellationToken token = default) =>
        windowsQuality ? TextRecognition.RecognizeWithWindowsAsync(image, token) : TextRecognition.RecognizeAsync(image, token);

    private static void CompareOcr(string path)
    {
        using var image = new Bitmap(path);
        foreach (bool windows in new[] { true, false })
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var result = Pump(windows ? TextRecognition.RecognizeWithWindowsAsync(image) : TextRecognition.RecognizeAsync(image));
            string name = windows ? "windows" : "paddle";
            File.WriteAllText(Path.Combine(root, name + "-comparison.txt"), result.Text);
            Console.WriteLine(name + ": " + watch.ElapsedMilliseconds + "ms, " + result.Words.Count + " selectable tokens");
            Console.WriteLine(result.Text);
        }
    }

    private static void TestPaddleFragments()
    {
        Sdcb.SimdPaddleOCR.PaddleOcrLine Region(string text, float x, float y, float width, float height) => new()
        {
            Text = text, Box = new(x, y, x + width, y, x + width, y + height, x, y + height, 1),
            RecognitionScore = .99f, ClassificationScore = 1, ClassificationLabel = 0,
            AppliedRotationDegrees = 0, EmittedCount = (uint)text.Length
        };
        Sdcb.SimdPaddleOCR.PaddleOcrLine[] raw = [
            Region("First line", 24, 10, 100, 20),
            Region("•", 10, 45, 5, 5),
            Region("Copy these words", 25, 40, 200, 20),
            Region("Next line", 24, 85, 120, 20)];
        var result = PaddleTextRecognition.Convert(raw, new Size(400, 140));
        Assert(result.Text == string.Join(Environment.NewLine, "First line", "• Copy these words", "Next line"),
            "Detached bullet became a separate line or changed reading order: " + result.Text);
        Assert(result.Words.Where(w => w.Text is "•" or "Copy").Select(w => w.Line).Distinct().Count() == 1,
            "Bullet and text would draw separate line boxes");
        Assert(result.SelectedText(Enumerable.Range(0, result.Words.Count)) == result.Text, "Fragment grouping changed copied selection");
    }

    private static void TestMultilingualPaddle()
    {
        using var image = new Bitmap(1500, 260); image.SetResolution(96, 96);
        using (var graphics = Graphics.FromImage(image))
        using (var font = new Font("Microsoft YaHei", 28))
        {
            graphics.Clear(Color.White);
            graphics.DrawString("中文识别：你好，世界！ English 12345", font, Brushes.Black, 24, 30);
            graphics.DrawString("繁體中文：文字辨識與螢幕截圖", font, Brushes.Black, 24, 140);
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var result = Pump(Recognize(image));
        Console.WriteLine("  " + result.Text.Replace(Environment.NewLine, " | "));
        Console.WriteLine("  Cold OCR ms: " + watch.ElapsedMilliseconds);
        Assert(result.Language.Contains("PP-OCRv6 Medium"), "The requested offline engine was not used");
        Assert((result.Text.Contains("中文识别") || result.Text.Contains("中文识別")) && result.Text.Contains("你好") && result.Text.Contains("English") && result.Text.Contains("12345"), "Mixed-language text missing: " + result.Text);
        Assert(result.Text.Contains("繁體中文") && result.Text.Contains("文字辨識"), "Traditional Chinese missing: " + result.Text);
        Assert(result.SelectedText(Enumerable.Range(0, result.Words.Count)) == result.Text, "Selecting Chinese inserted spaces or lost punctuation");
        Assert(result.Words.All(w => w.Bounds.Left >= 0 && w.Bounds.Top >= 0 && w.Bounds.Right <= image.Width + 1 && w.Bounds.Bottom <= image.Height + 1), "Paddle geometry escaped the image");
        watch.Restart();
        var repeat = Pump(Recognize(image));
        Assert(repeat.Text == result.Text, "Reusing the offline model changed the result");
        Console.WriteLine("  Warm OCR ms: " + watch.ElapsedMilliseconds);
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        Throws<OperationCanceledException>(() => Pump(Recognize(image, cancelled.Token)));
        image.Save(Path.Combine(root, "mixed-chinese-english.png"));
        File.WriteAllText(Path.Combine(root, "mixed-chinese-english.txt"), result.Text);
    }

    private static void PreserveClipboard(Action test)
    {
        var backup = new DataObject();
        var owned = new List<IDisposable>();
        var original = Clipboard.GetDataObject();
        if (original != null)
        foreach (string format in original.GetFormats(false))
        {
            try
            {
                object? value = original.GetData(format, false);
                if (value is MemoryStream stream)
                {
                    var copy = new MemoryStream(stream.ToArray()); owned.Add(copy); value = copy;
                }
                else if (value is Image image)
                {
                    var copy = (Image)image.Clone(); owned.Add(copy); value = copy;
                }
                if (value != null) backup.SetData(format, false, value);
            }
            catch (Exception) { }
        }
        try { test(); }
        finally
        {
            Clipboard.SetDataObject(backup, true, 5, 100);
            foreach (var item in owned) item.Dispose();
        }
    }

    private static void TestFreeformClipboard() => PreserveClipboard(() =>
        {
            using var desktop = new Bitmap(160, 140);
            using (var graphics = Graphics.FromImage(desktop)) graphics.Clear(Color.Coral);
            Point[] shape = [new(10, 10), new(140, 10), new(10, 120)];
            using var cutout = CaptureService.CropFreeform(desktop, shape, new Rectangle(10, 10, 131, 111));
            var delivered = Pump(CaptureService.DeliverAsync(cutout, CaptureMode.Save, Path.Combine(root, "freeform")));
            Assert(delivered.Copied && delivered.SavedPath != null, "Freeform delivery failed");
            using var saved = new Bitmap(delivered.SavedPath!);
            Assert(saved.GetPixel(125, 105).A == 0 && saved.GetPixel(5, 5).A == 255, "Saved PNG lost the silhouette");
            var clipboard = Clipboard.GetDataObject()!;
            Assert(clipboard.GetDataPresent("PNG", false), "Clipboard PNG format is missing");
            using var png = (MemoryStream)clipboard.GetData("PNG", false)!;
            png.Position = 0;
            using var pasted = new Bitmap(png);
            Assert(pasted.GetPixel(125, 105).A == 0, "Clipboard PNG flattened the transparent corners");
            Assert(pasted.GetPixel(5, 5).ToArgb() == Color.Coral.ToArgb(), "Clipboard PNG changed captured pixels");
            using var dib = (MemoryStream)clipboard.GetData(DataFormats.GetFormat(17).Name, false)!;
            byte[] bytes = dib.ToArray();
            Assert(BitConverter.ToUInt32(bytes, 0) == 124 && BitConverter.ToUInt32(bytes, 52) == 0xff000000, "DIBV5 is missing its alpha mask");
            Assert(bytes[124 + (105 * cutout.Width + 125) * 4 + 3] == 0, "DIBV5 flattened transparency");
            Assert(Clipboard.ContainsImage(), "Legacy image paste compatibility was lost");
            File.Copy(delivered.SavedPath!, Path.Combine(root, "freeform-alpha.png"), true);
        });

    private static void TestPassageRecognition()
    {
        foreach (string family in new[] { "Segoe UI Variable Text", "Arial" })
        foreach (float points in new[] { 10f, 12f })
        foreach (bool dark in new[] { false, true })
        {
            using var image = new Bitmap(1000, 220);
            image.SetResolution(96, 96);
            using (var graphics = Graphics.FromImage(image))
            using (var font = new Font(family, points))
            using (var heading = new Font(family, points + 1, FontStyle.Bold))
            {
                graphics.Clear(dark ? Color.FromArgb(32, 32, 32) : Color.White);
                var ink = dark ? Brushes.White : Brushes.Black;
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                graphics.DrawString("Installed v0.4.3.", heading, ink, 14, 15);
                graphics.DrawString("• Each line now has one subtle box, with continuous highlighting when selecting words.", font, ink, 14, 65);
                graphics.DrawString("• Added duration-aware correction for 24m Ils → 24m 11s.", font, ink, 14, 110);
                graphics.DrawString("• All 13 targeted checks passed; settings and shortcuts preserved.", font, ink, 14, 155);
            }
            if (family.StartsWith("Segoe") && points == 12 && dark) image.Save(Path.Combine(root, "reported-passage-source.png"));
            var corrected = Pump(Recognize(image));
            Assert(corrected.Text.Contains("Installed v0.4.3."), "Version number was misread: " + corrected.Text);
            Assert(corrected.Text.Contains("24m Ils → 24m 11s."), "Arrow, duration, or punctuation was damaged: " + corrected.Text);
            Assert(corrected.Text.Contains("All 13 targeted checks passed; settings and shortcuts preserved."), "The bottom line was clipped or misread: " + corrected.Text);
            Assert(corrected.Text == corrected.SelectedText(Enumerable.Range(0, corrected.Words.Count)), "Copy all and selected text format differently");
            if (family.StartsWith("Segoe"))
            {
                string expected = string.Join(Environment.NewLine,
                    "Installed v0.4.3.",
                    "• Each line now has one subtle box, with continuous highlighting when selecting words.",
                    "• Added duration-aware correction for 24m Ils → 24m 11s.",
                    "• All 13 targeted checks passed; settings and shortcuts preserved.");
                Assert(corrected.Text == expected, "The reproduced passage differs from the source: " + corrected.Text);
            }
        }
    }

    private static void TestDpiAndFormatting()
    {
        using var source = new Bitmap(700, 230);
        source.SetResolution(96, 96);
        using (var graphics = Graphics.FromImage(source))
        using (var font = new Font("Segoe UI", 18))
        {
            graphics.Clear(Color.White);
            graphics.DrawString("TOP LINE 12345", font, Brushes.Black, 18, 18);
            graphics.DrawString("BOTTOM LINE 67890", font, Brushes.Black, 18, 180);
        }
        TextRecognitionResult? baseline = null;
        foreach (int dpi in new[] { 96, 144, 192 })
        {
            using var image = (Bitmap)source.Clone(); image.SetResolution(dpi, dpi);
            var result = Pump(Recognize(image));
            Assert(result.Text.Contains("12345") && result.Text.Contains("67890"), "DPI metadata clipped the source image");
            if (baseline != null)
                Assert(result.Text == baseline.Text && result.Words.Select(w => w.Bounds).SequenceEqual(baseline.Words.Select(w => w.Bounds)), "DPI metadata changed OCR pixels or word geometry");
            baseline = result;
        }
        var punctuation = new TextRecognitionResult("Hello , world .", [
            new("Hello", new(0, 0, 35, 20), 0),
            new(",", new(35, 0, 3, 20), 0),
            new("world", new(45, 0, 35, 20), 0),
            new(".", new(80, 0, 3, 20), 0)], "English").Format();
        Assert(punctuation.Text == "Hello, world." && punctuation.SelectedText([0, 1, 2, 3]) == punctuation.Text, "Punctuation introduced spaces in copied selections");
        var noSpaces = new TextRecognitionResult("中文。", [
            new("中", new(0, 0, 20, 20), 0, ""),
            new("文", new(20, 0, 20, 20), 0, ""),
            new("。", new(40, 0, 5, 20), 0, "")], "Chinese").Format();
        Assert(noSpaces.Text == "中文。" && noSpaces.SelectedText([0, 1, 2]) == "中文。", "Selection inserted spaces into text without word separators");
        foreach (string text in new[] { "vo.4.3", "vO.12.0", "v1.O.2" })
        {
            var corrected = VersionTextCorrection.Apply(new(text, [new(text, new(0, 0, 50, 20), 0)], "English"));
            Assert(!corrected.Text.Contains('o') && !corrected.Text.Contains('O'), "A dotted version retained an O/0 error");
        }
        foreach (string text in new[] { "hello", "voodoo", "OOO", "O C 0", "cavo.4.3" })
            Assert(VersionTextCorrection.Apply(new(text, [new(text, new(0, 0, 50, 20), 0)], "English")).Text == text, "Version disambiguation changed ordinary text");
    }

    private static void TestArrowSymbols()
    {
        foreach (string symbol in new[] { "→", "←", "—Y", "—i", "-4", "m", "w", "⊣", "⊢" })
        {
            using var image = new Bitmap(700, 100); image.SetResolution(96, 96);
            using (var graphics = Graphics.FromImage(image))
            using (var font = new Font("Segoe UI", 18))
            {
                graphics.Clear(Color.White);
                graphics.DrawString("Alpha " + symbol + " Beta", font, Brushes.Black, 14, 28);
            }
            var result = Pump(Recognize(image));
            if (symbol is "→" or "←")
                Assert(result.Text.Contains(symbol), "A real inline arrow was not recovered: " + result.Text);
            else
                Assert(!result.Text.Contains('→') && !result.Text.Contains('←'), "Non-arrow pixels were replaced by an arrow: " + symbol + " -> " + result.Text);
        }
    }

    private static void TestDurationRecognition()
    {
        TextRecognitionResult Recognized(string text)
        {
            var words = new List<RecognizedWord>();
            string[] lines = text.Split('\n');
            for (int line = 0; line < lines.Length; line++)
            {
                int x = 0;
                foreach (string word in lines[line].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                { words.Add(new(word, new RectangleF(x, line * 24, word.Length * 8, 20), line)); x += (word.Length + 1) * 8; }
            }
            return new(text, words, "English");
        }
        foreach (var (input, expected) in new[]
        {
            ("Worked for 24m Ils", "Worked for 24m 11s"),
            ("Worked for 24m IIs", "Worked for 24m 11s"),
            ("Worked for 24m lls.", "Worked for 24m 11s."),
            ("Worked for 24m 1ls", "Worked for 24m 11s"),
            ("Worked for 24m 1 Is .", "Worked for 24m 11s."),
            ("Worked for 24m 11 s.", "Worked for 24m 11s."),
            ("Worked for 24m I5s", "Worked for 24m 15s"),
            ("Worked for 1h 5ls", "Worked for 1h 51s"),
            ("Worked for 1h 24m Ils\nIls parlent", "Worked for 1h 24m 11s\nIls parlent")
        })
        {
            var raw = Recognized(input);
            var corrected = DurationTextCorrection.Apply(raw);
            Assert(corrected.Text == expected.Replace("\n", Environment.NewLine), "Duration correction failed: " + corrected.Text);
            Assert(corrected.Words.Select(w => w.Bounds).Aggregate(RectangleF.Union) == raw.Words.Select(w => w.Bounds).Aggregate(RectangleF.Union), "Duration correction moved text");
            Assert(corrected.SelectedText(Enumerable.Range(0, corrected.Words.Count)) == corrected.Text, "Selected duration and Copy all disagree");
        }
        foreach (string text in new[]
        {
            "Ils parlent", "IIS server", "Worked for 24m IIS", "Worked for 24m Ils parlent",
            "Worked for 24ms", "Worked for 24m 11s", "Worked for 24m 6Is", "IIs", "for 24m Files"
        })
            Assert(DurationTextCorrection.Apply(Recognized(text)).Text == text, "Ordinary text was changed: " + text);

        var merged = new TextRecognitionResult("Worked for 24m Ils", [
            new("Worked", new RectangleF(0, 0, 40, 20), 0),
            new("for", new RectangleF(48, 0, 20, 20), 0),
            new("24m Ils", new RectangleF(76, 0, 50, 20), 0)], "English");
        var mergedCorrection = DurationTextCorrection.Apply(merged);
        Assert(mergedCorrection.Text == "Worked for 24m 11s" && mergedCorrection.Words[2].Text == "24m 11s", "A merged OCR token corrupted the duration or copied text");

        foreach (bool dark in new[] { false, true })
        foreach (float points in new[] { 9f, 10f, 11f, 12f })
        {
            using var image = new Bitmap(420, 70);
            image.SetResolution(96, 96);
            using (var graphics = Graphics.FromImage(image))
            using (var font = new Font("Segoe UI Variable Text", points))
            {
                graphics.Clear(dark ? Color.FromArgb(32, 32, 32) : Color.White);
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                graphics.DrawString("Worked for 24m 11s", font, dark ? Brushes.White : Brushes.Black, 12, 20);
            }
            var actual = Pump(Recognize(image));
            Assert(System.Text.RegularExpressions.Regex.IsMatch(actual.Text, @"24\s*m\s*11\s*s"), $"Duration misread at {points}pt, dark={dark}: {actual.Text}");
        }
    }

    private static void TestLineHighlights()
    {
        using var image = new Bitmap(1040, 260);
        image.SetResolution(96, 96);
        using (var graphics = Graphics.FromImage(image))
        using (var font = new Font("Segoe UI Variable Text", 14))
        {
            graphics.Clear(Color.FromArgb(32, 32, 32));
            graphics.DrawString("Improved small-text OCR and filtering for the supplied icons.", font, Brushes.White, 24, 30);
            graphics.DrawString("1. Replaced copy, X, and ... with custom rounded-stroke glyphs.", font, Brushes.White, 24, 100);
            graphics.DrawString("2. Passed 24 targeted checks; settings and shortcuts preserved.", font, Brushes.White, 24, 150);
        }
        var recognized = Pump(Recognize(image));
        var rows = recognized.Words.Select((word, index) => (word, index)).GroupBy(item => item.word.Line).ToArray();
        Assert(rows.Length == 3 && recognized.Words.Count > 20, "The paragraph fixture lost its text lines: " + recognized.Text);
        foreach (bool native in new[] { false, true })
        {
            Theme.TestDark = native;
            using var host = new Form { ClientSize = native ? image.Size : new Size(780, 230), ShowInTaskbar = false, AutoScaleMode = AutoScaleMode.None };
            using var canvas = new TextRecognitionCanvas(image) { Dock = DockStyle.Fill, NativePixels = native };
            host.Controls.Add(canvas); canvas.SetResult(recognized, false);
            host.Show(); Application.DoEvents();
            Assert(canvas.LineBounds.Count == 3, "The paragraph did not have one box per line");
            using (var rendered = new Bitmap(canvas.Width, canvas.Height))
            {
                canvas.DrawToBitmap(rendered, new Rectangle(Point.Empty, rendered.Size));
                rendered.Save(Path.Combine(root, native ? "line-highlights-native.png" : "line-highlights-scaled.png"), ImageFormat.Png);
                var a = canvas.WordBounds(rows[0].First().index);
                var b = canvas.WordBounds(rows[0].Skip(1).First().index);
                int x = (int)((a.Right + b.Left) / 2), y = (int)(canvas.LineBounds[0].Top + 3);
                Assert(rendered.GetPixel(x, y).ToArgb() != image.GetPixel(0, 0).ToArgb(), "The line highlight left a gap between words");
            }
            Point Center(int index)
            {
                var bounds = canvas.WordBounds(index);
                return Point.Round(new PointF(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2));
            }
            void Drag(int start, int end)
            {
                var a = Center(start); var b = Center(end);
                CanvasEvent(canvas, "OnMouseDown", new(MouseButtons.Left, 1, a.X, a.Y, 0));
                CanvasEvent(canvas, "OnMouseMove", new(MouseButtons.Left, 0, b.X, b.Y, 0));
                CanvasEvent(canvas, "OnMouseUp", new(MouseButtons.Left, 1, b.X, b.Y, 0));
            }
            int first = rows[0].Skip(1).First().index, second = rows[0].Skip(2).First().index;
            Drag(first, second);
            Assert(canvas.SelectedIndices.Count == 2 && canvas.SelectionBounds.Count == 1, "Adjacent selected words were not one continuous span");
            Assert(recognized.SelectedText(canvas.SelectedIndices) == recognized.SelectedText([first, second]), "Word selection changed with line boxes");
            int nextLine = rows[1].Skip(1).First().index;
            Drag(nextLine, first);
            Assert(canvas.SelectionBounds.Count == 2, "A selection across lines was not split by line");
            Assert(canvas.SelectedIndices.Count == nextLine - first + 1, "Reverse multi-line drag lost words");
            using (var rendered = new Bitmap(canvas.Width, canvas.Height))
            {
                canvas.DrawToBitmap(rendered, new Rectangle(Point.Empty, rendered.Size));
                rendered.Save(Path.Combine(root, native ? "line-selection-native.png" : "line-selection-scaled.png"), ImageFormat.Png);
            }
            var beforeGap = canvas.WordBounds(rows[0].First().index);
            var afterGap = canvas.WordBounds(rows[0].Skip(1).First().index);
            int gapX = (int)((beforeGap.Right + afterGap.Left) / 2), gapY = (int)(canvas.LineBounds[0].Top + canvas.LineBounds[0].Height / 2);
            CanvasEvent(canvas, "OnMouseDown", new(MouseButtons.Left, 1, gapX, gapY, 0));
            CanvasEvent(canvas, "OnMouseUp", new(MouseButtons.Left, 1, gapX, gapY, 0));
            Assert(canvas.SelectedIndices.Count == 1, "Clicking a space inside the line could not start a text selection");

            canvas.SelectAllWords();
            Assert(canvas.SelectedIndices.Count == recognized.Words.Count && canvas.SelectionBounds.Count == 3, "Select all did not retain line grouping");
            canvas.SetResult(new("", [], "English"), false);
            Assert(canvas.LineBounds.Count == 0 && canvas.SelectionBounds.Count == 0, "Old line highlights survived an empty result");
            canvas.SetResult(new("i", [new("i", new RectangleF(1, 1, 1, 1), 0)], "English"), false);
            using (var tiny = new Bitmap(canvas.Width, canvas.Height)) canvas.DrawToBitmap(tiny, new Rectangle(Point.Empty, tiny.Size));
            host.Close();
        }
        Theme.TestDark = null;
    }

    private static void TestSmallTextQuality()
    {
        foreach (bool dark in new[] { false, true })
        foreach (float points in new[] { 8f, 9f, 10f, 11f })
        foreach (string contraction in new[] { "Let's", "let's" })
        {
            using var image = new Bitmap(720, 80);
            image.SetResolution(96, 96);
            using (var graphics = Graphics.FromImage(image))
            using (var font = new Font("Segoe UI Variable Text", points))
            using (var brush = new SolidBrush(dark ? Color.FromArgb(190, 190, 190) : Color.FromArgb(70, 70, 70)))
            {
                graphics.Clear(dark ? Color.FromArgb(32, 32, 32) : Color.White);
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                graphics.DrawString(contraction + " keep going. Don't change O, C or 0.", font, brush, 12, 20);
            }
            var result = Pump(Recognize(image));
            string text = result.Text.Replace('’', '\'');
            Assert(text.Contains("let's", StringComparison.OrdinalIgnoreCase), $"The apostrophe in let's was lost at {points}pt, dark={dark}: {text}");
            Assert(text.Contains("O") && text.Contains("C"), "Real O/C text was removed: " + text);
        }
        var mapped = TextRecognition.MapBounds(new RectangleF(42, 32, 30, 15), 0, new Size(324, 174), new Size(100, 50), 12);
        Assert(Math.Abs(mapped.X - 10) < .001 && Math.Abs(mapped.Y - 20f / 3) < .001 && Math.Abs(mapped.Width - 10) < .001 && Math.Abs(mapped.Height - 5) < .001, "OCR margin or scale shifted word coordinates");
        var rotated = TextRecognition.MapBounds(new RectangleF(30, 40, 10, 20), 90, new Size(100, 100), new Size(100, 100), 0);
        Assert(Math.Abs(rotated.X - 40) < .01 && Math.Abs(rotated.Y - 30) < .01 && Math.Abs(rotated.Width - 20) < .01, "Deskewed word geometry did not map back to the screen");
    }

    private static void TestIconFalsePositives()
    {
        foreach (string name in new[] { "refresh-icon.png", "edit-icon.png" })
        {
            using var icon = new Bitmap(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Ocr", name));
            var fakeWord = new RecognizedWord(name.StartsWith("refresh") ? "O" : "c", new RectangleF(0, 0, icon.Width, icon.Height), 0);
            Assert(IconTextFilter.IsIconLike(icon, fakeWord), "Disconnected icon strokes were retained as a letter: " + name);
            var filtered = IconTextFilter.Apply(icon, new TextRecognitionResult(fakeWord.Text, [fakeWord], "English"));
            Assert(filtered.Words.Count == 0 && filtered.Text.Length == 0, "The rejected icon remained in copied text");
            Assert(Pump(Recognize(icon)).Words.Count == 0, "The icon was returned as text: " + name);
        }
        using var realLetter = new Bitmap(70, 70);
        foreach (string letter in new[] { "O", "C", "o", "c" })
        {
            using (var graphics = Graphics.FromImage(realLetter))
            using (var font = new Font("Segoe UI", 26))
            { graphics.Clear(Color.White); graphics.DrawString(letter, font, Brushes.Black, 12, 12); }
            Assert(!IconTextFilter.IsIconLike(realLetter, new RecognizedWord(letter, new RectangleF(0, 0, 70, 70), 0)), "A genuine standalone letter was filtered: " + letter);
        }

        using var refresh = new Bitmap(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Ocr", "refresh-icon.png"));
        using var edit = new Bitmap(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Ocr", "edit-icon.png"));
        using var row = new Bitmap(700, 90);
        using (var graphics = Graphics.FromImage(row))
        using (var font = new Font("Segoe UI", 12))
        {
            graphics.Clear(Color.FromArgb(32, 32, 32));
            graphics.DrawImageUnscaled(refresh, 12, 10);
            graphics.DrawImageUnscaled(edit, 75, 10);
            graphics.DrawString("Let's copy text. O C and 0.", font, Brushes.White, 150, 22);
        }
        var actual = Pump(Recognize(row));
        Assert(actual.Words.All(w => w.Bounds.Left > 130), "An inline icon was treated as text");
        Assert(actual.Text.Contains("Let's") && actual.Text.Contains("O C"), "Filtering damaged adjacent text: " + actual.Text);
        var raw = new TextRecognitionResult("O" + Environment.NewLine + "c" + Environment.NewLine + actual.Text,
            [new("O", new RectangleF(12, 10, refresh.Width, refresh.Height), 0),
             new("c", new RectangleF(75, 10, edit.Width, edit.Height), 1),
             ..actual.Words.Select(word => word with { Line = word.Line + 2 })], "English");
        var cleaned = IconTextFilter.Apply(row, raw);
        Assert(cleaned.Text == actual.Text && cleaned.Words.Count == actual.Words.Count, "Icon cleanup changed neighboring text or left ghost characters");
    }

    private static void TestRoundedToolbarGlyphs()
    {
        using var atlas = new Bitmap(850, 420);
        using (var graphics = Graphics.FromImage(atlas))
        using (var labelFont = new Font("Segoe UI", 11))
        {
            graphics.Clear(Color.FromArgb(29, 31, 36));
            for (int row = 0; row < 5; row++)
            {
                float scale = new[] { 1f, 1.25f, 1.5f, 2f, 3f }[row];
                graphics.DrawString((scale * 100) + "%", labelFont, Brushes.White, 20, 25 + row * 78);
                int column = 0;
                foreach (var glyph in new[] { ToolbarGlyph.Back, ToolbarGlyph.Copy, ToolbarGlyph.More, ToolbarGlyph.Close })
                {
                    ToolbarGlyphs.Draw(graphics, glyph, new RectangleF(140 + column++ * 170, 20 + row * 78, 20 * scale, 20 * scale), Color.White);
                }
            }
        }
        atlas.Save(Path.Combine(root, "rounded-toolbar-glyphs.png"), ImageFormat.Png);
    }

    private static void TestShortcuts()
    {
        Assert(new AppSettings().CopyHotkey.ToString() == "Ctrl + Alt + S", "Default shortcut");
        Assert(!new Hotkey(Keys.D, HotkeyModifiers.None).IsValid, "Plain typing must not become a global shortcut");
        Assert(!new Hotkey(Keys.ShiftKey, HotkeyModifiers.Control).IsValid, "Modifier-only shortcut accepted");
        Assert(!new Hotkey((Keys)900, HotkeyModifiers.Control).IsValid, "Unknown key accepted");
        Assert(!new Hotkey(Keys.F24, (HotkeyModifiers)8).IsValid, "Windows-key flag accepted");
        Assert(new Hotkey(Keys.F24, HotkeyModifiers.Control | HotkeyModifiers.Shift).IsValid, "Function shortcut rejected");
        Throws<ArgumentException>(() => new AppSettings { SaveHotkey = new AppSettings().CopyHotkey }.Validate());
    }

    private static void TestStartupCommands()
    {
        const string executable = @"C:\Apps\Snipping Tool+\Snipping Tool+.exe";
        Assert(StartupManager.MatchesInstall("\"" + executable + "\" --background", executable), "New startup command rejected");
        Assert(StartupManager.MatchesInstall(@"""C:\Apps\Snipping Tool+\QuietSnip.exe"" --background", executable), "Legacy startup command rejected");
        Assert(StartupManager.MatchesInstall(@"""c:\apps\snipping tool+\QUIETSNIP.EXE"" --background", executable), "Windows path case rejected");
        Assert(!StartupManager.MatchesInstall(@"""C:\Other\QuietSnip.exe"" --background", executable), "Another installation matched");
        Assert(!StartupManager.MatchesInstall(@"""C:\Apps\Snipping Tool+\QuietSnip.exe"" --quit", executable), "Wrong arguments matched");
        Assert(!StartupManager.MatchesInstall(null, executable), "Missing startup entry matched");
    }

    private static void TestSettings()
    {
        var store = new SettingsStore(root);
        var settings = new AppSettings { SaveFolder = Path.Combine(root, "Screenshots"),
            CopyHotkey = new Hotkey(Keys.F12, HotkeyModifiers.Alt) };
        store.Save(settings);
        Assert(JsonSerializer.Serialize(store.Load()) == JsonSerializer.Serialize(settings), "Settings did not round-trip");
        Assert(!File.Exists(store.FilePath + ".tmp"), "Temporary settings file left behind");
        File.WriteAllText(store.FilePath, "{broken");
        Throws<JsonException>(() => store.Load());
        store.Save(settings);
        Throws<ArgumentException>(() => (settings with { SaveFolder = "relative" }).Validate());
        Throws<ArgumentException>(() => (settings with { SaveFolder = store.FilePath }).Validate());
    }

    private static void TestSelection()
    {
        var size = new Size(3840, 2160);
        var expected = new Rectangle(100, 200, 300, 500);
        Assert(CaptureService.SelectionBetween(new Point(400, 700), new Point(100, 200), size) == expected, "Reverse drag");
        Assert(CaptureService.SelectionBetween(new Point(100, 200), new Point(400, 700), size) == expected, "Forward drag");
        Assert(CaptureService.SelectionBetween(new Point(100, 700), new Point(400, 200), size) == expected, "Mixed drag");
        Assert(CaptureService.SelectionBetween(new Point(-10, -20), new Point(5000, 3000), size)
            == new Rectangle(Point.Empty, size), "Out-of-screen pointer not clamped");
        var virtualBounds = new Rectangle(-1920, -400, 3840, 2160);
        Point screenPoint = new(-1820, -200);
        var local = new Point(screenPoint.X - virtualBounds.X, screenPoint.Y - virtualBounds.Y);
        Assert(CaptureService.SelectionBetween(local, new Point(400, 700), virtualBounds.Size) == expected,
            "Negative desktop origin conversion");
    }

    private static void TestImages()
    {
        using var bitmap = new Bitmap(80, 60);
        using (var graphics = Graphics.FromImage(bitmap)) graphics.Clear(Color.Coral);
        bitmap.SetPixel(20, 10, Color.Blue);
        using var crop = CaptureService.Crop(bitmap, new Rectangle(20, 10, 30, 25));
        Assert(crop.Size == new Size(30, 25) && crop.GetPixel(0, 0).ToArgb() == Color.Blue.ToArgb(), "Crop lost pixels");
        Throws<ArgumentException>(() => CaptureService.Crop(bitmap, new Rectangle(-1, 0, 2, 2)));
        string images = Path.Combine(root, "png-tests");
        DateTime sameTime = new(2026, 10, 28, 12, 30, 0, 123);
        string first = CaptureService.SavePng(crop, images, sameTime);
        string second = CaptureService.SavePng(crop, images, sameTime);
        Assert(Path.GetFileName(first).StartsWith("Screenshot 2026-10-28 123000"), "Screenshot naming format incorrect");
        Assert(first != second && File.Exists(first), "Saved image overwritten");
        using var loaded = new Bitmap(second);
        Assert(loaded.RawFormat.Guid == ImageFormat.Png.Guid && loaded.Size == crop.Size, "PNG not readable");
        Assert(loaded.GetPixel(0, 0).ToArgb() == Color.Blue.ToArgb(), "PNG lost pixels");
    }

    private static void TestCaptureShapes()
    {
        using var desktop = new Bitmap(100, 100);
        using (var graphics = Graphics.FromImage(desktop)) graphics.Clear(Color.Coral);
        Point[] triangle = [new(10, 10), new(90, 10), new(10, 90)];
        using var cutout = CaptureService.CropFreeform(desktop, triangle, new Rectangle(10, 10, 81, 81));
        Assert(cutout.GetPixel(5, 5).ToArgb() == Color.Coral.ToArgb(), "Freeform interior changed color");
        Assert(cutout.GetPixel(75, 75).A == 0, "Freeform exterior is not transparent");
        string png = CaptureService.SavePng(cutout, Path.Combine(root, "freeform"));
        using var reloaded = new Bitmap(png);
        Assert(reloaded.GetPixel(75, 75).A == 0, "PNG lost freeform transparency");
        Rectangle bounds = SystemInformation.VirtualScreen;
        using var screen = CaptureService.FreezeDesktop(bounds);
        using var overlay = new SelectionOverlay(screen, bounds, CaptureMode.Copy, CaptureShape.FullScreen);
        Assert(overlay.ShowDialog() == DialogResult.OK, "Full-screen selection failed");
        using var full = overlay.CreateImage();
        Assert(full.Size == Screen.FromPoint(Cursor.Position).Bounds.Size, "Full-screen dimensions incorrect");
    }

    private static void TestDelivery()
    {
        using var bitmap = new Bitmap(42, 27);
        using (var graphics = Graphics.FromImage(bitmap)) graphics.Clear(Color.MediumPurple);
        string destination = Path.Combine(root, "delivery-" + Guid.NewGuid().ToString("N"));
        var copy = Wait(CaptureService.DeliverAsync(bitmap, CaptureMode.Copy, destination));
        Assert(copy.Copied && copy.SavedPath == null && !Directory.Exists(destination), "Copy mode created a folder or failed");
        using (var clip = Clipboard.GetImage())
            Assert(clip?.Size == bitmap.Size, "Clipboard image missing");
        var save = Wait(CaptureService.DeliverAsync(bitmap, CaptureMode.Save, destination));
        Assert(save.Copied && File.Exists(save.SavedPath) && Directory.GetFiles(destination).Length == 1, "Save mode failed");
        using var saved = new Bitmap(save.SavedPath!);
        Assert(saved.Size == bitmap.Size, "Saved dimensions incorrect");
    }

    private static T Wait<T>(Task<T> task)
    {
        while (!task.IsCompleted) { Application.DoEvents(); Thread.Sleep(10); }
        return task.GetAwaiter().GetResult();
    }

    private static void TestDesktop()
    {
        Rectangle bounds = SystemInformation.VirtualScreen;
        using var desktop = CaptureService.FreezeDesktop(bounds);
        Assert(desktop.Size == bounds.Size, "Desktop capture dimensions incorrect");
        Console.WriteLine($"  Desktop bounds: {bounds}");
    }

    private static void TestHotkeyRollback()
    {
        using var original = new HotkeyWindow("SnippingToolPlus.Tests.Original");
        var combinations = new List<Hotkey>();
        for (Keys key = Keys.F13; key <= Keys.F24; key++)
        {
            var candidate = new Hotkey(key, HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift);
            if (NativeMethods.RegisterHotKey(IntPtr.Zero, 200, (uint)candidate.Modifiers, (uint)candidate.Key))
            {
                NativeMethods.UnregisterHotKey(IntPtr.Zero, 200);
                combinations.Add(candidate);
                if (combinations.Count == 5) break;
            }
        }
        Assert(combinations.Count == 5, "Not enough free test shortcuts");
        var old = new AppSettings { CopyHotkey = combinations[0], SaveHotkey = combinations[1] };
        original.Apply(old);
        using var other = new HotkeyWindow("SnippingToolPlus.Tests.Other");
        other.Apply(old with { CopyHotkey = combinations[2], SaveHotkey = combinations[3] });
        Throws<InvalidOperationException>(() => original.Apply(old with { CopyHotkey = combinations[4], SaveHotkey = combinations[2] }));
        Assert(!NativeMethods.RegisterHotKey(IntPtr.Zero, 201, (uint)old.CopyHotkey.Modifiers, (uint)old.CopyHotkey.Key),
            "Original copy shortcut was not restored after a conflict");
        Assert(!NativeMethods.RegisterHotKey(IntPtr.Zero, 202, (uint)old.SaveHotkey.Modifiers, (uint)old.SaveHotkey.Key),
            "Original save shortcut was not restored after a conflict");
        Assert(NativeMethods.RegisterHotKey(IntPtr.Zero, 203, (uint)combinations[4].Modifiers, (uint)combinations[4].Key),
            "Partial new registration was leaked");
        NativeMethods.UnregisterHotKey(IntPtr.Zero, 203);
    }

    private static void TestSettingsThemes()
    {
        using (var logo = new Bitmap(685, 204))
        {
            using var g = Graphics.FromImage(logo);
            g.Clear(Color.White);
            SettingsWordmark.DrawLogo(g, false);
            logo.Save(Path.Combine(root, "wordmark.png"), ImageFormat.Png);
        }
        foreach (bool dark in new[] { false, true })
        {
            Theme.TestDark = dark;
            using var themed = new SettingsForm(new AppSettings(), (_, _) => null, null, _ => { }, startupEnabled: false);
            themed.Show(); Application.DoEvents(); themed.RefreshTheme();
            string mode = dark ? "dark" : "light";
            foreach (string page in new[] { "Capture", "Shortcuts", "Folders" })
            {
                Descendants(themed).OfType<ActionButton>().Single(b => b.Tag as string == "navigation" && b.Text == page).PerformClick();
                Application.DoEvents();
                using var render = new Bitmap(themed.Width, themed.Height);
                themed.DrawToBitmap(render, new Rectangle(Point.Empty, render.Size));
                render.Save(Path.Combine(root, $"settings-{mode}-{page.ToLowerInvariant()}.png"), ImageFormat.Png);
            }
            foreach (Control item in Descendants(themed))
                Assert(item.Font.FontFamily.Name.StartsWith("Segoe UI Variable"), $"Wrong font: {item.GetType().Name} {item.Font.Name}");
            themed.Close();
        }
        Theme.TestDark = null;
    }

    private static void TestLayout()
    {
        TestSettingsThemes();
        using var form = new SettingsForm(new AppSettings(), (_, _) => null, null, startupEnabled: false);
        form.Show();
        Application.DoEvents();
        Console.WriteLine($"  Settings: DPI {form.DeviceDpi}, client {form.ClientSize}");
        using var preview = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(preview, new Rectangle(Point.Empty, preview.Size));
        preview.Save(Path.Combine(root, "settings-layout.png"), ImageFormat.Png);
        var picker = Descendants(form).OfType<ShapePicker>().Single();
        picker.PerformClick();
        Application.DoEvents();
        Assert(picker.Region == null, "Capture button uses a jagged binary clipping region");
        Assert(picker.Popup.Region == null, "Capture menu uses a jagged binary clipping region");
        foreach (ToolStripItem item in picker.Popup.Items)
        {
            int trailing = picker.Popup.ClientSize.Width - item.Bounds.Right;
            Assert(Math.Abs(item.Bounds.Left - trailing) <= 1, "Capture mode highlight is off-center");
        }
        using (var onScreen = CaptureService.FreezeDesktop(picker.Popup.Bounds))
            onScreen.Save(Path.Combine(root, "capture-menu-onscreen.png"), ImageFormat.Png);
        using (var popup = new Bitmap(picker.Popup.Width, picker.Popup.Height))
        {
            picker.Popup.DrawToBitmap(popup, new Rectangle(Point.Empty, popup.Size));
            popup.Save(Path.Combine(root, "capture-menu.png"), ImageFormat.Png);
        }
        ((ToolStripMenuItem)picker.Popup.Items[1]).PerformClick();
        Assert(picker.SelectedIndex == 1, "Freeform selection did not update");
        picker.Popup.Close();
        // Exercise the actual capture overlay, not just the settings window.
        Rectangle desktopBounds = SystemInformation.VirtualScreen;
        using (var background = new Bitmap(desktopBounds.Width, desktopBounds.Height))
        {
            using (var graphics = Graphics.FromImage(background)) graphics.Clear(Color.LightGoldenrodYellow);
            using var overlay = new SelectionOverlay(background, desktopBounds, CaptureMode.Copy);
            overlay.Show();
            Application.DoEvents();
            using var rendered = new Bitmap(overlay.Width, overlay.Height);
            overlay.DrawToBitmap(rendered, new Rectangle(Point.Empty, rendered.Size));
            Rectangle button = overlay.PickerBounds;
            Assert(rendered.GetPixel(button.Left, button.Top).ToArgb() == rendered.GetPixel(button.Left - 2, button.Top).ToArgb(),
                "Overlay picker has an opaque rectangular background outside its rounded surface");
            using var detail = rendered.Clone(Rectangle.Inflate(button, 12, 12), PixelFormat.Format32bppArgb);
            detail.Save(Path.Combine(root, "overlay-picker.png"), ImageFormat.Png);
            overlay.Close();
        }
        foreach (var label in Descendants(form).OfType<Label>())
        {
            Assert(label.Height >= label.Font.Height, $"Clipped label '{label.Text}': height {label.Height}, font {label.Font.Height}");
        }
        form.Close();
    }

    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }
    private static void TestCaptureMemory()
    {
        string destination = Path.Combine(root, "memory-" + Guid.NewGuid().ToString("N"));
        using var memory = new CaptureMemory();
        using (var bitmap = new Bitmap(27, 19))
        {
            using (var graphics = Graphics.FromImage(bitmap)) graphics.Clear(Color.SteelBlue);
            memory.Replace(bitmap, null);
        }
        Assert(!Directory.Exists(destination) && memory.Image?.Size == new Size(27, 19), "Capture was not retained independently in memory");
        string file = memory.EnsureSaved(destination);
        Assert(File.Exists(file) && memory.EnsureSaved(destination) == file, "Save last duplicated an already saved image");
        memory.CopyAsFile(destination);
        Assert(Clipboard.GetFileDropList().Contains(file), "Clipboard file drop missing");
        Clipboard.SetText(file);
        Assert(Clipboard.GetText() == file, "Path copy incorrect");
        using var replacement = new Bitmap(12, 10);
        memory.Replace(replacement, null);
        Assert(memory.Image?.Width == 12 && memory.SavedPath == null && memory.LastSavedPath == file, "Last capture state was not replaced");
        string second = memory.EnsureSaved(destination);
        Assert(second != file && Directory.GetFiles(destination).Length == 2, "Replacement did not save separately");
    }

    private static void TestRegionMemory()
    {
        string directory = Path.Combine(root, "regions"); Directory.CreateDirectory(directory);
        var memory = new RegionMemory(directory);
        Rectangle firstMonitor = new(-1920, 0, 1920, 1080), secondMonitor = new(0, 0, 2560, 1440);
        Rectangle selection = new(-1800, 100, 300, 200);
        Point[] polygon = [new(0, 0), new(299, 0), new(0, 199)];
        memory.Remember("left", firstMonitor, selection, CaptureShape.Freeform, polygon);
        memory.Remember("right", secondMonitor, new Rectangle(200, 300, 800, 600), CaptureShape.Rectangle, []);
        var restored = new RegionMemory(directory);
        var first = restored.Recall("left", firstMonitor, new Rectangle(-1920, 0, 4480, 1440));
        Assert(first?.OnMonitor(firstMonitor) == selection && first.Polygon.SequenceEqual(polygon), "Saved freeform region did not round-trip");
        Assert(restored.Recall("right", secondMonitor, new Rectangle(-1920, 0, 4480, 1440))?.Width == 800, "Monitor regions mixed");
        Assert(restored.Recall("left", new Rectangle(-1280, 0, 1280, 720), new Rectangle(-1920, 0, 4480, 1440)) == null, "Changed resolution was not rejected");
        Assert(restored.Recall("missing", secondMonitor, secondMonitor) == null, "Missing monitor has a region");
    }

    private static void OverlayEvent(SelectionOverlay overlay, string method, EventArgs args) =>
        typeof(SelectionOverlay).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(overlay, new object[] { args });

    private static void TestPlacement()
    {
        using var desktop = new Bitmap(1000, 800);
        using var overlay = new SelectionOverlay(desktop, new Rectangle(0, 0, 1000, 800), CaptureMode.Copy);
        OverlayEvent(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 100, 150, 0));
        OverlayEvent(overlay, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, 300, 350, 0));
        Assert(overlay.Selection == new Rectangle(100, 150, 200, 200), "Initial region");
        OverlayEvent(overlay, "OnKeyDown", new KeyEventArgs(Keys.Space));
        OverlayEvent(overlay, "OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, 340, 370, 0));
        Assert(overlay.Selection == new Rectangle(140, 170, 200, 200), "Space changed selection size");
        OverlayEvent(overlay, "OnKeyUp", new KeyEventArgs(Keys.Space));
        OverlayEvent(overlay, "OnKeyDown", new KeyEventArgs(Keys.Right | Keys.Shift));
        Assert(overlay.Selection.X == 150 && overlay.Selection.Width == 200, "Shift+arrow did not move 10 pixels");
        OverlayEvent(overlay, "OnKeyDown", new KeyEventArgs(Keys.Left));
        Assert(overlay.Selection.X == 149, "Arrow did not move 1 pixel");
        Assert(SelectionGeometry.Move(new Rectangle(900, 700, 100, 100), 50, 50, desktop.Size) == new Rectangle(900, 700, 100, 100), "Movement escaped desktop");
        Assert(SelectionOverlay.ResolveMode(CaptureMode.Copy, true) == CaptureMode.Save &&
            SelectionOverlay.ResolveMode(CaptureMode.Save, true) == CaptureMode.Copy &&
            SelectionOverlay.ResolveMode(CaptureMode.Copy, false) == CaptureMode.Copy, "Destination override incorrect");
        using var fixedOverlay = new SelectionOverlay(desktop, new Rectangle(0, 0, 1000, 800), CaptureMode.Copy,
            CaptureShape.Rectangle, new AppSettings { ExactSize = true, CaptureWidth = 320, CaptureHeight = 240 });
        OverlayEvent(fixedOverlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 900, 700, 0));
        Assert(fixedOverlay.Selection.Size == new Size(320, 240) && fixedOverlay.Selection.Right == 1000 && fixedOverlay.Selection.Bottom == 800,
            "Exact-size selection was resized instead of clamped");
        using var image = fixedOverlay.CreateImage();
        Assert(image.Size == new Size(320, 240), "Exact-size output incorrect");
    }

    private static void TestOptionalHotkeys()
    {
        using var window = new HotkeyWindow("SnippingToolPlus.OptionalTests");
        var settings = new AppSettings { CopyHotkey = new(Keys.F19, HotkeyModifiers.Control | HotkeyModifiers.Shift),
            SaveHotkey = new(Keys.F20, HotkeyModifiers.Control | HotkeyModifiers.Shift),
            ExtraHotkeys = new() { [AppAction.SaveLast] = new(Keys.F21, HotkeyModifiers.Control | HotkeyModifiers.Shift) } };
        settings.Validate(); window.Apply(settings);
        Assert(!NativeMethods.RegisterHotKey(IntPtr.Zero, 240, 6, (uint)Keys.F21), "Optional shortcut wasn't registered");
        Throws<ArgumentException>(() => (settings with { ExtraHotkeys = new() { [AppAction.CopyPath] = settings.CopyHotkey } }).Validate());
        var proposed = settings with { ExtraHotkeys = new() { [AppAction.CopyPath] = new(Keys.F22, HotkeyModifiers.Control | HotkeyModifiers.Shift) } };
        Assert(NativeMethods.RegisterHotKey(IntPtr.Zero, 241, 6, (uint)Keys.F22), "Test shortcut is occupied");
        try
        {
            Throws<InvalidOperationException>(() => window.Apply(proposed));
            Assert(!NativeMethods.RegisterHotKey(IntPtr.Zero, 242, 6, (uint)Keys.F21), "Original optional shortcut wasn't restored");
        }
        finally { NativeMethods.UnregisterHotKey(IntPtr.Zero, 241); }
    }

    private static void TestSaveAndClose()
    {
        using (var success = new SettingsForm(new AppSettings(), (_, _) => null, null))
        { success.Show(); Application.DoEvents(); Descendants(success).OfType<ActionButton>().Single(b => b.Text == "Save settings").PerformClick(); Assert(!success.Visible, "Successful save did not return to tray"); }
        using var failed = new SettingsForm(new AppSettings(), (_, _) => "Shortcut is occupied", null);
        failed.Show(); Application.DoEvents(); failed.SaveSettings();
        Assert(failed.Visible, "Failed save hid the error"); failed.Close();
    }

    private static void TestActionButtons()
    {
        var called = new List<AppAction>();
        bool hasCapture = false;
        using var form = new SettingsForm(new AppSettings(), (_, _) => null, null, called.Add,
            action => action == AppAction.SaveLast && !hasCapture ? "Capture first" : null, startupEnabled: false);
        form.Show(); Application.DoEvents();
        Assert(form.Controls.OfType<SettingsWordmark>().Single().AccessibleName == "Snipping Tool+" &&
            !form.Controls.OfType<ActionButton>().Any(b => b.Glyph != ToolbarGlyph.None) &&
            !form.Controls.OfType<Label>().Any(label => label.Text == "New snip"), "Unexpected settings header");
        Descendants(form).OfType<ActionButton>().Single(b => b.Tag as string == "navigation" && b.Text == "Shortcuts").PerformClick();
        Assert(form.ActionButtons.Count == Enum.GetValues<AppAction>().Length, "An action is missing its button");
        Assert(!form.ActionButtons[AppAction.SaveLast].Enabled, "Unavailable action isn't disabled");
        hasCapture = true; form.RefreshActions();
        foreach (var pair in form.ActionButtons)
        {
            Assert(pair.Value.Enabled, "Button incorrectly depends on hotkey enablement: " + pair.Key);
            pair.Value.PerformClick();
        }
        Assert(called.SequenceEqual(Enum.GetValues<AppAction>()), "Buttons did not dispatch the corresponding actions");
        var lastAction = form.ActionButtons[AppAction.ScanCode];
        var scroll = (Panel)lastAction.Parent!;
        scroll.ScrollControlIntoView(lastAction); Application.DoEvents();
        Assert(scroll.ClientRectangle.Contains(lastAction.Bounds), "The last text action is clipped after scrolling");
        Assert(!scroll.HorizontalScroll.Visible, "Shortcut actions require horizontal scrolling");
        using (var rendered = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(rendered, new Rectangle(Point.Empty, rendered.Size));
            rendered.Save(Path.Combine(root, "settings-text-shortcuts.png"), ImageFormat.Png);
        }
        foreach (var input in Descendants(form).OfType<HotkeyBox>().Where(input => input.AccessibleName != "Copy to clipboard shortcut" && input.AccessibleName != "Save + copy shortcut"))
            Assert(!input.Enabled, "Running an action enabled its global hotkey");
        form.Close();
    }

    // Run with <output-directory> --export-icon to regenerate app.ico from the Settings symbol.
    private static void ExportIcon(string path)
    {
        int[] sizes = [16, 20, 24, 28, 32, 36, 40, 44, 48, 56, 60, 64, 72, 80, 96, 128, 256];
        using var file = File.Create(path);
        using var writer = new BinaryWriter(file);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)sizes.Length);
        int offset = 6 + sizes.Length * 16;
        foreach (int size in sizes)
        {
            using var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.ScaleTransform(size / 144f, size / 144f);
                using var tile = Theme.RoundedRectangle(new Rectangle(0, 0, 144, 144), 32);
                g.FillPath(Brushes.White, tile);
                g.TranslateTransform(-19, -36.5f);
                using var ink = new SolidBrush(SettingsWordmark.Navy);
                using var blue = new SolidBrush(SettingsWordmark.Blue);
                SettingsWordmark.DrawSymbol(g, ink, blue);
            }
            using var png = new MemoryStream();
            bitmap.Save(png, ImageFormat.Png);
            writer.Write((byte)(size % 256));
            writer.Write((byte)(size % 256));
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write((int)png.Length);
            writer.Write(offset);
            long next = file.Position;
            file.Position = offset;
            png.WriteTo(file);
            offset += (int)png.Length;
            file.Position = next;
        }
    }

    private static void TestIcons()
    {
        using var data = typeof(CaptureMemory).Assembly.GetManifestResourceStream("SnippingToolPlus.app.ico")!;
        using var reader = new BinaryReader(data);
        Assert(reader.ReadUInt16() == 0 && reader.ReadUInt16() == 1, "Invalid ICO header");
        int count = reader.ReadUInt16();
        var sizes = new List<int>();
        for (int index = 0; index < count; index++)
        {
            int width = reader.ReadByte(); sizes.Add(width == 0 ? 256 : width);
            data.Position += 15;
        }
        foreach (int size in new[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 })
        {
            Assert(sizes.Contains(size), "Missing native icon size: " + size);
            using var icon = AppIcons.Load(size);
            Assert(icon.Width == size && icon.Height == size, $"Icon requested {size}px but loaded {icon.Width} × {icon.Height}");
            using var bitmap = icon.ToBitmap();
            Assert(bitmap.GetPixel(0, 0).A == 0, "Icon has an opaque square background");
            var accent = bitmap.GetPixel(size * 105 / 144, size * 41 / 144);
            Assert(accent.B > 195 && accent.R < 100 && accent.G < 185, $"Missing blue plus at {size}px");
            var elbow = bitmap.GetPixel(size * 120 / 144, size * 119 / 144);
            Assert(elbow.R < 120 && elbow.B < 160, $"Missing lower right elbow at {size}px");
            if (size == 256 || size == AppIcons.TrayPixels)
                bitmap.Save(Path.Combine(root, $"icon-{size}.png"), ImageFormat.Png);
            bool antialiasing = false;
            for (int y = 0; y < size && !antialiasing; y++)
                for (int x = 0; x < size; x++)
                { int alpha = bitmap.GetPixel(x, y).A; if (alpha > 0 && alpha < 255) { antialiasing = true; break; } }
            Assert(antialiasing, "Icon is using a hard binary edge at " + size + " pixels");
        }
        Assert(sizes.Contains(AppIcons.TrayPixels), "The taskbar DPI has no native tray icon frame");
        Console.WriteLine($"  Native tray icon size: {AppIcons.TrayPixels}px");
    }

    private static void TestConfirmation()
    {
        using var owner = new Form { Text = "Snipping Tool+ confirmation check", Size = new Size(360, 180), ShowInTaskbar = false };
        owner.Show(); owner.Activate(); Application.DoEvents();
        IntPtr foreground = GetForegroundWindow();
        Rectangle work = Screen.PrimaryScreen!.WorkingArea;
        var selection = new Rectangle(work.Left + 100, work.Top + 100, 300, 200);
        using var notice = new CaptureNotice("Copied", selection);
        notice.Show(); Application.DoEvents();
        Assert(work.Contains(notice.Bounds) && notice.Top >= selection.Bottom, "Confirmation isn't beside the capture");
        Assert(GetForegroundWindow() != notice.Handle, "Confirmation became the foreground window");
        DateTime deadline = DateTime.UtcNow.AddSeconds(2);
        while (notice.Visible && DateTime.UtcNow < deadline) { Application.DoEvents(); Thread.Sleep(10); }
        Assert(!notice.Visible, "Confirmation didn't dismiss itself");
        owner.Close();
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();

    private static void TestRapidCapture()
    {
        Rectangle bounds = SystemInformation.VirtualScreen;
        using var desktop = new Bitmap(bounds.Width, bounds.Height);
        using var owner = new HotkeyWindow("SnippingToolPlus.Tests.RapidCapture");
        using var notice = new CaptureNotice("Copied", new Rectangle(bounds.Left + 100, bounds.Top + 100, 300, 200));
        notice.Show();
        Application.DoEvents();
        using var overlay = new SelectionOverlay(desktop, bounds, CaptureMode.Copy);
        using var cancel = new System.Windows.Forms.Timer { Interval = 1300 };
        cancel.Tick += (_, _) => { cancel.Stop(); OverlayEvent(overlay, "OnKeyDown", new KeyEventArgs(Keys.Escape)); };
        overlay.Shown += (_, _) => cancel.Start();
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        DialogResult result = overlay.ShowDialog(owner);
        Assert(elapsed.ElapsedMilliseconds >= 1100,
            $"Second overlay closed after {elapsed.ElapsedMilliseconds}ms when the previous confirmation expired");
        Assert(result == DialogResult.Cancel, "Explicit cancellation did not close the second overlay");
    }

    private static void TestRapidCaptureThroughTray()
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var confirm = typeof(TrayApplication).GetMethod("Confirm", flags)!;
        var execute = typeof(TrayApplication).GetMethod("Execute", flags)!;
        var busy = typeof(TrayApplication).GetField("busy", flags)!;
        using var app = new TrayApplication("SnippingToolPlus.Tests.RapidCapture." + Guid.NewGuid().ToString("N"));
        for (int cycle = 0; cycle < 3; cycle++)
        {
            confirm.Invoke(app, [cycle % 2 == 0 ? "Copied" : "Saved + copied", null]);
            var notice = Application.OpenForms.OfType<CaptureNotice>().Single();
            bool noticeDismissed = false;
            SelectionOverlay? active = null;
            long shownAt = 0, closedAt = 0;
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            using var watchdog = new System.Windows.Forms.Timer { Interval = 25 };
            watchdog.Tick += (_, _) =>
            {
                var overlay = Application.OpenForms.OfType<SelectionOverlay>().FirstOrDefault();
                if (active == null && overlay != null)
                {
                    active = overlay; shownAt = elapsed.ElapsedMilliseconds;
                    noticeDismissed = notice.IsDisposed || !notice.Visible;
                    overlay.FormClosed += (_, _) => closedAt = elapsed.ElapsedMilliseconds;
                }
                if (active is { IsDisposed: false, Visible: true } && elapsed.ElapsedMilliseconds - shownAt >= 1300)
                    OverlayEvent(active, "OnKeyDown", new KeyEventArgs(Keys.Escape));
            };
            watchdog.Start();
            execute.Invoke(app, [AppAction.CopySnip]);
            try
            {
                while ((bool)busy.GetValue(app)! && elapsed.ElapsedMilliseconds < 5000)
                { Application.DoEvents(); Thread.Sleep(5); }
                Assert(active != null, "The next capture did not open");
                Assert(closedAt - shownAt >= 1100, $"Capture cycle {cycle} closed after {closedAt - shownAt}ms");
                Assert(noticeDismissed, "The previous confirmation was still visible when the next capture opened");
                Assert(!(bool)busy.GetValue(app)!, "Cancelling left the app busy");
            }
            finally
            {
                watchdog.Stop();
                if (active is { IsDisposed: false }) OverlayEvent(active, "OnKeyDown", new KeyEventArgs(Keys.Escape));
            }
        }
    }

    private static void TestOverlayBaseline()
    {
        Rectangle bounds = SystemInformation.VirtualScreen;
        using var background = new Bitmap(bounds.Width, bounds.Height);
        var timings = new List<double>();
        var samples = new List<object>();
        int deviceDpi = 0;
        uint warmGdi = 0, warmUser = 0, finalGdi = 0, finalUser = 0;
        for (int i = 0; i < 100; i++)
        {
            using (var graphics = Graphics.FromImage(background)) graphics.Clear(i % 2 == 0 ? Color.White : Color.FromArgb(20, 20, 20));
            var clock = System.Diagnostics.Stopwatch.StartNew();
            using (var overlay = new SelectionOverlay(background, bounds, CaptureMode.Copy))
            using (var timer = new System.Windows.Forms.Timer { Interval = 20 })
            {
                deviceDpi = overlay.DeviceDpi;
                int cycle = i;
                Exception? cycleError = null;
                overlay.Shown += (_, _) => { timings.Add(clock.Elapsed.TotalMilliseconds); timer.Start(); };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    try
                    {
                        if (cycle is 0 or 99)
                        {
                            var picker = (ShapePicker)typeof(SelectionOverlay).GetField("shapePicker", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(overlay)!;
                            picker.OpenMenuAt(overlay, new Point(picker.Left, picker.Bottom + 6));
                            Application.DoEvents(); DwmFlush();
                            using var shot = CaptureService.FreezeDesktop(bounds);
                            shot.Save(Path.Combine(root, "actual-overlay-popup-" + cycle + ".png"), ImageFormat.Png);
                            picker.Popup.Close();
                        }
                    }
                    catch (Exception error) { cycleError = error; }
                    finally { OverlayEvent(overlay, "OnKeyDown", new KeyEventArgs(Keys.Escape)); }
                };
                Assert(overlay.ShowDialog() == DialogResult.Cancel, "Escape did not cancel overlay cycle " + i);
                if (cycleError != null) throw new Exception("Overlay evidence failed at cycle " + i, cycleError);
            }
            if (i is 9 or 49 or 99)
            {
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                using var process = System.Diagnostics.Process.GetCurrentProcess(); process.Refresh();
                uint gdi = GetGuiResources(process.Handle, 0), user = GetGuiResources(process.Handle, 1);
                // Windows Forms font/menu caches had not plateaued at cycle 10 in the initial run.
                if (i == 49) { warmGdi = gdi; warmUser = user; }
                if (i == 99) { finalGdi = gdi; finalUser = user; }
                samples.Add(new { Cycle = i + 1, GdiObjects = gdi, UserObjects = user, process.HandleCount, process.PrivateMemorySize64 });
            }
        }
        timings.Sort();
        File.WriteAllText(Path.Combine(root, "overlay-baseline.json"), JsonSerializer.Serialize(new {
            Cycles = 100, DeviceDpi = deviceDpi,
            ShownMedianMs = timings[50], ShownP95Ms = timings[94], Samples = samples,
            GdiGrowthAfterWarmup = (long)finalGdi - warmGdi, UserGrowthAfterWarmup = (long)finalUser - warmUser,
            Scope = "Production overlay shown modally over a synthetic full desktop; Escape dispatched through its key handler. Does not test WM_HOTKEY latency, clipboard contention, mixed DPI, or manual pointer smoothness."
        }, new JsonSerializerOptions { WriteIndented = true }));
        Assert(finalGdi <= warmGdi + 2 && finalUser <= warmUser + 2, "Overlay GUI resources grew after warmup; inspect evidence");
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] private static extern int DwmFlush();
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern uint GetGuiResources(IntPtr process, uint flags);
}

