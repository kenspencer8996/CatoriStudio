using CatoriInterfaces;
using ModelDesignerSharpDX.Controls;

using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using System;
using System.Numerics;
using System.Windows;
using System.Windows.Media.Media3D;
using static System.Windows.Forms.Design.AxImporter;
using Color = System.Windows.Media.Color;
using Colors = System.Windows.Media.Colors;
using MeshGeometry3D = HelixToolkit.SharpDX.MeshGeometry3D;
namespace ModelDesignerSharpDX.Controls;
public class PaintMachine3D : GroupModel3D, IKeyframeAnimatable, IKeyframePlayback, ModelDesignerSharpDX.Services.IWorldPathInteractionProvider
{
    public IReadOnlyList<ModelDesignerSharpDX.Models.WorldPathInteraction> PathInteractions => new[]
    {
        new ModelDesignerSharpDX.Models.WorldPathInteraction(new Point3D(-Length / 2, 0, Clearance / 2), "StartPainting"),
        new ModelDesignerSharpDX.Models.WorldPathInteraction(new Point3D(Length / 2, 0, Clearance / 2), "StopPainting")
    };
    public const string AssetReference = "builtin:paintmachine";

    public double Length { get; set; } = 10;
    public double Width { get; set; } = 8;
    public double Height { get; set; } = 9;
    public double Clearance { get; set; } = 6.5;
    public double LegThickness { get; set; } = 0.4;

    public Color BodyColor { get; set; } = Colors.SteelBlue;
    public Color FrameColor { get; set; } = Colors.DimGray;
    public Color TrimColor { get; set; } = Colors.Silver;
    public Color PaintColor { get; set; } = Colors.DodgerBlue;

    public bool IsPainting { get; private set; }
    public bool LightsOn { get; private set; } = true;

    private PhongMaterial greenLight = null!;
    private PhongMaterial amberLight = null!;
    private PhongMaterial redLight = null!;
    private PhongMaterial interiorLight = null!;

    public event EventHandler? PaintingStarted;
    public event EventHandler? PaintingCompleted;

    public Rect3D LocalBounds { get; private set; }

    public PaintMachine3D()
    {
        Rebuild();
    }
public void Rebuild()
    {
        ValidateDimensions();

        Children.Clear();

        var body = CreateMaterial(BodyColor);
        var frame = CreateMaterial(FrameColor);
        var trim = CreateMaterial(TrimColor);
        var black = CreateMaterial(Colors.Black);

        greenLight = CreateMaterial(Colors.LimeGreen);
        amberLight = CreateMaterial(Colors.Orange);
        redLight = CreateMaterial(Colors.Red);
        interiorLight = CreateMaterial(Colors.Ivory);

        BuildFrame(frame);
        BuildHousing(body, trim);
        BuildSprayNozzles(trim);
        BuildInteriorLights();
        BuildControlPanel(frame, black);
        BuildStatusTower(frame);

        LocalBounds = new Rect3D(
            -Length / 2,
            -Width / 2 - 0.3,
            0,
            Length,
            Width + 0.3,
            Height + 1.1);

        UpdateLights();
    }

    private void ValidateDimensions()
    {
        if (Length <= 2 || Width <= 2)
            throw new ArgumentException(
                "Invalid paint machine dimensions.");

        if (Clearance <= 0 || Height <= Clearance + 0.5)
            throw new ArgumentException(
                "Invalid overhead clearance.");

        if (LegThickness <= 0 ||
            LegThickness >= Math.Min(Length, Width) / 4)
            throw new ArgumentException(
                "Invalid leg thickness.");
    }

    private void BuildFrame(PhongMaterial material)
    {
        double x = Length / 2 - LegThickness / 2;
        double y = Width / 2 - LegThickness / 2;

        foreach (double px in new[] { -x, x })
        {
            foreach (double py in new[] { -y, y })
            {
                AddBox(
                    px, py, Clearance / 2,
                    LegThickness,
                    LegThickness,
                    Clearance,
                    material);

                AddBox(
                    px, py, 0.075,
                    LegThickness + 0.3,
                    LegThickness + 0.3,
                    0.15,
                    material);
            }
        }
    }

    private void BuildHousing(
        PhongMaterial body,
        PhongMaterial trim)
    {
        double housingHeight = Height - Clearance;
        double centerZ = Clearance + housingHeight / 2;

        // Top enclosure
        AddBox(
            0, 0, Height - 0.15,
            Length, Width, 0.3,
            body);

        // Side panels
        foreach (double side in new[] { -1.0, 1.0 })
        {
            AddBox(
                0,
                side * (Width / 2 - 0.125),
                centerZ,
                Length,
                0.25,
                housingHeight,
                body);

            AddBox(
                0,
                side * (Width / 2 - 0.125),
                Clearance + 0.15,
                Length,
                0.3,
                0.3,
                trim);
        }

        // Overhead entrance and exit panels
        foreach (double end in new[] { -1.0, 1.0 })
        {
            AddBox(
                end * (Length / 2 - 0.125),
                0,
                centerZ,
                0.25,
                Width,
                housingHeight,
                body);
        }
    }

