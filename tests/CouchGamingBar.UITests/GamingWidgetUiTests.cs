using FlaUI.Core.AutomationElements;
using FlaUI.Core.WindowsAPI;
using Xunit;
using Xunit.Abstractions;

namespace CouchGamingBar.UITests;

[Collection("WidgetUI")]
public sealed class GamingWidgetUiTests
{
    private readonly WidgetAppFixture _app;
    private readonly ITestOutputHelper _output;

    private sealed record TabSpec(
        string Key,
        string NavButtonId,
        string PivotItemId,
        string[] AnchorControlIds,
        string ScreenshotFile,
        bool Optional = false);

    private static readonly TabSpec[] Tabs =
    [
        new("QuickAccess", "NavTabButton_QuickAccess", "QuickAccessPivotItem", ["QuickVirtualKeyboardButton", "QuickOSDToggleButton"], "01_QuickAccess.png"),
        new("Performance", "NavTabButton_Performance", "PerformancePivotItem", ["OSDLevel0Button", "LimitFPSToggle"], "02_Performance.png"),
        new("Shortcuts",   "NavTabButton_Shortcuts",   "ShortcutsPivotItem",   ["AddShortcutButton"], "03_Shortcuts.png"),
        new("Cursor",      "NavTabButton_Cursor",      "CursorPivotItem",      ["GamepadCursorEnabledToggle", "MouseSpeedSlider"], "04_Cursor.png"),
        new("System",      "NavTabButton_System",      "SystemPivotItem",      ["UiScaleSlider", "HDRToggle"], "05_System.png"),
        new("GpuConfig",   "NavTabButton_GpuConfig",   "GpuConfigPivotItem",   ["LaunchAmdAppButton", "LaunchNvidiaAppButton", "AMDFluidMotionFrameToggle"], "06_GpuConfig.png", Optional: true),
    ];

    private bool WaitUntilTabVisible(TabSpec tab, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(3));
        while (DateTime.UtcNow < deadline)
        {
            foreach (var anchorId in tab.AnchorControlIds)
            {
                if (_app.IsElementVisible(_app.FindById(anchorId)))
                {
                    return true;
                }
            }

            if (_app.IsElementVisible(_app.FindById(tab.PivotItemId)))
            {
                return true;
            }

            Thread.Sleep(150);
        }

