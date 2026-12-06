using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Catori.Studio.Dev.Views.VisualDesigners;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AvatarPartType
{
    Body,
    Head,
    LeftUpperArm,
    LeftLowerArm,
    RightUpperArm,
    RightLowerArm,
    LeftUpperLeg,
    LeftLowerLeg,
    RightUpperLeg,
    RightLowerLeg,
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AvatarSelectionShape
{
    Polygon,
    Rectangle,
    Ellipse,
}

public sealed class AvatarPoint
{
    public double X { get; set; }
    public double Y { get; set; }

    public AvatarPoint() { }

    public AvatarPoint(double x, double y)
    {
        X = x;
        Y = y;
    }
}

public sealed class AvatarPartDefinition
{
    public string Name { get; set; } = string.Empty;
    public string SourceImagePath { get; set; } = string.Empty;
    public string CleanedImagePath { get; set; } = string.Empty;
    public AvatarSelectionShape SelectionShape { get; set; } = AvatarSelectionShape.Polygon;
    public double SelectionRotationDegrees { get; set; }
    public List<AvatarPoint> Polygon { get; set; } = [];
    public double PivotSourceX { get; set; }
    public double PivotSourceY { get; set; }
    public double EndJointSourceX { get; set; }
    public double EndJointSourceY { get; set; }
    public double InitialAngle { get; set; }
    public bool HasPivot { get; set; }
    public bool HasEndJoint { get; set; }
    public bool IsComplete { get; set; }
    public int OriginalX { get; set; }
    public int OriginalY { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int ZOrder { get; set; }

    [JsonIgnore]
    public bool HasSelection =>
        SelectionShape == AvatarSelectionShape.Polygon ? Polygon.Count >= 3 : Polygon.Count >= 2;

    [JsonIgnore]
    public string Status => IsComplete
        ? "Complete"
        : HasSelection
            ? (HasPivot ? "Ready to Complete" : "Needs Pivot")
            : "Not Defined";
}

public sealed class AvatarProject
{
    public int SchemaVersion { get; set; } = 1;
    public string Name { get; set; } = "New Visual Object";
    public string VisualObjectType { get; set; } = string.Empty;
    public string SourceImagePath { get; set; } = string.Empty;
    public List<string> SourceImagePaths { get; set; } = [];
    public string ExportFolder { get; set; } = string.Empty;
    public Dictionary<string, AvatarPartDefinition> Parts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string SelectedPart { get; set; } = string.Empty;
    public string? OverlayPart { get; set; }
    public double OverlayOpacity { get; set; } = .35;
    public string CleanupBackground { get; set; } = "Dark";

    public void EnsureParts(IEnumerable<string> partNames)
    {
        foreach (string partName in partNames.Where(name => !string.IsNullOrWhiteSpace(name)))
        {
            string normalizedName = partName.Trim();
            if (!Parts.ContainsKey(normalizedName))
            {
                Parts[normalizedName] = new AvatarPartDefinition
                {
                    Name = normalizedName,
                    ZOrder = Parts.Count,
                };
            }
        }
        if (string.IsNullOrWhiteSpace(SelectedPart) || !Parts.ContainsKey(SelectedPart))
        {
            SelectedPart = Parts.Keys.FirstOrDefault() ?? string.Empty;
        }
    }

    public static AvatarProject Load(string path)
    {
        var project =
            JsonSerializer.Deserialize<AvatarProject>(File.ReadAllText(path), JsonOptions)
            ?? throw new InvalidDataException("Avatar project was empty.");
        if (
            project.SourceImagePaths.Count == 0
            && !string.IsNullOrWhiteSpace(project.SourceImagePath)
        )
            project.SourceImagePaths.Add(project.SourceImagePath);
        foreach (var pair in project.Parts)
        {
            pair.Value.Name = pair.Key;
            if (string.IsNullOrWhiteSpace(pair.Value.SourceImagePath))
            {
                pair.Value.SourceImagePath = project.SourceImagePath;
            }
        }
        return project;
    }

    public void Save(string path) =>
        File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };
}

public sealed class AvatarExportMetadata
{
    public int SchemaVersion { get; set; } = 1;
    public string Name { get; set; } = string.Empty;
    public string SourceImage { get; set; } = string.Empty;
    public List<AvatarExportPart> Parts { get; set; } = [];
}

public sealed class AvatarExportPart
{
    public AvatarPartType PartType { get; set; }
    public string PngFilename { get; set; } = string.Empty;
    public string SourceImage { get; set; } = string.Empty;
    public int OriginalX { get; set; }
    public int OriginalY { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double PivotX { get; set; }
    public double PivotY { get; set; }
    public double EndJointX { get; set; }
    public double EndJointY { get; set; }
    public bool HasEndJoint { get; set; }
    public double? Offset { get; set; }
    public double? InitialAngle { get; set; }
    public int ZOrder { get; set; }
}
