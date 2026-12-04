using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityLayoutGenerator
{
    public static CommunityGenerationPlan Generate(CommunityGenerationOptions options)
    {
        options.Validate();
        var plan = new CommunityGenerationPlan(options);
        CommunityStreetGenerator.Generate(plan);
        CommunityConnectionGenerator.Generate(plan);
        CommunityLotGenerator.Generate(plan);
        _ = CommunityDocument.Read(plan.ToDocument());
        return plan;
    }
}
