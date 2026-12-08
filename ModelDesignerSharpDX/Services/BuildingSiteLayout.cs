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
        var parkingCenters = new List<double>();
        bool loadingDoors = s.Loading && b.Doors.Any(door=>door.Type is BuildingDoorType.Loading or BuildingDoorType.Shipping);
        if (loadingDoors) pw=Math.Min(pw,b.Width);
        double driveWidth = Math.Min(s.DrivewayWidth,w);
        double driveX = -w/2+driveWidth/2;
        double aisle = facade-walk-s.SpaceDepth-s.LaneWidth/2;
        bool parking = s.Parking && pd >= s.SpaceDepth+s.LaneWidth && pw >= driveWidth+s.SpaceWidth;
        if (parking)
        {
            Patch("Parking",0,facade-walk-pd/2,pw,pd,"#55585B");
            Patch("TravelLane",0,aisle,w,s.LaneWidth,"#55585B");
            int capacity = (int)Math.Floor((pw-driveWidth)/s.SpaceWidth);
            for(int i=0;i<capacity && parkingCenters.Count<s.RequestedSpaces;i++)
            {
                double x=-pw/2+driveWidth+(i+.5)*s.SpaceWidth;
                if (loadingDoors && b.Doors.Any(door=>door.Wall==BuildingWallSide.Front && door.Type is BuildingDoorType.Loading or BuildingDoorType.Shipping && Math.Abs(x-door.Position)<door.Width/2+s.SpaceWidth/2+2)) continue;
                parkingCenters.Add(x);
                foreach(double edgeX in new[]{x-s.SpaceWidth/2,x+s.SpaceWidth/2})
                    r.Stripes.Add(new("Stripe",edgeX,facade-walk-s.SpaceDepth/2,.18,s.SpaceDepth,"White"));
            }
            r.ParkingSpaces=parkingCenters.Count;
            for(int i=0;i<parkingCenters.Count;i++)
            {
                double x=parkingCenters[i];
                var start=new Point3D(driveX,aisle,.18);
                var turn=new Point3D(x,aisle,.18);
                var stall=new Point3D(x,facade-walk-s.SpaceDepth/2,.18);
                Add("Parking "+(i+1),"DeepSkyBlue",start,turn,stall);
                Add("Parking exit "+(i+1),"DeepSkyBlue",stall,turn,start);
            }
        }
        else aisle=facade-Math.Min(front/2,Math.Max(walk,s.LaneWidth/2+1));
        var gate=new Point3D(driveX,edge,.18);
        var entry=new Point3D(driveX,aisle,.18);
        if (s.Driveway && front > .1)
        {
            Patch("Driveway",driveX,(edge+aisle)/2,driveWidth,aisle-edge,"#55585B");
            Add("Driveway entrance","DeepSkyBlue",gate,entry);
            Add("Driveway exit","DeepSkyBlue",entry,gate);
        }
        if (!loadingDoors && s.Loading && side >= s.LoadingWidth && d/2 - facade >= s.LoadingDepth && front >= s.LoadingWidth+2)
        {
            double x=b.Width/2+s.LoadingWidth/2;
            double y=facade+s.LoadingDepth/2;
            Patch("TruckLoading",x,y,s.LoadingWidth,s.LoadingDepth,"#77736C");
            Patch("TruckAccess",(driveX+x)/2,aisle,x-driveX+s.LoadingWidth,s.LaneWidth,"#77736C");
            r.Stripes.Add(new("LoadingBay",x,y,s.LoadingWidth,.15,"White"));
            Add("Truck loading","Orange",entry,new(x,aisle,.18),new(x,y,.18));
            Add("Truck exit","Orange",new(x,y,.18),new(x,aisle,.18),entry);
        }
        foreach (var door in b.Doors)
        {
            bool truck=door.Type is BuildingDoorType.Loading or BuildingDoorType.Shipping;
            if(truck && !s.Loading) continue;
            if (door.Wall != BuildingWallSide.Front && (side < 3 || front < 3)) continue;
            var center=BuildingWallCoordinates.DoorCenter(b,door);
            var outward=BuildingWallCoordinates.Outward(door.Wall);
            double available=door.Wall switch {BuildingWallSide.Front=>center.Y+d/2,BuildingWallSide.Rear=>d/2-center.Y,BuildingWallSide.Left=>center.X+w/2,_=>w/2-center.X};
            double depth=truck?(s.AutoSize?Math.Min(s.LoadingDepth,available):s.LoadingDepth):Math.Min(5,available);
            double apronWidth=truck?Math.Max(s.LoadingWidth,door.Width+4):3;
            double tangentRoom=door.Wall is BuildingWallSide.Front or BuildingWallSide.Rear?w/2-Math.Abs(center.X):d/2-Math.Abs(center.Y);
            double accessWidth=truck?Math.Min(s.LoadingWidth,door.Wall==BuildingWallSide.Front?front-2:Math.Min(side-2,front-2)):3;
            if(depth<=0 || depth>available || apronWidth/2>tangentRoom || (truck && (depth<18 || accessWidth<8))) continue;
            double stopDistance=truck?Math.Max(6,accessWidth/2+.5):0;
            var outer=center+outward*(truck?depth-accessWidth/2:depth);
            var stop=center+outward*stopDistance;
            outer.Z=.18;stop.Z=truck?.18:b.FoundationHeight+.18;
            double left=-b.Width/2-side/2,right=b.Width/2+side/2,rear=b.Depth/2+front/2;
            var route=new List<Point3D>{entry};
            if(door.Wall==BuildingWallSide.Front)route.Add(new(center.X,aisle,.18));
            else if(door.Wall==BuildingWallSide.Left){route.Add(new(left,aisle,.18));route.Add(new(left,center.Y,.18));}
            else if(door.Wall==BuildingWallSide.Right){route.Add(new(right,aisle,.18));route.Add(new(right,center.Y,.18));}
            else {route.Add(new(left,aisle,.18));route.Add(new(left,rear,.18));route.Add(new(center.X,rear,.18));}
            route.Add(outer);route.Add(stop);
            if(truck)
            {
                var midpoint=center+outward*(depth/2);
                bool horizontal=door.Wall is BuildingWallSide.Front or BuildingWallSide.Rear;
                Patch("LoadingApron_"+door.Id.ToString("N"),midpoint.X,midpoint.Y,horizontal?apronWidth:depth,horizontal?depth:apronWidth,"#77736C");
                r.Stripes.Add(new("LoadingPosition",stop.X,stop.Y,horizontal?door.Width:.15,horizontal?.15:door.Width,"White"));
                Add("Loading door "+door.Id,"Orange",route.ToArray());
                Add("Loading exit "+door.Id,"Orange",route.AsEnumerable().Reverse().ToArray());
            }
            else
            {
                Add("Pedestrian entrance "+door.Id,"LimeGreen",route.ToArray());
                if(door.Wall==BuildingWallSide.Front)
                for(int i=0;i<parkingCenters.Count;i++)
                    Add("Walk from space "+(i+1)+" to "+door.Id,"LimeGreen",new(parkingCenters[i],facade-walk,.18),new(parkingCenters[i],facade-walk/2,.18),new(center.X,facade-walk/2,.18),stop);
            }
            for(int i=1;i<route.Count;i++)
            {
                var from=route[i-1];var to=route[i];
                // Axis-aligned access strips avoid the building footprint.
                double width=Math.Abs(to.X-from.X)+accessWidth,dep=Math.Abs(to.Y-from.Y)+accessWidth;
                Patch(truck?"LoadingAccess":"EntranceWalk",(from.X+to.X)/2,(from.Y+to.Y)/2,width,dep,truck?"#77736C":"#C5BCA9");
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

