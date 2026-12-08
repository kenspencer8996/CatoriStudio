using System.ComponentModel;
using Catori.Studio.Dev.Data.Data;
namespace ViewDesignerTool.Views;
public sealed class BomRelationshipNode : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public BomDesignerItem Item { get; }
    public BomPart Part { get; }
    public string Name => Part.PartName;
    public string? ImagePath => Part.ImagePath;
    public string Detail => "Qty " + Item.Quantity + " " + Part.UnitOfMeasure;
    public double AnchorX => X + 90;
    public double X
    {
        get => Item.X;
        set
        {
            Item.X = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(X)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AnchorX)));
        }
    }
    public double Y
    {
        get => Item.Y;
        set
        {
            Item.Y = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Y)));
        }
    }
    public BomRelationshipNode(BomDesignerItem item, BomPart part)
    {
        Item = item;
        Part = part;
    }
}
