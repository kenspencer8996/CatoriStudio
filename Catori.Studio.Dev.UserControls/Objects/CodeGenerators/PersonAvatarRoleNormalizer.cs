using System.Text.Json.Nodes;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class PersonAvatarRoleNormalizer
{
    public static string Apply(string json, string role)
    {
        var settings = JsonNode.Parse(json) as JsonObject
            ?? throw new InvalidOperationException("Avatar settings must be a JSON object.");
        settings["PersonRole"] = role;
        return settings.ToJsonString();
    }
}
