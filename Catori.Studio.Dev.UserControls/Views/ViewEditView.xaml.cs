using Catori.Studio.Dev.Data.Entities;
using Microsoft.Win32;
using System.Windows;
using Catori.Studio.Dev.UserControls.Controllers;
namespace ViewDesignerUserControls.Views
{
    public partial class ViewEditView : Window
    {
        private readonly ViewEditViewController _controller;
        public ViewEditView()
            : this(new ViewEntity())
        {
        }

        public ViewEditView(ViewEntity location)
        {
            View = location;
            InitializeComponent();
            _controller = new ViewEditViewController(this);
            WorldTypeComboBox.ItemsSource = Enum.GetValues<ViewWorldType>();
            DataContext = View;
        }

        public ViewEntity View { get; }

      
        private void OKButton_Click(object sender, RoutedEventArgs e)
        {
            if (!Catori.Studio.Dev.UserControls.Objects.EditorNameValidation.Validate(this, View.ViewName, "View name", fileName: true))
            {
                return;
            }
            DialogResult = true;
            this.Hide();
        }
        private void BrowseLaunchButtonImage_Click(object sender,RoutedEventArgs e)
        {
            var dialog=new OpenFileDialog{Title="Select Launch Button Image",Filter="Image files|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*",CheckFileExists=true};
            if(dialog.ShowDialog(this)!=true)return;
            View.LaunchButtonImagePath=dialog.FileName;
            View.LaunchButtonTransparent=false;
            LaunchButtonImagePathTextBox.GetBindingExpression(System.Windows.Controls.TextBox.TextProperty)?.UpdateTarget();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await _controller.Loading();
        }
    }
}
