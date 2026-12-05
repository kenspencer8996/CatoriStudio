namespace CommunityDesigner.Models;
public sealed record CommunityGenerationOptions(string Name = "New Community", int CrossStreetCount = 2, int EdgeStreetCount = 2, int IndustrialLotCount = 1)
{
    public CommunityStreetSpacing Spacing { get; init; } = new();
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 80)
        {
            throw new ArgumentException("Enter a community name of 1–80 characters.");
        }
        if (CrossStreetCount < 0 || CrossStreetCount > 8 || EdgeStreetCount < 0 || EdgeStreetCount > 8 || IndustrialLotCount < 0 || IndustrialLotCount > 100)
        {
            throw new ArgumentException("Use 0–8 cross streets, 0–8 edge streets and 0–100 industrial lots.");
        }
        _ = CommunityDesigner.Services.CommunityStreetPositions.Rows(Spacing, CrossStreetCount);
        _ = CommunityDesigner.Services.CommunityStreetPositions.Columns(Spacing, EdgeStreetCount);
        if (CrossStreetCount + EdgeStreetCount == 0 && IndustrialLotCount > 0)
        {
            throw new ArgumentException("At least one street is required for industrial lot frontage.");
        }
    }
}
