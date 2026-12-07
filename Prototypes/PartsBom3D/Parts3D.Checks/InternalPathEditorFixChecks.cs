using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace Parts3D.Checks;
public static class InternalPathEditorFixChecks
{
    public static void Run(CheckWindow host, Action<bool, string> check)
    {
        string? previousDirectory = ControlInternalPathDefaults.DirectoryOverride;
        string directory = Path.Combine(Environment.CurrentDirectory, "InternalDefaultAcceptance", Guid.NewGuid().ToString("N"));
        ControlInternalPathDefaults.DirectoryOverride = directory;
        ControlInternalPathDefaults.ClearRegistered();
        using var editor = new ControlInternalPathEditorUC();
        host.TestSurfaceHost.Content = editor;
        host.UpdateLayout();
        try
        {
            editor.Controller.SetControl(new WorldModelInstance { Name = "PaintHostA", ModelPath = PaintMachine3D.AssetReference, SourceYUp = false }, maximumSize: 12);
            host.UpdateLayout();
            var owner = editor.Controller.Owner!;
            var world = editor.PreviewWorld;
            var first = editor.Controller.AddPath();
            var frame = ControlInternalPathCoordinates.Frame(world.Models.GetControl(owner.InstanceId), editor.Controller.Capture());
            Add(first, frame.Transform(new Point3D(0, 0, 3)));
            Add(first, frame.Transform(new Point3D(2, 0, 3)));
            var second = editor.Controller.AddPath();
            Add(second, frame.Transform(new Point3D(2, 0, 3)));
            Add(second, frame.Transform(new Point3D(4, 0, 3)));
            ((ComboBox)world.FindName("WorldPathSelector")).SelectedItem = first;
            check(first.TargetInstanceId != Guid.Empty && first.TargetInstanceId != owner.InstanceId && first.ActionTargetInstanceId == owner.InstanceId, "Internal preview provides a separate traveler container and targets host actions independently");
            ((Button)world.FindName("WorldAddKeyframeButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var action = first.Keyframes.Single();
            var grid = (DataGrid)world.FindName("WorldPathKeyframesGrid");
            grid.ScrollIntoView(action);
            host.UpdateLayout();
            grid.UpdateLayout();
            var selector = FindActionSelector(grid) ?? throw new InvalidOperationException("Visible keyframe action dropdown was not rendered.");
            check(selector.Items.Contains("StartPainting") && selector.Items.Contains("StopPainting") && !selector.Items.Contains("StartEngine1"), "Keyframe rows visibly offer the hosting control's supported actions instead of an aircraft action or JSON entry");
            selector.SelectedItem = "StopPainting";
            check(action.Action == "StopPainting", "Selecting a keyframe action immediately updates the saved keyframe binding");
            selector.SelectedItem = "StartPainting";
            var parameters = grid.Columns.Single(column => Equals(column.Header, "Parameters (JSON)"));
            var advanced = (CheckBox)world.FindName("WorldShowKeyframeParametersCheck");
            check(grid.Columns[1].Header.Equals("Select action") && parameters.Visibility == Visibility.Collapsed, "The action selector precedes optional parameters and remains visible in the compact editor");
            advanced.IsChecked = true;
            check(parameters.Visibility == Visibility.Visible, "Advanced action parameters remain available without replacing the action dropdown");
            advanced.IsChecked = false;
            action.PositionPercent = 50;
            check(action.TargetInstanceId == owner.InstanceId && ((Button)world.FindName("WorldAddKeyframeButton")).ToolTip.ToString() == "Add action", "Add action works without a scene traveler and uses the hosting control's GetActions");
            var definition = editor.Controller.Capture();
            var sequence = new ControlInternalPathSequence { Name = "Entrance, pause, exit" };
            sequence.Steps.Add(new ControlInternalPathStep { PathId = definition.Paths[0].PathId, Seconds = 2 });
            sequence.Steps.Add(new ControlInternalPathStep { Name = "Pause", Kind = ControlInternalPathStepKind.Pause, Seconds = 5 });
            sequence.Steps.Add(new ControlInternalPathStep { PathId = definition.Paths[1].PathId, Seconds = 2 });
            sequence.Steps[1].Keyframes.Add(new WorldPathKeyframe { Action = "StopPainting", PositionPercent = 50 });
            sequence.Events.Add(new ControlInternalPathEventBinding { Kind = ControlInternalPathEventKind.SequenceStarted, ActionJson = "ShowObject" });
            definition.Sequences.Add(sequence);
            ControlInternalPathConnections.Designate(definition, sequence);
            check(definition.Paths[0].Keyframes.Single().TargetInstanceId == Guid.Empty, "Captured path actions retain local host semantics without saving preview instance IDs");
            editor.Controller.SetControl(definition.Control, definition);
            var previewOwner = editor.Controller.Owner!;
            var play = editor.TestPlayer.Controller;
            play.Restart();
            play.Pause();
            play.Player!.AdvanceTime(1);
            check(world.Models.GetControl(previewOwner.InstanceId).PaintMachine!.IsPainting && previewOwner.X == 0 && previewOwner.Y == 0, "Geometry keyframes animate the host while the separate sample moves through it");
            play.Player.AdvanceTime(3.5);
            check(!world.Models.GetControl(previewOwner.InstanceId).PaintMachine!.IsPainting && play.Player.CurrentStep!.Kind == ControlInternalPathStepKind.Pause, "Pause steps retain position and execute their own timed host actions");
            play.Stop();
            editor.Controller.SaveAssetDefault();
            check(Directory.GetFiles(directory, "*.internalpaths.json").Length == 1, "A complete asset-keyed default is persisted independently of the instance name");
            using var scene = new ModelDesignerSharpDX.Views.ModelWorldSharpDXUC();
            var one = new WorldModelInstance { Name = "DifferentInstanceOne", ModelPath = PaintMachine3D.AssetReference, SourceYUp = false };
            var two = new WorldModelInstance { Name = "DifferentInstanceTwo", ModelPath = PaintMachine3D.AssetReference, SourceYUp = false };
            scene.Models.Add(one);
            scene.Models.Add(two);
            var custom = ControlInternalPathPersistence.Read(one.InternalPathDefinitionJson);
            custom.Sequences[0].Steps[1].Seconds = 7;
            one.InternalPathDefinitionJson = ControlInternalPathPersistence.Write(custom);
            check(ControlInternalPathPersistence.Read(two.InternalPathDefinitionJson).Sequences[0].Steps[1].Seconds == 5, "New instances automatically receive independent copies of their asset default");
            var changed = editor.Controller.Capture();
            changed.Sequences[0].Steps[1].Seconds = 8;
            changed.Control.Name = "ACompletelyDifferentAuthorName";
            ControlInternalPathDefaults.Save(PaintMachine3D.AssetReference, changed);
            var three = new WorldModelInstance { Name = "ThirdInstance", ModelPath = PaintMachine3D.AssetReference, SourceYUp = false };
            scene.Models.Add(three);
            check(ControlInternalPathPersistence.Read(one.InternalPathDefinitionJson).Sequences[0].Steps[1].Seconds == 7 && ControlInternalPathPersistence.Read(two.InternalPathDefinitionJson).Sequences[0].Steps[1].Seconds == 5 && ControlInternalPathPersistence.Read(three.InternalPathDefinitionJson).Sequences[0].Steps[1].Seconds == 8, "Changing the asset default affects future instances without changing existing custom copies");
            ControlInternalPathDefaults.Restore(one);
            var restored = ControlInternalPathPersistence.Read(one.InternalPathDefinitionJson);
            check(restored.Paths.Count == 2 && restored.Paths[0].Keyframes.Count == 1 && restored.Sequences[0].Steps.Count == 3 && restored.Sequences[0].Steps[1].Seconds == 8 && restored.Sequences[0].Steps[1].Keyframes.Count == 1 && restored.Sequences[0].Events.Count == 1 && restored.Sequences[0].Entrance is not null && restored.Sequences[0].Exit is not null, "Restore Default restores all paths, pause durations, path/step keyframes, events and connection points");
            ControlInternalPathDefaults.ClearRegistered();
            check(ControlInternalPathDefaults.Read(PaintMachine3D.AssetReference)!.Sequences[0].Steps[1].Seconds == 8 && Directory.GetFiles(directory, "*.internalpaths.json").Length == 1, "Asset defaults reopen from disk and changing instance names does not create separate defaults");
            using var legacy = new ModelDesignerSharpDX.Views.ModelWorldSharpDXUC();
            var existing = new WorldModelInstance { Name = "Saved blank instance", ModelPath = PaintMachine3D.AssetReference, SourceYUp = false };
            legacy.Models.Load(new[] { existing });
            check(string.IsNullOrEmpty(existing.InternalPathDefinitionJson), "Reopening an existing scene does not silently apply a new default to an existing blank instance");
            File.WriteAllText("internal-default-generated.txt", Catori.Studio.Dev.UserControls.Objects.CodeGenerators.InternalPathDefaultGeneration.Initializers(new[] { PaintMachine3D.AssetReference }));
            DragChecks(host, editor, check);
        }
        finally
        {
            host.TestSurfaceHost.Content = null;
            ControlInternalPathDefaults.ClearRegistered();
            ControlInternalPathDefaults.DirectoryOverride = previousDirectory;
        }
    }
    private static ComboBox? FindActionSelector(DependencyObject root)
    {
        if (root is ComboBox selector && selector.Name == "WorldKeyframeActionSelector")
        {
            return selector;
        }
        for (int index = 0; index < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var found = FindActionSelector(System.Windows.Media.VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }
        return null;
    }
    private static void Add(WorldPathDefinition path, Point3D point)
    {
        path.Points.Add(new WorldPathPoint { X = point.X, Y = point.Y, Z = point.Z });
    }
    private static void DragChecks(CheckWindow host, ControlInternalPathEditorUC editor, Action<bool, string> check)
    {
        host.UpdateLayout();
        var viewport = editor.PreviewWorld.Designer.Viewport;
        check(viewport.ActualWidth > 0 && viewport.ActualHeight > 0, "Point dragging is tested in an arranged live viewport");
        var point = new WorldPathPoint { X = 1, Y = 2, Z = 3 };
        var camera = new HelixToolkit.Wpf.SharpDX.OrthographicCamera { Position = new Point3D(1, -18, 3), LookDirection = new Vector3D(0, 20, 0), UpDirection = new Vector3D(0, 0, 1), Width = 20, NearPlaneDistance = .1, FarPlaneDistance = 1000 };
        viewport.Camera = camera;
        var pointer = new Point(viewport.ActualWidth / 2, viewport.ActualHeight / 2);
        var drag = new WorldPathPointDrag(viewport);
        check(drag.Begin(point, pointer, "Auto") && drag.EffectiveAxis == "XZ" && drag.Move(new Point(pointer.X + 45, pointer.Y - 30)) && Math.Abs(point.X - 1) > .001 && Math.Abs(point.Z - 3) > .001 && point.Y == 2, "Side-view orange-point drag changes length and height together on the XZ plane");
        drag.End();
        point.X = 1;
        point.Y = 2;
        point.Z = 3;
        camera.Position = new Point3D(21, 2, 3);
        camera.LookDirection = new Vector3D(-20, 0, 0);
        check(drag.Begin(point, pointer, "Auto") && drag.EffectiveAxis == "YZ" && drag.Move(new Point(pointer.X + 45, pointer.Y - 30)) && Math.Abs(point.Y - 2) > .001 && Math.Abs(point.Z - 3) > .001 && point.X == 1, "The perpendicular side view edits sideways and height on the YZ plane");
        drag.End();
        point.X = 1;
        point.Y = 2;
        point.Z = 3;
        camera.Position = new Point3D(1, 2, 23);
        camera.LookDirection = new Vector3D(0, 0, -20);
        camera.UpDirection = new Vector3D(0, 1, 0);
        check(drag.Begin(point, pointer, "Auto") && drag.EffectiveAxis == "XY" && drag.Move(new Point(pointer.X + 45, pointer.Y - 30)) && Math.Abs(point.X - 1) > .001 && Math.Abs(point.Y - 2) > .001 && point.Z == 3, "Top-view point dragging edits both horizontal coordinates while retaining altitude");
        drag.End();
    }
}
