# Snipping Tool+

A Windows screen capture app with configurable global shortcuts, rectangle and freeform selections, full-screen capture, PNG saving, and clipboard copying.

The app and executable are named **Snipping Tool+**. Source projects use `SnippingToolPlus` as their code identifier.

## Build and run

Requires x64 Windows 10 version 2004 or later and the .NET 10 SDK with Windows Desktop support. The published app requires the .NET 10 Desktop Runtime. Keep the bundled OCR models and runtime DLLs beside the executable.

```powershell
dotnet build .\SnippingToolPlus-investigation\SnippingToolPlus\SnippingToolPlus.csproj -c Release
dotnet run --project .\SnippingToolPlus-investigation\SnippingToolPlus\SnippingToolPlus.csproj -c Release
```

Default shortcuts:

- **Ctrl + Alt + S**: select and copy a snip.
- **Ctrl + Alt + D**: select, save, and copy a snip.

Use the tray menu to open settings and configure shortcuts, capture options, and save folders.

The local runnable app lives directly in this project's main folder as `Snipping Tool+.exe`, alongside its runtime files, `settings.json`, and `regions.json`. To rebuild it there:

```powershell
dotnet publish .\SnippingToolPlus-investigation\SnippingToolPlus\SnippingToolPlus.csproj -c Release --self-contained false -o .
```

To update an existing QuietSnip installation, close the old app and place the new build in the same folder, keeping `settings.json` and `regions.json`. Existing shortcuts, save folders, and saved regions are retained. If startup was enabled, save settings once in the new app to update the Windows startup entry. New installations save screenshots to `Pictures\Snipping Tool+` by default.

## Window and scrolling capture

Start a snip using Copy or Save + copy and open the capture mode menu.

- Choose **Section**, click each pane you want to include, then press **Enter** or click the checkmark beside the selector. Click a selected pane again to remove it. The outline shows the smallest rectangle containing your selection, including the screen content between panes. The app detects long horizontal and vertical dividers on the current monitor.
- Choose **Window**, hover to highlight a window, and click it. The app brings it forward and captures its on-screen bounds.
- Choose **Scroll this section**, hover to preview a detected pane, and click inside its scrolling content. Capture starts at the current position and stitches the pane as it scrolls. Fixed headers and footers inside the selected area appear once, at the top and bottom of the image.
- Choose **Scrolling capture** and drag a rectangle around the content that moves. Leave fixed headers and sidebars outside the rectangle. Starting at the current position, the app scrolls down and stitches overlapping screen pixels into one image. Capture stops at the bottom. Choose **Finish** to keep the image so far or **Cancel** to discard it. This works the same way in Chrome and other apps.

## Color picker

Open a snip and choose **Color**, or choose **Pick a screen color** from the tray. Hover over a pixel to see its magnified surroundings, swatch, nearest named color, and value. Choose **HEX**, **RGB**, or **HSL**, then click to copy. Scroll or press Ctrl and plus/minus to zoom. Arrow keys move one pixel, Tab cycles formats, Enter copies, and Escape cancels.

The picker and PNG use the same 8-bit sRGB image. On HDR monitors the app captures linear scRGB pixels and converts them using that monitor’s Windows SDR white level. Values outside the SDR channel range clip at black or white. The picker marks the closest named swatch with ≈ when the RGB values differ.

## Text recognition

Start your normal snip, click **Text** in the capture toolbar, and select a region. The selected box stays exactly where you drew it on the frozen screen. Each recognized line has one subtle highlight inside the box; drag across words to select text, or press Ctrl+A to select everything. Ctrl+C copies the selected words, or all recognized text if nothing is selected.

A compact floating toolbar provides **Back**, **Copy all text**, **More**, and **Close**. Back starts a fresh region selection; Close or Escape dismisses OCR. Drag the box edges or corners to resize the region and recognize it again. Resizing cancels stale recognition work so older results cannot overwrite the new selection.

The More menu contains **Copy selected**, **Select all**, **Remove line breaks**, and **Open in app**. The larger editable text window opens only when you choose Open in app or explicitly use **Text actions for last snip** from the tray. The normal app window is never the default result of a text capture. Optional shortcuts for fresh text capture and last-snip text actions are available under Settings → Shortcuts.

