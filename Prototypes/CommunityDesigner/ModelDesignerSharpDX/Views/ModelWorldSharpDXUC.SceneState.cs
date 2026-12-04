using System.Windows;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    public static readonly DependencyProperty SceneDefinitionJsonProperty = DependencyProperty.Register(
        nameof(SceneDefinitionJson), typeof(string), typeof(ModelWorldSharpDXUC), new PropertyMetadata("", SceneStateChanged));
    public string SceneDefinitionJson
    {
        get => (string)GetValue(SceneDefinitionJsonProperty);
        set => SetValue(SceneDefinitionJsonProperty, value);
    }
    private static void SceneStateChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var world = (ModelWorldSharpDXUC)sender;
        WorldSceneState.Load(world, (string)e.NewValue);
        world.hasFramedWorld = true;
    }
}
