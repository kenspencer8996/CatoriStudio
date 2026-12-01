using System.Runtime.InteropServices;

namespace Studio.Common;

public static class XInputController
{
    // Native XInput button masks.
    internal const ushort DPadUp = 0x0001;
    internal const ushort DPadDown = 0x0002;
    internal const ushort DPadLeft = 0x0004;
    internal const ushort DPadRight = 0x0008;

    internal const ushort StartMask = 0x0010;
    internal const ushort BackMask = 0x0020;

    internal const ushort LeftThumbMask = 0x0040;
    internal const ushort RightThumbMask = 0x0080;

    internal const ushort LeftShoulderMask = 0x0100;
    internal const ushort RightShoulderMask = 0x0200;

    internal const ushort A = 0x1000;
    internal const ushort B = 0x2000;
    internal const ushort X = 0x4000;
    internal const ushort Y = 0x8000;

    private const short DeadZone = 7849;

    [StructLayout(LayoutKind.Sequential)]
    public struct Gamepad
    {
        internal ushort Buttons;
        internal byte LeftTrigger;
        internal byte RightTrigger;
        internal short ThumbLX;
        internal short ThumbLY;
        internal short ThumbRX;
        internal short ThumbRY;

        internal readonly bool Left =>
     ThumbLX < -DeadZone ||
     (Buttons & DPadLeft) != 0;

        internal readonly bool Right =>
            ThumbLX > DeadZone ||
            (Buttons & DPadRight) != 0;

        internal readonly bool Up =>
            ThumbLY > DeadZone ||
            (Buttons & DPadUp) != 0;

        internal readonly bool Down =>
            ThumbLY < -DeadZone ||
            (Buttons & DPadDown) != 0;

        internal readonly bool AButton =>
            (Buttons & A) != 0;

        internal readonly bool BButton =>
            (Buttons & B) != 0;

        internal readonly bool XButton =>
            (Buttons & X) != 0;

        internal readonly bool YButton =>
            (Buttons & Y) != 0;

        internal readonly bool LeftShoulder =>
            (Buttons & LeftShoulderMask) != 0;

        internal readonly bool RightShoulder =>
            (Buttons & RightShoulderMask) != 0;

        internal readonly bool Back =>
            (Buttons & BackMask) != 0;

        internal readonly bool Start =>
            (Buttons & StartMask) != 0;

        internal readonly bool LeftStickButton =>
            (Buttons & LeftThumbMask) != 0;

        internal readonly bool RightStickButton =>
            (Buttons & RightThumbMask) != 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct State
    {
        internal uint PacketNumber;
        internal Gamepad Gamepad;
    }

    [DllImport("xinput1_4.dll", ExactSpelling = true)]
    private static extern uint XInputGetState(
        uint userIndex,
        out State state);

    internal static Gamepad Read()
    {
        // Poll all four slots: controllers can reconnect on a different slot.
        for (uint index = 0; index < 4; index++)
        {
            if (XInputGetState(index, out State state) == 0)
            {
                return state.Gamepad;
            }
        }

        // Disconnection releases every control.
        return default;
    }
}