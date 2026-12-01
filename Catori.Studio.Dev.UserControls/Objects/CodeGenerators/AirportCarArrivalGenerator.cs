using System.Globalization;
using System.Windows.Media;
using CatoriApp.Game.Objects.AnimationOnPath;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

/// <summary>Generates the beach airport's traveling-avatar hide/reveal sequence.</summary>
public static class AirportCarArrivalGenerator
{
    public static string Apply(string controller, bool enabled)
    {
        if (!enabled)
        {
            return controller;
        }
        const string anchor = "        _sceneIndex = nextIndex;";
        if (!controller.Contains(anchor, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The controller template requires its scene-index assignment for car arrival.");
        }
        const string completion = "        OnGeneratedAnimationCompleted(message);";
        if (!controller.Contains(completion, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The controller template requires its animation completion hook for car arrival.");
        }
        return controller.Replace(anchor, anchor + Environment.NewLine + "        PrepareBeachCarArrival();", StringComparison.Ordinal)
            .Replace(completion, "        CompleteBeachCarArrival(message);" + Environment.NewLine + completion, StringComparison.Ordinal);
    }

    public static string Render(string controllerName, string? canvasName, string? carName, string? pathName, string? pathData = null)
    {
        if (canvasName == null || carName == null || pathName == null)
        {
            return $$"""
                namespace CatoriApp.Game.Controllers;

                public sealed partial class {{controllerName}}
                {
                }
                """;
        }
        var arrivalPath = PathGeometry.CreateFromGeometry(Geometry.Parse(LayoutItemPathSetSerializer.GetFirstPath(pathData)));
        arrivalPath.GetPointAtFractionLength(1, out var endpoint, out _);
        string arrivalX = endpoint.X.ToString("R", CultureInfo.InvariantCulture);
        string arrivalY = endpoint.Y.ToString("R", CultureInfo.InvariantCulture);
        return $$"""
            using System;
            using System.Windows;
            using System.Windows.Controls;
            using System.Windows.Media;
            using CatoriApp.Core.Objects.Arguments;
            using CatoriApp.Game.Objects;
            using CatoriApp.Game.Objects.AnimationOnPath;
            using CatoriUCLibrary.Views;

            namespace CatoriApp.Game.Controllers;

            public sealed partial class {{controllerName}}
            {
                private PersonUC? beachCarTraveler;

                private void PrepareBeachCarArrival()
                {
                    beachCarTraveler = null;
                    if (_disposed || _sceneIds[_sceneIndex] != 18L)
                    {
                        return;
                    }
                    var traveler = TravelerNavigation.FindTraveler(_view);
                    if (traveler == null)
                    {
                        return;
                    }
                    _inputNavigation?.ClearSelection();
                    traveler.Visibility = Visibility.Collapsed;
                    GameAnimationHelper.DetachFromParent(traveler);
                    _view.{{canvasName}}.Children.Add(traveler);
                    beachCarTraveler = traveler;
                }

                private void CompleteBeachCarArrival(AnimationCompleteMessage message)
                {
                    if (_disposed || _sceneIds[_sceneIndex] != 18L || beachCarTraveler == null
                        || !string.Equals(message.AnimationName, "{{pathName}}", StringComparison.Ordinal)
                        || !ReferenceEquals(message.Part, _view.{{carName}}))
                    {
                        return;
                    }
                    var traveler = beachCarTraveler;
                    beachCarTraveler = null;
                    var scene = _view.{{canvasName}};
                    var car = _view.{{carName}};
                    scene.UpdateLayout();
                    double carWidth = car.ActualWidth > 0 ? car.ActualWidth : car.Width;
                    double carHeight = car.ActualHeight > 0 ? car.ActualHeight : car.Height;
                    // The car may already be attached to its departure path host. Use the completed authored path endpoint.
                    traveler.BeginAnimation(Canvas.LeftProperty, null);
                    traveler.BeginAnimation(Canvas.TopProperty, null);
                    traveler.RenderTransform = Transform.Identity;
                    double width = traveler.Width > 0 && double.IsFinite(traveler.Width) ? traveler.Width : 120;
                    double height = traveler.Height > 0 && double.IsFinite(traveler.Height) ? traveler.Height : 160;
                    double sceneWidth = scene.ActualWidth > 0 ? scene.ActualWidth : 1920;
                    double sceneHeight = scene.ActualHeight > 0 ? scene.ActualHeight : 1080;
                    Canvas.SetLeft(traveler, Math.Clamp({{arrivalX}} - width / 2, 0, Math.Max(0, sceneWidth - width)));
                    Canvas.SetTop(traveler, Math.Clamp({{arrivalY}} + carHeight / 2 - height, 0, Math.Max(0, sceneHeight - height)));
                    Panel.SetZIndex(traveler, 3001);
                    traveler.CurrentActivity = PersonActivity.Idle;
                    traveler.Visibility = Visibility.Visible;
                    _inputNavigation?.SelectTraveler(traveler);
                }
            }
            """;
    }
}
