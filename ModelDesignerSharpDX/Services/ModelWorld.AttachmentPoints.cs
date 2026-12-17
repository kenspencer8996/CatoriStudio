using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public sealed partial class ModelWorld
{
    public AttachmentPointFrame GetAttachmentPointFrame(Guid modelId, Guid pointId)
    {
        var control = GetControl(modelId);
        var point = control.Definition.AttachmentPoints.SingleOrDefault(point => point.Id == pointId)
            ?? throw new ArgumentException("The attachment point does not belong to this model.");
        return AttachmentPointTransforms.ToWorld(point, control.Transform.Value);
    }
}
