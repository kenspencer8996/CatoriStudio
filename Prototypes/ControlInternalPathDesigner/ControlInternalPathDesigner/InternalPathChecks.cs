using System.IO;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
namespace ControlInternalPathDesigner;
public static class InternalPathChecks
{
    public static int Run(ControlInternalPathEditorUC editor)
    {
        var results = new List<string>();
        void Check(bool condition, string description)
        {
            if (!condition)
            {
                throw new InvalidOperationException("FAIL: " + description);
            }
            results.Add("PASS: " + description);
        }
        try
        {
            var owner = editor.Controller.Owner!;
            var world = editor.PreviewWorld;
            var control = world.Models.GetControl(owner.InstanceId);
            Check(control.PaintMachine is not null && !control.WorldBounds.IsEmpty, "Live selected control is rendered through the existing SharpDX wrapper");
            Check(control.GetActions().Contains("StartPainting"), "Available preview actions come from the selected control");
            editor.Controller.ExecuteAction("StartPainting");
            Check(control.PaintMachine!.IsPainting, "Preview control actions use the common keyframe interface");
            editor.Controller.ExecuteAction("StopPainting");
            var path = editor.Controller.AddPath();
            var definition = editor.Controller.Capture();
            var frame = ControlInternalPathCoordinates.Frame(control, definition);
            foreach (var local in new[] { new Point3D(-2, 0, 1), new Point3D(2, 0, 1) })
            {
                var position = frame.Transform(local);
                path.Points.Add(new WorldPathPoint { X = position.X, Y = position.Y, Z = position.Z });
            }
            definition = editor.Controller.Capture();
            var localPath = definition.Paths.Single();
            Check((localPath.Points[0].Position - new Point3D(-2, 0, 1)).Length < .000001, "Path coordinates are stored relative to the control in reference-size feet");
            Check(localPath.PathId != Guid.Empty && !string.IsNullOrWhiteSpace(localPath.Name), "Each internal path has its own stable identity and editable name");
            owner.X += 10;
            owner.RotationZ = 90;
            owner.ScaleX *= 2;
            var transformed = editor.Controller.Capture();
            Check((transformed.Paths.Single().Points[0].Position - localPath.Points[0].Position).Length < .000001, "Internal paths follow control translation, rotation and nonuniform scale without local-coordinate drift");
            Check(transformed.Paths.Single().PathId == localPath.PathId, "Transforming the preview preserves authored path identities");
            path.Points[1].Z += 2;
            Check(editor.Controller.Capture().Paths.Single().Points[1].Z != localPath.Points[1].Z, "Existing point editing updates the internal definition");
            path.Points.RemoveAt(1);
            Check(editor.Controller.Capture().Paths.Single().Points.Count == 1, "Existing point deletion is retained in local coordinates");
            var another = editor.Controller.AddPath();
            Check(editor.Controller.Capture().Paths.Select(item => item.PathId).Distinct().Count() == 2, "Multiple internal paths have independent identities");
            world.Paths.Items.Remove(another);
            var saved = editor.Controller.Capture();
            var other = new ControlInternalPathEditorUC();
            try
            {
                other.Controller.SetControl(saved.Control, saved);
                Check(other.Controller.Capture().Paths.Single().PathId == localPath.PathId, "A reusable editor instance restores local paths without changing definition identity");
                Check(other.Controller.Owner!.InstanceId != owner.InstanceId && other.PreviewWorld.Paths.Items.Single().PathId != path.PathId, "Preview instances use independent control and runtime path identities");
                other.PreviewWorld.Paths.Items.Single().Points.Clear();
                Check(editor.Controller.Capture().Paths.Single().Points.Count == 1, "Editing one preview instance cannot mutate another instance's definition");
            }
            finally
            {
                other.Dispose();
            }
            InternalPathSequenceChecks.Run(editor, Check);
            InternalPathEventChecks.Run(editor, Check);
            InternalPathPersistenceChecks.Run(editor, Check);
            InternalPathInsertionChecks.Run(editor, Check);
            InternalPathClockChecks.Run(editor, Check);
            InternalPathPauseChecks.Run(Check);
            InternalPathNamingChecks.Run(editor, Check);
            File.WriteAllLines("internal-path-checks.log", results);
            return 0;
        }
        catch (Exception error)
        {
            results.Add(error.ToString());
            File.WriteAllLines("internal-path-checks.log", results);
            return 1;
        }
    }
}
