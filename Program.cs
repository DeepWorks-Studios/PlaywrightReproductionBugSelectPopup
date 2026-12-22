// Headless WebKit on Windows: opening a <select> shows a visible native popup window on the desktop.
//
// For each way of opening a <select>, this launches headless WebKit, opens the select, waits one second
// and then lists visible top-level windows of class WebKit2WebPopupMenuProxyWindowClass that belong to a
// process started by this program. Expected: none. Exit code = number of cases that showed a window.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Playwright;

if (!OperatingSystem.IsWindows())
{
    Console.WriteLine("Windows only.");
    return 0;
}

const string Html = "<select id=\"s\"><option>a</option><option>b</option><option>c</option></select>";

var cases = new (string Name, Func<IPage, Task> Open)[]
{
    ("click", page => page.ClickAsync("#s")),
    ("Space", async page => { await page.FocusAsync("#s"); await page.Keyboard.PressAsync("Space"); }),
    ("Enter", async page => { await page.FocusAsync("#s"); await page.Keyboard.PressAsync("Enter"); }),
    ("Alt+ArrowDown", async page => { await page.FocusAsync("#s"); await page.Keyboard.PressAsync("Alt+ArrowDown"); }),
};

using var playwright = await Playwright.CreateAsync();
int failed = 0;

foreach (var (name, open) in cases)
{
    await using var browser = await playwright.Webkit.LaunchAsync(new() { Headless = true });
    var page = await browser.NewPageAsync();
    await page.SetContentAsync(Html);
    await open(page);
    await Task.Delay(1000);

    var popups = Windows.VisiblePopupsOfDescendants(Environment.ProcessId);
    if (popups.Count == 0)
    {
        Console.WriteLine($"PASS  {name}: no desktop window");
    }
    else
    {
        failed++;
        Console.WriteLine($"FAIL  {name}: visible desktop window(s): {string.Join(", ", popups)}");
    }
}

Console.WriteLine($"Microsoft.Playwright {typeof(IPage).Assembly.GetName().Version}, {failed} of {cases.Length} cases showed a window.");
return failed;

static class Windows
{
    const string PopupClass = "WebKit2WebPopupMenuProxyWindowClass";

    // "pid ClassName" for every visible popup window owned by a descendant process of rootPid.
    public static List<string> VisiblePopupsOfDescendants(int rootPid)
    {
        var descendants = Descendants(rootPid);
        var result = new List<string>();
        EnumWindows((hwnd, _) =>
        {
            GetWindowThreadProcessId(hwnd, out uint pid);
            if (IsWindowVisible(hwnd) && descendants.Contains((int)pid))
            {
                var cls = new StringBuilder(256);
                GetClassName(hwnd, cls, cls.Capacity);
                if (cls.ToString() == PopupClass)
                {
                    result.Add($"{Process.GetProcessById((int)pid).ProcessName}.exe pid {pid} {cls}");
                }
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }

    static HashSet<int> Descendants(int rootPid)
    {
        var parentOf = new Dictionary<int, int>();
        IntPtr snap = CreateToolhelp32Snapshot(0x2 /* TH32CS_SNAPPROCESS */, 0);
        try
        {
            var e = new PROCESSENTRY32 { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>() };
            for (bool ok = Process32First(snap, ref e); ok; ok = Process32Next(snap, ref e))
            {
                parentOf[(int)e.th32ProcessID] = (int)e.th32ParentProcessID;
            }
        }
        finally
        {
            CloseHandle(snap);
        }

        var result = new HashSet<int>();
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (var (pid, parent) in parentOf)
            {
                if ((parent == rootPid || result.Contains(parent)) && pid != rootPid && result.Add(pid))
                {
                    grew = true;
                }
            }
        }
        return result;
    }

    delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, StringBuilder name, int max);
    [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32First(IntPtr snap, ref PROCESSENTRY32 e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32Next(IntPtr snap, ref PROCESSENTRY32 e);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PROCESSENTRY32
    {
        public uint dwSize, cntUsage, th32ProcessID;
        public IntPtr th32DefaultHeapID;
        public uint th32ModuleID, cntThreads, th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile;
    }
}
