using ViewDesignerTool.Objects.Data;
using System.Windows;

namespace ViewDesignerUserControls.Views
{
    public partial class ItemTypeEditView : Window
    {
        public ItemTypeEditView()
            : this(new ItemTypeEntity())
        {
        }

        public ItemTypeEditView(ItemTypeEntity layoutItemType)
        {
            LayoutItemType = layoutItemType;
            InitializeComponent();
            DataContext = LayoutItemType;
        }

        public ItemTypeEntity LayoutItemType { get; }

        private void OKButton_Click(object sender, RoutedEventArgs e)
        {
            if (!Catori.Studio.Dev.UserControls.Objects.EditorNameValidation.Validate(this, LayoutItemType.ItemTypeName, "Item type name"))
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
