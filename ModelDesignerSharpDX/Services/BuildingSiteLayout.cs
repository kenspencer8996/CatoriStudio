using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;

public sealed record SitePatch(string Name, double X, double Y, double Width, double Depth, string Color);
public sealed class BuildingSitePlan
{
    public List<SitePatch> Patches { get; } = new();
    public List<SitePatch> Stripes { get; } = new();
    public List<WorldPathDefinition> Paths { get; } = new();
    public int ParkingSpaces { get; set; }
}
public static class BuildingSiteLayout
{
    public static void Validate(BuildingDefinition b)
    {
        var s = b.Site ?? throw new ArgumentException("Building site settings are missing.");
        if (!s.Enabled) return;
        foreach (var v in new[] { s.LotWidth, s.LotDepth, s.ParkingWidth, s.ParkingDepth, s.SpaceWidth, s.SpaceDepth, s.LaneWidth, s.DrivewayWidth, s.LoadingWidth, s.LoadingDepth })
            if (!double.IsFinite(v) || v <= 0 || v > 100000) throw new ArgumentException("Site dimensions must be positive and finite (maximum 100,000 feet).");
        if (s.RequestedSpaces < 0 || s.RequestedSpaces > 500) throw new ArgumentException("Choose between 0 and 500 parking spaces.");
    }
    public static BuildingSitePlan Create(BuildingDefinition b)
    {
        Validate(b);
        var r = new BuildingSitePlan();
        var s = b.Site;
        if (!s.Enabled) return r;
        double w = s.LotWidth, d = s.LotDepth;
        double side = Math.Max(0, (w - b.Width) / 2), front = Math.Max(0, (d - b.Depth) / 2);
        double edge = -d / 2, facade = -b.Depth / 2;
        void Patch(string name, double x, double y, double pw, double pd, string color)
        {
            double left=Math.Max(-w/2,x-pw/2),right=Math.Min(w/2,x+pw/2);
            double bottom=Math.Max(-d/2,y-pd/2),top=Math.Min(d/2,y+pd/2);
            if (right-left > .01 && top-bottom > .01) r.Patches.Add(new(name,(left+right)/2,(bottom+top)/2,right-left,top-bottom,color));
        }
        if (s.GreenArea)
        {
            Patch("FrontLawn",0,edge+front/2,w,front,"#659B46");
            Patch("RearLawn",0,d/2-front/2,w,front,"#659B46");
            Patch("LeftLawn",-w/2+side/2,0,side,Math.Min(b.Depth,d),"#659B46");
            Patch("RightLawn",w/2-side/2,0,side,Math.Min(b.Depth,d),"#659B46");
        }
        // Leave a pedestrian strip between the front row and the building/porch.
        double walk = Math.Min(front, Math.Max(5, b.Porch.Type == BuildingPorchType.None ? 5 : b.Porch.Depth + 3));
        double pw = Math.Min(w, s.AutoSize ? w : s.ParkingWidth);
        double pd = Math.Min(Math.Max(0,front-walk), s.AutoSize ? front : s.ParkingDepth);
        double driveWidth = Math.Min(s.DrivewayWidth,w);
        double driveX = -w/2+driveWidth/2;
        double aisle = facade-walk-s.SpaceDepth-s.LaneWidth/2;
        bool parking = s.Parking && pd >= s.SpaceDepth+s.LaneWidth && pw >= driveWidth+s.SpaceWidth;
        if (parking)
        {
            Patch("Parking",0,facade-walk-pd/2,pw,pd,"#55585B");
            Patch("TravelLane",0,aisle,w,s.LaneWidth,"#55585B");
            int count = Math.Min(s.RequestedSpaces,(int)Math.Floor((pw-driveWidth)/s.SpaceWidth));
            r.ParkingSpaces = count;
            for (int i=0; i<=count; i++)
                r.Stripes.Add(new("Stripe",-pw/2+driveWidth+i*s.SpaceWidth,facade-walk-s.SpaceDepth/2,.12,s.SpaceDepth,"White"));
            for (int i=0; i<count; i++)
            {
                double x=-pw/2+driveWidth+(i+.5)*s.SpaceWidth;
                var start=new Point3D(driveX,aisle,.12);
                var turn=new Point3D(x,aisle,.12);
                var stall=new Point3D(x,facade-walk-s.SpaceDepth/2,.12);
                Add("Parking "+(i+1),"DeepSkyBlue",start,turn,stall);
                Add("Parking exit "+(i+1),"DeepSkyBlue",stall,turn,start);
            }
        }
        else aisle=facade-Math.Min(front/2,walk);
        var gate=new Point3D(driveX,edge,.12);
        var entry=new Point3D(driveX,aisle,.12);
        if (s.Driveway && front > .1)
        {
            Patch("Driveway",driveX,(edge+aisle)/2,driveWidth,aisle-edge,"#55585B");
            Add("Driveway entrance","DeepSkyBlue",gate,entry);
            Add("Driveway exit","DeepSkyBlue",entry,gate);
        }
        if (s.Loading && side >= s.LoadingWidth && d/2 - facade >= s.LoadingDepth && front > .1)
        {
            double x=b.Width/2+s.LoadingWidth/2;
            double y=facade+s.LoadingDepth/2;
            Patch("TruckLoading",x,y,s.LoadingWidth,s.LoadingDepth,"#77736C");
            Patch("TruckAccess",(driveX+x)/2,aisle,x-driveX+s.LoadingWidth,s.LaneWidth,"#77736C");
            r.Stripes.Add(new("LoadingBay",x,y,s.LoadingWidth,.15,"White"));
            Add("Truck loading","Orange",entry,new(x,aisle,.12),new(x,y,.12));
            Add("Truck exit","Orange",new(x,y,.12),new(x,aisle,.12),entry);
        }
        foreach (var door in b.Doors)
        {
            if (front <= .1 || Math.Abs(door.Position) > w/2) continue;
            var landing=new Point3D(door.Position,facade-walk/2,.12);
            var entrance=new Point3D(door.Position,facade,b.FoundationHeight+.12);
            if (door.Type is BuildingDoorType.Loading or BuildingDoorType.Shipping)
            {
                if (s.Loading && side >= s.LoadingWidth && d/2 - facade >= s.LoadingDepth)
                    Add("Loading door "+door.Id,"Orange",new(b.Width/2+s.LoadingWidth/2,facade+s.LoadingDepth/2,.12),new(b.Width/2+s.LoadingWidth/2,aisle,.12),new(door.Position,aisle,.12),entrance);
                continue;
            }
            Patch("EntranceWalk",door.Position,(facade+landing.Y)/2,3,facade-landing.Y,"#C5BCA9");
            Patch("ParkingWalk",(driveX+door.Position)/2,landing.Y,Math.Abs(door.Position-driveX)+3,3,"#C5BCA9");
            Add("Pedestrian entrance "+door.Id,"LimeGreen",new(driveX,aisle,.12),new(driveX,landing.Y,.12),landing,entrance);
            for (int i=0;i<r.ParkingSpaces;i++)
            {
                double x=-pw/2+driveWidth+(i+.5)*s.SpaceWidth;
                Add("Walk from space "+(i+1)+" to "+door.Id,"LimeGreen",new(x,facade-walk,.12),new(x,landing.Y,.12),landing,entrance);
            }
        }
        return r;
        void Add(string name,string color,params Point3D[] points)
        {
            var path=new WorldPathDefinition { Name=name,Color=color,StreetPathKey="site:"+name };
            foreach(var point in points)
                if (path.Points.Count==0 || (path.Points[^1].Position-point).Length>.001) path.Points.Add(StreetLayout.Point(point));
            if(path.Points.Count>=2) r.Paths.Add(path);
        }
    }
    public static List<WorldPathDefinition> Generate(BuildingDefinition b, Guid owner, Transform3D transform)
    {
        var paths=Create(b).Paths;
        foreach(var path in paths)
        {
            path.StreetInstanceId=owner;
            foreach(var point in path.Points)
            {
                var p=transform.Transform(point.Position); point.X=p.X;point.Y=p.Y;point.Z=p.Z;
            }
            path.StreetGeneratedFingerprint=StreetPathGeneration.Fingerprint(path);
        }
        return paths;
    }
}
