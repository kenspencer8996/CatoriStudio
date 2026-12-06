using System.ComponentModel;
using System.Runtime.CompilerServices;
using ViewDesignerUserControls.Enums;

namespace ViewDesignerUserControls.Models;

public class DesignerLayoutElement : INotifyPropertyChanged
{
    private bool _isSelected;
    private double _x;
    private double _y;

    public Guid DesignerId { get; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public LayoutElementType ElementType { get; set; }
     public double RotationDegrees { get; set; }
    public int ZIndex { get; set; }

    public double X
    {
        get => _x;
        set => SetField(ref _x, value);
    }

    public double Y
    {
        get => _y;
        set => SetField(ref _y, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
