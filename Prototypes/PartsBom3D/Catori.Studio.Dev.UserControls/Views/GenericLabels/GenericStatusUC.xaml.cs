using System.Collections.ObjectModel;
using System.Windows.Controls;

namespace ViewDesignerUserControls.Views.GenericLabels;

public partial class GenericStatusUC : UserControl
{
    public GenericStatusUC()
    {
        InitializeComponent();
    }

    public ObservableCollection<GenericLabelItem> Items { get; } = [];

    public GenericLabelItem? SelectedItem => ItemsHost.SelectedItem as GenericLabelItem;

    public void ClearItems() => Items.Clear();

    public void AddItem(GenericLabelUC item)
    {
        ArgumentNullException.ThrowIfNull(item);

        item.ShowOnlyIndicator = false;
        Items.Add(new GenericLabelItem
        {
            Indicator = item.Indicator,
            Color = item.Color,
            Name = item.LabelName
        });
    }
}
