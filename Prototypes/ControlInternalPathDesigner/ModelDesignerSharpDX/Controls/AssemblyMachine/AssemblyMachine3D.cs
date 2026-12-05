using CatoriInterfaces;
using ModelDesignerSharpDX.Controls;

using System;
using System.Numerics;
using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using Color = System.Windows.Media.Color;
using Colors = System.Windows.Media.Colors;
using MeshGeometry3D = HelixToolkit.SharpDX.MeshGeometry3D;
namespace ModelDesignerSharpDX.Controls;
public class AssemblyMachine3D : GroupModel3D,IKeyframeAnimatable
{
    public IReadOnlyList<ModelDesignerSharpDX.Models.WorldPathInteraction> PathInteractions => new[]
    {
        new ModelDesignerSharpDX.Models.WorldPathInteraction(new Point3D(-Length / 2, 0, Clearance / 2), "StartAssembly"),
        new ModelDesignerSharpDX.Models.WorldPathInteraction(new Point3D(Length / 2, 0, Clearance / 2), "StopAssembly")
    };
    public const string AssetReference = "builtin:assemblymachine";

    public double Length { get; set; } = 8;
    public double Width { get; set; } = 8;
    public double Height { get; set; } = 10;
    public double Clearance { get; set; } = 7;
    public double LegThickness { get; set; } = 0.5;
    public double HeadTravel { get; set; } = 3;

    public Color BodyColor { get; set; } = Colors.Goldenrod;
    public Color FrameColor { get; set; } = Colors.DimGray;
    public Color HeadColor { get; set; } = Colors.Silver;

    public bool IsAssembling { get; private set; }
    public bool LightsOn { get; private set; } = true;
    public double HeadPosition { get; private set; }

    public Rect3D LocalBounds { get; private set; }

    private GroupModel3D assemblyHead = null!;
    private TranslateTransform3D headTransform = null!;

    private PhongMaterial greenLight = null!;
    private PhongMaterial amberLight = null!;
    private PhongMaterial redLight = null!;
    private PhongMaterial workLight = null!;

    public event EventHandler? AssemblyStarted;
    public event EventHandler? AssemblyCompleted;
    public event EventHandler? HeadLowered;
    public event EventHandler? HeadRaised;

    public AssemblyMachine3D()
    {
        Rebuild();
    }
public void Rebuild()
    {
        ValidateDimensions();

        Children.Clear();

        var body = CreateMaterial(BodyColor);
        var frame = CreateMaterial(FrameColor);
        var steel = CreateMaterial(HeadColor);
        var dark = CreateMaterial(Colors.Black);

        greenLight = CreateMaterial(Colors.LimeGreen);
        amberLight = CreateMaterial(Colors.Orange);
        redLight = CreateMaterial(Colors.Red);
        workLight = CreateMaterial(Colors.Ivory);

        BuildFrame(frame);
        BuildHousing(body, frame);
        BuildActuator(steel, frame);
        BuildAssemblyHead(steel, frame);
        BuildWorkLights();
        BuildControlPanel(frame, dark);
        BuildStatusTower(frame);

        LocalBounds = new Rect3D(
            -Length / 2 - 0.15,
            -Width / 2 - 0.5,
            0,
            Length + 0.3,
            Width + 0.65,
            Height + 1.2);

        SetHeadPosition(HeadPosition);
        UpdateLights();
    }

    private void ValidateDimensions()
    {
        if (Length <= 3 || Width <= 3)
            throw new ArgumentException(
                "Invalid machine dimensions.");

        if (Clearance <= 2 ||
            Height <= Clearance + 0.5)
            throw new ArgumentException(
                "Invalid machine clearance.");

        if (HeadTravel <= 0 ||
            HeadTravel >= Clearance - 1.5)
            throw new ArgumentException(
                "Invalid assembly head travel.");

        if (LegThickness <= 0 ||
            LegThickness >= Math.Min(Length, Width) / 4)
            throw new ArgumentException(
                "Invalid leg thickness.");
    }

    private void BuildFrame(PhongMaterial frame)
    {
        double x = Length / 2 - LegThickness / 2;
        double y = Width / 2 - LegThickness / 2;

        foreach (double px in new[] { -x, x })
        {
            foreach (double py in new[] { -y, y })
            {
                // Vertical support
                AddBox(
                    this,
                    px, py, Clearance / 2,
                    LegThickness,
                    LegThickness,
                    Clearance,
                    frame);

                // Mounting foot
                AddBox(
                    this,
                    px, py, 0.1,
                    LegThickness + 0.3,
                    LegThickness + 0.3,
                    0.2,
                    frame);
            }
        }

        // Upper crossmembers
        foreach (double px in new[] { -x, x })
        {
            AddBox(
                this,
                px, 0, Clearance + 0.2,
                LegThickness,
                Width,
                0.4,
                frame);
        }
    }

