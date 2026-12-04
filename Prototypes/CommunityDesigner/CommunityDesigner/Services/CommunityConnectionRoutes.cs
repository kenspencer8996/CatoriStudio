using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityConnectionRoutes
{
    public static List<WorldPathDefinition> Generate(CommunityConnection link, StreetDefinition from, StreetDefinition to)
    {
        var block = new StreetBlockDefinition { Name = "Community connection" };
        block.Streets.Add(from);
        block.Streets.Add(to);
        block.Connections.Add(new StreetConnection { Id = link.Id, FromStreetId = link.FromStreetId, FromEnd = link.FromEnd, ToStreetId = link.ToStreetId, ToEnd = link.ToEnd });
        StreetValidation.Validate(block);
        return StreetPathGeneration.Generate(block, link.Id, Transform3D.Identity).Where(p => p.StreetPathKey.StartsWith(link.Id + ":", StringComparison.Ordinal)).ToList();
    }
}
