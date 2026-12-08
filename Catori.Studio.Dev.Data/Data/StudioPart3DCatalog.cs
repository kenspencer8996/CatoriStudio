using CatoriInterfaces.Parts;
namespace Catori.Studio.Dev.Data.Data;
public sealed class StudioPart3DCatalog : IPart3DCatalog
{
    public Part3DProgram Read()
    {
        return new Part3DAssetStore(SqlHelper.GetDatabasePath()).Read();
    }
}
