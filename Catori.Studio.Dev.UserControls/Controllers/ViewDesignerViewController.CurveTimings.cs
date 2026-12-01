using System.Windows;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.UserControls.Objects;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private PathProductionSettings? _curveTimingSettings;

    internal void RefreshCurveTimings(bool reloadSettings = false)
    {
        _view.PathCurveTimingsOverlay.ItemsSource = null;
        if (_view.ShowCurveTimingsCheckBox.IsChecked != true)
        {
            _curveTimingSettings = null;
            return;
        }
        if (_selectedGeometry is not { } item || !sceneGeometrys.Contains(item) || !IsPathLayoutItem(item))
        {
            _view.ShowCurveTimingsCheckBox.ToolTip = "Select a path to show approximate curve traversal times.";
            return;
        }
        try
        {
            if (reloadSettings || _curveTimingSettings?.SourceLayoutItemId != item.SceneGeometryId)
            {
                _curveTimingSettings = new PathProductionSettingsService().Get(item.SceneGeometryId);
            }
            var settings = _curveTimingSettings!;
            var curves = PathCurveTimingAnalyzer.Analyze(GetActivePathData(item), settings.DurationSeconds,
                settings.AccelerationRatio, settings.DecelerationRatio);
            _view.PathCurveTimingsOverlay.ItemsSource = PathCurveTimingLabelLayout.Arrange(curves,
                new Size(_view.DesignCanvas.Width, _view.DesignCanvas.Height));
            _view.ShowCurveTimingsCheckBox.ToolTip = $"{item.ItemName}: {curves.Count} curves, {settings.DurationSeconds:0.###} s path duration."
                + Environment.NewLine + "Approximate one-way transit times; acceleration/deceleration included, start delays excluded."
                + Environment.NewLine + (curves.Count == 0 ? "No rounded curves detected."
                    : string.Join(Environment.NewLine, curves.Select(curve => curve.Summary)));
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or InvalidOperationException)
        {
            _view.ShowCurveTimingsCheckBox.ToolTip = "Curve timings unavailable: " + exception.Message;
        }
    }
}
