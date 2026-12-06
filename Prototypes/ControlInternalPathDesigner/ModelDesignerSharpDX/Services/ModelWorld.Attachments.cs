using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public sealed partial class ModelWorld
{
    public void AttachToBuilding(Guid childId, Guid buildingId)
    {
        var child = GetControl(childId);
        var parent = GetControl(buildingId);
        if (childId == buildingId || !BuildingDocument.IsBuilding(parent.Definition.ModelPath))
        {
            throw new ArgumentException("Drop a component onto a different building.");
        }
        Attach(childId, buildingId);
    }
    public void Attach(Guid childId, Guid buildingId, bool preserveWorld = true)
    {
        if (childId == buildingId)
        {
            throw new ArgumentException("An object cannot attach to itself.");
        }
        var child = GetControl(childId);
        var parent = GetControl(buildingId);
        for (var ancestor = parent.Definition; ancestor.ParentInstanceId != Guid.Empty; ancestor = GetControl(ancestor.ParentInstanceId).Definition)
        {
            if (ancestor.ParentInstanceId == childId)
            {
                throw new ArgumentException("A building cannot become a child of its own component.");
            }
        }
        var binding = preserveWorld ? child.AttachmentFrame : WorldAttachment.Read(child.Definition.AttachmentTransform);
        if (preserveWorld)
        {
            var inverse = parent.Transform.Value;
            inverse.Invert();
            binding.Append(inverse);
        }
        child.Definition.ParentInstanceId = buildingId;
        child.Definition.AttachmentTransform = WorldAttachment.Write(binding);
        RefreshAttachments();
        TransformChanged?.Invoke();
        Notify();
    }
    public void RefreshHierarchy()
    {
        WorldAttachment.Validate(items);
        RefreshAttachments();
        TransformChanged?.Invoke();
        Notify();
    }
    public void DetachFromBuilding(Guid childId)
    {
        var child = GetControl(childId);
        child.Definition.AttachmentTransform = WorldAttachment.Write(child.AttachmentFrame);
        child.Definition.ParentInstanceId = Guid.Empty;
        RefreshAttachments();
        TransformChanged?.Invoke();
        Notify();
    }
    private void RefreshAttachments(Guid? changed = null, bool preserveChangedPose = false)
    {
        var affected = changed.HasValue ? new HashSet<Guid> { changed.Value } : items.Select(item => item.InstanceId).ToHashSet();
        bool expanded;
        do
        {
            expanded = false;
            foreach (var child in items.Where(item => affected.Contains(item.ParentInstanceId)))
            {
                expanded |= affected.Add(child.InstanceId);
            }
        } while (expanded);
        var updated = new HashSet<Guid>();
        var visiting = new HashSet<Guid>();
        void Update(WorldModelInstance data)
        {
            if (!affected.Contains(data.InstanceId) || updated.Contains(data.InstanceId))
            {
                return;
            }
            if (!visiting.Add(data.InstanceId))
            {
                throw new ArgumentException("Cyclic building attachment.");
            }
            var frame = WorldAttachment.Read(data.AttachmentTransform);
            bool visible = true;
            if (data.ParentInstanceId != Guid.Empty && instances.TryGetValue(data.ParentInstanceId, out var parent))
            {
                Update(parent.Definition);
                frame.Append(parent.Transform.Value);
                visible = parent.Visibility == System.Windows.Visibility.Visible;
            }
            if (!preserveChangedPose || data.InstanceId != changed)
            {
                GetControl(data.InstanceId).SetAttachmentFrame(frame, visible);
            }
            visiting.Remove(data.InstanceId);
            updated.Add(data.InstanceId);
        }
        foreach (var data in items)
        {
            Update(data);
        }
    }
}
