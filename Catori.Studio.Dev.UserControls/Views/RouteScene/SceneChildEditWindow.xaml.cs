using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneChildEditWindow : Window
{
    private readonly SceneContainerWindow editor;

    public SceneChildEditWindow(SceneContainerWindow editor)
    {
        this.editor = editor;
        InitializeComponent();
    }

    private void NewFromEditor_Click(object sender, RoutedEventArgs e)
    {
        editor.RepeatNew_Click(sender, e);
    }

    private void CloseEditor_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void SaveChildProperties_Click(object sender, RoutedEventArgs e)
    {
        editor.SaveChildProperties_Click(sender, e);
    }

private void Attach_Click(object sender, RoutedEventArgs e)
    {
        editor.Attach_Click(sender, e);
    }

    private void ChildRotationLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        editor.ChildRotationLostFocus(sender, e);
    }

    private void ChildSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        editor.ChildSelectionChanged(sender, e);
    }

    private void Detach_Click(object sender, RoutedEventArgs e)
    {
        editor.Detach_Click(sender, e);
    }

private void RotateChildClick(object sender, RoutedEventArgs e)
    {
        editor.RotateChildClick(sender, e);
    }

}


