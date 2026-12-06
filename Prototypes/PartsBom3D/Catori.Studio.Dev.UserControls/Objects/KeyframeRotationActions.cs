using System.Text.Json;
using System.Text.Json.Nodes;
using CatoriUCLibrary.Views.Airliner3D;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class KeyframeRotationActions
{
    public static void Apply(JsonObject frame, string controlName, Airplane3DUC airplane,
        double originalRoll, double originalPitch, double originalHeading, string? legacyName = null)
    {
        var controls = frame["Actions"]!.AsArray();
        var matching = controls.OfType<JsonObject>().Where(node => string.Equals(node["ControlName"]?.GetValue<string>(),
            controlName, StringComparison.OrdinalIgnoreCase)
            || legacyName is not null && string.Equals(node["ControlName"]?.GetValue<string>(), legacyName, StringComparison.OrdinalIgnoreCase)).ToArray();
        // Multiple payloads are legal. Update the last action for each channel in execution order.
        foreach (var axis in Enum.GetValues<RotationAxis>())
        {
            double value = axis switch
            {
                RotationAxis.Roll => airplane.PreviewRoll,
                RotationAxis.Pitch => airplane.PreviewPitch,
                _ => airplane.PreviewHeading
            };
            double original = axis switch
            {
                RotationAxis.Roll => originalRoll,
                RotationAxis.Pitch => originalPitch,
                _ => originalHeading
            };
            if (Math.Abs(Math.IEEERemainder(value - original, 360)) < 0.000001)
            {
                continue;
            }
            JsonObject? selectedControl = null;
            JsonObject? selectedPayload = null;
            JsonObject? selectedAction = null;
            foreach (var control in matching)
            {
                var payload = JsonNode.Parse(control["ActionJson"]!.GetValue<string>())!.AsObject();
                foreach (var action in payload["Actions"]!.AsArray().OfType<JsonObject>())
                {
                    if (Matches(action["Action"], axis))
                    {
                        selectedControl = control;
                        selectedPayload = payload;
                        selectedAction = action;
                    }
                }
            }
            if (selectedControl is null)
            {
                selectedControl = matching.LastOrDefault();
                if (selectedControl is null)
                {
                    selectedControl = new JsonObject { ["ControlName"] = controlName, ["ActionJson"] = "{\"Actions\":[]}" };
                    controls.Add(selectedControl);
                    matching = new[] { selectedControl };
                }
                selectedPayload = JsonNode.Parse(selectedControl["ActionJson"]!.GetValue<string>())!.AsObject();
                var actions = selectedPayload["Actions"]!.AsArray();
                selectedAction = new JsonObject
                {
                    ["Order"] = actions.OfType<JsonObject>().Select(action => action["Order"]?.GetValue<int>() ?? 0).DefaultIfEmpty(-1).Max() + 1,
                    // Existing Mapper default for new airplane actions.
                    ["Duration"] = 2.0
                };
                actions.Add(selectedAction);
            }
            selectedAction!["Action"] = axis switch
            {
                RotationAxis.Roll => value < 0 ? "BankLeft" : "BankRight",
                RotationAxis.Pitch => value < 0 ? "NoseDown" : "NoseUp",
                _ => "SetHeading"
            };
            selectedAction["Angle"] = axis == RotationAxis.Heading ? value : Math.Abs(value);
            selectedControl["ActionJson"] = selectedPayload!.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }
    }

    private static bool Matches(JsonNode? action, RotationAxis axis)
    {
        string value = action?.ToString() ?? "";
        return axis switch
        {
            RotationAxis.Roll => value is "BankLeft" or "BankRight" or "InvertLeft" or "InvertRight" or "0" or "1" or "2" or "3",
            RotationAxis.Pitch => value is "NoseUp" or "NoseDown" or "9" or "10",
            _ => value is "SetHeading" or "16"
        };
    }
}
