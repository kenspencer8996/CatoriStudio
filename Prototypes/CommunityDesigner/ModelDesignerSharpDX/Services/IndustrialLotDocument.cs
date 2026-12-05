using System.Text;
using System.Text.Json;
using System.Windows.Media;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class IndustrialLotDocument
{
    private const string Prefix = "lot:";
    public static bool IsLot(string path)
    {
        return path.StartsWith(Prefix, StringComparison.Ordinal);
    }
    public static void Validate(IndustrialLotDefinition lot)
    {
        if (!Enum.IsDefined(lot.LotType))
        {
            throw new ArgumentException("Choose a valid lot type.");
        }
        if (!double.IsFinite(lot.Width) || !double.IsFinite(lot.Depth) || lot.Width <= 0 || lot.Depth <= 0 || lot.Width > 10000 || lot.Depth > 10000)
        {
            throw new ArgumentException("Lot width and depth must be between 0 and 10,000 feet.");
        }
        if (string.IsNullOrWhiteSpace(lot.Color) || ColorConverter.ConvertFromString(lot.Color) is not Color)
        {
            throw new ArgumentException("Choose a valid lot color.");
        }
    }
    public static string Encode(IndustrialLotDefinition lot)
    {
        Validate(lot);
        return Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(lot, ModelJsonContext.Default.IndustrialLotDefinition)));
    }
    public static IndustrialLotDefinition Read(string path)
    {
        if (!IsLot(path))
        {
            throw new ArgumentException("An embedded street lot is required.");
        }
        var lot = JsonSerializer.Deserialize(Encoding.UTF8.GetString(Convert.FromBase64String(path[Prefix.Length..])), ModelJsonContext.Default.IndustrialLotDefinition) ?? throw new ArgumentException("Invalid street lot.");
        Validate(lot);
        return lot;
    }
}
