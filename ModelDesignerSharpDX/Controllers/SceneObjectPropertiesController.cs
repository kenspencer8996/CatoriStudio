using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class SceneObjectPropertiesController
{
    private readonly SceneObjectPropertiesWindow view;
    public SceneObjectProperties Properties { get; }

    public SceneObjectPropertiesController(SceneObjectPropertiesWindow view, SceneObjectProperties properties)
    {
        this.view = view;
        Properties = properties;
    }

    public void Close()
    {
        view.Close();
    }
}
