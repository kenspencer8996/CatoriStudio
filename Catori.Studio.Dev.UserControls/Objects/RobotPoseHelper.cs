using CatoriUCLibrary.Views.RobotArm;
using System.Text.Json;

namespace Catori.Studio.Dev.UserControls.Objects;

internal static class RobotPoseHelper
{
    internal const int MoveDurationMilliseconds=1500;
    internal const int PauseDurationMilliseconds=1000;

    internal static double NormalizeAngle(double angle)
    {
        angle%=360;
        if(angle>180)angle-=360;
        if(angle<=-180)angle+=360;
        return angle;
    }

    internal static RobotPose Deserialize(string? json)
    {
        var angles=JsonSerializer.Deserialize<double[]>(json??"[]")??[];
        double Get(int index)=>NormalizeAngle(index<angles.Length?angles[index]:0);
        return new RobotPose(Get(0),Get(1),Get(2),Get(3));
    }

    internal static RobotPose ForShortestMove(RobotPose current,string? savedJson)
    {
        var target=Deserialize(savedJson);
        double Closest(double from,double to)=>to+Math.Round((from-to)/360.0)*360.0;
        return new RobotPose(
            Closest(current.Joint1,target.Joint1),Closest(current.Joint2,target.Joint2),
            Closest(current.Joint3,target.Joint3),Closest(current.JointHand,target.JointHand));
    }

    internal static string Describe(RobotPose pose)
    {
        var angles=Normalize(pose);
        double x=0,y=0,worldAngle=0;
        foreach(double angle in angles)
        {
            worldAngle+=angle;
            double radians=worldAngle*Math.PI/180.0;
            x+=Math.Cos(radians)*124;
            y+=Math.Sin(radians)*124;
        }
        return $"Joints: {string.Join(", ",angles.Select(angle=>angle.ToString("0.0°")))}\nHand offset: X {x:0}, Y {y:0}";
    }

    internal static double[] Normalize(RobotPose pose)=>
    [
        NormalizeAngle(pose.Joint1),NormalizeAngle(pose.Joint2),
        NormalizeAngle(pose.Joint3),NormalizeAngle(pose.JointHand)
    ];

}
