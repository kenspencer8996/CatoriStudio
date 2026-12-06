using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Enums;
using ViewDesignerUserControls.Models;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace ViewDesignerUserControls.ViewModels;

public class ViewDesignerViewModel : INotifyPropertyChanged
{
    private InteriorElement _currentElement = InteriorElement.Select;
    private DesignerConveyorPath? _activeConveyorPath;
    private string? _backgroundImagePath;
    private string _statusMessage = "Ready";
    private int _nextElementNumber = 1;
    SqlScriptHelper sql = new SqlScriptHelper();
    public string ZoneType { get; set; }

    public ViewDesignerViewModel()
    {
        SelectToolCommand = new RelayCommand(parameter => SelectTool(parameter?.ToString()));
    }

    public double CanvasWidth { get; } = 1920;
    public double CanvasHeight { get; } = 1080;
    public string LayoutName { get; set; } = "Image Layout";
    public ObservableCollection<DesignerLayoutElement> Elements { get; set; } = new();
    public ObservableCollection<MajorItemTypeEntity> MajorItemTypes { get; set; } = new();
    public ObservableCollection<ItemTypeEntity> ItemTypes { get; set; } = new();

    public InteriorElement CurrentElement
    {
        get => _currentElement;
        set
        {
            if (SetField(ref _currentElement, value) 
                && value != InteriorElement.ConveyorPath)
                _activeConveyorPath = null;
        }
    }

  
    public string? BackgroundImagePath
    {
        get => _backgroundImagePath;
        set => SetField(ref _backgroundImagePath, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetField(ref _statusMessage, value);
    }

    public ICommand SelectToolCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public void HandleCanvasClick(Point canvasPoint)
    {
        switch (CurrentElement)
        {
            case InteriorElement.ConveyorPath:
                AddConveyorPoint(canvasPoint);
                break;
            case InteriorElement.Table:
                AddBoxElement(LayoutElementType.Table, "Table", canvasPoint, 150, 95);
                break;
        }
    }

    
    private void AddConveyorPoint(Point canvasPoint)
    {
        if (_activeConveyorPath is null)
        {
            _activeConveyorPath = new DesignerConveyorPath
            {
                Name = $"Conveyor {_nextElementNumber++}",
                ZIndex = Elements.Count + 1
            };
            Elements.Add(_activeConveyorPath);
        }

        _activeConveyorPath.AddPoint(canvasPoint.X, canvasPoint.Y);
        StatusMessage = $"Conveyor point {_activeConveyorPath.Points.Count} added at {canvasPoint.X:0}, {canvasPoint.Y:0}";
    }

    private void AddBoxElement(LayoutElementType elementType, string namePrefix, Point canvasPoint, double width, double height)
    {
        var element = new DesignerLayoutElement
        {
            Name = $"{namePrefix} {_nextElementNumber++}",
            ElementType = elementType,
              X = Math.Clamp(canvasPoint.X - width / 2, 0, CanvasWidth - width),
            Y = Math.Clamp(canvasPoint.Y - height / 2, 0, CanvasHeight - height),
            ZIndex = Elements.Count + 1
        };

        Elements.Add(element);
        StatusMessage = $"{element.Name} added";
    }



    public void LoadBackgroundImage()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Load background image",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*"
        };

        if (dialog.ShowDialog() != true)
            return;

        BackgroundImagePath = dialog.FileName;
        GlobalUsercontrolItems.AppSettings.LastFileName = dialog.FileName;
        StatusMessage = $"Background loaded: {System.IO.Path.GetFileName(dialog.FileName)}";
    }

    public async Task SaveLayoutAsync(double polygonLeft, double polygonTop)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save layout SQL script",
            Filter = "SQL script|*.sql|All files|*.*",
            FileName = $"{SanitizeFileName(LayoutName)}.sql"
        };

        if (dialog.ShowDialog() != true)
            return;
        double x = polygonLeft;
        double y = polygonTop;
        double width = 0;
        double height = 0;
        string sql ="";
        string outputPath = dialog.FileName;
        sql = await new SqlScriptHelper().GetSqlScriptAsync(
            BackgroundImagePath,
            LayoutName,
            ZoneType,
            x,y,width,height,
            Elements);
        await System.IO.File.WriteAllTextAsync(outputPath, sql);
         
        StatusMessage = $"SQL script saved: " + outputPath;
    }

    private void SelectTool(string? toolName)
    {
        if (Enum.TryParse<InteriorElement>(toolName, out var tool))
            CurrentElement = tool;
    }

    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = System.IO.Path.GetInvalidFileNameChars();
        var sanitized = new string(fileName.Select(character => invalidChars.Contains(character) ? '_' : character).ToArray());
        return string.IsNullOrWhiteSpace(sanitized) ? "ImageLayout" : sanitized;
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
