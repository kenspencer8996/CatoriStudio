namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class PathAnimationAnchorGenerator
{
    public static string Apply(string registration, string controlType)
    {
        // Studio keeps people on their feet and centers vehicles on the authored path.
        if (controlType == "PersonUC")
        {
            return registration;
        }
        string result = registration.Replace("ControlAnchorOnPath = new Point(0.5, 1)",
            "ControlAnchorOnPath = new Point(0.5, 0.5)", StringComparison.Ordinal);
        if (controlType == "Airplane3DUC")
        {
            const string anchor = "ControlAnchorOnPath = ";
            if (!result.Contains(anchor, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Airliner path registration must declare its control anchor.");
            }
            result = result.Replace(anchor, "PreserveControlSizeOnHandoff = true," + Environment.NewLine + "ControlAnchorOnPath = ", StringComparison.Ordinal);
        }
        return result;
    }
}
