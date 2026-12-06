using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerEditWindow : Window
{
    private readonly SceneContainerWindow editor;

    public SceneContainerEditWindow(SceneContainerWindow editor)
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

    private void DeleteChildren_Click(object sender, RoutedEventArgs e)
    {
        editor.DeleteChildren_Click(sender, e);
    }

    private void DeleteKeep_Click(object sender, RoutedEventArgs e)
    {
        editor.DeleteKeep_Click(sender, e);
    }

private void New_Click(object sender, RoutedEventArgs e)
    {
        editor.New_Click(sender, e);
    }

    private void RotationLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        editor.RotationLostFocus(sender, e);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        editor.Save_Click(sender, e);
    }

}