        return false;
    }

    public GamingWidgetUiTests(WidgetAppFixture app, ITestOutputHelper output)
    {
        _app = app;
        _output = output;
    }

    [Fact]
    public void StandaloneWindow_LaunchesWithHeaderAndTriggerNavHud()
    {
        var bounds = _app.MainWindow.BoundingRectangle;
        Assert.True(bounds.Width >= 400, $"Expected window width >= 400, got {bounds.Width}.");
        Assert.True(bounds.Height >= 500, $"Expected window height >= 500, got {bounds.Height}.");

        // Core header & trigger controls
        var runningGame = _app.WaitForElement("RunningGameText");
        var ltButton = _app.WaitForElement("NavTriggerLeftButton");
        var rtButton = _app.WaitForElement("NavTriggerRightButton");

        Assert.NotNull(runningGame);
        Assert.NotNull(ltButton);
        Assert.NotNull(rtButton);
        Assert.True(_app.IsElementVisible(ltButton), "LT trigger button should be visible.");
        Assert.True(_app.IsElementVisible(rtButton), "RT trigger button should be visible.");

        // Verify LT/RT text and ensure LB/RB are never used in the nav HUD (reserved by Xbox Game Bar shell).
        Assert.True(_app.HasLabel(ltButton, "LT"), "NavTriggerLeftButton should display 'LT'.");
        Assert.True(_app.HasLabel(rtButton, "RT"), "NavTriggerRightButton should display 'RT'.");

        var navCard = _app.FindById("TabNavigationHeaderCard");
        if (navCard is not null)
        {
            Assert.False(_app.HasLabel(navCard, "LB"), "LB must never be used in the widget nav HUD.");
            Assert.False(_app.HasLabel(navCard, "RB"), "RB must never be used in the widget nav HUD.");
        }

        // Core 5 tabs must always be present and visible.
        foreach (var tab in Tabs.Where(t => !t.Optional))
        {
            var btn = _app.WaitForElement(tab.NavButtonId);
            Assert.NotNull(btn);
            Assert.True(_app.IsElementVisible(btn), $"Expected tab button '{tab.NavButtonId}' to be visible.");
        }
    }

    [Fact]
    public void AllVisibleTabs_SwitchCleanlyAndCaptureVisualScreenshots()
    {
        foreach (var tab in Tabs)
        {
            var navButton = _app.FindById(tab.NavButtonId);
            if (tab.Optional && !_app.IsElementVisible(navButton))
            {
                _output.WriteLine($"Skipping optional tab '{tab.Key}' (hidden on current hardware/GPU configuration).");
                continue;
            }

            Assert.NotNull(navButton);
            _app.ClickElement(tab.NavButtonId, settleMs: 450);

            Assert.True(WaitUntilTabVisible(tab), $"Expected tab '{tab.Key}' content to be visible after clicking '{tab.NavButtonId}'.");

            var screenshotPath = _app.CaptureScreenshot(tab.ScreenshotFile);
            Assert.True(File.Exists(screenshotPath), $"Screenshot was not written: {screenshotPath}");
            Assert.True(new FileInfo(screenshotPath).Length > 1024, $"Screenshot looks empty: {screenshotPath}");
            _output.WriteLine($"Captured {tab.Key}: {screenshotPath}");
        }

        // Return to QuickAccess and dump the UIA tree for programmatic inspection.
        _app.ClickElement("NavTabButton_QuickAccess", settleMs: 350);
        var treePath = _app.DumpUiTree("ui-tree-QuickAccess.txt");
        _output.WriteLine($"Dumped UIA tree: {treePath}");
    }

    [Fact]
    public void TriggerButtons_RTAndLT_CycleBetweenTabs()
    {
        var quickTab = Tabs[0];
        var perfTab = Tabs[1];

        _app.ClickElement(quickTab.NavButtonId, settleMs: 350);
        Assert.True(WaitUntilTabVisible(quickTab));

        // Click RT -> should advance to Performance tab
        _app.ClickElement("NavTriggerRightButton", settleMs: 400);
        Assert.True(WaitUntilTabVisible(perfTab), "Clicking RT from QuickAccess should switch to Performance.");

        // Click LT -> should return to QuickAccess tab
        _app.ClickElement("NavTriggerLeftButton", settleMs: 400);
        Assert.True(WaitUntilTabVisible(quickTab), "Clicking LT from Performance should switch back to QuickAccess.");
    }

    [Fact]
    public void KeyboardNavigation_PageDownAndPageUp_CycleTabs()
    {
        var quickTab = Tabs[0];
        var perfTab = Tabs[1];

        _app.ClickElement(quickTab.NavButtonId, settleMs: 350);
        Assert.True(WaitUntilTabVisible(quickTab));

        // PageDown maps to GamepadRightTrigger in GamingWidget.xaml.cs
        _app.PressKey(VirtualKeyShort.NEXT, settleMs: 450);
        Assert.True(WaitUntilTabVisible(perfTab), "Pressing PageDown from QuickAccess should switch to Performance.");

        // PageUp maps to GamepadLeftTrigger in GamingWidget.xaml.cs
        _app.PressKey(VirtualKeyShort.PRIOR, settleMs: 450);
        Assert.True(WaitUntilTabVisible(quickTab), "Pressing PageUp from Performance should switch back to QuickAccess.");
    }

    [Fact]
    public void KeyboardXYFocus_ArrowKeysNavigateWithinWindowWithoutCrashing()
    {
        var quickTab = Tabs[0];
        var perfTab = Tabs[1];

        _app.ClickElement(quickTab.NavButtonId, settleMs: 350);

        // Move focus through several controls via keyboard arrows and verify window stays alive & focused.
        for (int i = 0; i < 4; i++)
        {
            _app.PressKey(VirtualKeyShort.DOWN, settleMs: 180);
        }

        var focused = _app.Automation.FocusedElement();
        Assert.NotNull(focused);

        var focusedId = focused.Properties.AutomationId.ValueOrDefault ?? "";
        var focusedName = focused.Properties.Name.ValueOrDefault ?? "";
        _output.WriteLine($"Focused element after 4x Down: id='{focusedId}', name='{focusedName}'");

        // Ensure the window is still responsive and can switch tabs afterward.
        _app.ClickElement(perfTab.NavButtonId, settleMs: 350);
        Assert.True(WaitUntilTabVisible(perfTab));
    }

    [Fact]
    public void QuickVirtualKeyboardButton_OpensKeyboardAndKeepsWidgetResponsive()
    {
        var quickTab = Tabs[0];
        _app.ClickElement(quickTab.NavButtonId, settleMs: 350);
        Assert.True(WaitUntilTabVisible(quickTab));

        _app.ClickElement("QuickVirtualKeyboardButton", settleMs: 1200);

        // Capture full desktop screenshot so we can visually inspect the summoned keyboard layout.
        var screenPath = Path.Combine(_app.ScreenshotDir, "09_VirtualKeyboard_Screen.png");
        using (var img = FlaUI.Core.Capturing.Capture.Screen())
        {
            img.ToFile(screenPath);
        }
        _output.WriteLine($"Captured screen screenshot: {screenPath}");

        var desktop = _app.Automation.GetDesktop();
        var topWindows = desktop.FindAllChildren();
        foreach (var w in topWindows)
        {
            var name = w.Properties.Name.ValueOrDefault ?? "";
            var cls = w.Properties.ClassName.ValueOrDefault ?? "";
            var rect = w.BoundingRectangle;
            if (name.Contains("Input", StringComparison.OrdinalIgnoreCase)
                || name.Contains("Keyboard", StringComparison.OrdinalIgnoreCase)
                || cls.Contains("CoreWindow", StringComparison.OrdinalIgnoreCase)
                || cls.Contains("IPTip", StringComparison.OrdinalIgnoreCase))
            {
                _output.WriteLine($"Keyboard/Input top window: Name='{name}' Class='{cls}' Rect=({rect.X},{rect.Y},{rect.Width}x{rect.Height})");
            }
        }

        // Dismiss keyboard if open and verify main window stays responsive.
        _app.PressKey(VirtualKeyShort.ESCAPE, settleMs: 300);
        Assert.True(_app.IsElementVisible(_app.FindById("QuickVirtualKeyboardButton")));
    }
}
