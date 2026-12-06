using System.Text.Json;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathDocument
{
    public static ControlInternalPathDefinition Clone(ControlInternalPathDefinition source)
    {
        return JsonSerializer.Deserialize(JsonSerializer.Serialize(source, ControlInternalPathJsonContext.Default.ControlInternalPathDefinition), ControlInternalPathJsonContext.Default.ControlInternalPathDefinition)!;
    }
}
