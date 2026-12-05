using System.Diagnostics;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using Xunit;

namespace CouchGamingBar.UITests;

internal static class DpiAwarenessInitializer
{
    private static readonly IntPtr DpiAwarenessContextPerMonitorAwareV2 = new(-4);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern IntPtr SetThreadDpiAwarenessContext(IntPtr dpiContext);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out Rect pvAttribute, int cbAttribute);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hwnd, out Rect lpRect);

    private const int DwmwaExtendedFrameBounds = 9;

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [ModuleInitializer]
    internal static void Initialize()
    {
        // Enable Per-Monitor V2 DPI awareness before UIA3 or GDI screen capture initializes,
        // so high-DPI displays (125%/150%/200%) report exact physical pixel bounds without cropping.
        try
        {
            SetProcessDpiAwarenessContext(DpiAwarenessContextPerMonitorAwareV2);
        }
        catch
        {
            // Ignore on older OS versions or if testhost already set process DPI awareness.
        }
    }

    internal static void CapturePhysicalWindowToFile(IntPtr hwnd, Rectangle fallback, string path)
    {
        IntPtr prevContext = IntPtr.Zero;
        try
        {
            prevContext = SetThreadDpiAwarenessContext(DpiAwarenessContextPerMonitorAwareV2);
            var bounds = fallback;

            if (hwnd != IntPtr.Zero)
            {
                if (DwmGetWindowAttribute(hwnd, DwmwaExtendedFrameBounds, out var dwmRect, Marshal.SizeOf<Rect>()) == 0
                    && dwmRect.Width > 0 && dwmRect.Height > 0)
                {
                    bounds = new Rectangle(dwmRect.Left, dwmRect.Top, dwmRect.Width, dwmRect.Height);
                }
                else if (GetWindowRect(hwnd, out var winRect) && winRect.Width > 0 && winRect.Height > 0)
                {
                    bounds = new Rectangle(winRect.Left, winRect.Top, winRect.Width, winRect.Height);
                }
            }

            using var capture = Capture.Rectangle(bounds);
            capture.ToFile(path);
        }
        finally
        {
            if (prevContext != IntPtr.Zero)
            {
                try { SetThreadDpiAwarenessContext(prevContext); } catch { }
            }
        }
    }
}

[CollectionDefinition("WidgetUI")]
public sealed class WidgetUiCollection : ICollectionFixture<WidgetAppFixture>
{
}

/// <summary>
/// Launches Couch Gaming Bar in standalone UWP window mode via the <c>couchgamingbar:</c>
/// protocol URI and attaches a UIA3 automation session for automated interaction and visual capture.
/// </summary>
public sealed class WidgetAppFixture : IDisposable
{
    public const string WindowTitle = "Couch Gaming Bar";
    public const string ProtocolUri = "couchgamingbar:";

    public UIA3Automation Automation { get; }
    public Window MainWindow { get; }
    public string ScreenshotDir { get; }

    private readonly bool _keepOpen;

    public WidgetAppFixture()
    {
        Automation = new UIA3Automation();
        ScreenshotDir = ResolveScreenshotDir();
        Directory.CreateDirectory(ScreenshotDir);

        _keepOpen = string.Equals(
            Environment.GetEnvironmentVariable("COUCHGAMINGBAR_UITEST_KEEP_OPEN"),
            "1",
            StringComparison.OrdinalIgnoreCase);

        MainWindow = LaunchOrAttachStandaloneWindow();
        FocusWindow();

        // Wait until the XAML tab navigation header finishes loading.
        var navReady = WaitForElement("NavTabButton_QuickAccess", TimeSpan.FromSeconds(15));
        if (navReady is null)
        {
            throw new InvalidOperationException(
                $"Window '{WindowTitle}' opened, but 'NavTabButton_QuickAccess' did not appear in the UIA tree within 15s.");
        }
    }

