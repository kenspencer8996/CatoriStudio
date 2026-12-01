using System.Windows.Controls;

namespace Catori.Studio.Dev.UserControls.Views
{
    /// <summary>
    /// Interaction logic for GenericTestUC.xaml
    /// </summary>
    public partial class GenericTestUC : UserControl
    {
        public GenericTestUC()
        {
            InitializeComponent();
        }

        public GenericTestUC(string? imagePath):this()
        {
            if(string.IsNullOrWhiteSpace(imagePath))
            {
                TestImage.Source = null;
                return;
            }
            try
            {
                TestImage.Source=new System.Windows.Media.Imaging.BitmapImage(
                    new Uri(imagePath,UriKind.RelativeOrAbsolute));
            }
            catch(Exception)
            {
                TestImage.Source = null;
            }
        }
    }
}
