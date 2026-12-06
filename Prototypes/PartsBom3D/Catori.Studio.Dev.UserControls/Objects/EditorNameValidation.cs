using System.IO;
using System.Windows;

namespace Catori.Studio.Dev.UserControls.Objects;

/// <summary>Editor-invoked validation. Never changes the supplied name.</summary>
public static class EditorNameValidation
{
    public static bool Validate(Window? owner, string? name, string label, bool fileName = false)
    {
        string? error = GetError(name, label, fileName);
        if (error == null)
        {
            return true;
        }
        if (owner == null)
        {
            MessageBox.Show(error, "Name", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show(owner, error, "Name", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        return false;
    }

    public static string? GetError(string? name, string label, bool fileName = false)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return label + " cannot be blank.";
        }
        if (fileName && (name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
        {
            return label + " contains characters that cannot be used in its keyframe file or folder name.";
        }
        return null;
    }
}
