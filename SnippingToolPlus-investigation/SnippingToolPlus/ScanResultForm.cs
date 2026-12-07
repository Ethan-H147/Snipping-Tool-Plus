using ZXing;

namespace SnippingToolPlus;

internal sealed class ScanResultForm : Form
{
    internal ScanResultForm(Result code)
    {
        Text = "Scan result";
        Font = Theme.MakeFont();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(424, 218);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ShowInTaskbar = false;
        TopMost = true;
        MaximizeBox = MinimizeBox = false;

        var heading = new Label
        {
            Text = code.BarcodeFormat == BarcodeFormat.QR_CODE ? "QR code" : code.BarcodeFormat.ToString().Replace('_', ' '),
            Bounds = new Rectangle(18, 14, 388, 26), Font = Theme.MakeFont(13, true)
        };
        var content = new TextBox
        {
            AccessibleName = "Decoded contents", Text = code.Text, ReadOnly = true, Multiline = true,
            WordWrap = true, ScrollBars = ScrollBars.Vertical, Bounds = new Rectangle(18, 48, 388, 107)
        };
        var close = new ActionButton { Text = "Close", Bounds = new Rectangle(210, 171, 92, 34), DialogResult = DialogResult.Cancel };
        var copy = new ActionButton { Text = "Copy", AccessibleName = "Copy decoded contents", Primary = true, Bounds = new Rectangle(310, 171, 96, 34) };
        copy.Click += (_, _) =>
        {
            try
            {
                Clipboard.SetDataObject(code.Text, true, 5, 60);
                DialogResult = DialogResult.OK;
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                MessageBox.Show(this, "The clipboard is busy. Try copying again.", Text);
            }
        };
        Controls.AddRange([heading, content, close, copy]);
        if (CodeScanner.WebLink(code.Text) is Uri link)
        {
            var open = new ActionButton { Text = "Open in browser", Bounds = new Rectangle(18, 171, 164, 34) };
            open.Click += (_, _) =>
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(link.AbsoluteUri) { UseShellExecute = true })?.Dispose();
                    DialogResult = DialogResult.OK;
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    MessageBox.Show(this, "Windows couldn’t open the link. You can copy it instead.", Text);
                }
            };
            Controls.Add(open);
        }
        AcceptButton = copy;
        CancelButton = close;
        Shown += (_, _) => { Theme.Apply(this); copy.Focus(); };
    }
}
