# Title

[Bug]: Headless WebKit on Windows shows the native `<select>` popup on the desktop

# Version

1.66.1

# Steps to reproduce

Windows only.

1. Clone https://github.com/DeepWorks-Studios/PlaywrightReproductionBugSelectPopup
2. `dotnet build`
3. `pwsh bin/Debug/net9.0/playwright.ps1 install webkit`
4. `dotnet run --no-build`
5. Four cases print `FAIL`, and a small option list flashes up near the top left of the desktop for each one.

The core of the repro:

```csharp
await using var browser = await playwright.Webkit.LaunchAsync(new() { Headless = true });
var page = await browser.NewPageAsync();
await page.SetContentAsync("<select id=\"s\"><option>a</option><option>b</option><option>c</option></select>");
await page.ClickAsync("#s");
await Task.Delay(1000); // the option list is now visible on the desktop
```

The program opens the select by click, Space, Enter and Alt+ArrowDown. After each one it uses Win32 `EnumWindows` / `IsWindowVisible` to list visible popup windows owned by the browser it launched. The exit code is the number of cases that showed a window.

# Expected behavior

With `Headless = true`, no window appears on the desktop. The program prints `PASS` for all 4 cases and exits with 0.

# Actual behavior

WebKit opens a visible native popup window (class `WebKit2WebPopupMenuProxyWindowClass`, owned by `Playwright.exe`) on the user's desktop. It stays there while the select is open.

```
FAIL  click: visible desktop window(s): Playwright.exe pid 114452 WebKit2WebPopupMenuProxyWindowClass
FAIL  Space: visible desktop window(s): Playwright.exe pid 71196 WebKit2WebPopupMenuProxyWindowClass
FAIL  Enter: visible desktop window(s): Playwright.exe pid 47172 WebKit2WebPopupMenuProxyWindowClass
FAIL  Alt+ArrowDown: visible desktop window(s): Playwright.exe pid 94424 WebKit2WebPopupMenuProxyWindowClass
Microsoft.Playwright 1.66.1.0, 4 of 4 cases showed a window.
```

# Additional context

- Reproduces with 1.66.1 (WebKit 27.2, build 2413) and 1.66.0 (build 2405). Also seen with 1.65 (build 2388).
- No window appears with `Locator.SelectOptionAsync()`, `ArrowDown`, `F4` or `DispatchEventAsync("click")`.
- Possible cause: in upstream WebKit, `WebPopupMenuProxyWin::showPopupMenu` (`Source/WebKit/UIProcess/win/WebPopupMenuProxyWin.cpp`) creates a `WS_POPUP` window and shows it with `AnimateWindow` or `ShowWindow`, and I see no headless check in that file. I have not checked Playwright's WebKit patches.
- Impact: UI tests that open a `<select>` make option lists flash up on the screen of whoever is using the machine.

# Environment

- Operating System: Windows 11 Pro 10.0.26300
- CPU: x64 (AMD Ryzen Threadripper PRO 5975WX)
- Browser: WebKit
- .NET Version (TFM): net9.0
- Other info: headless mode
