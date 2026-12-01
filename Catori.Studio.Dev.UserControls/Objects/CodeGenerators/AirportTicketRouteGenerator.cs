namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class AirportTicketRouteGenerator
{
    public static string Apply(string controller, string locationName)
    {
        if (!string.Equals(locationName, "AirportTerminalExterior", StringComparison.Ordinal))
        {
            return controller;
        }
        controller = controller.Replace(
            "long targetSceneId = long.Parse(message.TargetName, System.Globalization.CultureInfo.InvariantCulture);",
            "long targetSceneId = ResolveTicketFlightScene(long.Parse(message.TargetName, System.Globalization.CultureInfo.InvariantCulture));",
            StringComparison.Ordinal);
        controller = controller.Replace(
            "\"FLying_Item_106\", \"\", \"\", ProductionAction.None,",
            "\"FLying_Item_106\", \"\", \"22\", ProductionAction.TransitionToScene,",
            StringComparison.Ordinal);
        int transitionStart = controller.IndexOf("    public void TransitionToScene(long sceneId)", StringComparison.Ordinal);
        int startAnimation = controller.IndexOf("        StartAnimation();", transitionStart, StringComparison.Ordinal);
        const string entryStarts = """
                StartAnimation();
                if (sceneId == 21L)
                {
                    _sessions[_view.FlyingOverMountains3Canvas_Scene_21].StartPath("FLying_Item_106");
                }
                if (sceneId == 22L)
                {
                    _sessions[_view.MountainAirportCanvas_Scene_22].StartPath("BaseLeg_Item_108");
                }
        """;
        controller = controller.Remove(startAnimation, "        StartAnimation();".Length).Insert(startAnimation, entryStarts);
        const string hook = "    partial void OnGeneratedHotspotActivated(string name);";
        return controller.Replace(hook, """
            private long ResolveTicketFlightScene(long authoredTarget)
            {
                if (authoredTarget != 14L)
                {
                    return authoredTarget;
                }
                var ticket = _view.New_Avatar_Item_72.Tickets.LastOrDefault();
                return string.Equals(ticket?.Destination?.Trim(), "Mountains", StringComparison.OrdinalIgnoreCase)
                    ? 21L
                    : authoredTarget;
            }

        """ + hook, StringComparison.Ordinal);
    }
}

