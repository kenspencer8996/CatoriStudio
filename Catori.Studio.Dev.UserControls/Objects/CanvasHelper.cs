using System;
using System.Collections.Generic;
using System.Text;

namespace ViewDesignerUserControls.Objects
{
    public class CanvasHelper
    {
        public static int ToCanvasZ(long value) => (int)Math.Clamp(value, int.MinValue, int.MaxValue);
        public static int OffsetCanvasZ(int value, int offset) => (int)Math.Clamp((long)value + offset, int.MinValue, int.MaxValue);

    }
}
