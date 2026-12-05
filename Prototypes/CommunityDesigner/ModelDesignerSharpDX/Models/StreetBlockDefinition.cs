using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class StreetBlockDefinition : StreetSettings
{
    // Optional authoring role; geometry and routes remain ordinary native streets.
    public string LayoutRole
    {
        get;
        set;
    } = "";
    private int schemaVersion = 2;
    public int SchemaVersion
    {
        get => schemaVersion;
        set => Set(ref schemaVersion, value);
    }
    private Guid id = Guid.NewGuid();
    public Guid Id
    {
        get => id;
        set => Set(ref id, value);
    }
    private string name = "Street block";
    public string Name
    {
        get => name;
        set => Set(ref name, value);
    }
    private string sourcePath = "";
    public string SourcePath
    {
        get => sourcePath;
        set => Set(ref sourcePath, value);
    }

    public ObservableCollection<StreetDefinition> Streets
    {
        get;
        set;
    } = new();
    public ObservableCollection<StreetConnection> Connections
    {
        get;
        set;
    } = new();

}
