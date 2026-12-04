using System.Collections.Concurrent;
using System.Drawing.Imaging;
using System.Text.RegularExpressions;
using Sdcb.SimdPaddleOCR;
using Sdcb.SimdPaddleOCR.Models.ChineseV6Medium;

namespace SnippingToolPlus;

internal static partial class PaddleTextRecognition
{
    private sealed record Work(Bitmap Image, CancellationToken Cancellation, TaskCompletionSource<TextRecognitionResult> Completion);
    private static readonly BlockingCollection<Work> Queue = new();

    static PaddleTextRecognition()
    {
        var worker = new Thread(Run) { IsBackground = true, Name = "Offline PaddleOCR" };
        worker.Start();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Queue.CompleteAdding();
    }

    internal static async Task<TextRecognitionResult> RecognizeAsync(Bitmap image, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        var completion = new TaskCompletionSource<TextRecognitionResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var snapshot = (Bitmap)image.Clone();
        try { Queue.Add(new(snapshot, cancellation, completion)); }
        catch { snapshot.Dispose(); throw; }
        using var registration = cancellation.Register(() => completion.TrySetCanceled(cancellation));
        return await completion.Task.ConfigureAwait(false);
    }

    private static void Run()
    {
        PaddleOcrAll? engine = null;
        try
        {
            foreach (var work in Queue.GetConsumingEnumerable())
            {
                using (work.Image)
                {
                    if (work.Cancellation.IsCancellationRequested)
                    { work.Completion.TrySetCanceled(work.Cancellation); continue; }
                    try
                    {
                        engine ??= PaddleOcrAll.LoadAsync(ChineseV6MediumModels.Default, new PaddleOcrOptions
                        {
                            Detector = new() { Backend = OcrBackend.Auto, LimitSideLength = 2048 },
                            Recognizer = new() { Backend = OcrBackend.Auto },
                            Classifier = new() { Backend = OcrBackend.Auto }
                        }).GetAwaiter().GetResult();
                        work.Cancellation.ThrowIfCancellationRequested();
                        var recognized = ReadImage(engine, work.Image);
                        work.Cancellation.ThrowIfCancellationRequested();
                        var result = Convert(recognized.Lines, work.Image.Size);
                        work.Completion.TrySetResult(result);
                    }
                    catch (OperationCanceledException) { work.Completion.TrySetCanceled(work.Cancellation); }
                    catch (Exception error)
                    {
                        work.Completion.TrySetException(new InvalidOperationException(
                            "Offline PaddleOCR could not recognize this image. " + error.Message, error));
                    }
                }
            }
        }
        finally { engine?.Dispose(); }
    }

    private static unsafe PaddleOcrResult ReadImage(PaddleOcrAll engine, Bitmap image)
    {
        using var flat = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb);
        var bounds = new Rectangle(Point.Empty, image.Size);
        using (var graphics = Graphics.FromImage(flat))
        {
            graphics.Clear(Color.White);
            graphics.DrawImage(image, bounds, bounds, GraphicsUnit.Pixel);
        }
        var data = flat.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var pixels = new ReadOnlySpan<byte>((void*)data.Scan0, checked(data.Stride * flat.Height));
            return engine.Run(pixels, flat.Width, flat.Height, data.Stride, ImagePixelFormat.Bgra32);
        }
        finally { flat.UnlockBits(data); }
    }

    [GeneratedRegex(@"[\p{IsCJKUnifiedIdeographs}\p{IsCJKUnifiedIdeographsExtensionA}]|[^\s\p{IsCJKUnifiedIdeographs}\p{IsCJKUnifiedIdeographsExtensionA}]+")]
    private static partial Regex Tokens();

    internal static TextRecognitionResult Convert(IEnumerable<PaddleOcrLine> lines, Size image)
    {
        var words = new List<RecognizedWord>();
        using var measureImage = new Bitmap(1, 1);
        using var graphics = Graphics.FromImage(measureImage);
        using var font = new Font("Segoe UI", 16, GraphicsUnit.Pixel);
        var regions = lines.Where(region => region.RecognitionScore >= .4f && !string.IsNullOrWhiteSpace(region.Text))
            .Select(region =>
            {
                var box = region.Box;
                var rect = RectangleF.FromLTRB(
                    Math.Min(Math.Min(box.X1, box.X2), Math.Min(box.X3, box.X4)),
                    Math.Min(Math.Min(box.Y1, box.Y2), Math.Min(box.Y3, box.Y4)),
                    Math.Max(Math.Max(box.X1, box.X2), Math.Max(box.X3, box.X4)),
                    Math.Max(Math.Max(box.Y1, box.Y2), Math.Max(box.Y3, box.Y4)));
                return (Text: region.Text.Trim(), Bounds: RectangleF.Intersect(rect, new RectangleF(Point.Empty, image)));
            }).Where(region => region.Bounds.Width > 0 && region.Bounds.Height > 0)
            .OrderBy(region => region.Bounds.Top + region.Bounds.Height / 2).ThenBy(region => region.Bounds.Left).ToArray();
        var rows = new List<List<(string Text, RectangleF Bounds)>>();
        foreach (var region in regions)
        {
            var row = rows.LastOrDefault(candidate => candidate.Any(other =>
                Math.Abs(other.Bounds.Top + other.Bounds.Height / 2 - region.Bounds.Top - region.Bounds.Height / 2)
                    <= Math.Max(4, Math.Min(other.Bounds.Height, region.Bounds.Height) * .55f)
                && (region.Bounds.Left >= other.Bounds.Right || other.Bounds.Left >= region.Bounds.Right)
                && Math.Max(region.Bounds.Left - other.Bounds.Right, other.Bounds.Left - region.Bounds.Right)
                    <= Math.Max(other.Bounds.Height, region.Bounds.Height) * 2));
            if (row == null) rows.Add([region]);
            else row.Add(region);
        }
        rows = rows.OrderBy(row => row.Min(region => region.Bounds.Top)).ToList();
        for (int line = 0; line < rows.Count; line++)
        foreach (var region in rows[line].OrderBy(region => region.Bounds.Left))
        {
            var bounds = region.Bounds;
            string text = region.Text;
            // Paddle supplies line geometry. Font advances estimate selectable word spans;
            // the complete line box always retains the detector's original pixel bounds.
            float Advance(string value) => value.Length == 0 ? 0 : graphics.MeasureString(value, font,
                int.MaxValue, StringFormat.GenericTypographic).Width;
            float total = Math.Max(1, Advance(text));
            int cursor = 0;
            foreach (Match token in Tokens().Matches(text))
            {
                float left = Math.Clamp(Advance(text[..token.Index]) / total, 0, 1);
                float right = Math.Clamp(Advance(text[..(token.Index + token.Length)]) / total, left, 1);
                words.Add(new(token.Value,
                    new RectangleF(bounds.X + left * bounds.Width, bounds.Y,
                        Math.Max(.5f, (right - left) * bounds.Width), bounds.Height),
                    line, cursor == 0 && token.Index == 0 && words.Count > 0 && words[^1].Line == line
                        ? " " : text[cursor..token.Index]));
                cursor = token.Index + token.Length;
            }
        }
        return new TextRecognitionResult("", words, "PaddleOCR PP-OCRv6 Medium · 中文 / English").Format();
    }
}
