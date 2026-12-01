using CatoriUCLibrary.Views.Airliner3D;
namespace Catori.Studio.Dev.UserControls.Objects;
public static class AirlinerTaxiOrientation
{
    public static void Attach(Airplane3DUC airplane)
    {
        airplane.AttachPathOrientation();
    }
}
