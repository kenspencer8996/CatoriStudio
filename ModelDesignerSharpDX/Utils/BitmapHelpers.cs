using System.Windows.Media.Imaging;

namespace ModelDesignerSharpDX
{
    public class BitmapHelpers
    {
        public static BitmapImage GetBitmap(string imageName)
        {
            var bitmap = new BitmapImage();

            bitmap.BeginInit();
            bitmap.UriSource = new Uri(imageName, UriKind.RelativeOrAbsolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();

            return bitmap;
        }
    }
}
