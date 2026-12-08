using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class StreetPresets
{
    public static string[] Types => new[] { "Residential", "Industrial", "Commercial", "Main street", "Highway", "Private road", "Resort", "Parking lot access road" };
    public static void Apply(StreetDefinition street, string type)
    {
        street.StreetType = type;
        street.Lanes = type == "Highway" ? 4 : 2;
        street.LaneWidth = type is "Private road" or "Resort" ? 10 : 12;
        street.Width = street.Lanes * street.LaneWidth;
        street.ShoulderWidth = type == "Highway" ? 8 : 2;
        street.SidewalkSides = type is "Highway" or "Private road" ? "Neither" : "Both";
        street.GreenSpaceWidth = type == "Resort" ? 10 : 4;
        street.TrafficDirection = "Two-way";
        street.CenterlineStyle = "Double";
        street.Name = type + " street";
    }
    public static StreetBlockDefinition Create(string shape)
    {
        var block = new StreetBlockDefinition { Name = shape };
        if (shape is "T-intersection" or "Intersection")
        {
            int count = shape == "Intersection" ? 4 : 3;
            for (int i = 0; i < count; i++)
            {
                double angle = i * Math.PI / 2;
                var street = new StreetDefinition { Name = "Arm " + (i + 1) };
                street.Centerline.Points.Clear();
                street.Centerline.Points.Add(new() { X = Math.Cos(angle) * 300, Y = Math.Sin(angle) * 300 });
                street.Centerline.Points.Add(new() { X = Math.Cos(angle) * 30, Y = Math.Sin(angle) * 30 });
                block.Streets.Add(street);
            }
            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    block.Connections.Add(new() { FromStreetId = block.Streets[i].Id, ToStreetId = block.Streets[j].Id, ToEnd = true, Kind = shape });
                }
            }
        }
        else if (shape == "Rectangular block")
        {
            for (int i = 0; i < 4; i++)
            {
                double x = i is 1 or 2 ? 400 : 0;
                double y = i >= 2 ? 300 : 0;
                double ex = (i + 1) % 4 is 1 or 2 ? 400 : 0;
                double ey = (i + 1) % 4 >= 2 ? 300 : 0;
                var street = new StreetDefinition { Name = "Block side " + (i + 1) };
                street.Centerline.Points.Clear();
                street.Centerline.Points.Add(new() { X = x, Y = y });
                street.Centerline.Points.Add(new() { X = ex, Y = ey });
                block.Streets.Add(street);
            }
            for (int i = 0; i < 4; i++)
            {
                block.Connections.Add(new() { FromStreetId = block.Streets[i].Id, ToStreetId = block.Streets[(i + 1) % 4].Id });
            }
        }
        else
        {
            var street = new StreetDefinition { Name = shape, CulDeSac = shape == "Cul-de-sac", Curved = shape == "Curved street" };
            if (street.Curved)
            {
                street.Centerline.Points.Insert(1, new() { X = 150, Y = 75, Z = 5 });
            }
            block.Streets.Add(street);
        }
        return block;
    }
}