Text recognition runs locally with **PaddleOCR PP-OCRv6 Medium**. Snipping Tool+ uses Vulkan on supported Windows GPUs and automatically uses the CPU when GPU acceleration is unavailable. The bundled multilingual model reads English, Simplified Chinese, and Traditional Chinese. Screenshots stay on the PC. Text mode changes the clipboard only when you choose a copy action. [SimdPaddleOCR](https://github.com/sdcb/SimdPaddleOCR)

The models load on the first text capture and stay on one background worker for subsequent captures. Closing or resizing the overlay cancels the pending UI result; an already running recognition pass finishes before the next request. Line boundaries come from the detector. Word spans inside each line are estimated from font advances, so partial-word selection is less precise than line selection. Chinese characters remain selectable without inserted word spaces. Recognition can still omit punctuation or confuse character variants.

The older Windows backend and its character-specific corrections remain available to the diagnostic comparison harness; they are not applied to PaddleOCR results. Use the comparison command below to assess both engines on the same screenshot.

## Freeform captures

Freeform PNG files retain transparent pixels outside the drawn outline. Image copying supplies PNG and alpha-aware CF_DIBV5 formats, plus a legacy bitmap for compatibility. Applications that accept PNG or DIBV5 can paste the silhouette without an opaque rectangle. Applications that flatten images or choose the legacy bitmap may show a background; use **Copy last as file** or the saved PNG in those applications.

The floating toolbar uses custom vector strokes with round caps, round joins, and rounded copy outlines instead of font glyphs. Line highlights ease in over 160 ms and respect Windows' animation setting. Capture shortcuts and toolbar changes remain immediate.


## Tests and diagnostics

Run the core tests with an isolated output directory:

```powershell
dotnet run --project .\SnippingToolPlus-investigation\SnippingToolPlus.Tests\SnippingToolPlus.Tests.csproj -c Release -- .\test-results\core --investigation-core
dotnet run --project .\SnippingToolPlus-investigation\SnippingToolPlus.Tests\SnippingToolPlus.Tests.csproj -c Release -- .\test-results\rapid-capture --rapid-capture
dotnet run --project .\SnippingToolPlus-investigation\SnippingToolPlus.Tests\SnippingToolPlus.Tests.csproj -c Release -- .\test-results\native-chrome --native-chrome
dotnet run --project .\SnippingToolPlus-investigation\SnippingToolPlus.Tests\SnippingToolPlus.Tests.csproj -c Release -- .\test-results\ocr --ocr-tests
dotnet run --project .\SnippingToolPlus-investigation\SnippingToolPlus.Tests\SnippingToolPlus.Tests.csproj -c Release -- .\test-results\windows-ocr-quality --windows-ocr-quality
dotnet run --project .\SnippingToolPlus-investigation\SnippingToolPlus.Tests\SnippingToolPlus.Tests.csproj -c Release -- .\test-results\ocr-ui --ocr-ui
dotnet run --project .\SnippingToolPlus-investigation\SnippingToolPlus.Tests\SnippingToolPlus.Tests.csproj -c Release -- .\test-results\ocr-overlay --ocr-overlay
dotnet run --project .\SnippingToolPlus-investigation\SnippingToolPlus.Tests\SnippingToolPlus.Tests.csproj -c Release -- .\test-results\paddle-freeform --paddle-and-freeform
dotnet run --project .\SnippingToolPlus-investigation\SnippingToolPlus.Tests\SnippingToolPlus.Tests.csproj -c Release -- .\test-results\comparison --compare-ocr "C:\path\to\screenshot.png"
dotnet build .\SnippingToolPlus-investigation\SnippingToolPlus.Diagnostics\SnippingToolPlus.Diagnostics.csproj -c Release
```

The core test mode checks shortcuts, settings, geometry, PNG output, saved regions, placement, and icons without writing to the clipboard. Other test modes can interact with the desktop and clipboard; review their source before running them.

The rapid capture checks open and cancel overlays to verify that an earlier confirmation popup cannot close the next capture. They leave the clipboard and saved settings unchanged.

See the [diagnostics guide](SnippingToolPlus-investigation/SnippingToolPlus.Diagnostics/README.md) and [investigation notes](SnippingToolPlus-investigation/INVESTIGATION.md) for the capture and HDR investigation.

Generated builds, local screenshots, machine-specific reports, and test output are excluded from version control.

PaddleOCR and SimdPaddleOCR use Apache-2.0. See THIRD-PARTY-NOTICES.txt for sources and license links.
