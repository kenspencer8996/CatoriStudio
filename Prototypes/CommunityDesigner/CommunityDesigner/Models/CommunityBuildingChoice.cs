using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace CommunityDesigner.Models;
public sealed record CommunityBuildingChoice(string Path, string Label, string Type, BuildingDefinition? Definition, Rect3D Bounds);
