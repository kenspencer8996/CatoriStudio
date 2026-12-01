using System;
using System.Collections.Generic;
using System.Text;

namespace Studio.Common;

public static class GameInput
{
    // Left stick / D-pad convenience movement.
    public static bool Left { get; private set; }
    public static bool Right { get; private set; }
    public static bool Up { get; private set; }
    public static bool Down { get; private set; }

    // Analog sticks.
    public static double LeftStickX { get; private set; }
    public static double LeftStickY { get; private set; }
    public static double RightStickX { get; private set; }
    public static double RightStickY { get; private set; }

    // Analog triggers.
    public static double LeftTrigger { get; private set; }
    public static double RightTrigger { get; private set; }

    // Face buttons - currently held.
    public static bool ADown { get; private set; }
    public static bool BDown { get; private set; }
    public static bool XDown { get; private set; }
    public static bool YDown { get; private set; }

    // Shoulder buttons.
    public static bool LeftShoulderDown { get; private set; }
    public static bool RightShoulderDown { get; private set; }

    // Misc buttons.
    public static bool BackDown { get; private set; }
    public static bool StartDown { get; private set; }

    // Stick-click buttons.
    public static bool LeftStickDown { get; private set; }
    public static bool RightStickDown { get; private set; }

    // Face buttons - became pressed THIS update.
    public static bool APressed { get; private set; }
    public static bool BPressed { get; private set; }
    public static bool XPressed { get; private set; }
    public static bool YPressed { get; private set; }

    public static bool StartPressed { get; private set; }
    public static bool BackPressed { get; private set; }

    public static bool LeftShoulderPressed { get; private set; }
    public static bool RightShoulderPressed { get; private set; }
    private static bool _previousLeftShoulder;
    private static bool _previousRightShoulder;
    private static bool _previousA;
    private static bool _previousB;
    private static bool _previousX;
    private static bool _previousY;
    private static bool _previousStart;
    private static bool _previousBack;

    public static void Update()
    {
        Update(XInputController.Read());
    }

    internal static void Update(XInputController.Gamepad reading)
    {
        // Directional movement.
        Left = reading.Left;
        Right = reading.Right;
        Up = reading.Up;
        Down = reading.Down;

        // Analog sticks.
        LeftStickX = NormalizeStick(reading.ThumbLX);
        LeftStickY = NormalizeStick(reading.ThumbLY);

        RightStickX = NormalizeStick(reading.ThumbRX);
        RightStickY = NormalizeStick(reading.ThumbRY);

        // Analog triggers.
        LeftTrigger = reading.LeftTrigger / 255.0;
        RightTrigger = reading.RightTrigger / 255.0;

        // Current button state.
        ADown = reading.AButton;
        BDown = reading.BButton;
        XDown = reading.XButton;
        YDown = reading.YButton;

        LeftShoulderDown = reading.LeftShoulder;
        RightShoulderDown = reading.RightShoulder;

        StartDown = reading.Start;
        BackDown = reading.Back;

        LeftStickDown = reading.LeftStickButton;
        RightStickDown = reading.RightStickButton;

        // Detect a new button press.
        APressed = ADown && !_previousA;
        BPressed = BDown && !_previousB;
        XPressed = XDown && !_previousX;
        YPressed = YDown && !_previousY;

        StartPressed = StartDown && !_previousStart;
        BackPressed = BackDown && !_previousBack;

        LeftShoulderPressed = LeftShoulderDown && !_previousLeftShoulder;
        RightShoulderPressed = RightShoulderDown && !_previousRightShoulder;
        _previousLeftShoulder = LeftShoulderDown;
        _previousRightShoulder = RightShoulderDown;
        // Remember current state for the next update.
        _previousA = ADown;
        _previousB = BDown;
        _previousX = XDown;
        _previousY = YDown;

        _previousStart = StartDown;
        _previousBack = BackDown;
    }

   

    private static double NormalizeStick(short value)
    {
        const double deadZone = 7849;
        double magnitude = Math.Abs((double)value);
        if (magnitude <= deadZone)
        {
            return 0;
        }
        double maximum = value >= 0 ? 32767 : 32768;
        return Math.Sign(value) * (magnitude - deadZone) / (maximum - deadZone);

    }
}

