using System.Globalization;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class AttachmentPointNameController
{
    private readonly AttachmentPointNameWindow view;
    public Point3D LocalPosition { get; }
    public AttachmentPointDefinition? CreatedPoint { get; private set; }
    public string PositionText => string.Format(CultureInfo.CurrentCulture, "X: {0:0.###}    Y: {1:0.###}    Z: {2:0.###}", LocalPosition.X, LocalPosition.Y, LocalPosition.Z);

    public AttachmentPointNameController(AttachmentPointNameWindow view, Point3D localPosition)
    {
        this.view = view;
        LocalPosition = localPosition;
    }

    public void Focus()
    {
        view.AttachmentPointNameInput.Focus();
    }

    public void Save()
    {
        try
        {
            CreatedPoint = new AttachmentPointDefinition
            {
                Name = view.AttachmentPointNameInput.Text,
                X = LocalPosition.X,
                Y = LocalPosition.Y,
                Z = LocalPosition.Z
            };
            view.DialogResult = true;
        }
        catch (ArgumentException error)
        {
            view.AttachmentPointNameError.Text = error.Message;
        }
    }

    public void Cancel()
    {
        view.Close();
    }
}
