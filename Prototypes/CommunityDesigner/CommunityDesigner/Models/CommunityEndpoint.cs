using System.Windows.Media.Media3D;
namespace CommunityDesigner.Models;
public sealed record CommunityEndpoint(Guid InstanceId, Guid StreetId, bool End, Point3D Position, Vector3D Outward, double Width, int Lanes, double LaneWidth, double Shoulder, double SidewalkWidth, string SidewalkSides, double SidewalkSetback, string TrafficDirection);
