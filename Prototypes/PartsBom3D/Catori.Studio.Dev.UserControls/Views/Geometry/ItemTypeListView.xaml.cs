using ViewDesignerTool.Objects.Data;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace ViewDesignerUserControls.Views
{
    public partial class ItemTypeListView : Window
    {
        ItemTypeRepository itemTypeRepository = new ItemTypeRepository();
        
  
        public ItemTypeListView()
        {
            var types = itemTypeRepository.GetAll();
            LayoutItemTypes = new ObservableCollection<ItemTypeEntity>(types);
            InitializeComponent();
            LayoutItemTypesDataGrid.ItemsSource = LayoutItemTypes;
        }

        public ObservableCollection<ItemTypeEntity> LayoutItemTypes { get; }
        public ItemTypeEntity? SelectedLayoutItemType { get; set; }

        private void LayoutItemTypesDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedLayoutItemType == null)
                return;

            var editView = new ItemTypeEditView(SelectedLayoutItemType)
            {
                Owner = this
            };

            editView.ShowDialog();
            LayoutItemTypesDataGrid.Items.Refresh();
        }

        private void NewButton_Click(object sender, RoutedEventArgs e)
        {
            var layoutItemType = new ItemTypeEntity
            {
                ItemTypeCode = "New",
                ItemTypeName = "New Item Type"
            };

            LayoutItemTypes.Add(layoutItemType);
            var editView = new ItemTypeEditView(layoutItemType)
            {
                Owner = this
            };

            editView.ShowDialog();
            LayoutItemTypesDataGrid.Items.Refresh();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            itemTypeRepository.SaveAll(LayoutItemTypes);
        }
    }
}
