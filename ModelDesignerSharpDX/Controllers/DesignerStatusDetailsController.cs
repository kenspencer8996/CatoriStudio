using System.Windows;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class DesignerStatusDetailsController
{
    private readonly DesignerStatusDetailsWindow view;
    public string Details { get; }

    public DesignerStatusDetailsController(DesignerStatusDetailsWindow view, string details)
    {
        this.view = view;
        Details = details;
    }

    public void Copy()
    {
        try
        {
            Clipboard.SetText(Details);
            view.DiagnosticCopyStatus.Text = "Copied all diagnostic details.";
        }
        catch (System.Runtime.InteropServices.ExternalException error)
        {
            CatoriShared.Diagnostics.GameSafetyLog.Error("Studio.Designer", "Copy diagnostic details", error);
            view.DiagnosticCopyStatus.Text = "Clipboard is busy. Select the text and press Ctrl+C, or try Copy again.";
        }
    }

    public void Close()
    {
        view.Close();
    }
}
