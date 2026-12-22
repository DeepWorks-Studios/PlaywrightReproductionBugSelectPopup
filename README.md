# Headless WebKit on Windows shows `<select>` popups on the desktop

Minimal reproduction for a Playwright bug report (C#, `Microsoft.Playwright` only).

With `Headless = true`, opening a `<select>` in WebKit on Windows creates a **visible native window** on the
user's desktop (class `WebKit2WebPopupMenuProxyWindowClass`, owned by `Playwright.exe`). It stays visible
while the select is open, so option lists flash up on the screen of whoever is using the machine.

## Run (Windows, .NET 9 SDK or newer)

```
dotnet build
pwsh bin/Debug/net9.0/playwright.ps1 install webkit
dotnet run --no-build
```

For each way of opening the select (click, Space, Enter, Alt+ArrowDown) the program launches headless WebKit,
opens the select, waits one second and lists visible top-level windows of that class that belong to a process it
started (Win32 `EnumWindows`, no other dependency).

**Expected:** `PASS` for all 4 cases, exit code 0 (no window appears).

**Actual:** `FAIL` for all 4, exit code 4. You can also see the list flash up on the desktop:

```
FAIL  click: visible desktop window(s): Playwright.exe pid 81576 WebKit2WebPopupMenuProxyWindowClass
FAIL  Space: visible desktop window(s): Playwright.exe pid 56268 WebKit2WebPopupMenuProxyWindowClass
FAIL  Enter: visible desktop window(s): Playwright.exe pid 96948 WebKit2WebPopupMenuProxyWindowClass
FAIL  Alt+ArrowDown: visible desktop window(s): Playwright.exe pid 79724 WebKit2WebPopupMenuProxyWindowClass
Microsoft.Playwright 1.66.1.0, 4 of 4 cases showed a window.
```

Not affected: `Locator.SelectOptionAsync()`, `ArrowDown`, `F4`, `DispatchEventAsync("click")`.

Environment: Windows 11 Pro (x64) 10.0.26300, .NET 9, `Microsoft.Playwright` 1.66.1 (WebKit 27.2, build 2413).
Also seen with Playwright 1.66.0 (WebKit build 2405) and 1.65 (WebKit build 2388).
