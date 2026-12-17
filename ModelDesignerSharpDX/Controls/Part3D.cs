using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;
using CatoriInterfaces;
using HelixToolkit.Wpf.SharpDX;

namespace ModelDesignerSharpDX.Controls;

public class Part3D : GroupModel3D, IKeyframeAnimatable
{
    public Guid PartInstanceId { get; } = Guid.NewGuid();
    public string PartNumber { get; set; } = string.Empty;
    public string PartName { get; set; } = string.Empty;
    public Element3D Visual { get; }
    public Rect3D LocalBounds { get; }

    public Part3D(Element3D visual, Rect3D localBounds)
    {
        Visual = visual ?? throw new ArgumentNullException(nameof(visual));
        LocalBounds = localBounds;
        Children.Add(Visual);
    }

    public List<string> GetActions() =>
        Visual is IKeyframeAnimatable animatable ? animatable.GetActions() : new();

    public void ExecuteKeyframe(string json)
    {
        if (Visual is IKeyframeAnimatable animatable)
            animatable.ExecuteKeyframe(json);
        else
            throw new InvalidOperationException("This part visual does not support keyframe actions.");
    }
}
