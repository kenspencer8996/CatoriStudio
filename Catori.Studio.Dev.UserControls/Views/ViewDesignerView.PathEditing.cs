using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private void PathEditing_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (IsKeyframePanelOpen)
        {
            e.Handled = true;
            return;
        }
        if (e.IsRepeat || Keyboard.Modifiers != ModifierKeys.None
            || Keyboard.FocusedElement is TextBoxBase or PasswordBox or ComboBox
            || (!DesignCanvas.IsKeyboardFocusWithin && !PathRail.IsKeyboardFocusWithin)
            || _controller._selectedGeometry is not { } selected
            || !_controller.IsPathLayoutItem(selected))
        {
            return;
        }

        if (e.Key == Key.Back)
        {
            e.Handled = true;
            _controller.DeleteLastPathPoint();
            RefreshPathRail();
        }
        else if (e.Key == Key.Delete)
        {
            e.Handled = true;
            _controller.DeleteSelectedPathItem();
            RefreshPathRail();
        }
    }
}