    private void BuildSprayNozzles(PhongMaterial trim)
    {
        var paint = CreateMaterial(PaintColor);

        // Overhead spray manifold
        AddBox(
            0, 0, Clearance + 0.35,
            Length - 1,
            0.25,
            0.25,
            trim);

        // Three overhead spray heads
        for (int i = -1; i <= 1; i++)
        {
            double x = i * Length / 3;

            AddBox(
                x, 0, Clearance + 0.1,
                0.18, 0.18, 0.4,
                trim);

            AddBox(
                x, 0, Clearance - 0.15,
                0.3, 0.3, 0.15,
                paint);
        }

        // Side spray heads
        foreach (double side in new[] { -1.0, 1.0 })
        {
            double y = side * (Width / 2 - 0.4);

            for (int i = -1; i <= 1; i++)
            {
                double x = i * Length / 3;

                AddBox(
                    x, y, Clearance - 0.4,
                    0.25, 0.5, 0.25,
                    trim);

                AddBox(
                    x,
                    y - side * 0.3,
                    Clearance - 0.4,
                    0.2, 0.2, 0.2,
                    paint);
            }
        }
    }

    private void BuildInteriorLights()
    {
        foreach (double side in new[] { -1.0, 1.0 })
        {
            AddBox(
                0,
                side * Width / 3,
                Clearance + 0.05,
                Length - 1,
                0.18,
                0.12,
                interiorLight);
        }
    }

    private void BuildControlPanel(
        PhongMaterial frame,
        PhongMaterial black)
    {
        double x = -Length / 2 + 0.65;
        double y = -Width / 2 - 0.1;

        AddBox(
            x, y, 4.5,
            0.8, 0.35, 1.2,
            frame);

        // Display
        AddBox(
            x, y - 0.18, 4.75,
            0.6, 0.05, 0.4,
            black);

        // Start and stop indicators
        AddBox(
            x - 0.18, y - 0.2, 4.25,
            0.18, 0.1, 0.18,
            greenLight);

        AddBox(
            x + 0.18, y - 0.2, 4.25,
            0.18, 0.1, 0.18,
            redLight);
    }

    private void BuildStatusTower(PhongMaterial frame)
    {
        double x = -Length / 2 + 0.6;
        double y = -Width / 2 + 0.6;

        AddBox(
            x, y, Height + 0.15,
            0.12, 0.12, 0.3,
            frame);

        AddBox(
            x, y, Height + 0.4,
            0.3, 0.3, 0.2,
            greenLight);

        AddBox(
            x, y, Height + 0.65,
            0.3, 0.3, 0.2,
            amberLight);

        AddBox(
            x, y, Height + 0.9,
            0.3, 0.3, 0.2,
            redLight);
    }

    public void StartPainting()
    {
        if (IsPainting)
            return;

        IsPainting = true;
        UpdateLights();

        PaintingStarted?.Invoke(this, EventArgs.Empty);
    }

    public void StopPainting()
    {
        if (!IsPainting)
            return;

        IsPainting = false;
        UpdateLights();

        PaintingCompleted?.Invoke(this, EventArgs.Empty);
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

    public void SetPaintColor(Color color)
    {
        PaintColor = color;
        Rebuild();
    }

    private void UpdateLights()
    {
        SetLamp(
            greenLight,
            Colors.LimeGreen,
            LightsOn && !IsPainting);

        SetLamp(
            amberLight,
            Colors.Orange,
            LightsOn && IsPainting);

        SetLamp(
            redLight,
            Colors.Red,
            !LightsOn);

        SetLamp(
            interiorLight,
            Colors.Ivory,
            LightsOn);
    }

    private static void SetLamp(
        PhongMaterial material,
        Color color,
        bool illuminated)
    {
        float intensity = illuminated ? 1.0f : 0.15f;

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

            SpecularColor = new(0.25f, 0.25f, 0.25f, 1),
            SpecularShininess = 30
        };
    }

    private void AddBox(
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

        Children.Add(new MeshGeometryModel3D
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
        StopPainting();
    }
    public void ExecuteKeyframe(string json)
    {
        var commands = KeyframeCommands.Read(json);
        KeyframeCommands.Validate(this, commands);
        foreach (var command in commands)
        {
            switch (command.Action.ToLowerInvariant())
            {
                case "startpainting":
                    StartPainting();
                    break;
                case "stoppainting":
                    StopPainting();
                    break;
                case "turnlightson":
                    TurnLightsOn();
                    break;
                case "turnlightsoff":
                    TurnLightsOff();
                    break;
                case "netpaintcolor(color)":
                case "setpaintcolor":
                    if (!command.TryGet("Color", out var color))
                    {
                        throw new ArgumentException("SetPaintColor requires Color.");
                    }
                    SetPaintColor((Color)System.Windows.Media.ColorConverter.ConvertFromString(color.GetString()!));
                    break;
            }
        }
    }
    public List<string> GetActions()
    {
        return new() { "StartPainting", "StopPainting", "TurnLightsOn", "TurnLightsOff", "SetPaintColor", "NetPaintColor(color)" };
    }
}

