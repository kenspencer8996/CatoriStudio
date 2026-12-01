using System.Windows;
using System.Windows.Input;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    internal void RotateChildClick(object sender, RoutedEventArgs e)
    {
        ApplyChildRotation();
    }

    internal void ChildRotationLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (e.NewFocus is System.Windows.Controls.Button { Name: "SaveChildPropertiesButton" })
        {
            return;
        }
        if (!creatingChild && !updatingChildSelection && rotateChild != null && EditingGeometryId != 0)
        {
            ApplyChildRotationPreservingProperties();
        }
    }

    private void ApplyChildRotation()
    {
        try
        {
            if (rotateChild == null || EditingGeometryId == 0)
            {
                throw new ArgumentException("Select a child first.");
            }
            if (!double.TryParse(ChildRotationInput.Text, out double angle) || !double.IsFinite(angle))
            {
                throw new ArgumentException("Enter a finite child rotation angle.");
            }
            var child = geometry().Single(item => item.SceneGeometryId == EditingGeometryId);
            if (Math.Abs(child.RotationDegrees - angle) < .000001)
            {
                return;
            }
            rotateChild(EditingGeometryId, angle);
            RefreshChildSelection(false);
            ShowChild(geometry().Single(item => item.SceneGeometryId == child.SceneGeometryId));
            ContainerStatus.Text = "Child and stock rotation saved.";
        }
        catch (Exception exception)
        {
            ContainerStatus.Text = exception.Message;
        }
    }
}



