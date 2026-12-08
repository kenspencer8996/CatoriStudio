using System.IO;
using System.Numerics;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Geometry;
using HelixToolkit.Maths;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using SharpDX;
using SharpDX.Direct3D11;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using Vector3 = System.Numerics.Vector3;
namespace ModelDesignerSharpDX.Controls;
/// <summary>Z-up native building. Front faces -Y; coordinates and dimensions are feet.</summary>
public sealed class Building3D : GroupModel3D
{
    public BuildingDefinition Definition
    {
        get;
    }
    private Rect3D bounds = Rect3D.Empty;
    public Rect3D LocalBounds => bounds;
    public Point3D Pivot => new(0, 0, 0);
    public Building3D(BuildingDefinition definition)
    {
        BuildingValidation.Validate(definition);
        Definition = BuildingDocument.Clone(definition);
        Name = "Building_" + definition.Id.ToString("N");
        try
        {
            Build();
        }
        catch
        {
            Dispose();
            throw;
        }
    }
    private PhongMaterial Material(string color, double opacity = 1, string texture = "", string textureData = "")
    {
        var c = (System.Windows.Media.Color)ColorConverter.ConvertFromString(color);
        var material = new PhongMaterial
        {
            DiffuseColor = new Color4(c.R / 255f, c.G / 255f, c.B / 255f, (float)(opacity * c.A / 255)),
            AmbientColor = new Color4(.2f, .2f, .2f, 1),
            SpecularColor = new Color4(.12f, .12f, .12f, 1),
            SpecularShininess = 24
        };
        if (!string.IsNullOrWhiteSpace(texture) || !string.IsNullOrWhiteSpace(textureData))
        {
            using var stream = new MemoryStream(string.IsNullOrWhiteSpace(textureData) ? File.ReadAllBytes(texture) : Convert.FromBase64String(textureData));
            material.DiffuseMap = TextureModel.Create(stream);
        }
        return material;
    }
    private GroupModel3D Group(string name)
    {
        var group = new GroupModel3D { Name = name };
        Children.Add(group);
        return group;
    }
    private void Mesh(GroupModel3D group, string name, MeshBuilder mesh, PhongMaterial material, bool transparent = false, Transform3D? transform = null)
    {
        var geometry = mesh.ToMeshGeometry3D();
        if (geometry.Positions.Count == 0)
        {
            return;
        }
        foreach (var position in geometry.Positions)
        {
            var point = new Point3D(position.X, position.Y, position.Z);
            bounds.Union(group.Transform.Transform((transform ?? Transform3D.Identity).Transform(point)));
        }
        group.Children.Add(new MeshGeometryModel3D
        {
            Name = name,
            Geometry = geometry,
            Material = material,
            CullMode = CullMode.None,
            IsTransparent = transparent,
            Transform = transform ?? Transform3D.Identity
        });
    }
    private void Box(GroupModel3D group, string name, double x, double y, double z, double width, double depth, double height, PhongMaterial material, bool transparent = false)
    {
        if (width <= 0 || depth <= 0 || height <= 0)
        {
            return;
        }
        var mesh = new MeshBuilder();
        mesh.AddBox(new Vector3((float)x, (float)y, (float)z), (float)width, (float)depth, (float)height);
        Mesh(group, name, mesh, material, transparent);

    }
    public void SetRoofVisible(bool visible)
    {
        foreach (var group in Children.OfType<GroupModel3D>())
        {
            if (group.Name.StartsWith("Roof_", StringComparison.Ordinal))
            {
                group.Visibility = visible ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
            }
            foreach (var roof in group.Children.OfType<MeshGeometryModel3D>().Where(child => child.Name == "PorchRoof"))
            {
                roof.Visibility = visible ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
            }
        }
    }
    private void Build()
    {
        var d = Definition;
        double f = d.FoundationHeight;
        double top = f + d.Height;
        double t = d.WallThickness;
        var foundation = Group("Foundation_" + d.Id.ToString("N"));
        Box(foundation, "Foundation", 0, 0, f / 2, d.Width, d.Depth, f, Material("#85817C"));
        // At zero foundation height a thin floor sits at ground level without lifting the building.
        if (f == 0)
        {
            Box(foundation, "GroundFloor", 0, 0, .005, d.Width, d.Depth, .01, Material("#85817C"));
        }
        Wall("FrontWall", d.Front, d.Width, -d.Depth / 2 + t / 2, false, BuildingValidation.Openings(d));
        Wall("RearWall", d.Rear, d.Width, d.Depth / 2 - t / 2, false, BuildingValidation.Openings(d, BuildingWallSide.Rear));
        Wall("LeftWall", d.Left, d.Depth - 2 * t, -d.Width / 2 + t / 2, true, BuildingValidation.Openings(d, BuildingWallSide.Left));
        Wall("RightWall", d.Right, d.Depth - 2 * t, d.Width / 2 - t / 2, true, BuildingValidation.Openings(d, BuildingWallSide.Right));
        Roof(top);
        foreach (var door in d.Doors)
        {
            Door(door);
        }
        foreach (var window in d.Windows)
        {
            Window(window);
        }
        Porch();
        BuildSite();
        bounds.Union(new Rect3D(-d.Width / 2, -d.Depth / 2, 0, d.Width, d.Depth, top));
    }
    private void BuildSite()
    {
        var site = BuildingSiteLayout.Create(Definition);
        if (!Definition.Site.Enabled) return;
        var group = Group("Site_" + Definition.Id.ToString("N"));
        foreach (var patch in site.Patches)
            Box(group, patch.Name, patch.X, patch.Y, patch.Color == "#659B46" ? -.04 : patch.Name.Contains("Walk") ? .06 : patch.Name.StartsWith("Loading") ? .04 : .02, patch.Width, patch.Depth, .08, Material(patch.Color));
        var entrance=site.Paths.FirstOrDefault(p=>p.Name=="Driveway entrance");
        if(Definition.Site.RoadConnectionLocal is { } road && entrance is not null)
        {
            var a=entrance.Points[0].Position; var b=road.Position;
            var delta=b-a; delta.Z=0;
            if(delta.Length>.01)
            {
                delta.Normalize(); var side=new Vector3D(-delta.Y,delta.X,0)*Math.Min(Definition.Site.DrivewayWidth,Definition.Site.LotWidth)/2;
                var mesh=new MeshBuilder();
                Vector3 V(Point3D q)=>new((float)q.X,(float)q.Y,(float)(q.Z-.12));
                mesh.AddQuad(V(a-side),V(b-side),V(b+side),V(a+side));
                Mesh(group,"StreetDrivewayConnection",mesh,Material("#55585B"));
            }
        }
        foreach (var stripe in site.Stripes)
            Box(group, "ParkingStripe", stripe.X, stripe.Y, .12, stripe.Width, stripe.Depth, .025, Material("White"));
    }
    private void Wall(string name, BuildingWallDefinition settings, double width, double perpendicular, bool side, IReadOnlyList<BuildingOpening> holes)
    {
        var d = Definition;
        var style = settings.InheritFront ? d.Front : settings;
        string color = string.IsNullOrWhiteSpace(style.Color) ? d.Color : style.Color;
        double opacity = style.Appearance == BuildingWallAppearance.GlassStorefront ? .35 : 1;
        var group = Group(name + "_" + settings.Id.ToString("N"));
        var material = Material(color, opacity, style.TexturePath, style.TextureData);
        var xs = new[] { -width / 2, width / 2 }.Concat(holes.SelectMany(h => new[] { h.Left, h.Right })).Distinct().Order().ToArray();
        var zs = new[] { d.FoundationHeight, d.FoundationHeight + d.Height }.Concat(holes.SelectMany(h => new[] { h.Bottom, h.Top })).Distinct().Order().ToArray();
        var mesh = new MeshBuilder();
        for (int i = 0; i < xs.Length - 1; i++)
        {
            for (int j = 0; j < zs.Length - 1; j++)
            {
                double u = (xs[i] + xs[i + 1]) / 2;
                double z = (zs[j] + zs[j + 1]) / 2;
                if (holes.Any(h => u > h.Left && u < h.Right && z > h.Bottom && z < h.Top))
                {
                    continue;
                }
                double a = xs[i];
                double b = xs[i + 1];
                double low = zs[j];
                double high = zs[j + 1];
                double half = d.WallThickness / 2;
                Vector3 Point(double along, double across, double altitude)
                {
                    return new Vector3((float)(side ? perpendicular + across : along), (float)(side ? along : perpendicular + across), (float)altitude);
                }
                void Face(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
                {
                    if (side)
                    {
                        mesh.AddQuad(p3, p2, p1, p0);
                    }
                    else
                    {
                        mesh.AddQuad(p0, p1, p2, p3);
                    }
                }
                bool Empty(int column, int row)
                {
                    if (column < 0 || row < 0 || column >= xs.Length - 1 || row >= zs.Length - 1)
                    {
                        return true;
                    }
                    double midX = (xs[column] + xs[column + 1]) / 2;
                    double midZ = (zs[row] + zs[row + 1]) / 2;
                    return holes.Any(h => midX > h.Left && midX < h.Right && midZ > h.Bottom && midZ < h.Top);
                }
                Face(Point(a, -half, low), Point(b, -half, low), Point(b, -half, high), Point(a, -half, high));
                Face(Point(b, half, low), Point(a, half, low), Point(a, half, high), Point(b, half, high));
                if (Empty(i - 1, j))
                {
                    Face(Point(a, half, low), Point(a, -half, low), Point(a, -half, high), Point(a, half, high));
                }
                if (Empty(i + 1, j))
                {
                    Face(Point(b, -half, low), Point(b, half, low), Point(b, half, high), Point(b, -half, high));
                }
                if (Empty(i, j + 1))
                {
                    Face(Point(a, -half, high), Point(b, -half, high), Point(b, half, high), Point(a, half, high));
                }
                if (Empty(i, j - 1))
                {
                    Face(Point(a, half, low), Point(b, half, low), Point(b, -half, low), Point(a, -half, low));
                }
            }
        }
        Mesh(group, name, mesh, material, opacity < 1);
        if (style.Appearance == BuildingWallAppearance.Smooth || !string.IsNullOrWhiteSpace(style.TexturePath))
        {
            return;
        }
        // Surface seams use the same opening clipping as the wall; they never bridge a door/window.
        var seams = new MeshBuilder();
        double exterior = perpendicular + Math.Sign(perpendicular) * (d.WallThickness / 2 + .012);
        void Strip(double a, double b, double bottom, double height)
        {
            foreach (var hole in holes.Where(h => bottom < h.Top && bottom + height > h.Bottom).OrderBy(h => h.Left))
            {
                if (hole.Right <= a || hole.Left >= b)
                {
                    continue;
                }
                if (hole.Left > a)
                {
                    Add(a, Math.Min(b, hole.Left), bottom, height);
                }
                a = Math.Max(a, hole.Right);
            }
            Add(a, b, bottom, height);
        }
        void Add(double a, double b, double bottom, double height)
        {
            if (b <= a || height <= 0)
            {
                return;
            }
            seams.AddBox(new Vector3((float)(side ? exterior : (a + b) / 2), (float)(side ? (a + b) / 2 : exterior), (float)(bottom + height / 2)),
                (float)(side ? .025 : b - a), (float)(side ? b - a : .025), (float)height);
        }
        double row = style.Appearance == BuildingWallAppearance.Brick ? .25 : style.Appearance == BuildingWallAppearance.Stone ? .65 : style.Appearance == BuildingWallAppearance.Concrete ? 4 : 1;
        int rows = Math.Min(400, (int)Math.Ceiling(d.Height / row));
        if (style.Appearance != BuildingWallAppearance.VerticalSiding)
        {
            for (int i = 1; i < rows; i++)
            {
                Strip(-width / 2, width / 2, d.FoundationHeight + i * d.Height / rows, .025);
            }
        }
        if (style.Appearance is BuildingWallAppearance.VerticalSiding or BuildingWallAppearance.Brick or BuildingWallAppearance.Stone or BuildingWallAppearance.GlassStorefront or BuildingWallAppearance.Concrete)
        {
            int count = Math.Min(200, (int)Math.Ceiling(width / (style.Appearance == BuildingWallAppearance.Brick ? .75 : 2)));
            for (int j = 0; j < rows; j++)
            {
                for (int i = 1; i < count; i++)
                {
                    double u = -width / 2 + (i + (style.Appearance is BuildingWallAppearance.Brick or BuildingWallAppearance.Stone ? .5 * (j % 2) : 0)) * width / count;
                    Strip(u, u + .025, d.FoundationHeight + j * d.Height / rows, d.Height / rows);
                }
            }
        }
        Mesh(group, name + "Surface", seams, Material("#737574"));
    }
    private void Roof(double top)
    {
        var d = Definition;
        var r = d.Roof;
        var group = Group("Roof_" + r.Id.ToString("N"));
        var material = Material(r.Color);
        double w = d.Width + r.Overhang * 2;
        double depth = d.Depth + r.Overhang * 2;
        if (r.Type == BuildingRoofType.Flat)
        {
            Box(group, "FlatRoof", 0, 0, top + r.Thickness / 2, w, depth, r.Thickness, material);
            return;
        }
        bool ridgeX = r.PeakDirection == BuildingPeakDirection.X;
        double span = ridgeX ? depth : w;
        double length = ridgeX ? w : depth;
        double slope = Math.Sqrt(span * span / 4 + r.PeakHeight * r.PeakHeight);
        double angle = Math.Atan2(r.PeakHeight, span / 2) * 180 / Math.PI;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var mesh = new MeshBuilder();
            mesh.AddBox(Vector3.Zero, (float)(ridgeX ? length : slope), (float)(ridgeX ? slope : length), (float)r.Thickness);
            var transform = new Transform3DGroup();
            transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(ridgeX ? new Vector3D(1, 0, 0) : new Vector3D(0, 1, 0), (ridgeX ? -sign : sign) * angle)));
            transform.Children.Add(new TranslateTransform3D(ridgeX ? 0 : sign * span / 4, ridgeX ? sign * span / 4 : 0, top + r.PeakHeight / 2 + r.Thickness / 2));
            Mesh(group, sign < 0 ? "RoofSlopeA" : "RoofSlopeB", mesh, material, transform: transform);
        }
        // End triangles close the gable without filling the interior.
        var ends = new MeshBuilder();
        double half = (ridgeX ? d.Depth : d.Width) / 2;
        foreach (int sign in new[] { -1, 1 })
        {
            double end = sign * (ridgeX ? d.Width : d.Depth) / 2;
            var a = new Vector3((float)(ridgeX ? end : -half), (float)(ridgeX ? -half : end), (float)top);
            var b = new Vector3((float)(ridgeX ? end : half), (float)(ridgeX ? half : end), (float)top);
            var c = new Vector3((float)(ridgeX ? end : 0), (float)(ridgeX ? 0 : end), (float)(top + r.PeakHeight));
            ends.AddTriangle(a, b, c);
        }
        Mesh(group, "GableEnds", ends, Material(d.Color));

    }
    private void Frame(GroupModel3D group, double x, double bottom, double width, double height, PhongMaterial material, bool sill)
    {
        double y = -Definition.Depth / 2 - .04;
        double frame = Math.Min(.15, Math.Min(width, height) / 8);
        Box(group, "LeftFrame", x - width / 2 + frame / 2, y, bottom + height / 2, frame, .16, height, material);
        Box(group, "RightFrame", x + width / 2 - frame / 2, y, bottom + height / 2, frame, .16, height, material);
        Box(group, "TopFrame", x, y, bottom + height - frame / 2, width, .16, frame, material);
        if (sill)
        {
            Box(group, "Sill", x, y, bottom + frame / 2, width, .16, frame, material);
        }
    }
    private void Door(BuildingDoorDefinition door)
    {
        var d = Definition;
        var group = Group("Door_" + door.Id.ToString("N"));
        group.Transform = BuildingWallCoordinates.FromFront(d,door.Wall);
        Frame(group, door.Position, d.FoundationHeight, door.Width, door.Height, Material(door.FrameColor), false);
        if (door.Type is BuildingDoorType.Loading or BuildingDoorType.Shipping)
            Box(group,"RollUpHousing",door.Position,-d.Depth/2-.12,d.FoundationHeight+door.Height+.2,door.Width+.4,.7,.4,Material(door.FrameColor));
        int count = door.Type == BuildingDoorType.Double ? 2 : 1;
        double frame = Math.Min(.15, Math.Min(door.Width / count, door.Height) / 8);
        for (int i = 0; i < count; i++)
        {
            // Each leaf has an independent hinge group reserved for future opening animation.
            var hinge = new GroupModel3D
            {
                Name = "DoorHinge_" + i,
                Transform = new TranslateTransform3D(door.Position - door.Width / 2 + i * door.Width / count + frame, -d.Depth / 2, d.FoundationHeight)
            };
            group.Children.Add(hinge);
            double width = door.Width / count - 2 * frame;
            Box(hinge, "DoorLeaf", width / 2, 0, (door.Height - frame) / 2, width, .1, door.Height - frame, Material(door.Color, door.Type == BuildingDoorType.GlassStorefront ? .35 : 1), door.Type == BuildingDoorType.GlassStorefront);
            if (door.Type is BuildingDoorType.Garage or BuildingDoorType.Loading or BuildingDoorType.Shipping)
            {
                int rows = Math.Min(100, (int)Math.Ceiling(door.Height));
                for (int j = 1; j < rows; j++)
                {
                    Box(hinge, "GaragePanel_" + j, width / 2, -.06, j * door.Height / rows, width, .03, .035, Material(door.FrameColor));
                }
            }
        }
    }
    private void Window(BuildingWindowDefinition window)
    {
        var group = Group("Window_" + window.Id.ToString("N"));
        var frame = Material(window.FrameColor);
        Frame(group, window.Position, window.HeightAboveGround, window.Width, window.Height, frame, true);
        Box(group, "Glass", window.Position, -Definition.Depth / 2 + Definition.WallThickness / 2, window.HeightAboveGround + window.Height / 2, Math.Max(.01, window.Width - .3), .04, Math.Max(.01, window.Height - .3), Material(window.GlassColor, window.GlassOpacity), window.GlassOpacity < 1);
        int panes = window.Type == BuildingWindowType.Double ? 2 : window.Type == BuildingWindowType.Storefront ? Math.Max(2, (int)Math.Ceiling(window.Width / 4)) : 1;
        for (int i = 1; i < panes; i++)
        {
            Box(group, "Mullion_" + i, window.Position - window.Width / 2 + i * window.Width / panes, -Definition.Depth / 2 - .04, window.HeightAboveGround + window.Height / 2, .1, .16, window.Height, frame);
        }
    }
    private void Porch()
    {
        var d = Definition;
        var p = d.Porch;
        if (p.Type == BuildingPorchType.None)
        {
            return;
        }
        var group = Group("Porch_" + p.Id.ToString("N"));
        double y = -d.Depth / 2 - p.Depth / 2;
        var floor = Material(p.FloorColor);
        Box(group, "PorchFloor", 0, y, p.FloorHeight - p.FloorThickness / 2, p.Width, p.Depth, p.FloorThickness, floor);
        if (p.Type >= BuildingPorchType.Covered)
        {
            Box(group, "PorchRoof", 0, y, p.RoofHeight + p.RoofThickness / 2, p.Width, p.Depth, p.RoofThickness, Material(p.RoofColor));
        }
        if (p.Type >= BuildingPorchType.Columns)
        {
            var columns = Group("Columns_" + p.Id.ToString("N"));
            for (int i = 0; i < p.ColumnCount; i++)
            {
                double x = -p.Width / 2 + p.ColumnWidth / 2 + i * (p.Width - p.ColumnWidth) / (p.ColumnCount - 1);
                Box(columns, "Column_" + i, x, y - p.Depth / 2 + p.ColumnDepth / 2, (p.RoofHeight + p.FloorHeight) / 2, p.ColumnWidth, p.ColumnDepth, p.RoofHeight - p.FloorHeight, Material(p.ColumnColor));
            }
        }
        if (p.Type == BuildingPorchType.Railings)
        {
            var rails = Group("Railings_" + p.Id.ToString("N"));
            var material = Material(p.ColumnColor);
            double z = p.FloorHeight + p.RailingHeight;
            foreach (int sign in new[] { -1, 1 })
            {
                Box(rails, "SideRail_" + sign, sign * p.Width / 2, y, z, .15, p.Depth, .15, material);
                int posts = Math.Min(100, (int)Math.Ceiling(p.Depth / .6));
                for (int i = 0; i <= posts; i++)
                {
                    Box(rails, "SideBaluster_" + sign + "_" + i, sign * p.Width / 2, y - p.Depth / 2 + i * p.Depth / posts, p.FloorHeight + p.RailingHeight / 2, .08, .08, p.RailingHeight, material);
                }
                // A central entry gap remains clear for the front steps and doorway.
                double gap = Math.Min(4, p.Width / 2);
                double length = (p.Width - gap) / 2;
                Box(rails, "FrontRail_" + sign, sign * (gap / 2 + length / 2), y - p.Depth / 2, z, length, .15, .15, material);
                int frontPosts = Math.Max(1, Math.Min(100, (int)Math.Ceiling(length / .6)));
                for (int i = 0; i <= frontPosts; i++)
                {
                    Box(rails, "FrontBaluster_" + sign + "_" + i, sign * (gap / 2 + i * length / frontPosts), y - p.Depth / 2, p.FloorHeight + p.RailingHeight / 2, .08, .08, p.RailingHeight, material);
                }
            }
        }
        if (p.Steps && p.FloorHeight > 0)
        {
            var steps = Group("Steps_" + p.Id.ToString("N"));
            int count = Math.Min(200, (int)Math.Ceiling(p.FloorHeight / .6));
            for (int i = 0; i < count; i++)
            {
                double height = p.FloorHeight * (count - i) / count;
                Box(steps, "Step_" + i, 0, y - p.Depth / 2 - .5 - i, height / 2, Math.Min(4, p.Width), 1, height, floor);
            }
        }
    }
}
