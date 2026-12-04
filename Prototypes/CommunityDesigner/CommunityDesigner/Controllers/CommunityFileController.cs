using System.IO;
using Microsoft.Win32;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Services;
using CommunityDesigner.Views;
namespace CommunityDesigner.Controllers;
public sealed class CommunityFileController
{
    private readonly CommunityDesignerWindow view;
    private readonly CommunityConnectionController connections;
    public string CommunityName { get; private set; } = "Community";
    public string FilePath { get; private set; } = "";
    public CommunityFileController(CommunityDesignerWindow view, CommunityConnectionController connections)
    {
        this.view = view;
        this.connections = connections;
    }
    public string Capture()
    {
        return CommunityDocument.Write(WorldSceneState.Capture(view.CommunitySurface), connections.Connections, connections.Enabled, CommunityName);
    }
    public void Restore(string json)
    {
        var metadata = CommunityDocument.Read(json);
        string before = Capture();
        var previous = CommunityDocument.Read(before);
        connections.Suspended = true;
        try
        {
            WorldSceneState.Load(view.CommunitySurface, json);
            connections.Restore(metadata.Connections);
            view.EnableSnappingCheckBox.IsChecked = metadata.SnappingEnabled;
            connections.Enabled = metadata.SnappingEnabled;
            CommunityName = metadata.Name;
        }
        catch
        {
            WorldSceneState.Load(view.CommunitySurface, before);
            connections.Restore(previous.Connections);
            view.EnableSnappingCheckBox.IsChecked = previous.SnappingEnabled;
            connections.Enabled = previous.SnappingEnabled;
            CommunityName = previous.Name;
            throw;
        }
        finally
        {
            connections.Suspended = false;
            view.Controller.Hints.Refresh();
            view.Controller.Camera.EnsureVisible();
        }
    }
    public void Commit(string json, string path)
    {
        CommunityDocument.Save(path, json);
        Restore(json);
        FilePath = path;
        view.CommunityStatus.Text = "Saved community: " + path;
    }
    public void Save(bool saveAs)
    {
        try
        {
            string path = saveAs ? "" : FilePath;
            if (path.Length == 0)
            {
                var picker = new SaveFileDialog { Filter = "Community design|*.community.json", DefaultExt = ".community.json", FileName = "Community" };
                if (picker.ShowDialog(view) != true)
                {
                    return;
                }
                path = picker.FileName;
            }
            CommunityDocument.Save(path, Capture());
            FilePath = path;
            view.CommunityStatus.Text = "Saved complete community: " + path;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or System.Text.Json.JsonException)
        {
            view.CommunityStatus.Text = error.Message;
        }
    }
    public void Open()
    {
        var picker = new OpenFileDialog { Filter = "Community designs and existing definitions|*.community.json;*.streetnetwork.json;*.streetnetworktest.json;*.street.json;*.streetblock.json|JSON documents|*.json" };
        if (picker.ShowDialog(view) != true)
        {
            return;
        }
        try
        {
            Restore(CommunityDocument.Import(picker.FileName));
            FilePath = picker.FileName.EndsWith(".community.json", StringComparison.OrdinalIgnoreCase) ? picker.FileName : "";
            view.CommunityStatus.Text = "Restored components, connections, paths and keyframes.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or FormatException or KeyNotFoundException or System.Text.Json.JsonException)
        {
            view.CommunityStatus.Text = error.Message;
        }
    }
}
