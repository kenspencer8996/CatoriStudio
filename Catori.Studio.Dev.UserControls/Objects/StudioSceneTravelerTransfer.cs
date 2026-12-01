using System.Windows;
using System.Runtime.CompilerServices;
using ViewDesignerUserControls.ViewModels;
using System.Windows.Controls;
using System.Windows.Media;
using CatoriUCLibrary.Views;
using CatoriApp.Game.Objects.AnimationOnPath;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class StudioSceneTravelerTransfer
{
    private static readonly ConditionalWeakTable<Canvas, Dictionary<long, PersonUC>> Travelers = new();

    public static bool TryRestore(Canvas scene, SceneGeometryViewModel item, out PersonUC? person)
    {
        person = null;
        if (!Travelers.TryGetValue(scene, out var travelers) || !travelers.TryGetValue(item.SceneGeometryId, out var remembered))
        {
            return false;
        }
        GameAnimationHelper.DetachFromParent(remembered);
        remembered.Tag = item;
        remembered.Width = item.Width;
        remembered.Height = item.Height;
        remembered.Visibility = item.IsVisible == false ? Visibility.Collapsed : Visibility.Visible;
        Canvas.SetLeft(remembered, item.X);
        Canvas.SetTop(remembered, item.Y);
        Panel.SetZIndex(remembered, (int)item.ZIndex);
        scene.Children.Add(remembered);
        person = remembered;
        return true;
    }

    public static void RemovePreviewTravelers(Canvas scene)
    {
        foreach (var person in scene.Children.OfType<PersonUC>().Where(person => person.Tag is null).ToList())
        {
            scene.Children.Remove(person);
        }
    }

    public static void Place(PersonUC person, Canvas destination, Point position)
    {
        if (person.Tag is SceneGeometryViewModel origin)
        {
            Travelers.GetOrCreateValue(destination)[origin.SceneGeometryId] = person;
            if (person.Parent is Canvas source)
            {
                Travelers.GetOrCreateValue(source)[origin.SceneGeometryId] = person;
            }
        }
        GameAnimationHelper.DetachFromParent(person);
        // The traveler is a preview instance, not an authored item in the destination scene.
        person.Tag = null;
        person.ContextMenu = null;
        person.RenderTransform = Transform.Identity;
        person.Visibility = Visibility.Visible;
        person.IsDragEnabled = true;
        person.CurrentActivity = default;
        double width = person.ActualWidth > 0 ? person.ActualWidth : person.Width;
        double height = person.ActualHeight > 0 ? person.ActualHeight : person.Height;
        double sceneWidth = destination.ActualWidth > 0 ? destination.ActualWidth : destination.Width;
        double sceneHeight = destination.ActualHeight > 0 ? destination.ActualHeight : destination.Height;
        Canvas.SetLeft(person, Math.Clamp(position.X, 0, Math.Max(0, sceneWidth - width)));
        Canvas.SetTop(person, Math.Clamp(position.Y, 0, Math.Max(0, sceneHeight - height)));
        Panel.SetZIndex(person, 3000);
        destination.Children.Add(person);
    }
}
