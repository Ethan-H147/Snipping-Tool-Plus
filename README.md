# Snipping Tool+

Capture a whole conversation in one image, copy a sentence from a screenshot, or pick a color straight from your screen. Snipping Tool+ runs in the Windows system tray and opens with a keyboard shortcut.

**[Get started on Windows](#get-started-on-windows)**

![Snipping Tool+ sampling the edge of a sunset illustration. The magnifier shows the selected pixel, named Coral, with the HEX value #FF7F50.](docs/images/color-picker.png)

## Capture a pane or a whole page

- **Click a section.** Hover over a sidebar, toolbar, or document to preview its boundaries. Click the panes you want and press **Enter** to copy the rectangle that contains them.
- **Scroll this section.** Click inside a long chat or article. The app scrolls down from your current position and stitches the content into one image, with a fixed header or footer shown once. Choose **Finish** when you have enough.
- **Draw your own snip.** Drag a rectangle, capture a window or the full screen, or trace a free-form shape. A free-form PNG keeps the area outside your outline transparent.

## Copy what’s inside the image

**Text.** Draw a box around a passage, then drag across the words you want and press **Ctrl + C**. The text stays selectable right where you found it. English, Simplified Chinese, and Traditional Chinese recognition runs on your PC, using a supported GPU or the CPU.

**Color.** Hover to magnify a pixel and see its nearest named color. Click to copy its **HEX**, **RGB**, or **HSL** value. On HDR displays, the picker samples the same sRGB image the app saves to PNG.

## Get started on Windows

Use 64-bit Windows 10 version 2004 or later, including Windows 11. To build the app, install the Windows x64 SDK from [Microsoft’s .NET 10 download page](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

1. [Download the source ZIP](https://github.com/Ethan-H147/Snipping-Tool-Plus/archive/refs/heads/main.zip) and extract it.
2. Open PowerShell in the extracted folder containing this README and run these two commands.

   ```powershell
   dotnet publish .\SnippingToolPlus-investigation\SnippingToolPlus\SnippingToolPlus.csproj -c Release --self-contained false -o .\portable
   & '.\portable\Snipping Tool+.exe'
   ```

3. Press **Ctrl + Alt + S** to copy your first snip, or **Ctrl + Alt + D** to save a PNG and copy it. To change either shortcut or the save folder, open **Settings** from the tray icon.

<details>
<summary>Technical details and credits</summary>

Text recognition uses **PaddleOCR PP-OCRv6 Medium** with Vulkan acceleration on supported GPUs. If you move the published app, keep the contents of the `portable` folder together. The destination PC needs the .NET 10 Desktop Runtime for x64.

[Third-party notices](SnippingToolPlus-investigation/SnippingToolPlus/THIRD-PARTY-NOTICES.txt) · [Capture diagnostics](SnippingToolPlus-investigation/SnippingToolPlus.Diagnostics/README.md)

</details>
