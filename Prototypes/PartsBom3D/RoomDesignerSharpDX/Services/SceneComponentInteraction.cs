using System.Windows;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using RoomDesignerSharpDX.Views;

namespace RoomDesignerSharpDX.Services;

public sealed class SceneComponentInteraction
{
    private readonly StudioRoomSharpDXUC scene;
    private readonly DispatcherTimer idle = new() { Interval = TimeSpan.FromMilliseconds(160) };
    private SceneComponentDefinition? component;
    private ModelPlacement? avatar;
    private Point3D? last;
    private Point start;
    private bool moved;
    private Guid? originalParent;
    private Point3D originalPosition;
    private int originalLevel;
    public bool IsDragging => component is not null || avatar is not null;
    public event Action<string>? Status;

    public SceneComponentInteraction(StudioRoomSharpDXUC scene)
    {
        this.scene = scene;
        idle.Tick += (_, _) => PauseWalking();
    }

    public bool Begin(Point pointer, bool editing)
    {
        Cancel();
        var hit = scene.Designer.Viewport.FindHits(pointer).OrderBy(hit => hit.Distance).FirstOrDefault();
        var pickedAvatar = AvatarPicking.Find(scene.Designer.Viewport, scene.Models, pointer, hit?.Distance ?? double.PositiveInfinity);
        if (hit is null && pickedAvatar is null)
        {
            return false;
        }
        if (!editing && scene.Components.ActivateKiosk(hit?.ModelHit))
        {
            return true;
        }
        component = pickedAvatar is null ? scene.Components.FindHit(hit!.ModelHit) : null;
        if (pickedAvatar is not null)
        {
            avatar = pickedAvatar;
            scene.Models.Select(avatar);
            scene.Components.Select(null);
        }
        else if (component is not null)
        {
            scene.Components.Select(component);
            scene.Models.Select(null);
            if (!editing && component.Kind != SceneComponentKind.Item)
            {
                component = null;
                return false;
            }
            originalParent = component.ParentId;
            originalPosition = new Point3D(component.X, component.Y, component.Z);
            originalLevel = component.Level;
        }
        else if (scene.Models.SelectHit(hit!.ModelHit))
        {
            scene.Components.Select(null);
            avatar = scene.Models.Selected;
            if (avatar is null)
            {
                return editing;
            }
        }
        else
        {
            return false;
        }
        start = pointer;
        moved = false;
        last = SharpDXRoomFloorProjection.FloorPoint(scene.Designer.Viewport, pointer);
        return true;
    }

    public bool Move(Point pointer)
    {
        if (!IsDragging || (pointer - start).Length < 3 && !moved)
        {
            return IsDragging;
        }
        var floor = SharpDXRoomFloorProjection.FloorPoint(scene.Designer.Viewport, pointer);
        if (floor is null)
        {
            return true;
        }
        if (last is null)
        {
            last = floor;
            return true;
        }
        var delta = floor.Value - last.Value;
        if (delta.Length < 0.000001)
        {
            return true;
        }
        moved = true;
        if (component is not null)
        {
            if (component.ParentId.HasValue)
            {
                scene.Components.DropToFloor(component.Id, floor.Value);
            }
            else
            {
                component.X += delta.X;
                component.Y += delta.Y;
            }
        }
        if (avatar is not null)
        {
            if (avatar.IsAvatar)
            {
                avatar.Rotation = Math.Atan2(delta.X, -delta.Y) * 180 / Math.PI;
            }
            avatar.X += delta.X;
            avatar.Y += delta.Y;
            try
            {
                if (avatar.IsAvatar && !scene.Models.GetControl(avatar.Id).IsPlaying)
                {
                    scene.Models.PlayAction(avatar.Id, avatar.WalkAction);
                }
                idle.Stop();
                idle.Start();
            }
            catch (InvalidOperationException exception)
            {
                Status?.Invoke(exception.Message);
            }
        }
        last = floor;
        return true;
    }

    public void RebaseAfterCameraChange()
    {
        last = null;
    }

    public void End(Point pointer)
    {
        try
        {
            if (moved && component?.Kind == SceneComponentKind.Item)
            {
                var item = component;
                var hits = scene.Designer.Viewport.FindHits(pointer).OrderBy(hit => hit.Distance)
                    .Where(hit => scene.Components.FindHit(hit.ModelHit)?.Id != item.Id).ToArray();
                var pickedAvatar = AvatarPicking.Find(scene.Designer.Viewport, scene.Models, pointer, hits.FirstOrDefault()?.Distance ?? double.PositiveInfinity);
                if (pickedAvatar is not null)
                {
                    scene.Models.Select(pickedAvatar);
                    scene.Components.PlaceOn(item.Id, pickedAvatar.Id, 0);
                    return;
                }
                foreach (var hit in hits)
                {
                    var target = scene.Components.FindHit(hit.ModelHit);
                    if (target?.Id == item.Id)
                    {
                        continue;
                    }
                    if (target?.Kind is SceneComponentKind.Shelf or SceneComponentKind.Counter)
                    {
                        var inverse = scene.Components.GetControl(target.Id).Transform.Value;
                        inverse.Invert();
                        var local = inverse.Transform(new Point3D(hit.PointHit.X, hit.PointHit.Y, hit.PointHit.Z));
                        int level = target.Kind == SceneComponentKind.Shelf
                            ? Enumerable.Range(0, target.Levels).MinBy(index => Math.Abs(ModelDesignerSharpDX.Geometry.ShelfGeometry.Surface(target, index) - local.Z)) : 0;
                        scene.Components.PlaceOn(item.Id, target.Id, level, local.X, local.Y);
                    }
                    else if (scene.Models.SelectHit(hit.ModelHit) && scene.Models.Selected?.IsAvatar == true)
                    {
                        scene.Components.PlaceOn(item.Id, scene.Models.Selected.Id, 0);
                    }
                    break;
                }
            }
        }
        catch (ArgumentException exception)
        {
            RestoreItem(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            RestoreItem(exception.Message);
        }
        finally
        {
            Cancel();
        }
    }

    private void RestoreItem(string message)
    {
        if (component is not null)
        {
            component.ParentId = originalParent;
            component.X = originalPosition.X;
            component.Y = originalPosition.Y;
            component.Z = originalPosition.Z;
            component.Level = originalLevel;
        }
        Status?.Invoke(message);
    }

    private void PauseWalking()
    {
        idle.Stop();
        if (avatar?.IsAvatar == true && scene.Models.Items.Any(model => model.Id == avatar.Id))
        {
            scene.Models.Pause(avatar.Id);
        }
    }

    public void Cancel()
    {
        PauseWalking();
        component = null;
        avatar = null;
        last = null;
        moved = false;
    }
}
