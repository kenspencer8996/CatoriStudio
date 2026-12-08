using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Xml;
using Catori.Studio.Dev.UserControls.Objects;

namespace ViewDesignerUserControls.Views;

public partial class Scene3DPreviewUC : UserControl
{
    private RoomDesignerSharpDX.Views.ModelSceneBackgroundSharpDXUC? modelBackground;
    private ModelDesignerSharpDX.Views.ModelWorldSharpDXUC RoomWorldEditor => RoomScene.WorldEditor;
    public RoomDesignerSharpDX.Views.StudioRoomSharpDXUC Scene => SceneHost.Content is RoomDesignerSharpDX.Views.ModelSceneBackgroundSharpDXUC background ? background.Scene : RoomScene;
    public event Action<long>? SceneTransitionRequested;
    public event Action? Changed;
    public event Action? PlaybackChanged;
    public ModelDesignerSharpDX.Views.ModelWorldSharpDXUC? WorldEditor => SceneHost.Content is RoomDesignerSharpDX.Views.ModelSceneBackgroundSharpDXUC background ? background.WorldEditor : SceneHost.Content == RoomSceneSurface ? RoomWorldEditor : null;

    public string SaveDefinition()
    {
        return SceneHost.Content is RoomDesignerSharpDX.Views.ModelSceneBackgroundSharpDXUC background ? background.SaveDefinition() : Scene.SaveDefinition();
    }

    public string SaveDefinition(string previous)
    {
        string saved = SaveDefinition();
        return ModelDesignerSharpDX.Services.WorldSceneState.HasLegacyImport(previous)
            ? ModelDesignerSharpDX.Services.WorldSceneState.MarkLegacyImport(saved) : saved;
    }
    public Scene3DPreviewUC()
    {
        InitializeComponent();

        RoomWorldEditor.IsEditing = true;
        RoomWorldEditor.ShowToolButtons = false;
        WorldPathKeyframeBinding.Configure(RoomWorldEditor);
        RoomWorldEditor.Models.Changed += () => Changed?.Invoke();
        RoomWorldEditor.Paths.Changed += () => Changed?.Invoke();
        RoomWorldEditor.PartsChanged += () => Changed?.Invoke();
        RoomWorldEditor.Playback.Changed += () => PlaybackChanged?.Invoke();
        RoomScene.UsesWorldEditing = true;
        RoomScene.IsEditing = true;
        RoomScene.SceneTransitionRequested += id => SceneTransitionRequested?.Invoke(id);
        RoomScene.Changed += () => Changed?.Invoke();
    }

    public bool ShowScene(string path, string modelPath = "", bool sourceYUp = true, string definitionJson = "")
    {
        path = SceneUserControlSource.ResolvePath(path);
        WorldEditor?.CloseToolPanels();
        WorldEditor?.Playback.Stop();
        bool supported = Supports(path);
        Visibility = supported ? Visibility.Visible : Visibility.Collapsed;
        if (!supported)
        {
            Scene.Models.PauseAll();
            Scene.ResetScene();
            return false;
        }
        var source = SceneUserControlSource.Read(path);
        Scene.Models.PauseAll();
        if (source.IsModelBackground)
        {
            if (modelBackground is null)
            {
                modelBackground = (RoomDesignerSharpDX.Views.ModelSceneBackgroundSharpDXUC)FindResource("ModelBackgroundScene");
                modelBackground.SetEditing(true);
                modelBackground.WorldEditor.ShowToolButtons = false;
                WorldPathKeyframeBinding.Configure(modelBackground.WorldEditor);
                modelBackground.WorldEditor.Models.Changed += () => Changed?.Invoke();
                modelBackground.WorldEditor.Paths.Changed += () => Changed?.Invoke();
                modelBackground.WorldEditor.PartsChanged += () => Changed?.Invoke();
                modelBackground.WorldEditor.Playback.Changed += () => PlaybackChanged?.Invoke();
                modelBackground.Scene.Changed += () => Changed?.Invoke();
                modelBackground.SceneTransitionRequested += id => SceneTransitionRequested?.Invoke(id);
            }
            SceneHost.Content = modelBackground;
            modelBackground.ConfigureModel(modelPath, sourceYUp);
            modelBackground.ConfigureDefinition(definitionJson);
        }
        else
        {
            SceneHost.Content = RoomSceneSurface;
            RoomScene.ConfigureModel(modelPath, sourceYUp);
        }
        bool unchanged = Scene.SceneDefinitionJson == definitionJson;
        Scene.SetCurrentValue(RoomDesignerSharpDX.Views.StudioRoomSharpDXUC.SceneDefinitionJsonProperty, definitionJson);
        if (unchanged || !Scene.IsLoaded)
        {
            Scene.ReloadDefinition();
        }
        Scene.ResetScene();
        if (source.IsModelBackground)
        {
            modelBackground!.FitBackground();
        }
        Scene.RestoreDesignCamera();
        return true;
    }
    public static bool Supports(string path)
    {
        path = SceneUserControlSource.ResolvePath(path);
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return false;
        }
        try
        {
            var source = SceneUserControlSource.Read(path);
            return source.IsSharpDX;
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or XmlException)
        {
            return false;
        }
    }
}

