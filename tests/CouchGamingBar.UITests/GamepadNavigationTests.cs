using FlaUI.Core.AutomationElements;
using Xunit;
using Xunit.Abstractions;

namespace CouchGamingBar.UITests;

/// <summary>
/// End-to-end gamepad UI navigation tests driven by a ViGEmBus virtual Xbox 360 controller.
/// Run just these tests with: <c>.\scripts\Run-UITests.ps1 -Filter "Category=Gamepad"</c>
/// </summary>
[Collection("WidgetUI")]
[Trait("Category", "Gamepad")]
public sealed class GamepadNavigationTests : IClassFixture<VirtualXbox360Gamepad>
{
    private readonly WidgetAppFixture _app;
    private readonly VirtualXbox360Gamepad _gamepad;
    private readonly ITestOutputHelper _output;

    private sealed record TabSpec(
        string Key,
        string NavButtonId,
        string PivotItemId,
        string[] AnchorControlIds,
        bool Optional = false);

    private static readonly TabSpec[] AllTabs =
    [
        new("QuickAccess", "NavTabButton_QuickAccess", "QuickAccessPivotItem", ["QuickVirtualKeyboardButton", "QuickOSDToggleButton"]),
        new("Performance", "NavTabButton_Performance", "PerformancePivotItem", ["OSDLevel0Button", "LimitFPSToggle"]),
        new("Shortcuts",   "NavTabButton_Shortcuts",   "ShortcutsPivotItem",   ["AddShortcutButton"]),
        new("Cursor",      "NavTabButton_Cursor",      "CursorPivotItem",      ["GamepadCursorEnabledToggle", "MouseSpeedSlider"]),
        new("System",      "NavTabButton_System",      "SystemPivotItem",      ["UiScaleSlider", "HDRToggle"]),
        new("GpuConfig",   "NavTabButton_GpuConfig",   "GpuConfigPivotItem",   ["LaunchAmdAppButton", "LaunchNvidiaAppButton", "AMDFluidMotionFrameToggle"], Optional: true),
    ];

    public GamepadNavigationTests(
        WidgetAppFixture app,
        VirtualXbox360Gamepad gamepad,
        ITestOutputHelper output)
    {
        _app = app;
        _gamepad = gamepad;
        _output = output;
    }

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

    private List<TabSpec> GetVisibleTabs()
    {
        return AllTabs
            .Where(t => !t.Optional || _app.IsElementVisible(_app.FindById(t.NavButtonId)))
            .ToList();
    }

    private string DescribeFocusedElement()
    {
        try
        {
            var focused = _app.Automation.FocusedElement();
            if (focused is null)
            {
                return "<null>";
            }

            var id = focused.Properties.AutomationId.ValueOrDefault ?? "";
            var name = focused.Properties.Name.ValueOrDefault ?? "";
            var type = focused.Properties.ControlType.ValueOrDefault.ToString();
            return $"[{type}] id='{id}' name='{name}'";
        }
        catch
        {
            return "<unavailable>";
        }
    }

    [Fact]
    public void Gamepad_TriggersRTAndLT_CycleThroughAllVisibleTabs()
    {
        var visibleTabs = GetVisibleTabs();
        Assert.True(visibleTabs.Count >= 5, $"Expected at least 5 visible tabs, found {visibleTabs.Count}.");

        _app.ClickElement(visibleTabs[0].NavButtonId, settleMs: 350);
        Assert.True(WaitUntilTabVisible(visibleTabs[0]), $"Expected initial tab '{visibleTabs[0].Key}' to be visible.");

        // Pull Right Trigger (RT) through every visible tab in order.
        for (int i = 1; i < visibleTabs.Count; i++)
        {
            _app.FocusWindow();
            _gamepad.PullRightTrigger();
            Assert.True(
                WaitUntilTabVisible(visibleTabs[i]),
                $"Expected RT #{i} to advance to tab '{visibleTabs[i].Key}'.");
            _output.WriteLine($"RT -> {visibleTabs[i].Key}");
        }

        // Pull Left Trigger (LT) all the way back to QuickAccess.
        for (int i = visibleTabs.Count - 2; i >= 0; i--)
        {
            _app.FocusWindow();
            _gamepad.PullLeftTrigger();
            Assert.True(
                WaitUntilTabVisible(visibleTabs[i]),
                $"Expected LT to step back to tab '{visibleTabs[i].Key}'.");
            _output.WriteLine($"LT -> {visibleTabs[i].Key}");
        }
    }

    [Fact]
    public void Gamepad_BumpersLBAndRB_DoNotSwitchTabs()
    {
        var quickTab = AllTabs[0];
        _app.ClickElement(quickTab.NavButtonId, settleMs: 350);
        Assert.True(WaitUntilTabVisible(quickTab));

        // Xbox Game Bar reserves LB/RB for switching between Game Bar widgets, so the widget must ignore them.
        _app.FocusWindow();
        _gamepad.PressRB();
        Assert.True(WaitUntilTabVisible(quickTab), "Pressing RB must NOT switch tabs inside CouchGamingBar.");

        _app.FocusWindow();
        _gamepad.PressLB();
        Assert.True(WaitUntilTabVisible(quickTab), "Pressing LB must NOT switch tabs inside CouchGamingBar.");
    }

