using System;
using System.Collections.Generic;
using System.Text;

namespace ModelDesignerSharpDX.Controls.Kiosk
{
    using System;
    using System.Numerics;
    using System.Windows.Media;
    using System.Windows.Media.Media3D;
    using HelixToolkit.Geometry;
    using HelixToolkit.Wpf.SharpDX;
    using HelixToolkit.SharpDX;

    public class Kiosk3D : GroupModel3D
    {
        public const string AssetReference = "builtin:kiosk";

        public double Width { get; set; } = 2.5;
        public double Depth { get; set; } = 1.5;
        public double Height { get; set; } = 5.5;

        public KioskShape Shape { get; set; }
            = KioskShape.Pedestal;

        public Color BodyColor { get; set; }
            = Color.FromRgb(232, 78, 72);

        public Color TrimColor { get; set; }
            = Color.FromRgb(142, 37, 49);

        public Color AccentColor { get; set; }
            = Color.FromRgb(255, 179, 77);

        public Color ScreenColor { get; set; }
            = Color.FromRgb(120, 183, 200);

        public Color ButtonColor { get; set; }
            = Color.FromRgb(241, 107, 105);

        public Color BaseColor { get; set; }
            = Color.FromRgb(65, 65, 70);

        public string HeaderText { get; set; }
            = "AIR TRAVEL";

        public string Destination { get; set; }
            = "Mountains";

        public string ButtonText { get; set; }
            = "BUY TICKET";

        public decimal Cost { get; set; } = 25;

        public string PurchaseStatus { get; private set; }
            = string.Empty;

        public MeshGeometryModel3D PurchaseButton
        {
            get;
            private set;
        } = null!;

        public MeshGeometryModel3D Screen
        {
            get;
            private set;
        } = null!;

        public MeshGeometryModel3D CardReader
        {
            get;
            private set;
        } = null!;

        public MeshGeometryModel3D Header
        {
            get;
            private set;
        } = null!;

        public event EventHandler? PurchaseRequested;

        public Rect3D LocalBounds => new(
            -Width / 2,
            -Depth / 2 - 0.12,
            0,
            Width,
            Depth + 0.12,
            Height);

        public Kiosk3D()
        {
            Rebuild();
        }

        public void Rebuild()
        {
            ValidateDimensions();

            foreach (var child in Children.ToArray())
            {
                Children.Remove(child);
                child.Dispose();
            }

            double w = Width;
            double d = Depth;
            double h = Height;

            var body = CreateMaterial(BodyColor);
            var trim = CreateMaterial(TrimColor);
            var accent = CreateMaterial(AccentColor);
            var screen = CreateMaterial(ScreenColor);
            var button = CreateMaterial(ButtonColor);
            var baseMaterial = CreateMaterial(BaseColor);

            var dark = CreateMaterial(
                Color.FromRgb(35, 45, 55));

            // Ground-level base

            AddBox(
                "Base",
                0, 0, h * 0.02,
                w, d, h * 0.04,
                baseMaterial);

            switch (Shape)
            {
                case KioskShape.Pedestal:

                    AddBox(
                        "Pedestal",
                        0, 0, h * 0.29,
                        w * 0.48,
                        d * 0.65,
                        h * 0.50,
                        body);

                    AddBox(
                        "PedestalAccent",
                        0, -d * 0.335, h * 0.29,
                        w * 0.30,
                        0.025,
                        h * 0.34,
                        accent);

                    break;

                case KioskShape.Cabinet:

                    AddBox(
                        "Cabinet",
                        0, 0, h * 0.29,
                        w * 0.94,
                        d * 0.94,
                        h * 0.50,
                        body);

                    AddBox(
                        "CabinetAccent",
                        0, -d * 0.48, h * 0.29,
                        w * 0.72,
                        0.025,
                        h * 0.34,
                        accent);

                    break;

                case KioskShape.AngledTerminal:

                    AddBox(
                        "TerminalSupport",
                        0, d * 0.10, h * 0.29,
                        w * 0.65,
                        d * 0.70,
                        h * 0.50,
                        body);

                    break;
            }

            BuildHead(body, trim, accent, screen, button, dark);
        }

