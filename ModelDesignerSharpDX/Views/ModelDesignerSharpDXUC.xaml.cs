using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Geometry;
using ModelDesignerSharpDX.Services;
using PerspectiveCamera = HelixToolkit.Wpf.SharpDX.PerspectiveCamera;
namespace ModelDesignerSharpDX.Views;

public partial class ModelDesignerSharpDXUC : UserControl, IDisposable
{
    private readonly SceneManager scene;
    private readonly ViewportPanGesture panGesture;
    private readonly SceneCameraController camera;
    private DefaultEffectsManager? effects;
    private bool disposed;
    private ModelAnimation? animation;
    private Rect3D animatedBounds = Rect3D.Empty;

    public event EventHandler? StatusChanged;
    public string Status { get; private set; } = "Ready";
    public string? RenderError { get; private set; }
    public int ObjectCount => scene.Count;
    public Viewport3DX Viewport => SceneViewport;
    public bool IsAnimationPlaying => animation?.IsPlaying == true;
    public bool CanPlayAnimation => CurrentGlbModel?.AnimationCount > 0;
    public double AnimationPosition => animation?.Position ?? 0;
    public ImportedGlbModel? CurrentGlbModel { get; private set; }

    public ModelDesignerSharpDXUC()
    {//SceneViewport
        InitializeComponent();
        panGesture = new ViewportPanGesture(SceneViewport);
        scene = new SceneManager(SceneRoot);
        camera = new SceneCameraController(SceneViewport, SceneCamera);
        Loaded += Control_Loaded;
        Unloaded += Control_Unloaded;
        SceneViewport.RenderExceptionOccurred += (_, e) =>
        {
            RenderError = e.Exception.Message;
            e.Handled = true;
            Dispatcher.BeginInvoke(() =>
            {
                animation?.Pause();
                Report("Rendering failed: " + RenderError);
            });
        };
        
        //SetCamera();
    }
    private void SetCamera()
    {
        var camera = new PerspectiveCamera
        {
            Position = new Point3D(300, -300, 200),
            LookDirection = new Vector3D(-300, 300, -200),
            UpDirection = new Vector3D(0, 0, 1),
            FieldOfView = 15,
            NearPlaneDistance = 0.1,
            FarPlaneDistance = 100000
        };
        
        SceneViewport.Camera = camera;
    }
    public void AddObject(Element3D element)
    {
        VerifyAvailable();
        scene.Add(element);
        Report("Object added.");
    }

    public bool RemoveObject(Element3D element)
    {
        VerifyAvailable();
        bool removed = scene.Remove(element);
        if (removed && ReferenceEquals(element, CurrentGlbModel?.Model))
        {
            ReleaseAnimation();
            CurrentGlbModel.Dispose();
            CurrentGlbModel = null;
        }
        Report(removed ? "Object removed." : "Object was not in this scene.");
        return removed;
    }

    public void ClearScene()
    {
        VerifyAvailable();
        ReleaseAnimation();
        scene.Clear();
        CurrentGlbModel?.Dispose();
        CurrentGlbModel = null;
        Report("Scene cleared.");
    }

    public void LoadSampleRoom()
    {
        VerifyAvailable();
        var room = SampleRoomFactory.Create();
        ReleaseAnimation();
        scene.Clear();
        CurrentGlbModel?.Dispose();
        CurrentGlbModel = null;
        scene.Add(room);
        camera.Reset();
        Report("Sample room loaded. Dimensions: 8 × 6 × 3.4 m; Z up.");
    }

    public void LoadGlbModel(string path)
    {
        VerifyAvailable();
        // Import completely before replacing the scene so a failed load preserves it.
        var imported = GlbModelLoader.Load(path);
        ClearScene();
        try
        {
            scene.Add(imported.Model);
            CurrentGlbModel = imported;
            camera.Reset();
            camera.Fit();
            Report($"Loaded {System.IO.Path.GetFileName(path)}: {imported.NodeCount} nodes, {imported.AnimationCount} animation clip(s). Imported pose; playback stopped. Bounds: {imported.Bounds.SizeX:G4} × {imported.Bounds.SizeY:G4} × {imported.Bounds.SizeZ:G4} m. Authored scale preserved.");
        }
        catch
        {
            scene.Remove(imported.Model);
            CurrentGlbModel = null;
            imported.Dispose();
            throw;
        }
    }

