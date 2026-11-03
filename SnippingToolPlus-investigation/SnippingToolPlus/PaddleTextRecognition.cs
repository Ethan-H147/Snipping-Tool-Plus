using System.Collections.Concurrent;
using System.Drawing.Imaging;
using System.Text.RegularExpressions;
using OpenCvSharp;
using Sdcb.PaddleInference;
using Sdcb.PaddleOCR;
using Sdcb.PaddleOCR.Models.Local;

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
                        engine ??= new PaddleOcrAll(LocalFullModels.ChineseV5,
                            PaddleDevice.Mkldnn(cacheCapacity: 2, cpuMathThreadCount: Math.Clamp(Environment.ProcessorCount / 2, 1, 8)))
                        {
                            AllowRotateDetection = false,
                            Enable180Classification = false
                        };
                        engine.Detector.MaxSize = 2048;
                        using var flat = new Bitmap(work.Image.Width, work.Image.Height, PixelFormat.Format24bppRgb);
                        using (var graphics = Graphics.FromImage(flat))
                        {
                            graphics.Clear(Color.White);
                            graphics.DrawImage(work.Image, new Rectangle(System.Drawing.Point.Empty, flat.Size),
                                new Rectangle(System.Drawing.Point.Empty, work.Image.Size), GraphicsUnit.Pixel);
                        }
                        using var png = new MemoryStream();
                        flat.Save(png, ImageFormat.Png);
                        using var source = Cv2.ImDecode(png.ToArray(), ImreadModes.Color);
                        var recognized = engine.Run(source);
                        work.Cancellation.ThrowIfCancellationRequested();
                        var result = Convert(recognized, work.Image.Size);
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

    [GeneratedRegex(@"[\p{IsCJKUnifiedIdeographs}\p{IsCJKUnifiedIdeographsExtensionA}]|[^\s\p{IsCJKUnifiedIdeographs}\p{IsCJKUnifiedIdeographsExtensionA}]+")]
    private static partial Regex Tokens();

    internal static TextRecognitionResult Convert(PaddleOcrResult result, System.Drawing.Size image)
    {
        var words = new List<RecognizedWord>();
        using var measureImage = new Bitmap(1, 1);
        using var graphics = Graphics.FromImage(measureImage);
        using var font = new Font("Segoe UI", 16, GraphicsUnit.Pixel);
        var regions = result.Regions.Where(region => region.Score >= .4f && !string.IsNullOrWhiteSpace(region.Text))
            .Select(region =>
            {
                var rect = region.Rect.BoundingRect();
                return (Text: region.Text.Trim(), Bounds: RectangleF.Intersect(
                    new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), new RectangleF(0, 0, image.Width, image.Height)));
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
        return new TextRecognitionResult("", words, "PaddleOCR PP-OCRv5 · 中文 / English").Format();
    }
}