        private void BuildHead(
            PhongMaterial body,
            PhongMaterial trim,
            PhongMaterial accent,
            PhongMaterial screen,
            PhongMaterial button,
            PhongMaterial dark)
        {
            double w = Width;
            double d = Depth;
            double h = Height;

            var head = new GroupModel3D
            {
                Name = "KioskHead"
            };

            Children.Add(head);

            // Main housing

            AddBox(
                "Housing",
                0, 0, h * 0.75,
                w, d * 0.90, h * 0.50,
                body, head);

            double front = -d * 0.45;

            // Destination header

            Header = AddBox(
                "Header",
                0, front - 0.025, h * 0.935,
                w * 0.85, 0.05, h * 0.085,
                trim, head);

            // Screen bezel

            AddBox(
                "ScreenBezel",
                0, front - 0.025, h * 0.77,
                w * 0.83, 0.05, h * 0.22,
                dark, head);

            // Display screen

            Screen = AddBox(
                "Screen",
                0, front - 0.065, h * 0.77,
                w * 0.74, 0.025, h * 0.18,
                screen, head);

            // Purchase button

            AddBox(
                "PurchaseButtonFrame",
                -w * 0.16, front - 0.025, h * 0.59,
                w * 0.48, 0.05, h * 0.09,
                trim, head);

            PurchaseButton = AddBox(
                "PurchaseButton",
                -w * 0.16, front - 0.065, h * 0.59,
                w * 0.43, 0.06, h * 0.07,
                button, head);

            // Card reader

            CardReader = AddBox(
                "CardReader",
                w * 0.29, front - 0.04, h * 0.59,
                w * 0.23, 0.08, h * 0.09,
                accent, head);

            // Card reader slot

            AddBox(
                "CardSlot",
                w * 0.29, front - 0.09, h * 0.59,
                w * 0.15, 0.025, h * 0.012,
                dark, head);

            // Card reader indicator

            AddBox(
                "CardReaderIndicator",
                w * 0.29, front - 0.09, h * 0.62,
                w * 0.045, 0.025, h * 0.012,
                CreateMaterial(Colors.LimeGreen), head);

            if (Shape == KioskShape.AngledTerminal)
            {
                head.Transform = new RotateTransform3D(
                    new AxisAngleRotation3D(
                        new Vector3D(1, 0, 0), -20),
                    new Point3D(0, 0, h * 0.75));
            }
        }

        private MeshGeometryModel3D AddBox(
            string name,
            double x,
            double y,
            double z,
            double width,
            double depth,
            double height,
            PhongMaterial material,
            GroupModel3D? parent = null)
        {
            var builder = new MeshBuilder();

            builder.AddBox(
                new Vector3(
                    (float)x,
                    (float)y,
                    (float)z),
                (float)width,
                (float)depth,
                (float)height);

            var model = new MeshGeometryModel3D
            {
                Name = name,
                Geometry = builder.ToMeshGeometry3D(),
                Material = material
            };

            (parent ?? this).Children.Add(model);

            return model;
        }

        private static PhongMaterial CreateMaterial(Color color)
        {
            return new PhongMaterial
            {
                DiffuseColor = new(
                    color.ScR,
                    color.ScG,
                    color.ScB,
                    color.ScA),

                AmbientColor = new(
                    0.25f, 0.25f, 0.25f, 1),

                SpecularColor = new(
                    0.35f, 0.35f, 0.35f, 1),

                SpecularShininess = 35
            };
        }

        public bool HandleHit(object? modelHit)
        {
            if (ReferenceEquals(modelHit, PurchaseButton) || ReferenceEquals(modelHit, PurchaseButton.SceneNode))
            {
                RequestPurchase();
                return true;
            }

            return false;
        }

        public void RequestPurchase()
        {
            PurchaseRequested?.Invoke(this, EventArgs.Empty);
        }

        public void SetPurchaseStatus(string status)
        {
            PurchaseStatus = status;
        }

        public void SetDestination(string destination)
        {
            Destination = destination;
        }

        public void SetCost(decimal cost)
        {
            Cost = cost;
        }

        private void ValidateDimensions()
        {
            if (Width <= 0 || Depth <= 0 || Height <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    "Kiosk dimensions must be positive.");
            }
        }
    }
}
