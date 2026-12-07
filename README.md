# Snipping Tool+

Capture a whole conversation in one image, copy a sentence from a screenshot, or pick a color straight from your screen. Snipping Tool+ runs in the Windows system tray and opens with a keyboard shortcut.

**[Download for Windows x64](https://github.com/Ethan-H147/Snipping-Tool-Plus/releases/latest/download/Snipping-Tool-Plus-win-x64.zip)** · [Release notes](https://github.com/Ethan-H147/Snipping-Tool-Plus/releases/latest)

![Snipping Tool+ sampling the edge of a sunset illustration. The magnifier shows the selected pixel, named Coral, with the HEX value #FF7F50.](docs/images/color-picker.png)

## Capture a pane or a whole page

- **Click a section.** Hover over a sidebar, toolbar, or document to preview its boundaries. Click the panes you want and press **Enter** to copy the rectangle that contains them.
- **Scroll this section.** Click inside a long chat or article. The app scrolls down from your current position and stitches the content into one image, with a fixed header or footer shown once. Choose **Finish** when you have enough.
- **Draw your own snip.** Drag a rectangle, capture a window or the full screen, or trace a free-form shape. A free-form PNG keeps the area outside your outline transparent.

## Copy what’s inside the image

**Text.** Draw a box around a passage, then drag across the words you want and press **Ctrl + C**. The text stays selectable right where you found it. English, Simplified Chinese, and Traditional Chinese recognition runs on your PC, using a supported GPU or the CPU.

**Color.** Hover to magnify a pixel and see its nearest named color. Click to copy its **HEX**, **RGB**, or **HSL** value. On HDR displays, the picker samples the same sRGB image the app saves to PNG.

## Get started on Windows

1. Download the **Windows x64 ZIP** above. It includes the .NET desktop runtime and the offline text recognition models.
2. Extract the entire ZIP to a folder you can write to, then double-click **Snipping Tool+.exe**. Keep the other files beside it.
3. Press **Ctrl + Alt + S** to copy a snip, or **Ctrl + Alt + D** to save a PNG and copy it. Open **Settings** from the tray icon to change the shortcuts or save folder.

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

[Third-party notices](SnippingToolPlus-investigation/SnippingToolPlus/THIRD-PARTY-NOTICES.txt) · [Capture diagnostics](SnippingToolPlus-investigation/SnippingToolPlus.Diagnostics/README.md)

</details>
