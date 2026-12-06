using System;
using System.Globalization;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class TravelerArrivalGenerator
{
    public static (double X, double Y) ResolvePosition(double x, double y, System.Collections.Generic.IEnumerable<(double X, double Y)> points)
    {
        var drawn = System.Linq.Enumerable.ToArray(points);
        return drawn.Length == 0 ? (x, y)
            : (System.Linq.Enumerable.Min(drawn, point => point.X), System.Linq.Enumerable.Min(drawn, point => point.Y));
    }

    public static string RenderView(string viewNamespace, string viewName, string canvasName, long sceneId,
        double x, double y, double width, double height, string? revealControlName = null)
    {
        string binding = string.IsNullOrWhiteSpace(revealControlName) ? string.Empty
            : TravelerRevealBindingGenerator.RenderArrival(revealControlName, canvasName, sceneId);
        return ViewTemplate.Replace("{{revealbinding}}", binding).Replace("{{namespace}}", viewNamespace).Replace("{{view}}", viewName)
            .Replace("{{canvas}}", canvasName).Replace("{{scene}}", sceneId.ToString(CultureInfo.InvariantCulture))
            .Replace("{{x}}", x.ToString(CultureInfo.InvariantCulture)).Replace("{{y}}", y.ToString(CultureInfo.InvariantCulture))
            .Replace("{{width}}", width.ToString(CultureInfo.InvariantCulture)).Replace("{{height}}", height.ToString(CultureInfo.InvariantCulture));
    }

    public static string RenderRuntime()
    {
        return RuntimeTemplate;
    }

    private const string ViewTemplate = """
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using CatoriUCLibrary.Views;
using CatoriApp.Game.Objects;

namespace {{namespace}};

public sealed partial class {{view}}
{
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void RegisterTravelerDestination()
    {
        TravelerNavigation.Register("{{namespace}}.{{view}}", () =>
        {
            var view = new {{view}}();
            return (view, view.ReceiveTraveler);
        });
    }

    public void ReceiveTraveler(PersonUC traveler)
    {
        _controllerNavigation?.ClearSelection();
        {{revealbinding}}
        _controller.TransitionToScene({{scene}}L);
        if (traveler.Parent is Canvas source)
        {
            source.Children.Remove(traveler);
        }
        foreach (var scene in MainCanvas.Children.OfType<Canvas>())
        {
            foreach (var placeholder in scene.Children.OfType<PersonUC>()
                .Where(person => !ReferenceEquals(person, traveler)
                    && (person.Role == PersonRole.Avatar || person.Role == PersonRole.Passenger)
                    && !person.Name.StartsWith("Pilot", StringComparison.Ordinal)).ToArray())
            {
                scene.Children.Remove(placeholder);
            }
        }
        {{canvas}}.Children.Add(traveler);
        traveler.Width = {{width}};
        traveler.Height = {{height}};
        traveler.Visibility = Visibility.Visible;
        traveler.CurrentActivity = PersonActivity.Idle;
        Canvas.SetLeft(traveler, {{x}});
        Canvas.SetTop(traveler, {{y}});
    }

    private void ReturnTravelerToAirport_Click(object sender, RoutedEventArgs e)
    {
        Window? owner = Owner;
        while (owner != null && owner is not CatoriApp.Game.Views.AirportTerminalExterior.AirportTerminalExteriorView)
        {
            owner = owner.Owner;
        }
        if (owner is not CatoriApp.Game.Views.AirportTerminalExterior.AirportTerminalExteriorView airport)
        {
            return;
        }
        var traveler = TravelerNavigation.FindTraveler(this);
        _controllerNavigation?.ClearSelection();
        airport.ReturnFromDestination(traveler);
        _controller.Dispose();
        Closing -= View_Closing;
        Close();
    }
}
""";

    private const string RuntimeTemplate = """
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using CatoriUCLibrary.Views;

namespace CatoriApp.Game.Objects;

public static class TravelerNavigation
{
    private static readonly Dictionary<string, Func<(Window Window, Action<PersonUC> Receive)>> Destinations = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<Window, PersonUC> Travelers = new();

    public static void Register(string name, Func<(Window Window, Action<PersonUC> Receive)> factory)
    {
        Destinations[name] = factory;
        string shortName = name.Split('.')[^1];
        Destinations[shortName] = factory;
        Destinations[shortName.EndsWith("View", StringComparison.Ordinal) ? shortName[..^4] : shortName] = factory;
    }

    public static PersonUC? FindTraveler(Window owner)
    {
        if (Travelers.TryGetValue(owner, out var traveler))
        {
            return traveler;
        }
        return People(owner.Content as DependencyObject)
            .FirstOrDefault(person => person.Role == PersonRole.Passenger)
            ?? People(owner.Content as DependencyObject).FirstOrDefault(person => person.Role == PersonRole.Avatar
                && !person.Name.StartsWith("Pilot", StringComparison.Ordinal));
    }

    private static IEnumerable<PersonUC> People(DependencyObject? element)
    {
        if (element is PersonUC person)
        {
            yield return person;
            yield break;
        }
        // Cockpit displays and other control internals are not the traveling avatar.
        if (element is UserControl)
        {
            yield break;
        }
        if (element is Panel panel)
        {
            foreach (UIElement child in panel.Children)
            {
                foreach (var nested in People(child))
                {
                    yield return nested;
                }
            }
        }
        else if (element is Viewbox viewbox)
        {
            foreach (var nested in People(viewbox.Child))
            {
                yield return nested;
            }
        }
        else if (element is Decorator decorator)
        {
            foreach (var nested in People(decorator.Child))
            {
                yield return nested;
            }
        }
        else if (element is ContentControl content)
        {
            foreach (var nested in People(content.Content as DependencyObject))
            {
                yield return nested;
            }
        }
    }

    public static Window Open(string target, Window owner)
    {
        return Open(target, owner, FindTraveler(owner));
    }

    public static Window Open(string target, Window owner, PersonUC? traveler)
    {
        if (!Destinations.TryGetValue(target, out var factory))
        {
            throw new InvalidOperationException("Regenerate destination view before traveling to " + target);
        }
        var destination = factory();
        destination.Window.Owner = owner;
        destination.Window.Show();
        if (traveler != null)
        {
            destination.Receive(traveler);
            Travelers[destination.Window] = traveler;
            destination.Window.Closed += (_, _) => Travelers.Remove(destination.Window);
        }
        return destination.Window;
    }
}
""";
}



