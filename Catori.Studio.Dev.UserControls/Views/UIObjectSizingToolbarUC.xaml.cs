using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ViewDesignerUserControls.Views
{
    /// <summary>
    /// Interaction logic for UIObjectSizingToolbarUC.xaml
    /// </summary>
    public partial class UIObjectSizingToolbarUC : UserControl
    {
        public UIObjectSizingToolbarUC()
        {
            InitializeComponent();
        }

        private void UserControl_MouseLeave(object sender, MouseEventArgs e)
        {
            this.Visibility = Visibility.Collapsed;
        }
        public string LengthText
        {
            get => LengthTextBox.Text;
            set => LengthTextBox.Text = value;
        }

        private void LengthTextBox_LostFocus(object sender, RoutedEventArgs e)
        {

        }

        private void LengthTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void RotateSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {

        }
    }
}