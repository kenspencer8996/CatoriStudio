using Catori.Studio.Dev.Data.Entities;
using ModelDesignerSharpDX.Models;
namespace Catori.Studio.Dev.UserControls.Objects;

public static class ViewWorldModelMapping
{
    public static WorldModelInstance ToInstance(ViewWorldModelEntity data)
    {
        return new WorldModelInstance
        {
            InstanceId = data.InstanceId, Name = data.Name, ModelPath = data.ModelPath,
            SourceYUp = data.SourceYUp, IsVisible = data.IsVisible,
            X = data.X,
            Y = data.Y,
            Z = data.Z,
            RotationX = data.RotationX,
            RotationY = data.RotationY,
            RotationZ = data.RotationZ,
            ScaleX = data.ScaleX,
            ScaleY = data.ScaleY,
            ScaleZ = data.ScaleZ,        };
    }
    public static ViewWorldModelEntity ToEntity(WorldModelInstance data, long viewId)
    {
        return new ViewWorldModelEntity
        {
            ViewId = viewId, InstanceId = data.InstanceId, Name = data.Name, ModelPath = data.ModelPath,
            SourceYUp = data.SourceYUp, IsVisible = data.IsVisible,
            X = data.X,
            Y = data.Y,
            Z = data.Z,
            RotationX = data.RotationX,
            RotationY = data.RotationY,
            RotationZ = data.RotationZ,
            ScaleX = data.ScaleX,
            ScaleY = data.ScaleY,
            ScaleZ = data.ScaleZ,
        };
    }
}
