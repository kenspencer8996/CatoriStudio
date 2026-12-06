using Catori.Studio.Dev.Data.Data;
using CatoriApp.Core.Objects.Production;
using ViewDesignerUserControls.ViewModels;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ViewDesignerUserControls.Views;

public sealed partial class PathProductionSettingsWindow : Window
{
    private readonly IReadOnlyList<PathTargetChoice> _pathTargets;
    private readonly IReadOnlyList<ViewTargetChoice> _locationTargets;
    private readonly IReadOnlyList<SceneTargetChoice> _sceneTargets;
    private readonly bool _isAirplane;

    public PathProductionSettings Settings
    {
        get;
    }

    public PathProductionSettingsWindow(
        SceneGeometryViewModel source,
        IEnumerable<PathTargetChoice> targets,
        IEnumerable<ViewTargetChoice> locations,
        PathProductionSettings settings,
        IEnumerable<SceneTargetChoice> scenes, IEnumerable<PathObjectChoice>? objects = null)
    {
        InitializeComponent();
        Settings = settings;
        TargetObjectComboBox.ItemsSource = new[] { new PathObjectChoice(null, "Same object") }.Concat(objects ?? []).ToList();
        TargetObjectComboBox.SelectedIndex = 0;
        if (settings.TargetControlId.HasValue)
        {
            TargetObjectComboBox.SelectedValue = settings.TargetControlId;
        }
        Title = $"Geometry Settings — {source.ItemName}";
        _isAirplane = string.Equals(source.ItemType, "Airplane", StringComparison.OrdinalIgnoreCase);
        LandingGearPanel.Visibility = _isAirplane ? Visibility.Visible : Visibility.Collapsed;
        _pathTargets = new[] { new PathTargetChoice(null, 0, "", "(None)") }
            .Concat(targets.Where(item => item.Id != source.SceneGeometryId))
            .ToList();
        _locationTargets = new[] { new ViewTargetChoice(null, "(None)") }
            .Concat(locations)
            .ToList();
        _sceneTargets = new[] { new SceneTargetChoice(null, "(None)") }.Concat(scenes).ToList();
        ActionComboBox.ItemsSource = Enum.GetValues<ProductionAction>();
        ActionComboBox.SelectedItem = Enum.TryParse(settings.Action, true, out ProductionAction action)
            ? action
            : ProductionAction.None;
        DurationTextBox.Text = Number(settings.DurationSeconds);
        WidthTextBox.Text = NullableNumber(settings.ControlWidth);
        HeightTextBox.Text = NullableNumber(settings.ControlHeight);
        SpeedTextBox.Text = Number(settings.SpeedRatio);
        AccelerationTextBox.Text = Number(settings.AccelerationRatio);
        DecelerationTextBox.Text = Number(settings.DecelerationRatio);
        ZIndexTextBox.Text = settings.ZIndex.ToString(CultureInfo.InvariantCulture);
        TargetDelayTextBox.Text = Number(settings.TargetDelaySeconds);
        StartDelayTextBox.Text = Number(settings.StartDelaySeconds);
        RotateCheckBox.IsChecked = settings.RotateWithPath;
        ReverseCheckBox.IsChecked = settings.AutoReverse;
        DeferredCheckBox.IsChecked = settings.IsDeferred;
        RetractGearCheckBox.IsChecked = settings.RetractLandingGearOnStart;
        LowerGearStartCheckBox.IsChecked = settings.LowerLandingGearOnStart;
        LowerGearEndCheckBox.IsChecked = settings.LowerLandingGearOnEnd;
        RefreshTargets();
    }

