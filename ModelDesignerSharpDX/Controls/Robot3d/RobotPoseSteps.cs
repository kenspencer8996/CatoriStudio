namespace ModelDesignerSharpDX.Controls
{
    public class RobotPoseSteps
    {
        public List<RobotAction> Steps { get; set; } = new List<RobotAction>();

        public void AddStep(string action, double angle, double duration)
        {
            Steps.Add(new RobotAction
            {
                Action = action,
                Angle = angle,
                Duration = duration
            });
        }   
    }
}