    private void BuildHousing(
        PhongMaterial body,
        PhongMaterial frame)
    {
        double housingHeight = Height - Clearance;

        // Main overhead enclosure
        AddBox(
            this,
            0, 0, Clearance + housingHeight / 2,
            Length,
            Width,
            housingHeight,
            body);

        // Lower reinforcing rails
        foreach (double side in new[] { -1.0, 1.0 })
        {
            AddBox(
                this,
                0,
                side * (Width / 2 - 0.15),
                Clearance,
                Length,
                0.3,
                0.3,
                frame);
        }
    }

    private void BuildActuator(
        PhongMaterial steel,
        PhongMaterial frame)
    {
        // Fixed hydraulic actuator housing
        AddBox(
            this,
            0, 0, Clearance - 0.3,
            1.4, 1.4, 0.8,
            frame);

        // Fixed upper mounting plate
        AddBox(
            this,
            0, 0, Clearance - 0.05,
            2.2, 2.2, 0.25,
            steel);
    }

    private void BuildAssemblyHead(
        PhongMaterial steel,
        PhongMaterial frame)
    {
        assemblyHead = new GroupModel3D();

        headTransform = new TranslateTransform3D();

        assemblyHead.Transform = headTransform;

        // Moving actuator shaft.
        // Long enough to remain inside the housing
        // throughout the full downward travel.
        double shaftBottom = Clearance - 1.2;
        double shaftTop = Clearance + HeadTravel;

        AddBox(
            assemblyHead,
            0, 0, (shaftTop + shaftBottom) / 2,
            0.45, 0.45,
            shaftTop - shaftBottom,
            steel);

        // Main moving head
        AddBox(
            assemblyHead,
            0, 0, Clearance - 1.0,
            1.6, 1.6, 0.6,
            steel);

        // Assembly pressure plate
        AddBox(
            assemblyHead,
            0, 0, Clearance - 1.4,
            2.2, 2.2, 0.2,
            frame);

        // Four locating pins
        foreach (double x in new[] { -0.8, 0.8 })
        {
            foreach (double y in new[] { -0.8, 0.8 })
            {
                AddBox(
                    assemblyHead,
                    x, y, Clearance - 1.6,
                    0.18, 0.18, 0.3,
                    steel);
            }
        }

        Children.Add(assemblyHead);
    }

    private void BuildWorkLights()
    {
        foreach (double side in new[] { -1.0, 1.0 })
        {
            AddBox(
                this,
                0,
                side * Width / 3,
                Clearance - 0.08,
                Length - 1,
                0.2,
                0.16,
                workLight);
        }
    }

    private void BuildControlPanel(
        PhongMaterial frame,
        PhongMaterial dark)
    {
        double x = -Length / 2 + 0.6;
        double y = -Width / 2 - 0.1;
        double z = Math.Min(4.5, Clearance - 1);

        // Panel enclosure
        AddBox(
            this,
            x, y, z,
            0.9, 0.4, 1.3,
            frame);

        // Display
        AddBox(
            this,
            x, y - 0.22, z + 0.25,
            0.65, 0.05, 0.45,
            dark);

        // Green indicator
        AddBox(
            this,
            x - 0.2, y - 0.24, z - 0.3,
            0.2, 0.1, 0.2,
            greenLight);

        // Red indicator
        AddBox(
            this,
            x + 0.2, y - 0.24, z - 0.3,
            0.2, 0.1, 0.2,
            redLight);
    }

    private void BuildStatusTower(PhongMaterial frame)
    {
        double x = -Length / 2 + 0.6;
        double y = -Width / 2 + 0.6;

        AddBox(
            this,
            x, y, Height + 0.15,
            0.15, 0.15, 0.3,
            frame);

        AddBox(
            this,
            x, y, Height + 0.4,
            0.35, 0.35, 0.2,
            greenLight);

        AddBox(
            this,
            x, y, Height + 0.65,
            0.35, 0.35, 0.2,
            amberLight);

        AddBox(
            this,
            x, y, Height + 0.9,
            0.35, 0.35, 0.2,
            redLight);

        AddBox(
            this,
            x, y, Height + 1.05,
            0.4, 0.4, 0.1,
            frame);
    }

    // Position is expressed as a percentage:
    // 0 = fully raised
    // 100 = fully lowered

    public void SetHeadPosition(double percentage)
    {
        HeadPosition = Math.Clamp(percentage, 0, 100);

        headTransform.OffsetZ =
            -(HeadPosition / 100.0) * HeadTravel;
    }

    public void LowerHead()
    {
        SetHeadPosition(100);

        HeadLowered?.Invoke(this, EventArgs.Empty);
    }

    public void RaiseHead()
    {
        SetHeadPosition(0);

        HeadRaised?.Invoke(this, EventArgs.Empty);
    }

    public void StartAssembly()
    {
        if (IsAssembling)
            return;

        IsAssembling = true;

        UpdateLights();

        AssemblyStarted?.Invoke(this, EventArgs.Empty);
    }