    private void ActionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TargetComboBox != null)
        {
            RefreshTargets();
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isAirplane && RetractGearCheckBox.IsChecked == true && LowerGearStartCheckBox.IsChecked == true)
        {
            StudioMessageBox.Show("Choose either retract or lower landing gear when the path starts, not both.", "Geometry Settings");
            return;
        }
        if (!TryDouble(DurationTextBox, out double duration) || duration <= 0
            || !TryDouble(SpeedTextBox, out double speed) || speed <= 0
            || !TryRatio(AccelerationTextBox, out double acceleration)
            || !TryRatio(DecelerationTextBox, out double deceleration)
            || acceleration + deceleration > 1
            || !int.TryParse(ZIndexTextBox.Text, out int zIndex)
            || !TryDouble(TargetDelayTextBox, out double targetDelay) || targetDelay < 0
            || !TryDouble(StartDelayTextBox, out double startDelay) || startDelay < 0)
        {
            StudioMessageBox.Show("Enter non-negative start/target delays, a positive duration and speed, acceleration/deceleration from 0 to 1 (combined no greater than 1), and a whole-number Z-index.", "Geometry Settings");
            return;
        }
        ProductionAction selectedAction = ActionComboBox.SelectedItem is ProductionAction action
            ? action
            : ProductionAction.None;
        Settings.Action = selectedAction.ToString();
        Settings.TargetControlId = selectedAction == ProductionAction.StartPath
            ? (TargetObjectComboBox.SelectedItem as PathObjectChoice)?.Id : null;
        Settings.TargetLayoutItemId = selectedAction is ProductionAction.StartPath or ProductionAction.RevealAndStartPath
            ? (TargetComboBox.SelectedItem as PathTargetChoice)?.Id
            : null;
        if (selectedAction == ProductionAction.RevealAndStartPath && Settings.TargetLayoutItemId == null)
        {
            StudioMessageBox.Show("Choose the path assigned to the object to reveal.", "Geometry Settings");
            return;
        }
        Settings.TargetViewId = selectedAction == ProductionAction.TransitionToView
            ? (TargetComboBox.SelectedItem as ViewTargetChoice)?.Id
            : null;
        Settings.TargetSceneId = selectedAction == ProductionAction.TransitionToScene
            ? (TargetComboBox.SelectedItem as SceneTargetChoice)?.Id
            : null;
        if (selectedAction == ProductionAction.TransitionToScene && Settings.TargetSceneId == null)
        {
            StudioMessageBox.Show("Choose a target scene.", "Geometry Settings");
            return;
        }
        Settings.DurationSeconds = duration;
        Settings.ControlWidth = OptionalDouble(WidthTextBox);
        Settings.ControlHeight = OptionalDouble(HeightTextBox);
        Settings.RotateWithPath = RotateCheckBox.IsChecked == true;
        Settings.AutoReverse = ReverseCheckBox.IsChecked == true;
        Settings.IsDeferred = DeferredCheckBox.IsChecked == true;
        Settings.SpeedRatio = speed;
        Settings.AccelerationRatio = acceleration;
        Settings.DecelerationRatio = deceleration;
        Settings.ZIndex = zIndex;
        Settings.TargetDelaySeconds = targetDelay;
        Settings.StartDelaySeconds = startDelay;
        Settings.RetractLandingGearOnStart = _isAirplane && RetractGearCheckBox.IsChecked == true;
        Settings.LowerLandingGearOnStart = _isAirplane && LowerGearStartCheckBox.IsChecked == true;
        Settings.LowerLandingGearOnEnd = _isAirplane && LowerGearEndCheckBox.IsChecked == true;
        DialogResult = true;
    }

    private void RefreshTargets()
    {
        bool useViews = ActionComboBox.SelectedItem is ProductionAction.TransitionToView;
        bool useScenes = ActionComboBox.SelectedItem is ProductionAction.TransitionToScene;
        TargetObjectPanel.Visibility = ActionComboBox.SelectedItem is ProductionAction.StartPath
            ? Visibility.Visible : Visibility.Collapsed;
        RevealPathHelpText.Visibility = ActionComboBox.SelectedItem is ProductionAction.RevealAndStartPath
            ? Visibility.Visible : Visibility.Collapsed;
        TargetLabel.Text = useScenes ? "Target scene" : useViews ? "Target location" : "Target path";
        TargetComboBox.DisplayMemberPath = useScenes || useViews ? "DisplayName" : "ItemName";
        TargetComboBox.SelectedValuePath = "Id";
        TargetComboBox.ItemsSource = useScenes ? _sceneTargets.Cast<object>()
            : useViews ? _locationTargets.Cast<object>() : _pathTargets.Cast<object>();
        TargetComboBox.SelectedValue = useScenes ? Settings.TargetSceneId
            : useViews ? Settings.TargetViewId : Settings.TargetLayoutItemId;
    }

    private static bool TryDouble(TextBox textBox, out double value)
    {
        return double.TryParse(textBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryRatio(TextBox textBox, out double value)
    {
        return TryDouble(textBox, out value) && value >= 0 && value <= 1;
    }

    private static double? OptionalDouble(TextBox textBox)
    {
        return string.IsNullOrWhiteSpace(textBox.Text)
            ? null
            : TryDouble(textBox, out double value) && value > 0
                ? value
                : null;
    }

    private static string Number(double value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static string NullableNumber(double? value)
    {
        return value.HasValue ? Number(value.Value) : string.Empty;
    }
}

public sealed record PathTargetChoice(long? Id, long ViewId, string ViewName, string ItemName)
{
    public string DisplayName
    {
        get
        {
            return Id.HasValue ? $"{ViewName} → {ItemName}" : ItemName;
        }
    }
}

public sealed record ViewTargetChoice(long? Id, string DisplayName);

public sealed record SceneTargetChoice(long? Id, string DisplayName);
