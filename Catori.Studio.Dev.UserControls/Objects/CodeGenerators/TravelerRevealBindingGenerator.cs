using System.Globalization;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class TravelerRevealBindingGenerator
{
    public static string RenderArrival(string controlName, string canvasName, long sceneId)
    {
        string scene = sceneId.ToString(CultureInfo.InvariantCulture);
        return $$"""
        if ({{controlName}} != null)
        {
            var authoredTraveler = {{controlName}};
            _controller.PrepareTravelerPathBinding();
            double authoredWidth = authoredTraveler.Width;
            double authoredHeight = authoredTraveler.Height;
            double authoredLeft = Canvas.GetLeft(authoredTraveler);
            double authoredTop = Canvas.GetTop(authoredTraveler);
            CatoriApp.Game.Objects.AnimationOnPath.GameAnimationHelper.DetachFromParent(traveler);
            CatoriApp.Game.Objects.AnimationOnPath.GameAnimationHelper.DetachFromParent(authoredTraveler);
            {{controlName}} = traveler;
            UnregisterName("{{controlName}}");
            RegisterName("{{controlName}}", traveler);
            traveler.Width = authoredWidth;
            traveler.Height = authoredHeight;
            traveler.RenderTransform = System.Windows.Media.Transform.Identity;
            traveler.Visibility = Visibility.Collapsed;
            traveler.CurrentActivity = default;
            Canvas.SetLeft(traveler, authoredLeft);
            Canvas.SetTop(traveler, authoredTop);
            {{canvasName}}.Children.Add(traveler);
            _controller.CompleteTravelerPathBinding({{scene}}L);
            return;
        }
""";
    }

    public static string AddControllerSupport(string controller, string cleanup)
    {
        const string marker = "private void SetupAnimations()";
        if (!controller.Contains(marker, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The controller template requires SetupAnimations for traveler path binding.");
        }
        string methods = $$"""
    public void PrepareTravelerPathBinding()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException("Path controller");
        }
        {{cleanup}}
        foreach (var canvas in _sessions.Keys.ToArray())
        {
            _sessions[canvas].Dispose();
            _sessions[canvas] = new PathAnimationSession();
        }
    }

    public void CompleteTravelerPathBinding(long sceneId)
    {
        SetupAnimations();
        TransitionToScene(sceneId);
    }

    private void SetupAnimations()
""";
        return controller.Replace(marker, methods, StringComparison.Ordinal);
    }
}
