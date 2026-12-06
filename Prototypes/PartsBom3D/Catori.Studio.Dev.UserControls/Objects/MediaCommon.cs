namespace Catori.Studio.Dev.UserControls.Objects
{
    public class MediaCommon
    {
        public static System.Windows.Media.Brush GetBrushForMajorItemType(string majorItemType)
        {
            switch (majorItemType)
            {
                case "Conveyor Run":
                    return System.Windows.Media.Brushes.Blue;
                case "Robot Zone":
                    return System.Windows.Media.Brushes.AliceBlue;
                case "Table Zone":
                    return System.Windows.Media.Brushes.Red;
                case "Drop zone":
                    return System.Windows.Media.Brushes.DarkRed;
                case "Hotspot":
                    return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(80, 0, 191, 255));
                default:
                    return System.Windows.Media.Brushes.LightCoral;
            }
        }
    }
}
