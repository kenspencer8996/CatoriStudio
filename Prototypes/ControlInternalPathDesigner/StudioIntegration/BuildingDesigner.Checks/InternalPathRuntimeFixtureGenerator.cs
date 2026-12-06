using System.IO;
namespace BuildingDesigner.Checks;
public static class InternalPathRuntimeFixtureGenerator
{
    public static void Generate(string folder, string initializers)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "InternalPathRuntime.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>WinExe</OutputType>
                <TargetFramework>net10.0-windows10.0.19041.0</TargetFramework>
                <UseWPF>true</UseWPF>
                <Nullable>enable</Nullable>
                <ImplicitUsings>enable</ImplicitUsings>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../CatoriInterfaces/CatoriInterfaces.csproj" />
                <ProjectReference Include="../CatoriShared/CatoriShared.csproj" />
              </ItemGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(folder, "App.xaml"), """
            <Application x:Class="InternalPathRuntime.App" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" StartupUri="RuntimeWindow.xaml">
            </Application>
            """);
        File.WriteAllText(Path.Combine(folder, "App.xaml.cs"), """
            using System.Windows;
            namespace InternalPathRuntime;
            public partial class App : Application
            {
            }
            """);
        File.WriteAllText(Path.Combine(folder, "RuntimeWindow.xaml"), """
            <Window x:Class="InternalPathRuntime.RuntimeWindow" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:world="clr-namespace:ModelDesignerSharpDX.Views;assembly=ModelDesignerSharpDX" Title="Internal path generated runtime acceptance" Width="900" Height="650" Loaded="Runtime_Loaded">
              <world:ModelWorldSharpDXUC x:Name="World3D" />
            </Window>
            """);
        File.WriteAllText(Path.Combine(folder, "RuntimeWindow.xaml.cs"), """
            using System.Windows;
            namespace InternalPathRuntime;
            public partial class RuntimeWindow : Window
            {
                private readonly RuntimeController controller;
                public RuntimeWindow()
                {
                    InitializeComponent();
                    controller = new RuntimeController(this);
                }
                private void Runtime_Loaded(object sender, RoutedEventArgs e)
                {
                    Dispatcher.BeginInvoke(controller.Check, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                }
            }
            """);
        File.WriteAllText(Path.Combine(folder, "RuntimeController.cs"), """
            using System.IO;
            using System.Windows;
            using ModelDesignerSharpDX.InternalPaths;
            namespace InternalPathRuntime;
            public sealed class RuntimeController
            {
                private readonly RuntimeWindow _view;
                public RuntimeController(RuntimeWindow view)
                {
                    _view = view;
            {{INITIALIZERS}}
                }
                public void Check()
                {
                    var results = new List<string>();
                    void Require(bool condition, string message)
                    {
                        if (!condition)
                        {
                            throw new InvalidOperationException(message);
                        }
                        results.Add("PASS: " + message);
                    }
                    try
                    {
                        var world = _view.World3D;
                        var root = world.Paths.Items.Single(path => path.InternalTraversal is not null);
                        var link = root.InternalTraversal!;
                        Require(world.Models.Items.Single(model => model.InstanceId == link.ControlInstanceId).Name == "RawConveyorL" && ControlInternalPathPersistence.Read(link.DefinitionJson).Paths[0].Name == "RawConveyorLPath1", "Generated runtime retains the control name and automatic internal path name");
                        var after = world.Paths.Items.Single(path => path.PathId == link.ResumePathId);
                        var expected = after.Points[^1].Position;
                        var log = new List<ControlInternalPathLogEntry>();
                        world.Playback.Logged += log.Add;
                        world.Playback.PlayAll(world.Paths.Items);
                        var execution = world.Playback.ExecutionId;
                        world.Playback.Pause();
                        world.Playback.AdvanceTime(root.Seconds + 4.5);
                        Require(log.Any(entry => entry.Context.Kind == ControlInternalPathEventKind.PauseStarted), "Generated external route enters the internal pause");
                        Require(log.Count(entry => entry.IsKeyframe && entry.Message.Contains("ShowObject")) == 2, "Generated program retains event and inherited keyframe execution");
                        Require(log.All(entry => entry.Context.ControlInstanceId == link.ControlInstanceId && entry.Context.TravelerInstanceId == root.TargetInstanceId && entry.Context.SequenceId == link.SequenceId), "Generated event identities match the Studio instances");
                        world.Playback.AdvanceTime(4.5 + after.Seconds);
                        var target = world.Models.GetControl(root.TargetInstanceId);
                        Require((target.Transform.Transform(target.Pivot) - expected).Length < .00001 && world.Playback.Current!.Progress == 1, "Generated runtime resumes external travel and reaches the original endpoint");
                        Require(log.Count(entry => !entry.IsKeyframe && entry.Context.Kind == ControlInternalPathEventKind.SequenceCompleted) == 1 && world.Playback.ExecutionId == execution, "Generated chain completes once with a stable playback identity");
                        world.Playback.Stop();
                        File.WriteAllLines("internal-generated-runtime-checks.log", results);
                        world.Dispose();
                        Application.Current.Shutdown(0);
                    }
                    catch (Exception error)
                    {
                        results.Add(error.ToString());
                        File.WriteAllLines("internal-generated-runtime-checks.log", results);
                        Application.Current.Shutdown(1);
                    }
                }
            }
            """.Replace("{{INITIALIZERS}}", initializers, StringComparison.Ordinal));
    }
}
