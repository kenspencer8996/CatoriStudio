using ViewDesignerUserControls.Objects;
using Catori.Studio.Dev.UserControls.Controllers.Helpers;
using Catori.Studio.Dev.UserControls.Objects;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Documents;
using CatoriUCLibrary.Views.Airliner3D;
using ViewDesignerUserControls.Views;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private RobotResizeAdorner? _airliner3DResizeAdorner;
    private Airplane3DUC? _selectedAirliner3D;

    private void PlayAirliner3D(SceneGeometryViewModel item)
    {
        
        
        var airplane = new CatoriUCLibrary.Views.Airliner3D.Airplane3DUC
        {
            Width = item.Width > 0 ? item.Width : 600,
            Height = item.Height > 0 ? item.Height : 340,
            Tag = item,
            ToolTip = "3D Airliner",
            Background = Brushes.Transparent,
            RenderTransformOrigin = new Point(.5, .5),
            RenderTransform = new RotateTransform(item.RotationDegrees),
            ContextMenu = (ContextMenu)_view.FindResource("ComponentImageContextMenu")
        };
        bool facingRight = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.IsFacingRight ?? false;
        AirlinerScenePresentation.Apply(airplane, facingRight, AirlinerScenePresentation.ParseBank(item.ControlProperties?.GetProperty("AirlinerBankDegrees")));
        airplane.InitialLandingGearRetracted = AirlinerScenePresentation.ParseSetting(item.ControlProperties?.GetProperty("InitialLandingGearRetracted"), false);
        airplane.AlignWithPath = AirlinerScenePresentation.ParseSetting(item.ControlProperties?.GetProperty("AlignWithPath"), true);
        airplane.PreserveSizeOnPath = AirlinerScenePresentation.ParseSetting(item.ControlProperties?.GetProperty("PreserveSizeOnPath"), true);
        airplane.ShowRotationalAxis = AirlinerScenePresentation.ParseSetting(item.ControlProperties?.GetProperty("ShowRotationalAxis"), false);
        airplane.PassengerDropCompleted += (_, _) => _view.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!sceneGeometrys.Contains(item) || airplane.BoardedPilot is null || airplane.BoardedPassenger is null
                || !ReferenceEquals(airplane.Parent, _view.DesignCanvas))
            {
                return;
            }
            long? pathId = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.TaxiPathLayoutItemId;
            var path = sceneGeometrys.FirstOrDefault(value => value.SceneGeometryId == pathId && UIHelper.IsPlayablePath(value));
            if (path is null)
            {
                StudioMessageBox.Show("Assign a path to this airplane before boarding its passenger.", "Automatic departure");
                return;
            }
            airplane.StartEngine(1);
            airplane.StartEngine(2);
            KeyframeExecutionLog.Write?.Invoke($"Boarding completed: control={item.SceneGeometryId}, path={path.ItemName}; starting departure.");
            player.RunSelectedProductLine(path, sceneGeometrys);
        }));
        Point? dragStart = null;
        Point originalPosition = default;
        airplane.PreviewMouseLeftButtonDown += (_, e) =>
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            SetSceneGeometry(item);
            if (!item.IsLocked && ReferenceEquals(airplane.Parent, _view.DesignCanvas))
            {
                dragStart = e.GetPosition(_view.DesignCanvas);
                originalPosition = new Point(item.X, item.Y);
                airplane.CaptureMouse();
            }
            e.Handled = true;
        };
        airplane.PreviewMouseMove += (_, e) =>
        {
            if (dragStart is not Point start || e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }
            Vector delta = e.GetPosition(_view.DesignCanvas) - start;
            Canvas.SetLeft(airplane, Math.Max(0, originalPosition.X + delta.X));
            Canvas.SetTop(airplane, Math.Max(0, originalPosition.Y + delta.Y));
            e.Handled = true;
        };
        airplane.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (dragStart == null)
            {
                return;
            }
            dragStart = null;
            item.X = Canvas.GetLeft(airplane);
            item.Y = Canvas.GetTop(airplane);
            airplane.ReleaseMouseCapture();
            if (item.X != originalPosition.X || item.Y != originalPosition.Y)
            {
                MarkDirty();
            }
            e.Handled = true;
        };
        airplane.LostMouseCapture += (_, _) =>
        {
            if (dragStart != null)
            {
                dragStart = null;
                item.X = Canvas.GetLeft(airplane);
                item.Y = Canvas.GetTop(airplane);
                if (item.X != originalPosition.X || item.Y != originalPosition.Y)
                {
                    MarkDirty();
                }
            }
        };
        airplane.PreviewMouseRightButtonDown += (_, e) =>
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            SetSceneGeometry(item);
            airplane.ContextMenu.PlacementTarget = airplane;
            airplane.ContextMenu.IsOpen = true;
            e.Handled = true;
        };
        Canvas.SetLeft(airplane, item.X);
        Canvas.SetTop(airplane, item.Y);
        Panel.SetZIndex(airplane, CanvasHelper.ToCanvasZ(item.ZIndex));
        _view.DesignCanvas.Children.Add(airplane);
        TrackShapeVisual(item.SceneGeometryId, airplane);

    }
    private void SelectAirliner3DForResize(SceneGeometryViewModel? selectedItem)
    {
        if (_airliner3DResizeAdorner != null && _selectedAirliner3D != null)
        {
            AdornerLayer.GetAdornerLayer(_selectedAirliner3D)?.Remove(_airliner3DResizeAdorner);
        }
        _airliner3DResizeAdorner = null;
        _selectedAirliner3D = null;
        if (selectedItem == null)
        {
            return;
        }
        var airplane = _view.DesignCanvas.Children.OfType<Airplane3DUC>()
            .FirstOrDefault(candidate => ReferenceEquals(candidate.Tag, selectedItem));
        if (airplane == null)
        {
            return;
        }
        void Attach()
        {
            var layer = AdornerLayer.GetAdornerLayer(airplane);
            if (layer == null || !ReferenceEquals(_selectedGeometry, selectedItem))
            {
                return;
            }
            _selectedAirliner3D = airplane;
            _airliner3DResizeAdorner = new RobotResizeAdorner(airplane, () => UpdateAirliner3DBounds(airplane));
            layer.Add(_airliner3DResizeAdorner);
        }
        if (airplane.IsLoaded)
        {
            Attach();
        }
        else
        {
            airplane.Loaded += Loaded;
        }
        void Loaded(object sender, RoutedEventArgs e)
        {
            airplane.Loaded -= Loaded;
            Attach();
        }
    }

    private void UpdateAirliner3DBounds(Airplane3DUC airplane)
    {
        if (airplane.Tag is not SceneGeometryViewModel item)
        {
            return;
        }
        item.X = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetLeft(airplane));
        item.Y = VisualHelper.NormalizeCanvasCoordinate(Canvas.GetTop(airplane));
        item.Width = airplane.ActualWidth > 0 ? airplane.ActualWidth : airplane.Width;
        item.Height = airplane.ActualHeight > 0 ? airplane.ActualHeight : airplane.Height;
        MarkDirty();
    }

    internal void SetAirliner3DFacing(SceneGeometryViewModel item, Airplane3DUC airplane, bool facingRight)
    {
        if (item.ControlProperties is not { } properties)
        {
            return;
        }
        properties.Properties["IsFacingRight"] = facingRight ? "true" : "false";
        AirlinerScenePresentation.Apply(airplane, facingRight, AirlinerScenePresentation.ParseBank(item.ControlProperties?.GetProperty("AirlinerBankDegrees")));
        MarkDirty();
    }

    internal void SetAirliner3DSetting(SceneGeometryViewModel item, Airplane3DUC airplane, string setting, bool value)
    {
        if (item.ControlProperties is not { } properties)
        {
            return;
        }
        switch (setting)
        {
            case "ShowRotationalAxis":
                airplane.ShowRotationalAxis = value;
                break;
            case "InitialLandingGearRetracted":
                airplane.InitialLandingGearRetracted = value;
                break;
            case "AlignWithPath":
                airplane.AlignWithPath = value;
                break;
            case "PreserveSizeOnPath":
                airplane.PreserveSizeOnPath = value;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(setting));
        }
        properties.Properties[setting] = value ? "true" : "false";
        MarkDirty();
    }

    internal void SetAirliner3DBank(SceneGeometryViewModel item, Airplane3DUC airplane, double bank)
    {
        if (item.ControlProperties is not { } properties)
        {
            return;
        }
        properties.Properties["AirlinerBankDegrees"] = bank.ToString(System.Globalization.CultureInfo.InvariantCulture);
        bool facingRight = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.IsFacingRight ?? false;
        AirlinerScenePresentation.Apply(airplane, facingRight, bank);
        MarkDirty();
    }

}


