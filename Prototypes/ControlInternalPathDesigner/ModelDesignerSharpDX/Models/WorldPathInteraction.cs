using System.Windows.Media.Media3D;
namespace ModelDesignerSharpDX.Models;
public sealed record WorldPathInteraction(Point3D Position, string Action, string ParametersJson = "", double Radius = 2);
