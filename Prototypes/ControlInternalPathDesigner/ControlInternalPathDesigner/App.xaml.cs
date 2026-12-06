using System.Windows;
namespace ControlInternalPathDesigner;
public partial class App : Application
{
    public App()
    {
        CatoriInterfaces.CatoriDataPaths.Root = CatoriInterfaces.CatoriDataPaths.StudioRoot;
    }
}