    public void StopAssembly()
    {
        if (!IsAssembling)
            return;

        IsAssembling = false;

        UpdateLights();

        AssemblyCompleted?.Invoke(this, EventArgs.Empty);
    }

    public void TurnLightsOn()
    {
        LightsOn = true;

        UpdateLights();
    }

    public void TurnLightsOff()
    {
        LightsOn = false;

        UpdateLights();
    }

    private void UpdateLights()
    {
        SetLamp(
            greenLight,
            Colors.LimeGreen,
            LightsOn && !IsAssembling);

        SetLamp(
            amberLight,
            Colors.Orange,
            LightsOn && IsAssembling);

        SetLamp(
            redLight,
            Colors.Red,
            !LightsOn);

        SetLamp(
            workLight,
            Colors.Ivory,
            LightsOn);
    }

    private static void SetLamp(
        PhongMaterial material,
        Color color,
        bool illuminated)
    {
        float intensity = illuminated ? 1f : 0.15f;

        material.DiffuseColor = new(
            color.R / 255f * intensity,
            color.G / 255f * intensity,
            color.B / 255f * intensity,
            1);

        material.EmissiveColor = new(
            illuminated ? color.R / 255f : 0,
            illuminated ? color.G / 255f : 0,
            illuminated ? color.B / 255f : 0,
            1);
    }

    private static PhongMaterial CreateMaterial(Color color)
    {
        return new PhongMaterial
        {
            DiffuseColor = new(
                color.R / 255f,
                color.G / 255f,
                color.B / 255f,
                1),

            SpecularColor = new(0.3f, 0.3f, 0.3f, 1),
            SpecularShininess = 35
        };
    }

    private static void AddBox(
        GroupModel3D parent,
        double x,
        double y,
        double z,
        double length,
        double width,
        double height,
        PhongMaterial material)
    {
        var geometry = new MeshGeometry3D
        {
            Positions = new(),
            Normals = new(),
            Indices = new()
        };

        float x0 = (float)(x - length / 2);
        float x1 = (float)(x + length / 2);
        float y0 = (float)(y - width / 2);
        float y1 = (float)(y + width / 2);
        float z0 = (float)(z - height / 2);
        float z1 = (float)(z + height / 2);

        Vector3 a = new(x0, y0, z0);
        Vector3 b = new(x1, y0, z0);
        Vector3 c = new(x1, y1, z0);
        Vector3 d = new(x0, y1, z0);

        Vector3 e = new(x0, y0, z1);
        Vector3 f = new(x1, y0, z1);
        Vector3 g = new(x1, y1, z1);
        Vector3 h = new(x0, y1, z1);

        AddFace(a, d, c, b, -Vector3.UnitZ);
        AddFace(e, f, g, h, Vector3.UnitZ);
        AddFace(a, b, f, e, -Vector3.UnitY);
        AddFace(d, h, g, c, Vector3.UnitY);
        AddFace(a, e, h, d, -Vector3.UnitX);
        AddFace(b, c, g, f, Vector3.UnitX);

        parent.Children.Add(new MeshGeometryModel3D
        {
            Geometry = geometry,
            Material = material
        });

        void AddFace(
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            Vector3 p4,
            Vector3 normal)
        {
            int start = geometry.Positions.Count;

            geometry.Positions.Add(p1);
            geometry.Positions.Add(p2);
            geometry.Positions.Add(p3);
            geometry.Positions.Add(p4);

            for (int i = 0; i < 4; i++)
                geometry.Normals.Add(normal);

            geometry.Indices.Add(start);
            geometry.Indices.Add(start + 1);
            geometry.Indices.Add(start + 2);

            geometry.Indices.Add(start);
            geometry.Indices.Add(start + 2);
            geometry.Indices.Add(start + 3);
        }
    }

    public void PauseKeyframes()
    {
    }
    public void ResumeKeyframes()
    {
    }
    public void ResetKeyframes()
    {
        StopAssembly();
    }
    public void ExecuteKeyframe(string json)
    {
        var commands = KeyframeCommands.Read(json);
        KeyframeCommands.Validate(this, commands);
        foreach (var command in commands)
        {
            switch (command.Action.ToLowerInvariant())
            {
                case "setheadposition(double percentage)":
                case "setheadposition":
                    SetHeadPosition(command.Number("Percentage", 0, 0, 100));
                    break;
                case "lowerhead":
                    LowerHead();
                    break;
                case "raisehead":
                    RaiseHead();
                    break;
                case "startassembly":
                    StartAssembly();
                    break;
                case "stopassembly":
                    StopAssembly();
                    break;
                case "turnlightson":
                    TurnLightsOn();
                    break;
                case "turnlightsoff":
                    TurnLightsOff();
                    break;
            }
        }
    }
    public List<string> GetActions()
    {
        return new() { "SetHeadPosition", "SetHeadPosition(double percentage)", "LowerHead", "RaiseHead", "StartAssembly", "StopAssembly", "TurnLightsOn", "TurnLightsOff" };
    }
}
