using System.IO;
using Microsoft.Win32;
using ModelDesignerSharpDX.Services;
using StreetDesignerVisual.Services;
using StreetDesignerVisual.Views;
namespace StreetDesignerVisual.Controllers;
public sealed class StreetNetworkFileController
{
    private readonly StreetNetworkWindow view;
    private readonly StreetNetworkConnectionController connections;
    public string FilePath { get; private set; } = "";
    public StreetNetworkFileController(StreetNetworkWindow view, StreetNetworkConnectionController connections)
    {
        this.view = view;
        this.connections = connections;
    }
    public string Capture()
    {
        return StreetNetworkDocument.Write(WorldSceneState.Capture(view.NetworkSurface), connections.Connections, connections.Enabled);
    }
    public void Restore(string json)
    {
        var metadata = StreetNetworkDocument.Read(json);
        string before = Capture();
        var previous = StreetNetworkDocument.Read(before);
        connections.Suspended = true;
        try
        {
            WorldSceneState.Load(view.NetworkSurface, json);
            connections.Restore(metadata.Connections);
            view.EnableSnappingCheckBox.IsChecked = metadata.SnappingEnabled;
            connections.Enabled = metadata.SnappingEnabled;
        }
        catch
        {
            WorldSceneState.Load(view.NetworkSurface, before);
            connections.Restore(previous.Connections);
            view.EnableSnappingCheckBox.IsChecked = previous.SnappingEnabled;
            connections.Enabled = previous.SnappingEnabled;
            throw;
        }
        finally
        {
            connections.Suspended = false;
            view.Controller.Hints.Refresh();
            view.Controller.Camera.EnsureVisible();
        }
    }
    public void Save(bool saveAs)
    {
        try
        {
            string path = saveAs ? "" : FilePath;
            if (path.Length == 0)
            {
                var picker = new SaveFileDialog { Filter = "Street network|*.streetnetwork.json", DefaultExt = ".streetnetwork.json", FileName = "Street network" };
                if (picker.ShowDialog(view) != true)
                {
                    return;
                }
                path = picker.FileName;
            }
            StreetNetworkDocument.Save(path, Capture());
            FilePath = path;
            view.NetworkStatus.Text = "Saved complete street network: " + path;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or System.Text.Json.JsonException)
        {
            view.NetworkStatus.Text = error.Message;
        }
    }
    public void Open()
    {
        var picker = new OpenFileDialog { Filter = "Street networks and existing definitions|*.streetnetwork.json;*.streetnetworktest.json;*.street.json;*.streetblock.json|JSON documents|*.json" };
        if (picker.ShowDialog(view) != true)
        {
            return;
        }
        try
        {
            Restore(StreetNetworkDocument.Import(picker.FileName));
            FilePath = WorldSceneState.IsSceneDocument(File.ReadAllText(picker.FileName)) ? picker.FileName : "";
            view.NetworkStatus.Text = "Restored components, connections, paths and keyframes.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or FormatException or KeyNotFoundException or System.Text.Json.JsonException)
        {
            view.NetworkStatus.Text = error.Message;
        }
    }
}