    [Fact]
    public void Gamepad_DPadAndLeftStick_Navigate2DXYFocusAndCaptureFocusRing()
    {
        var quickTab = AllTabs[0];
        _app.ClickElement(quickTab.NavButtonId, settleMs: 350);
        Assert.True(WaitUntilTabVisible(quickTab));

        var visited = new HashSet<string>(StringComparer.Ordinal);

        void RecordFocus(string action)
        {
            var desc = DescribeFocusedElement();
            visited.Add(desc);
            _output.WriteLine($"{action} -> {desc}");
        }

        _app.FocusWindow();
        RecordFocus("Initial");

        _gamepad.PressDPadDown();
        RecordFocus("DPad Down 1");

        _gamepad.PressDPadDown();
        RecordFocus("DPad Down 2");

        // Capture a visual screenshot so we can inspect the high-visibility Xbox Green gamepad focus ring.
        var focusShot = _app.CaptureScreenshot("07_GamepadFocus_QuickAccess.png");
        Assert.True(File.Exists(focusShot), $"Expected screenshot at {focusShot}");
        _output.WriteLine($"Captured gamepad focus ring: {focusShot}");

        _gamepad.PressDPadRight();
        RecordFocus("DPad Right");

        _gamepad.PressDPadLeft();
        RecordFocus("DPad Left");

        _gamepad.FlickLeftStickDown();
        RecordFocus("LeftStick Down");

        _gamepad.FlickLeftStickUp();
        RecordFocus("LeftStick Up");

        Assert.True(
            visited.Count >= 2,
            $"Expected D-Pad / Left Stick navigation to move focus across at least 2 distinct controls, saw: {string.Join(" | ", visited)}");
    }

    [Fact]
    public void Gamepad_AAndB_OpenAndDismissShortcutEditorOverlay()
    {
        var shortcutsTab = AllTabs[2];
        _app.ClickElement(shortcutsTab.NavButtonId, settleMs: 400);
        Assert.True(WaitUntilTabVisible(shortcutsTab));

        var addBtn = _app.WaitForElement("AddShortcutButton", TimeSpan.FromSeconds(3));
        Assert.NotNull(addBtn);

        _app.FocusWindow();
        addBtn!.Focus();
        Thread.Sleep(250);

        // Press Gamepad A to open the Shortcut Editor overlay.
        _gamepad.PressA(settleMs: 500);

        var cancelBtn = _app.WaitForElement("EditorCancelButton", TimeSpan.FromSeconds(3));
        Assert.True(
            _app.IsElementVisible(cancelBtn),
            "Pressing Gamepad A on AddShortcutButton should open the Shortcut Editor overlay.");

        var modalShot = _app.CaptureScreenshot("08_GamepadModal_ShortcutEditor.png");
        Assert.True(File.Exists(modalShot), $"Expected screenshot at {modalShot}");
        _output.WriteLine($"Captured shortcut editor modal: {modalShot}");

        // Press Gamepad B to cancel/dismiss without saving or mutating shortcuts.
        _app.FocusWindow();
        _gamepad.PressB(settleMs: 450);

        Assert.False(
            _app.IsElementVisible(_app.FindById("EditorCancelButton")),
            "Pressing Gamepad B should dismiss the Shortcut Editor overlay cleanly.");
    }

    [Fact]
    public void Gamepad_ClosedComboBox_DPadDownMovesFocusWithoutChangingSelection()
    {
        var systemTab = AllTabs[4];
        _app.ClickElement(systemTab.NavButtonId, settleMs: 400);
        Assert.True(WaitUntilTabVisible(systemTab));

        var combo = FindFirstEnabledComboBox("RefreshRatesComboBox", "ResolutionsComboBox");
        if (combo is null)
        {
            _output.WriteLine("No enabled ComboBox on System tab (helper may be disconnected); verifying D-Pad focus stays responsive.");
            _app.FocusWindow();
            _gamepad.PressDPadDown();
            Assert.NotNull(_app.Automation.FocusedElement());
            return;
        }

        var comboId = combo.Properties.AutomationId.ValueOrDefault ?? "";
        var beforeValue = ReadComboSelection(combo);
        _output.WriteLine($"Testing closed ComboBox '{comboId}' with initial selection '{beforeValue}'");

        _app.FocusWindow();
        combo.Focus();
        Thread.Sleep(250);

        // When closed, D-Pad Down must move focus past the ComboBox without altering its selected value.
        _gamepad.PressDPadDown(settleMs: 350);

        var afterValue = ReadComboSelection(combo);
        var focusedId = _app.Automation.FocusedElement()?.Properties.AutomationId.ValueOrDefault ?? "";
        _output.WriteLine($"After DPad Down -> focused='{focusedId}', selection='{afterValue}'");

        Assert.Equal(beforeValue, afterValue);
        Assert.NotEqual(comboId, focusedId);
    }

    private AutomationElement? FindFirstEnabledComboBox(params string[] automationIds)
    {
        foreach (var id in automationIds)
        {
            var el = _app.FindById(id);
            if (el is not null && _app.IsElementVisible(el) && el.Properties.IsEnabled.ValueOrDefault)
            {
                return el;
            }
        }

        return null;
    }

    private static string ReadComboSelection(AutomationElement combo)
    {
        try
        {
            if (combo.Patterns.Selection.IsSupported)
            {
                var selected = combo.Patterns.Selection.Pattern.Selection.ValueOrDefault;
                if (selected is { Length: > 0 })
                {
                    return selected[0].Properties.Name.ValueOrDefault ?? "";
                }
            }
        }
        catch
        {
        }

        return combo.Properties.Name.ValueOrDefault ?? "";
    }
}
