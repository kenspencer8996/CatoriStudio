using System.Text;
using System.Text.Json;
using ModelDesignerSharpDX.InternalPaths;
namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
public static class InternalPathDefaultGeneration
{
    public static string Initializers(IEnumerable<string> assetReferences)
    {
        var output = new StringBuilder();
        foreach (string asset in assetReferences.Where(asset => !string.IsNullOrWhiteSpace(asset)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (ControlInternalPathDefaults.Read(asset) is { } definition)
            {
                output.AppendLine("ModelDesignerSharpDX.InternalPaths.ControlInternalPathDefaults.Register(" + JsonSerializer.Serialize(asset) + ", " + JsonSerializer.Serialize(ControlInternalPathPersistence.Write(definition)) + ");");
            }
        }
        return output.ToString();
    }
}
