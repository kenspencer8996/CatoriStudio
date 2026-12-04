using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class BuildingWallDefinition : BuildingSettings
{
    private Guid id = Guid.NewGuid();
    public Guid Id
    {
        get => id;
        set => Set(ref id, value);
    }
    private bool inheritFront = true;
    public bool InheritFront
    {
        get => inheritFront;
        set => Set(ref inheritFront, value);
    }
    private BuildingWallAppearance appearance = BuildingWallAppearance.Smooth;
    public BuildingWallAppearance Appearance
    {
        get => appearance;
        set => Set(ref appearance, value);
    }
    private string color = "";
    public string Color
    {
        get => color;
        set => Set(ref color, value);
    }
    private string texturePath = "";
    public string TexturePath
    {
        get => texturePath;
        set
        {
            if (Set(ref texturePath, value))
            {
                TextureData = "";
            }
        }
    }
    public string TextureData
    {
        get;
        set;
    } = "";
}
