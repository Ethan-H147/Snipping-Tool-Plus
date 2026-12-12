# Snipping Tool+

Capture a whole conversation in one image, copy a sentence from a screenshot, or pick a color straight from your screen. Snipping Tool+ runs in the Windows system tray and opens with a keyboard shortcut.

**[Download the Windows installer](https://github.com/Ethan-H147/Snipping-Tool-Plus/releases/latest/download/Snipping-Tool-Plus-Setup-win-x64.exe)**

[Portable ZIP](https://github.com/Ethan-H147/Snipping-Tool-Plus/releases/latest/download/Snipping-Tool-Plus-win-x64.zip)

[Release notes](https://github.com/Ethan-H147/Snipping-Tool-Plus/releases/latest)

## Capture a pane or a whole page

- **Click a section.** Hover over a sidebar, toolbar, or document to preview its boundaries. Click the panes you want and press **Enter** to copy the rectangle that contains them.
- **Scroll this section.** Click inside a long chat or article. The app scrolls down from your current position and stitches the content into one image, with a fixed header or footer shown once. Choose **Finish** when you have enough.
- **Fullscreen shortcut.** In **Settings → Shortcuts**, enable **Fullscreen snip** and record a key combination. It captures the monitor under your pointer. Enable the two-second thumbnail and click it to crop, draw, add arrows, outline rectangles, highlight, type labels, or blur an area. The color dot opens color and thickness options. Use **Ctrl + Z** to undo and **Ctrl + Y** to redo. Press **Enter** to place a label. The checkmark copies the edited snip and leaves any saved original PNG intact.
- **Draw your own snip.** Drag a rectangle, capture a window or the full screen, or trace a free-form shape. A free-form PNG keeps the area outside your outline transparent.

## Pin to screen

Click the fullscreen thumbnail, crop or annotate the snip, then select **Pin to screen**. The snip stays above other windows without changing the clipboard. Drag it to move it or scroll over it to resize it. Click the **×** to dismiss it. You have one second to select **Undo** and restore the snip in place.

## Recents

Open **Recents** from the tray menu or Settings. Click a thumbnail to copy the full image. Search by time, dimensions, capture type, or text inside screenshots. Text recognition runs locally when you search.

By default, the app keeps local PNG copies for 24 hours, including clipboard-only snips and both the original and confirmed edits of fullscreen snips. It checks for expired files while running and at startup. Text extraction, scans and color picks stay out of Recents.

Right-click a thumbnail to remove it, or choose **Clear all**. Your saved screenshots stay in their folders. Uncheck **Keep snips on this PC for 24 hours** and save settings to stop adding new entries.

## Copy what's inside the image

**Text.** Draw a box around a passage, then drag across the words you want and press **Ctrl + C**. The text stays selectable right where you found it. English, Simplified Chinese, and Traditional Chinese recognition runs on your PC, using a supported GPU or the CPU.

**Scan.** Choose **Scan** and drag around one QR code or barcode. Choose **Open in browser** for a web link, or **Copy** to copy the decoded text. Scanning runs offline.

**Color.** Hover to magnify a pixel and see its nearest named color. Click to copy its **HEX**, **RGB**, or **HSL** value. On HDR displays, the picker samples the same sRGB image the app saves to PNG.

## Get started on Windows

1. Download and run **Snipping-Tool-Plus-Setup-win-x64.exe**. Setup installs the app for your Windows account and adds a Start menu shortcut. The .NET runtime and offline OCR models are included.
2. On first install, choose whether to start Snipping Tool+ when you sign in. Select **Launch Snipping Tool+** on the last screen, or open it from Start later.
3. Press **Ctrl + Alt + S** to copy a snip, or **Ctrl + Alt + D** to save a PNG and copy it. Open **Settings** from the tray icon to change the shortcuts or save folder.

To upgrade an installed copy, run the newer installer. Your settings and saved regions carry over. To remove it, open **Installed apps** in Windows Settings and uninstall **Snipping Tool+**.

Prefer the portable version? Extract the ZIP into a writable folder and open **Snipping Tool+.exe**. If you switch from the ZIP to the installer, quit the portable copy from the tray first so the installed app can register its shortcuts.

Requires 64-bit Windows 10 version 2004 or later, including Windows 11.

<details>
<summary>Build from source</summary>

Install the [Windows x64 .NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). From the repository root, run these commands in PowerShell.

```powershell
dotnet publish .\SnippingToolPlus-investigation\SnippingToolPlus\SnippingToolPlus.csproj -c Release -r win-x64 --self-contained true -o .\portable
& '.\portable\Snipping Tool+.exe'
```

</details>

<details>
<summary>Technical details and credits</summary>

Text recognition uses **PaddleOCR PP-OCRv6 Medium** with Vulkan acceleration on supported GPUs.

[Third-party notices](SnippingToolPlus-investigation/SnippingToolPlus/THIRD-PARTY-NOTICES.txt)

[Capture diagnostics](SnippingToolPlus-investigation/SnippingToolPlus.Diagnostics/README.md)

</details>
