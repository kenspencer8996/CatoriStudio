using CatoriInterfaces;
using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;

namespace ModelDesignerSharpDX.Controls;

public sealed class ModelInstanceControl : GroupModel3D, IKeyframeAnimatable
{
    public Matrix3D AttachmentFrame { get; private set; } = Matrix3D.Identity;
    private bool attachmentVisible = true;
    public void SetAttachmentFrame(Matrix3D frame, bool visible = true)
    {
        AttachmentFrame = frame;
        attachmentVisible = visible;
        ApplyTransform();
    }
	 public Cnc3DPrinter cnc3DPrinter;
	 public CncLathe3D cncLathe3D;
	 public CncMillingMachine3D cncMillingMachine3D;
	 public DeliveryTruck3D deliveryTruck3D;
	 public Forklift3D forklift3D;

	 public Pallet3D pallet3D;

	 public FilamentSpool3D filamentSpool3D;

	 public CurvedConveyor3D curvedConveyor3D;

	 public ConveyorOffloader3D conveyorOffloader3D;

	 public SnowGlobe3D snowGlobe3D;

	 public FidgetSpinner3D fidgetSpinner3D;

    public WorldModelInstance Definition { get; }
    public ModelBackground Asset { get; } = null!;
    public AirlinerModel3D? Airliner { get; }
    public RollingRobot3D? RollingRobot { get; }
    public DeliveryDrone3D? Drone { get; }
    public PaintMachine3D? PaintMachine { get; }
    public AssemblyMachine3D? AssemblyMachine { get; }