    private static string ResolveScreenshotDir()
    {
        var envDir = Environment.GetEnvironmentVariable("COUCHGAMINGBAR_UITEST_SCREENSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(envDir))
        {
            return Path.GetFullPath(envDir);
        }

        // Walk up from bin/<Config>/<TFM> to repository root (where .git or CouchGamingBar.sln exists).
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, ".git")) ||
                File.Exists(Path.Combine(dir.FullName, "CouchGamingBar.sln")))
            {
                return Path.Combine(dir.FullName, "TestResults", "UI");
            }

            dir = dir.Parent;
        }

        return Path.Combine(AppContext.BaseDirectory, "Screenshots");
    }

    private Window LaunchOrAttachStandaloneWindow()
    {
        var existing = TryFindWidgetWindow();
        if (existing is null)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = ProtocolUri,
                UseShellExecute = true
            });
        }

        var result = Retry.WhileNull(
            TryFindWidgetWindow,
            timeout: TimeSpan.FromSeconds(20),
            interval: TimeSpan.FromMilliseconds(250));

        if (!result.Success || result.Result is null)
        {
            var topLevelCount = 0;
            try
            {
                topLevelCount = Automation.GetDesktop().FindAllChildren().Length;
            }
            catch
            {
            }

            if (topLevelCount == 0)
            {
                throw new InvalidOperationException(
                    $"UI Automation detected 0 top-level desktop windows after launching '{ProtocolUri}'. " +
                    "Run the UI tests from an unlocked, interactive Windows desktop session (not a headless/isolated terminal session).");
            }

            throw new InvalidOperationException(
                $"Could not find standalone UWP window '{WindowTitle}' among {topLevelCount} desktop windows after launching '{ProtocolUri}'. " +
                "Make sure CouchGamingBarPackage is installed/registered (run scripts\\Run-UITests.ps1 -Register).");
        }

        return result.Result;
    }

    private Window? TryFindWidgetWindow()
    {
        try
        {
            var desktop = Automation.GetDesktop();
            var candidates = desktop.FindAllChildren(cf => cf.ByControlType(ControlType.Window));

            foreach (var candidate in candidates)
            {
                var window = candidate.AsWindow();
                if (window is null)
                {
                    continue;
                }

                var name = SafeGet(() => window.Properties.Name.ValueOrDefault) ?? "";
                if (!name.Contains(WindowTitle, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Prefer the UWP ApplicationFrameWindow host (avoid matching a terminal/editor window with a similar title).
                var className = SafeGet(() => window.Properties.ClassName.ValueOrDefault);
                if (string.Equals(className, "ApplicationFrameWindow", StringComparison.OrdinalIgnoreCase))
                {
                    return window;
                }

                if (window.FindFirstDescendant(cf => cf.ByAutomationId("NavTabButton_QuickAccess")) is not null)
                {
                    return window;
                }
            }
        }
        catch
        {
            // Transient UIA errors while the UWP frame is initializing.
        }

        return null;
    }

    public void FocusWindow()
    {
        try
        {
            if (MainWindow.Patterns.Window.IsSupported)
            {
                var state = MainWindow.Patterns.Window.Pattern.WindowVisualState.ValueOrDefault;
                if (state == WindowVisualState.Minimized)
                {
                    MainWindow.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Normal);
                }
            }

            MainWindow.Focus();
            Thread.Sleep(250);
        }
        catch
        {
            // Best-effort focus.
        }
    }

    public AutomationElement? FindById(string automationId)
    {
        return MainWindow.FindFirstDescendant(cf => cf.ByAutomationId(automationId));
    }

    public AutomationElement? WaitForElement(string automationId, TimeSpan? timeout = null)
    {
        var result = Retry.WhileNull(
            () =>
            {
                try
                {
                    return FindById(automationId);
                }
                catch
                {
                    return null;
                }
            },
            timeout: timeout ?? TimeSpan.FromSeconds(5),
            interval: TimeSpan.FromMilliseconds(150));

        return result.Result;
    }

    public bool HasLabel(AutomationElement? element, string expectedText)
    {
        if (element is null)
        {
            return false;
        }

        var name = SafeGet(() => element.Properties.Name.ValueOrDefault);
        if (string.Equals(name, expectedText, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return element.FindFirstDescendant(cf => cf.ByName(expectedText)) is not null
            || element.FindFirstDescendant(cf => cf.ByText(expectedText)) is not null;
    }

    public bool IsElementVisible(AutomationElement? element)
    {
        if (element is null)
        {
            return false;
        }

        try
        {
            if (element.Properties.IsOffscreen.ValueOrDefault)
            {
                return false;
            }

            var rect = element.BoundingRectangle;
            return !rect.IsEmpty && rect.Width > 1 && rect.Height > 1;
        }
        catch
        {
            return false;
        }
    }

    public void ClickElement(string automationId, int settleMs = 350)
    {
        var element = WaitForElement(automationId, TimeSpan.FromSeconds(5))
            ?? throw new InvalidOperationException($"Element '{automationId}' was not found.");

        FocusWindow();

        if (element.Patterns.Invoke.IsSupported)
        {
            element.Patterns.Invoke.Pattern.Invoke();
        }
        else
        {
            element.Click();
        }

        Thread.Sleep(settleMs);
    }

    public void PressKey(VirtualKeyShort key, int settleMs = 350)
    {
        FocusWindow();
        Keyboard.Press(key);
        Thread.Sleep(settleMs);
    }

    public string CaptureScreenshot(string fileName)
    {
        FocusWindow();
        Thread.Sleep(250);

        var path = Path.Combine(ScreenshotDir, fileName);
        var hwnd = SafeGet(() => MainWindow.Properties.NativeWindowHandle.ValueOrDefault);
        DpiAwarenessInitializer.CapturePhysicalWindowToFile(hwnd, MainWindow.BoundingRectangle, path);
        return path;
    }

    public string DumpUiTree(string fileName, int maxDepth = 8)
    {
        var sb = new StringBuilder();
        var windowRect = SafeGet(() => MainWindow.BoundingRectangle);
        sb.AppendLine($"Window: {WindowTitle} Bounds=({windowRect.X},{windowRect.Y},{windowRect.Width}x{windowRect.Height})");
        AppendTree(MainWindow, sb, depth: 0, maxDepth: maxDepth);

        var path = Path.Combine(ScreenshotDir, fileName);
        File.WriteAllText(path, sb.ToString());
        return path;
    }

    private static void AppendTree(AutomationElement node, StringBuilder sb, int depth, int maxDepth)
    {
        if (depth > maxDepth)
        {
            return;
        }

        AutomationElement[] children;
        try
        {
            children = node.FindAllChildren();
        }
        catch
        {
            return;
        }

        var indent = new string(' ', depth * 2);
        foreach (var child in children)
        {
            var id = SafeGet(() => child.Properties.AutomationId.ValueOrDefault) ?? "";
            var name = SafeGet(() => child.Properties.Name.ValueOrDefault) ?? "";
            var type = SafeGet(() => child.Properties.ControlType.ValueOrDefault.ToString()) ?? "";
            var rect = SafeGet(() => child.BoundingRectangle);
            var offscreen = SafeGet(() => child.Properties.IsOffscreen.ValueOrDefault);

            if (!string.IsNullOrEmpty(id) || !string.IsNullOrEmpty(name))
            {
                sb.AppendLine(
                    $"{indent}- [{type}] id='{id}' name='{Truncate(name, 60)}' " +
                    $"bounds=({rect.X:0},{rect.Y:0},{rect.Width:0}x{rect.Height:0}) offscreen={offscreen}");
            }

            AppendTree(child, sb, depth + 1, maxDepth);
        }
    }

    private static string Truncate(string value, int maxLen)
    {
        var singleLine = value.Replace("\r", " ").Replace("\n", " ").Trim();
        return singleLine.Length <= maxLen ? singleLine : singleLine[..maxLen] + "...";
    }

    private static T? SafeGet<T>(Func<T> getter)
    {
        try
        {
            return getter();
        }
        catch
        {
            return default;
        }
    }

    public void Dispose()
    {
        if (!_keepOpen)
        {
            try
            {
                MainWindow.Close();
            }
            catch
            {
                // Ignore if window was already closed.
            }
        }

        Automation.Dispose();
    }
}
