using System.Windows;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.UserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class PlacementItemFilterWindow : Window
{
    public PlacementItemFilter Filter { get; private set; }

    public PlacementItemFilterWindow(PlacementItemFilter filter, MasterPlaceableItemsStore store)
    {
        InitializeComponent();
        Filter = filter;
        PlacementFilterTypeBox.ItemsSource = new PlaceableItemTypesStore(store).Load();
        PlacementFilterNameBox.Text = filter.Name;
        PlacementFilterDescriptionBox.Text = filter.Description;
        PlacementFilterTagsBox.Text = filter.Tags;
        PlacementFilterTypeBox.Text = filter.ItemType;
        PlacementFilterShelfWidthBox.Text = filter.ShelfWidth?.ToString() ?? "";
        PlacementFilterShelfHeightBox.Text = filter.ShelfHeight?.ToString() ?? "";
        PlacementFilterPlacedWidthBox.Text = filter.PlacedWidth?.ToString() ?? "";
        PlacementFilterPlacedHeightBox.Text = filter.PlacedHeight?.ToString() ?? "";
        PlacementFilterPriceBox.Text = filter.Price?.ToString() ?? "";
        PlacementFilterQuantityBox.Text = filter.Quantity?.ToString() ?? "";
        PlacementFilterWeightBox.Text = filter.Weight?.ToString() ?? "";
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (!TryPrice(PlacementFilterPriceBox.Text, out decimal? price)
            || !TrySize(PlacementFilterShelfWidthBox.Text, out double? shelfwidth)
            || !TrySize(PlacementFilterShelfHeightBox.Text, out double? shelfheight)
            || !TrySize(PlacementFilterPlacedWidthBox.Text, out double? placedwidth)
            || !TrySize(PlacementFilterPlacedHeightBox.Text, out double? placedheight)
            || !TryPositiveInteger(PlacementFilterQuantityBox.Text, out int? quantity)
            || !TryPositiveInteger(PlacementFilterWeightBox.Text, out int? weight))
        {
            PlacementFilterErrorText.Text = "Enter non-negative sizes and price, and positive whole-number quantity or weight, or leave them blank.";
            return;
        }
        Filter = new PlacementItemFilter
        {
            Name = PlacementFilterNameBox.Text.Trim(),
            Description = PlacementFilterDescriptionBox.Text.Trim(),
            Tags = PlacementFilterTagsBox.Text.Trim(),
            ItemType = PlacementFilterTypeBox.Text.Trim(),
            ShelfWidth = shelfwidth,
            ShelfHeight = shelfheight,
            PlacedWidth = placedwidth,
            PlacedHeight = placedheight,
            Price = price,
            Quantity = quantity,
            Weight = weight
        };
        DialogResult = true;
    }

    private static bool TrySize(string text, out double? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }
        if (!double.TryParse(text, out double number) || !double.IsFinite(number) || number < 0)
        {
            return false;
        }
        value = number;
        return true;
    }

    private static bool TryPrice(string text, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }
        if (!decimal.TryParse(text, out decimal number) || number < 0)
        {
            return false;
        }
        value = number;
        return true;
    }

    private static bool TryPositiveInteger(string text, out int? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }
        if (!int.TryParse(text, out int number) || number < 1)
        {
            return false;
        }
        value = number;
        return true;
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        PlacementFilterNameBox.Clear();
        PlacementFilterDescriptionBox.Clear();
        PlacementFilterTagsBox.Clear();
        PlacementFilterTypeBox.Text = "";
        PlacementFilterShelfWidthBox.Clear();
        PlacementFilterShelfHeightBox.Clear();
        PlacementFilterPlacedWidthBox.Clear();
        PlacementFilterPlacedHeightBox.Clear();
        PlacementFilterPriceBox.Clear();
        PlacementFilterQuantityBox.Clear();
        PlacementFilterWeightBox.Clear();
        PlacementFilterErrorText.Text = "";
    }
}
