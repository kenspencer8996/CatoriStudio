using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
namespace ModelDesignerSharpDX.Services;
public static class SceneDeleteInput
{
    public static bool IsEditingText()
    {
        return FocusedAncestor<TextBoxBase>() is not null || FocusedAncestor<PasswordBox>() is not null || FocusedAncestor<DataGridCell>() is { IsEditing: true };
    }
    public static T? FocusedAncestor<T>() where T : DependencyObject
    {
        for (var element = Keyboard.FocusedElement as DependencyObject; element is not null; element = (element is Visual ? VisualTreeHelper.GetParent(element) : null) ?? LogicalTreeHelper.GetParent(element))
        {
            if (element is T match)
            {
                return match;
            }
        }
        return null;
    }
}
