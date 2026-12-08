using System.Windows;

namespace ModelTesterSharpDX;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Designer.StatusChanged += Designer_StatusChanged;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Run(Designer.LoadSampleRoom);
    }

    private void LoadSampleRoom_Click(object sender, RoutedEventArgs e)
    {
        Run(Designer.LoadSampleRoom);
    }

    private void LoadGirlGlb_Click(object sender, RoutedEventArgs e)
    {
        //Run(() => Designer.LoadGlbModel(@"C:\Development\Gaming\Models\Avatars\rosie_rigged_cartoon_girl_character.glb"));
        Run(() => Designer.LoadGlbModel(@"C:\Development\Gaming\Models\Avatars\girlanimated.glb"));
    }

    private void PlayAnimation_Click(object sender, RoutedEventArgs e)
    {
        Run(Designer.PlayAnimation);
    }

    private void PauseAnimation_Click(object sender, RoutedEventArgs e)
    {
        Run(Designer.PauseAnimation);
    }

    private void StopAnimation_Click(object sender, RoutedEventArgs e)
    {
        Run(Designer.StopAnimation);
    }

    private void ClearScene_Click(object sender, RoutedEventArgs e)
    {
        Run(Designer.ClearScene);
    }

    private void FitView_Click(object sender, RoutedEventArgs e)
    {
        Run(Designer.FitCamera);
    }

    private void ResetCamera_Click(object sender, RoutedEventArgs e)
    {
        Run(Designer.ResetCamera);
    }

    private void Run(Action operation)
    {
        try
        {
            operation();
        }
        catch (Exception exception)
        {
            OperationStatus.Text = "Operation failed: " + exception.Message;
        }
    }

    private void Designer_StatusChanged(object? sender, EventArgs e)
    {
        OperationStatus.Text = Designer.Status;
        PlayAnimationButton.IsEnabled = Designer.CanPlayAnimation && !Designer.IsAnimationPlaying;
        PauseAnimationButton.IsEnabled = Designer.IsAnimationPlaying;
        StopAnimationButton.IsEnabled = Designer.CanPlayAnimation;
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        Designer.StatusChanged -= Designer_StatusChanged;
        Designer.Dispose();
    }
}
