using System;
using System.Collections.Generic;
using System.Text;

namespace ModelDesignerSharpDX.Controls
{
    /// <summary>
    /// Represents a robot action, including its name, angle, and duration.
    /// You can also set it to Pause with angle set to value to cause wait time
    /// before next action
    /// </summary>
    public class RobotAction
    {
        public string Action { get; set; } = "";
        public double Angle { get; set; }
        public double Duration { get; set; }
    }
}