    public RobotPose? RobotPose { get; }
    public ModelDesignerSharpDX.Controls.Kiosk.Kiosk3D? Kiosk { get; }
    public WorldModelActions Actions { get; }
    public Rect3D LocalBounds { get; }
    private Point3D pivot;
    public Point3D Pivot => Definition.IsAvatar && Asset is not null ? new Point3D(LocalBounds.X + LocalBounds.SizeX / 2, LocalBounds.Y + LocalBounds.SizeY / 2, LocalBounds.Z) : pivot;
    public Rect3D WorldBounds => Transform.TransformBounds(LocalBounds);
    public ModelInstanceControl(WorldModelInstance definition)
    {
        Definition = definition;
        AttachmentFrame = WorldAttachment.Read(definition.AttachmentTransform);
        Name = "WorldModel_" + definition.InstanceId.ToString("N");
        if (definition.ModelPath == AirlinerModel3D.AssetReference)
        {
            Airliner = new AirlinerModel3D();

            Children.Add(Airliner);
            LocalBounds = new Rect3D(-72, -66, -20, 144, 132, 50);
        }
        //InsertNewWidgetsHere

else if (definition.ModelPath ==  FidgetSpinner3D.AssetReference)
{
   fidgetSpinner3D = new  FidgetSpinner3D();
    Children.Add(fidgetSpinner3D);
    LocalBounds = fidgetSpinner3D.LocalBounds;
}


else if (definition.ModelPath ==  SnowGlobe3D.AssetReference)
{
   snowGlobe3D = new  SnowGlobe3D();
    Children.Add(snowGlobe3D);
    LocalBounds = snowGlobe3D.LocalBounds;
}


else if (definition.ModelPath ==  ConveyorOffloader3D.AssetReference)
{
   conveyorOffloader3D = new  ConveyorOffloader3D();
    Children.Add(conveyorOffloader3D);
    LocalBounds = conveyorOffloader3D.LocalBounds;
}


else if (definition.ModelPath ==  CurvedConveyor3D.AssetReference)
{
   curvedConveyor3D = new  CurvedConveyor3D();
    Children.Add(curvedConveyor3D);
    LocalBounds = curvedConveyor3D.LocalBounds;
}


else if (definition.ModelPath ==  FilamentSpool3D.AssetReference)
{
   filamentSpool3D = new  FilamentSpool3D();
    Children.Add(filamentSpool3D);
    LocalBounds = filamentSpool3D.LocalBounds;
}


else if (definition.ModelPath ==  Pallet3D.AssetReference)
{
   pallet3D = new  Pallet3D();
    Children.Add(pallet3D);
    LocalBounds = pallet3D.LocalBounds;
}

else if (definition.ModelPath ==  Cnc3DPrinter.AssetReference)
{
   cnc3DPrinter = new  Cnc3DPrinter();
    Children.Add(cnc3DPrinter);
    LocalBounds = cnc3DPrinter.LocalBounds;
}
else if (definition.ModelPath ==  CncLathe3D.AssetReference)
{
   cncLathe3D = new  CncLathe3D();
    Children.Add(cncLathe3D);
    LocalBounds = cncLathe3D.LocalBounds;
}
else if (definition.ModelPath ==  CncMillingMachine3D.AssetReference)
{
   cncMillingMachine3D = new  CncMillingMachine3D();
    Children.Add(cncMillingMachine3D);
    LocalBounds = cncMillingMachine3D.LocalBounds;
}
else if (definition.ModelPath ==  DeliveryTruck3D.AssetReference)
{
   deliveryTruck3D = new  DeliveryTruck3D();
    Children.Add(deliveryTruck3D);
    LocalBounds = deliveryTruck3D.LocalBounds;
}
else if (definition.ModelPath ==  Forklift3D.AssetReference)
{
   forklift3D = new  Forklift3D();
    Children.Add(forklift3D);
    LocalBounds = forklift3D.LocalBounds;
}
        else if (definition.ModelPath == ConveyorWithRollers.AssetReference)
        {
            ConveyorWithRollers conveyor = new ConveyorWithRollers();
            Children.Add(conveyor);
            LocalBounds = conveyor.LocalBounds;
        }
        else if (definition.ModelPath == RollingRobot3D.AssetReference)
        {
            RollingRobot = new RollingRobot3D();
            Children.Add(RollingRobot);
            LocalBounds = new Rect3D(-1, -1, 0, 2, 2, 3);
            //LocalBounds = new Rect3D(-72, -66, -20, 144, 132, 50);
        }
        else if (definition.ModelPath == WorkTable3D.AssetReference)
        {
            WorkTable3D workTable = new WorkTable3D();
            Children.Add(workTable);
            LocalBounds = new Rect3D(
                -3, -1.5, 0,
                 6, 3, 3);
        }
        else if (definition.ModelPath == Robot3D.AssetReference)
        {
            RobotPose = new RobotPose();
            Robot3D robot = new Robot3D(RobotPose);
            robot.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), 90));
            Children.Add(robot);
            LocalBounds = new Rect3D(
                -3, -1.5, 0,
                 6, 3, 3);
        }

        else if (definition.ModelPath == DeliveryDrone3D.AssetReference)
        {
            Drone = new DeliveryDrone3D();
            Drone.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), 90));
            Children.Add(Drone);
            LocalBounds = new Rect3D(
                -3, -1.5, 0,
                 6, 3, 3);
        }
        else if (definition.ModelPath == PaintMachine3D.AssetReference)
        {
            PaintMachine = new PaintMachine3D();
            Children.Add(PaintMachine);
            LocalBounds = PaintMachine.LocalBounds;
        }
        else if (definition.ModelPath == AssemblyMachine3D.AssetReference)
        {
            AssemblyMachine = new AssemblyMachine3D();
            Children.Add(AssemblyMachine);
            LocalBounds = AssemblyMachine.LocalBounds;
        }
        else if (definition.ModelPath == SceneComponentControl.SimpleCarAssetReference)
        {
            var car = new SceneComponentControl(new SceneComponentDefinition { Kind = SceneComponentKind.SimpleCar, Variant = "Blue", Name = "Car", Width = 6, Depth = 15, Height = 5 });
            car.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), 90));
            Children.Add(car);
            LocalBounds = car.Transform.TransformBounds(car.LocalBounds);
        }
        else if (definition.ModelPath == ModelDesignerSharpDX.Controls.Kiosk.Kiosk3D.AssetReference)
        {
            Kiosk = new ModelDesignerSharpDX.Controls.Kiosk.Kiosk3D();
            Children.Add(Kiosk);
            LocalBounds = Kiosk.LocalBounds;
        }
        else
        {

            Asset = ModelBackground.Load(definition.ModelPath, definition.SourceYUp);
            Children.Add(Asset.Model);
            LocalBounds = Asset.Bounds;
        }
        if (Asset is null)
        {
            var measured = NativeModelBounds.Measure(this);
            if (!measured.IsEmpty)
            {
                LocalBounds = measured;
            }
        }
        var bounds = LocalBounds;
        pivot = definition.ModelPath == ConveyorWithRollers.AssetReference ? new Point3D(0, 0, 5) : definition.ModelPath == SceneComponentControl.SimpleCarAssetReference ? new Point3D(bounds.X + bounds.SizeX / 2, bounds.Y + bounds.SizeY / 2, bounds.Z) : Asset?.Model is Street3D ? new Point3D(0, 0, 0) : Asset?.Model is Building3D building ? building.Pivot
            : new Point3D(bounds.X + bounds.SizeX / 2, bounds.Y + bounds.SizeY / 2, bounds.Z + bounds.SizeZ / 2);
        ApplyTransform();
        Actions = new WorldModelActions(this);
    }
    public bool? ActionVisibility
    {
        get;
        private set;
    }
    public void ResetActionVisibility()
    {
        ActionVisibility = null;
        ApplyTransform();
    }
    public List<string> GetActions()
    {
        return Children.OfType<IKeyframeAnimatable>().SelectMany(control => control.GetActions())
            .Concat(new[] { "ShowObject", "HideObject" }).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
    public void ExecuteKeyframe(string json)
    {
        var commands = KeyframeCommands.Read(json);
        KeyframeCommands.Validate(this, commands);
        foreach (var command in commands)
        {
            if (command.Action.Equals("ShowObject", StringComparison.OrdinalIgnoreCase) || command.Action.Equals("HideObject", StringComparison.OrdinalIgnoreCase))
            {
                ActionVisibility = command.Action.Equals("ShowObject", StringComparison.OrdinalIgnoreCase);
                Visibility = ActionVisibility.Value ? Visibility.Visible : Visibility.Collapsed;
                continue;
            }
            var control = Children.OfType<IKeyframeAnimatable>()
              .First(item => item.GetActions()
                  .Select(KeyframeCommands.GetActionName)
                  .Contains(command.Action, StringComparer.OrdinalIgnoreCase));

            control.ExecuteKeyframe(command.Json);
        }
    }
    public event Action<Guid>? PoseChanged;
    public void ApplyPlaybackPose(Point3D position, double heading, double pitch)
    {
        var result = LocalTransform();
        result.Children.RemoveAt(result.Children.Count - 1);
        var anchor = Children.OfType<IWorldPathAnchor>().FirstOrDefault()?.GetPathAnchor(Pivot) ?? Pivot;
        var transformedAnchor = result.Transform(anchor);
        result.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), -pitch), transformedAnchor));
        result.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), heading), transformedAnchor));
        result.Children.Add(new TranslateTransform3D(position.X - transformedAnchor.X, position.Y - transformedAnchor.Y, position.Z - transformedAnchor.Z));
        result.Children.Add(new MatrixTransform3D(AttachmentFrame));
        Transform = result;
        PoseChanged?.Invoke(Definition.InstanceId);
    }
    public void ApplyTransform()
    {
        var result = LocalTransform();
        result.Children.Add(new MatrixTransform3D(AttachmentFrame));
        Transform = result;
        Visibility = (attachmentVisible && (Actions?.VisibilityOverride ?? Definition.IsVisible)) ? Visibility.Visible : Visibility.Collapsed;
    }
    private Transform3DGroup LocalTransform()
    {
        var data = Definition;
        var result = new Transform3DGroup();
        result.Children.Add(new ScaleTransform3D(data.ScaleX, data.ScaleY, data.ScaleZ, Pivot.X, Pivot.Y, Pivot.Z));
        result.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), data.RotationX), Pivot));
        result.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), data.RotationY), Pivot));
        result.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), data.RotationZ), Pivot));
        result.Children.Add(new TranslateTransform3D(data.X, data.Y, data.Z));
        return result;
    }
}







