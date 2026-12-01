using ViewDesignerTool.Objects.Data;
using System.Windows;

namespace ViewDesignerUserControls.Views
{
    public partial class MajorItemTypeEditView : Window
    {
        public MajorItemTypeEditView()
            : this(new MajorItemTypeEntity())
        {
        }

        public MajorItemTypeEditView(MajorItemTypeEntity layoutMajorItemType)
        {
            LayoutMajorItemType = layoutMajorItemType;
            InitializeComponent();
            DataContext = LayoutMajorItemType;
        }

        public MajorItemTypeEntity LayoutMajorItemType { get; }

        private void OKButton_Click(object sender, RoutedEventArgs e)
        {
            if (!Catori.Studio.Dev.UserControls.Objects.EditorNameValidation.Validate(this, LayoutMajorItemType.ItemTypeName, "Major item type name"))
            {
                return;
            }
            DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
