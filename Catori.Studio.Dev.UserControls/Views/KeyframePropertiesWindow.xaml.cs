using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Windows;
using Catori.Studio.Dev.UserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class KeyframePropertiesWindow : Window
{
    private readonly KeyframePropertiesDocument _document;
    private readonly ObservableCollection<KeyframeControlActionProperties> _actions = new();

    public KeyframePropertiesWindow(string file, int index, string expectedPath, double expectedDistance, IReadOnlyList<string> paths)
    {
        _document = new KeyframePropertiesDocument(file, index, expectedPath, expectedDistance);
        InitializeComponent();
        Title = $"Keyframe {index + 1} properties";
        ScenePathComboBox.ItemsSource = paths.Append(expectedPath).Distinct().OrderBy(path => path).ToList();
        ScenePathComboBox.SelectedItem = expectedPath;
        KeyframeDistanceTextBox.Text = expectedDistance.ToString(CultureInfo.CurrentCulture);
        foreach (var action in _document.Frame["Actions"]?.AsArray() ?? new JsonArray())
        {
            if (action is JsonObject node)
            {
                _actions.Add(new KeyframeControlActionProperties((JsonObject)node.DeepClone()));
            }
        }
        ControlActionsList.ItemsSource = _actions;
        ControlActionsList.SelectedItem = _actions.FirstOrDefault();
    }

    private void AddActionClicked(object sender, RoutedEventArgs e)
    {
        var action = new KeyframeControlActionProperties(new JsonObject
        {
            ["ControlName"] = "",
            ["ActionJson"] = "{\n  \"Actions\": []\n}"
        });
        _actions.Add(action);
        ControlActionsList.SelectedItem = action;
        ControlNameTextBox.Focus();
    }

    private void RemoveActionClicked(object sender, RoutedEventArgs e)
    {
        if (ControlActionsList.SelectedItem is KeyframeControlActionProperties action)
        {
            _actions.Remove(action);
            ControlActionsList.SelectedItem = _actions.FirstOrDefault();
        }
    }

    private void SaveClicked(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ScenePathComboBox.SelectedItem is not string path)
            {
                throw new InvalidOperationException("Choose a scene path.");
            }
            if (!double.TryParse(KeyframeDistanceTextBox.Text, out double distance) || !double.IsFinite(distance) || distance < 0)
            {
                throw new InvalidOperationException("Distance must be a finite number of zero or greater.");
            }
            _document.Frame["PathName"] = path;
            _document.Frame["KeyframeDistance"] = distance;
            _document.Frame["Actions"] = new JsonArray(_actions.Select(action => (JsonNode)action.Node.DeepClone()).ToArray());
            _document.Save();
            DialogResult = true;
        }
        catch (Exception exception)
        {
            ValidationErrorText.Text = exception.Message;
        }
    }
}
