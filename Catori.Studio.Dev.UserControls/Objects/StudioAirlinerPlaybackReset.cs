using System.Windows;
using System.Windows.Media;
using CatoriUCLibrary.Views.Airliner3D;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class StudioAirlinerPlaybackReset
{
    public static void Apply(FrameworkElement control, bool forPlayback = false)
    {
        if (control is not Airplane3DUC airplane || control.Tag is not SceneGeometryViewModel item)
        {
            return;
        }
        airplane.WingsLevel(TimeSpan.Zero);
        airplane.ReturnToAutomaticOrientation(TimeSpan.Zero);
        airplane.SetPitch(0);
        bool facingRight = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.IsFacingRight ?? false;
        double bank = AirlinerScenePresentation.ParseBank(item.ControlProperties?.GetProperty("AirlinerBankDegrees"));
        AirlinerScenePresentation.Apply(airplane, facingRight, bank);
        // Placement rotation is restored after playback; it must not become an extra aircraft attitude.
        airplane.RenderTransform = forPlayback ? Transform.Identity : new RotateTransform(item.RotationDegrees);
    }
}
