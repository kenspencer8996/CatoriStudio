using System.Windows;

namespace ViewDesignerUserControls.Objects;

public sealed record StudioStatusMessage(string Message, string Title, MessageBoxImage Image);

public static class StudioStatusService
{
    public static event EventHandler<StudioStatusMessage>? StatusChanged;

    public static void Report(
        string message,
        string title = "Catori Studio",
        MessageBoxImage image = MessageBoxImage.Information)
    {
        StatusChanged?.Invoke(null, new StudioStatusMessage(message, title, image));
    }
}

public static class StudioMessageBox
{
    public static MessageBoxResult Show(Window owner, string message, string title)
    {
        return Report(message, title, MessageBoxImage.Information);
    }

    public static MessageBoxResult Show(string message)
    {
        return Report(message, "Catori Studio", MessageBoxImage.Information);
    }

    public static MessageBoxResult Show(string message, string title)
    {
        return Report(message, title, MessageBoxImage.Information);
    }

    public static MessageBoxResult Show(
        string message,
        string title,
        MessageBoxButton buttons)
    {
        return ShowCore(null, message, title, buttons, MessageBoxImage.None);
    }

    public static MessageBoxResult Show(
        string message,
        string title,
        MessageBoxButton buttons,
        MessageBoxImage image)
    {
        return ShowCore(null, message, title, buttons, image);
    }

    public static MessageBoxResult Show(
        Window owner,
        string message,
        string title,
        MessageBoxButton buttons,
        MessageBoxImage image)
    {
        return ShowCore(owner, message, title, buttons, image);
    }

    private static MessageBoxResult ShowCore(
        Window? owner,
        string message,
        string title,
        MessageBoxButton buttons,
        MessageBoxImage image)
    {
        if (buttons == MessageBoxButton.OK)
        {
            return Report(message, title, image);
        }
        return owner == null
            ? MessageBox.Show(message, title, buttons, image)
            : MessageBox.Show(owner, message, title, buttons, image);
    }

    private static MessageBoxResult Report(
        string message,
        string title,
        MessageBoxImage image)
    {
        StudioStatusService.Report(message, title, image);
        return MessageBoxResult.OK;
    }
}
