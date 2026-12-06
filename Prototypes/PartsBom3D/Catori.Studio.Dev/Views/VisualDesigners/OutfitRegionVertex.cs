using System.ComponentModel;
namespace Catori.Studio.Dev.Views.VisualDesigners;
public sealed class OutfitRegionVertex : INotifyPropertyChanged
{
    private double _x;
    private double _y;
    public int Index { get; init; }
    public double X => _x;
    public double Y => _y;
    public event PropertyChangedEventHandler? PropertyChanged;
    public void Move(double x, double y)
    {
        _x = x - 8;
        _y = y - 8;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(X)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Y)));
    }
}
