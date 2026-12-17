using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using CatoriInterfaces;
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.SharpDX;
using V = System.Numerics.Vector3;
using Color = System.Windows.Media.Color;
using MeshGeometry3D = HelixToolkit.SharpDX.MeshGeometry3D;

namespace ModelDesignerSharpDX.Controls;

internal static class LogisticsGeometry
{
    internal static PhongMaterial Material(Color color) => new() { DiffuseColor = new(color.ScR,color.ScG,color.ScB,color.ScA) };

    internal static MeshGeometryModel3D Box(GroupModel3D parent,double x,double y,double z,double l,double w,double h,PhongMaterial material)
    {
        var vertices = new V[] {
            new((float)(x-l/2),(float)(y-w/2),(float)(z-h/2)),
            new((float)(x+l/2),(float)(y-w/2),(float)(z-h/2)),
            new((float)(x+l/2),(float)(y+w/2),(float)(z-h/2)),
            new((float)(x-l/2),(float)(y+w/2),(float)(z-h/2)),
            new((float)(x-l/2),(float)(y-w/2),(float)(z+h/2)),
            new((float)(x+l/2),(float)(y-w/2),(float)(z+h/2)),
            new((float)(x+l/2),(float)(y+w/2),(float)(z+h/2)),
            new((float)(x-l/2),(float)(y+w/2),(float)(z+h/2)) };
        var geometry = NewMesh();
        int[,] faces = {{0,3,2,1},{4,5,6,7},{0,1,5,4},{1,2,6,5},{2,3,7,6},{3,0,4,7}};
        for(int i=0;i<6;i++)
        {
            Triangle(geometry,vertices[faces[i,0]],vertices[faces[i,1]],vertices[faces[i,2]]);
            Triangle(geometry,vertices[faces[i,0]],vertices[faces[i,2]],vertices[faces[i,3]]);
        }
        var model = new MeshGeometryModel3D { Geometry = geometry, Material = material };
        parent.Children.Add(model);
        return model;
    }

    internal static MeshGeometry3D NewMesh() => new() { Positions = new(), Normals = new(), Indices = new() };

    internal static void Triangle(MeshGeometry3D mesh,V a,V b,V c)
    {
        V n = V.Normalize(V.Cross(b-a,c-a));
        int i = mesh.Positions.Count;
        mesh.Positions.Add(a); mesh.Positions.Add(b); mesh.Positions.Add(c);
        mesh.Normals.Add(n); mesh.Normals.Add(n); mesh.Normals.Add(n);
        mesh.Indices.Add(i); mesh.Indices.Add(i+1); mesh.Indices.Add(i+2);
    }

    internal static void Cylinder(GroupModel3D parent,V a,V b,double radius,PhongMaterial material)
    {
        V axis = V.Normalize(b-a);
        V u = V.Normalize(V.Cross(axis,Math.Abs(axis.Z)>.9f ? V.UnitX : V.UnitZ));
        V v = V.Cross(axis,u);
        var mesh = NewMesh();
        for(int i=0;i<24;i++)
        {
            double t = i*Math.PI/12, next=(i+1)*Math.PI/12;
            V r = (float)radius*((float)Math.Cos(t)*u+(float)Math.Sin(t)*v);
            V s = (float)radius*((float)Math.Cos(next)*u+(float)Math.Sin(next)*v);
            Triangle(mesh,a+r,a+s,b+s);
            Triangle(mesh,a+r,b+s,b+r);
            Triangle(mesh,a,a+s,a+r);
            Triangle(mesh,b,b+r,b+s);
        }
        parent.Children.Add(new MeshGeometryModel3D { Geometry = mesh, Material = material });
    }
}
