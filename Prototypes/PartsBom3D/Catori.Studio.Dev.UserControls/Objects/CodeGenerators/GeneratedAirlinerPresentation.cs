using System.Globalization;
using System.Xml;
using Catori.Studio.Dev.UserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class GeneratedAirlinerPresentation
{
    public static string Render(
        string name,
        bool facingRight,
        double bankDegrees = 0,
        bool initialGearRetracted = false,
        bool alignWithPath = true,
        bool preserveSizeOnPath = true,
        bool showRotationalAxis = false
    )
    {
        XmlConvert.VerifyNCName(name);
        string bank = bankDegrees.ToString(CultureInfo.InvariantCulture);
        string heading = facingRight ? "0" : "180";
        string width = AirlinerScenePresentation.CameraWidth.ToString(CultureInfo.InvariantCulture);
        return $"        this.@{name}.SetRoll({bank});"
            + Environment.NewLine
            + $"        this.@{name}.SetHeading({heading});"
            + Environment.NewLine
            + $"        this.@{name}.ConfigureSceneCamera({width} * System.Math.Max(1, this.@{name}.Width / this.@{name}.Height));"
            + Environment.NewLine
            + $"        this.@{name}.InitialLandingGearRetracted = {initialGearRetracted.ToString().ToLowerInvariant()};"
            + Environment.NewLine
            + $"        this.@{name}.AlignWithPath = {alignWithPath.ToString().ToLowerInvariant()};"
            + Environment.NewLine
            + $"        this.@{name}.PreserveSizeOnPath = {preserveSizeOnPath.ToString().ToLowerInvariant()};"
            + Environment.NewLine
            + $"        this.@{name}.ShowRotationalAxis = {showRotationalAxis.ToString().ToLowerInvariant()};"
            + Environment.NewLine
            + RenderTaxiOrientation(name);
    }

    private static string RenderTaxiOrientation(string name)
    {
        return $$"""
            this.@{{name}}.Loaded += (_, _) => this.@{{name}}.AttachPathOrientation();
            """;
    }
}