    public void PlayAnimation()
    {
        VerifyAvailable();
        if (!IsLoaded)
        {
            throw new InvalidOperationException("The viewer must be loaded before playing animation.");
        }
        var model = CurrentGlbModel ?? throw new InvalidOperationException("Load an animated GLB first.");
        bool firstPlay = animation is null;
        animation ??= new ModelAnimation(model);
        try
        {
            if (firstPlay)
            {
                var manager = effects ?? throw new InvalidOperationException("The renderer is not initialized.");
                var host = SceneViewport.RenderHost ?? throw new InvalidOperationException("The viewport is not initialized.");
                animatedBounds = ModelAnimationBounds.Measure(model, manager, host);
                camera.ResetForGlbAnimation();

                FitAnimatedCamera();

                
            }
            animation.Play();
        }
        catch
        {
            if (firstPlay)
            {
                ReleaseAnimation();
            }
            else
            {
                animation.Pause();
            }
            throw;
        }
        Report($"Playing {animation.Name} in a loop ({animation.Duration:F2} seconds).");
    }

    public void PauseAnimation()
    {
        VerifyAvailable();
        animation?.Pause();
        Report("Animation paused.");
    }

    public void StopAnimation()
    {
        VerifyAvailable();
        if (animation is null)
        {
            Report("Animation has not started.");
            return;
        }
        animation.Stop();
        Report("Animation stopped at its first frame.");
    }

    private void FitAnimatedCamera()
    {
        var bounds = SceneViewport.FindBounds3D();
        bounds.Union(animatedBounds);
        camera.Fit(bounds);
    }

    private void ReleaseAnimation()
    {
        animation?.Dispose();
        animation = null;
        animatedBounds = Rect3D.Empty;
    }

    public void FitBounds(Rect3D bounds)
    {
        VerifyAvailable();
        camera.Fit(bounds);
    }

    public void FitCamera()
    {
        VerifyAvailable();
        if (scene.Count == 0)
        {
            Report("Scene is empty; nothing to fit.");
            return;
        }
        if (animation is not null)
        {
            FitAnimatedCamera();
        }
        else
        {
            camera.Fit();
        }
        Report("Camera fitted to scene.");
    }

    public void ResetCamera()
    {
        VerifyAvailable();
        if (animation is not null)
        {
            camera.ResetForGlbAnimation();
            FitAnimatedCamera();
        }
        else
        {
            camera.Reset();
            if (CurrentGlbModel is not null)
            {
                camera.Fit();
            }
        }
        Report("Initial camera restored.");
    }

    private void Control_Loaded(object sender, RoutedEventArgs e)
    {
        if (disposed || effects is not null)
        {
            return;
        }
        try
        {
            effects = new DefaultEffectsManager();
            SceneViewport.EffectsManager = effects;
            RenderError = null;
        }
        catch (Exception exception)
        {
            RenderError = exception.Message;
            ReleaseRenderer();
            Report("Direct3D initialization failed: " + RenderError);
        }
    }

    private void Control_Unloaded(object sender, RoutedEventArgs e)
    {
        if (animation?.IsPlaying == true)
        {
            animation.Pause();
            Report("Animation paused because the viewer was unloaded.");
        }
        ReleaseRenderer();
    }

    private void ReleaseRenderer()
    {
        SceneViewport.EffectsManager = null;
        effects?.Dispose();
        effects = null;
    }

    private void Report(string message)
    {
        Status = RenderError is null ? message : "Renderer error: " + RenderError;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private void VerifyAvailable()
    {
        Dispatcher.VerifyAccess();
        ObjectDisposedException.ThrowIf(disposed, this);
    }

    public void Dispose()
    {
        Dispatcher.VerifyAccess();
        if (disposed)
        {
            return;
        }
        disposed = true;
        Loaded -= Control_Loaded;
        Unloaded -= Control_Unloaded;
        ReleaseAnimation();
        scene.Clear();
        CurrentGlbModel?.Dispose();
        CurrentGlbModel = null;
        ReleaseRenderer();
        panGesture.Dispose();
        SceneViewport.Dispose();
        GC.SuppressFinalize(this);
    }
}



