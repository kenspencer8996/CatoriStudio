using System.Windows;
using ModelDesignerSharpDX.Models;
namespace CommunityDesigner.Models;
// Planning data only. The scene contains ordinary WorldModelInstance streets.
public sealed record CommunityPlannedStreet(WorldModelInstance Instance, StreetBlockDefinition Definition, Rect Footprint, bool IsJunction);
