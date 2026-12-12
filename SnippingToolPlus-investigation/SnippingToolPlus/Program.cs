using System.Security.Cryptography;
using System.Text;

namespace SnippingToolPlus;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetDefaultFont(Theme.MakeFont());

        string instanceId = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(AppContext.BaseDirectory.ToUpperInvariant())))[..16];
        // Keep the existing per-folder IPC identity compatible with earlier builds.
        string messageName = "QuietSnip.ShowSettings." + instanceId;
        string instanceName = @"Local\QuietSnip." + instanceId;
        bool quit = args.Contains("--quit");
        // A second launch of the same build should just open Settings. When a portable
        // update replaces the files, the previous process still owns the old artwork.
        using var build = new Mutex(false, instanceName + "." + typeof(Program).Module.ModuleVersionId, out bool newBuild);
        using var mutex = new Mutex(true, instanceName, out bool first);
        if (!first)
        {
            bool restart = !quit && newBuild && !args.Contains("--background") &&
                MessageBox.Show("A different build of Snipping Tool+ is running from this folder. " +
                    "Restart to use v" + typeof(Program).Assembly.GetName().Version!.ToString(3) +
                    "?\n\nUnsaved edits and the last snip in memory will be lost.",
                    "Restart Snipping Tool+?", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            NativeMethods.PostMessage(new IntPtr(0xffff), NativeMethods.RegisterWindowMessage(messageName),
                quit || restart ? new IntPtr(1) : IntPtr.Zero, IntPtr.Zero);
            if (!restart) return;
            try
            {
                if (!mutex.WaitOne(TimeSpan.FromSeconds(5)))
                {
                    MessageBox.Show("Quit the running copy from the tray and open Snipping Tool+ again.", "Snipping Tool+");
                    return;
                }
            }
            catch (AbandonedMutexException) { /* Older builds exit without releasing the mutex. */ }
        }
        if (quit) return;

        try
        {
            var cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Snipping Tool+", "Recents", instanceId);
            using var context = new TrayApplication(messageName, new RecentSnips(cache, TimeProvider.System));
            Application.Run(context);
        }
        catch (Exception exception)
        {
            MessageBox.Show("Snipping Tool+ couldn't start.\n\n" + exception.Message,
                "Snipping Tool+", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { mutex.ReleaseMutex(); }
    }
}

