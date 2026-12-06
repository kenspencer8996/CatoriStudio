using System.Windows;
using System;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Catori.Studio.Dev.Data.Entities;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    private bool close3DToolsOnMouseUp;

    public void ConfigureScene3DTools(bool active, IEnumerable<ViewSceneEntity> targets)
    {
        SynchronizeDesignerPanMode();
        Scene3DToolsPopup.IsOpen = false;
        SceneWorldToolbar.SetEditor(ActiveWorld3D, Scene3DPreview.Visibility == Visibility.Visible ? Scene3DPreview.Scene.ActionZones : null);
        if (World3DHost.Visibility == Visibility.Visible)
        {
            Scene3DToolsPopup.IsOpen = false;
            ButonPanel2D.Visibility = Visibility.Collapsed;
            StandardSceneToolsPanel.Visibility = Visibility.Collapsed;
            GeometryToolbarPanel.Visibility = Visibility.Collapsed;
            Scene3DToolsButton.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            Context3DToolbar.SetScene(null, targets);
            return;
        }
        Scene3DToolsPopup.IsOpen = false;
        ButonPanel2D.Visibility = active ? Visibility.Collapsed : Visibility.Visible;
        StandardSceneToolsPanel.Visibility = active ? Visibility.Collapsed : Visibility.Visible;
        GeometryToolbarPanel.Visibility = active ? Visibility.Collapsed : Visibility.Visible;
        Context3DToolbar.SetScene(active ? Scene3DPreview.Scene : null, targets);
        Context3DToolbar.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        Scene3DToolsButton.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Scene3DTools_MouseEnter(object sender, MouseEventArgs e)
    {
        if (World3DHost.Visibility != Visibility.Visible)
        {
            OpenScene3DTools();
        }
    }

    private void Scene3DTools_Click(object sender, RoutedEventArgs e)
    {
        OpenScene3DTools();
    }

    private void OpenScene3DTools()
    {
        if (Scene3DToolsButton.Visibility == Visibility.Visible && _controller.OpenExistingRoomTools())
        {
            Context3DToolbar.Visibility = Visibility.Visible;
            Scene3DToolsPopup.IsOpen = true;
        }
    }

    private void Scene3DTools_Opened(object? sender, EventArgs e)
    {
        close3DToolsOnMouseUp = false;
        Context3DToolbar.Visibility = Visibility.Visible;
    }

    private void Scene3DTools_Closed(object? sender, EventArgs e)
    {
        close3DToolsOnMouseUp = false;
    }

    private void Scene3DTool_Click(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is Button)
        {
            Scene3DToolsPopup.IsOpen = false;
        }
    }

    private void Scene3DTool_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Scene3DToolsPopup.IsOpen && e.AddedItems.Count > 0
            && e.OriginalSource is Selector selector && selector.IsKeyboardFocusWithin)
        {
            if (Mouse.LeftButton == MouseButtonState.Pressed)
            {
                close3DToolsOnMouseUp = true;
            }
            else
            {
                Scene3DToolsPopup.IsOpen = false;
            }
        }
    }

    private void Scene3DSelection_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (close3DToolsOnMouseUp)
        {
            Scene3DToolsPopup.IsOpen = false;
        }
    }
}
