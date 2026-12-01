using ViewDesignerTool.Objects.Data;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace ViewDesignerUserControls.Views
{
    public partial class MajorItemTypeListView : Window
    {
        MajorItemTypeRepository majorItemRepository = new MajorItemTypeRepository();
        public MajorItemTypeListView()
            : this(new ObservableCollection<MajorItemTypeEntity>())
        {
        }

        public MajorItemTypeListView(ObservableCollection<MajorItemTypeEntity> layoutMajorItemTypes)
        {
            var items = majorItemRepository.GetAll();
            MajorItemTypes =  new ObservableCollection<MajorItemTypeEntity>(items);
            
            InitializeComponent();
            MajorItemTypesDataGrid.ItemsSource = MajorItemTypes;
        }

        public ObservableCollection<MajorItemTypeEntity> MajorItemTypes { get; }
        public MajorItemTypeEntity? SelectedLayoutMajorItemType { get; set; }

        private void LayoutMajorItemTypesDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
           
        }

        private void NewButton_Click(object sender, RoutedEventArgs e)
        {
            var layoutMajorItemType = new MajorItemTypeEntity
            {
                ItemTypeCode = "New",
                ItemTypeName = "New Major Item Type"
            };

            MajorItemTypes.Add(layoutMajorItemType);
            var editView = new MajorItemTypeEditView(layoutMajorItemType)
            {
                Owner = this
            };

            editView.ShowDialog();
            MajorItemTypesDataGrid.Items.Refresh();
        }
        public void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            majorItemRepository.SaveAll(MajorItemTypes);
        }
          

        private void MajorItemTypesDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedLayoutMajorItemType == null)
                return;

            var editView = new MajorItemTypeEditView(SelectedLayoutMajorItemType)
            {
                Owner = this
            };

            editView.ShowDialog();
            MajorItemTypesDataGrid.Items.Refresh();
        }
    }
}
