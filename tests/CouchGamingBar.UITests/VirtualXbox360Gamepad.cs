using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Exceptions;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace CouchGamingBar.UITests;

/// <summary>
/// Wraps a ViGEmBus virtual Xbox 360 controller for automated end-to-end gamepad UI testing.
/// Plugs in a virtual controller on construction and immediately disconnects it on <see cref="Dispose"/>.
/// </summary>
public sealed class VirtualXbox360Gamepad : IDisposable
{
    private readonly ViGEmClient _client;
    private readonly IXbox360Controller _controller;
    private bool _disposed;

    public VirtualXbox360Gamepad() : this(600)
    {
    }

    internal VirtualXbox360Gamepad(int connectWarmupMs)
    {
        try
        {
            _client = new ViGEmClient();
        }
        catch (VigemBusNotFoundException ex)
        {
            throw new InvalidOperationException(
                "ViGEmBus driver is not installed. Install it with: winget install --id ViGEm.ViGEmBus -e",
                ex);
        }

        _controller = _client.CreateXbox360Controller();
        _controller.AutoSubmitReport = false;
        _controller.Connect();
        _controller.ResetReport();
        _controller.SubmitReport();

        // Give Windows PnP and UWP GameInput a brief moment to register the virtual controller.
        Thread.Sleep(connectWarmupMs);
    }

    public void PressButton(Xbox360Button button, int holdMs = 100, int settleMs = 300)
    {
        ThrowIfDisposed();
        _controller.SetButtonState(button, true);
        _controller.SubmitReport();
        Thread.Sleep(holdMs);

        _controller.SetButtonState(button, false);
        _controller.SubmitReport();
        Thread.Sleep(settleMs);
    }

    public void PressA(int settleMs = 350) => PressButton(Xbox360Button.A, settleMs: settleMs);
    public void PressB(int settleMs = 350) => PressButton(Xbox360Button.B, settleMs: settleMs);
    public void PressX(int settleMs = 350) => PressButton(Xbox360Button.X, settleMs: settleMs);
    public void PressY(int settleMs = 350) => PressButton(Xbox360Button.Y, settleMs: settleMs);
    public void PressMenu(int settleMs = 350) => PressButton(Xbox360Button.Start, settleMs: settleMs);
    public void PressLB(int settleMs = 350) => PressButton(Xbox360Button.LeftShoulder, settleMs: settleMs);
    public void PressRB(int settleMs = 350) => PressButton(Xbox360Button.RightShoulder, settleMs: settleMs);

    public void PressDPadUp(int settleMs = 250) => PressButton(Xbox360Button.Up, holdMs: 90, settleMs: settleMs);
    public void PressDPadDown(int settleMs = 250) => PressButton(Xbox360Button.Down, holdMs: 90, settleMs: settleMs);
    public void PressDPadLeft(int settleMs = 250) => PressButton(Xbox360Button.Left, holdMs: 90, settleMs: settleMs);
    public void PressDPadRight(int settleMs = 250) => PressButton(Xbox360Button.Right, holdMs: 90, settleMs: settleMs);

    public void PullLeftTrigger(int holdMs = 110, int settleMs = 450)
    {
        ThrowIfDisposed();
        _controller.SetSliderValue(Xbox360Slider.LeftTrigger, byte.MaxValue);
        _controller.SubmitReport();
        Thread.Sleep(holdMs);

        _controller.SetSliderValue(Xbox360Slider.LeftTrigger, 0);
        _controller.SubmitReport();
        Thread.Sleep(settleMs);
    }

    public void PullRightTrigger(int holdMs = 110, int settleMs = 450)
    {
        ThrowIfDisposed();
        _controller.SetSliderValue(Xbox360Slider.RightTrigger, byte.MaxValue);
        _controller.SubmitReport();
        Thread.Sleep(holdMs);

        _controller.SetSliderValue(Xbox360Slider.RightTrigger, 0);
        _controller.SubmitReport();
        Thread.Sleep(settleMs);
    }

    public void FlickLeftStick(short x, short y, int holdMs = 120, int settleMs = 300)
    {
        ThrowIfDisposed();
        _controller.SetAxisValue(Xbox360Axis.LeftThumbX, x);
        _controller.SetAxisValue(Xbox360Axis.LeftThumbY, y);
        _controller.SubmitReport();
        Thread.Sleep(holdMs);

        _controller.SetAxisValue(Xbox360Axis.LeftThumbX, 0);
        _controller.SetAxisValue(Xbox360Axis.LeftThumbY, 0);
        _controller.SubmitReport();
        Thread.Sleep(settleMs);
    }

    public void FlickLeftStickDown(int settleMs = 300) => FlickLeftStick(0, short.MinValue, settleMs: settleMs);
    public void FlickLeftStickUp(int settleMs = 300) => FlickLeftStick(0, short.MaxValue, settleMs: settleMs);
    public void FlickLeftStickLeft(int settleMs = 300) => FlickLeftStick(short.MinValue, 0, settleMs: settleMs);
    public void FlickLeftStickRight(int settleMs = 300) => FlickLeftStick(short.MaxValue, 0, settleMs: settleMs);

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(VirtualXbox360Gamepad));
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _controller.ResetReport();
            _controller.SubmitReport();
            _controller.Disconnect();
        }
        catch
        {
            // Best-effort unplug.
        }
        finally
        {
            _client.Dispose();
        }
    }
}
