using System.Globalization;
using CatoriUCLibrary.Views.Airliner3D;
using System.Windows.Media.Media3D;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class AirlinerScenePresentation
{
    // Reserve enough vertical camera space for the scaled aircraft at any pitch or bank.
    public const double CameraWidth = 260;

    public static void Apply(Airplane3DUC airplane, bool facingRight, double bankDegrees = 0)
    {
        airplane.SetRoll(bankDegrees);
        airplane.SetHeading(facingRight ? 0 : 180);
        airplane.ConfigureSceneCamera(CameraWidth * Math.Max(1, airplane.Width / airplane.Height));
    }

    public static bool ParseSetting(string? value, bool fallback)
    {
        return bool.TryParse(value, out bool parsed) ? parsed : fallback;
    }

    public static double ParseBank(string? value)
    {
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double bank)
            && double.IsFinite(bank) && bank >= -90 && bank <= 90)
        {
            return bank;
        }
        return 0;
    }

}
