using System.Windows.Input;
using System.Windows.Controls;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    private ToolTip WorldPathJointToolTip => (ToolTip)EditorViewer.ToolTip;
    private TextBlock WorldPathJointToolTipText => (TextBlock)WorldPathJointToolTip.Content;
    private void UpdatePathJointToolTip(MouseEventArgs e)
    {
        if (!IsEditing || drawingPath || e.LeftButton == MouseButtonState.Pressed || e.RightButton == MouseButtonState.Pressed || SelectedPath is not { } path)
        {
            WorldPathJointToolTip.IsOpen = false;
            return;
        }
        var pointer = e.GetPosition(EditorViewer.Viewport);
        var frames = keyframeEditing.HitTest(path, pointer);
        if (frames.Count > 0)
        {
            WorldPathJointToolTipText.Text = path.Name + Environment.NewLine + string.Join(Environment.NewLine,
                frames.Select(frame => $"{frame.PositionPercent:0.##}% — {frame.Action} — {frame.Duration:0.##} s"));
            WorldPathJointToolTip.IsOpen = true;
            return;
        }
        int nearest = -1;
        double closest = 12;
        for (int index = 0; index < path.Points.Count; index++)
        {
            var position = EditorViewer.Viewport.Project(path.Points[index].Position);
            double distance = (position - pointer).Length;
            if (distance <= closest)
            {
                closest = distance;
                nearest = index;
            }
        }
        if (nearest < 0)
        {
            WorldPathJointToolTip.IsOpen = false;
            return;
        }
        WorldPathJointToolTipText.Text = $"{path.Name} — Joint {nearest + 1}: {WorldPathMetrics.JointPercent(path, nearest):0.##}% of path";
        WorldPathJointToolTip.IsOpen = true;
    }
    private void World_MouseLeave(object sender, MouseEventArgs e)
    {
        WorldPathJointToolTip.IsOpen = false;
    }
}
