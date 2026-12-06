using System.Windows;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class PlaceableItemBulkEditWindow : Window
{
    private readonly Action<PlaceableItemChanges> save;
    private readonly PlaceableItemTypesStore types;

    public PlaceableItemBulkEditWindow(IReadOnlyList<PlaceableItemEntity> items, MasterPlaceableItemsStore store, string scope, Action<PlaceableItemChanges> save)
    {
        InitializeComponent();
        this.save = save;
        types = new PlaceableItemTypesStore(store);
        BulkItemsScopeText.Text = $"Edit {items.Count} selected items — {scope}";
        BulkItemTypeInput.ItemsSource = types.Load();
        BulkItemTypeInput.Text = Common(items, item => item.ItemType);
        BulkPlacementTargetTypeInput.Text = Common(items, item => item.PlacementTargetType);
        BulkTagsInput.Text = Common(items, item => item.Tags);
        BulkDescriptionInput.Text = Common(items, item => item.Description);
        BulkPriceInput.Text = Common(items, item => item.Price.ToString());
        BulkQuantityInput.Text = Common(items, item => item.Quantity.ToString());
        BulkWeightInput.Text = Common(items, item => item.Weight.ToString());
        BulkShelfWidthInput.Text = Common(items, item => SizeText(item.ShelfWidth));
        BulkShelfHeightInput.Text = Common(items, item => SizeText(item.ShelfHeight));
        BulkPlacedWidthInput.Text = Common(items, item => SizeText(item.PlacedWidth));
        BulkPlacedHeightInput.Text = Common(items, item => SizeText(item.PlacedHeight));
    }

    private static string Common(IReadOnlyList<PlaceableItemEntity> items, Func<PlaceableItemEntity, string> select)
    {
        var values = items.Select(select).Distinct().Take(2).ToArray();
        return values.Length == 1 ? values[0] : "";
    }

    private static string SizeText(double value)
    {
        return value > 0 ? value.ToString() : "";
    }

    private static int PositiveInteger(string text, string name)
    {
        if (!int.TryParse(text, out int value) || value < 1)
        {
            throw new ArgumentException(name + " must be a positive whole number.");
        }
        return value;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var changes = new PlaceableItemChanges();
            if (ApplyBulkItemTypeCheckBox.IsChecked == true)
            {
                changes.ItemType = BulkItemTypeInput.Text.Trim();
            }
            if (ApplyBulkPlacementTargetTypeCheckBox.IsChecked == true)
            {
                changes.PlacementTargetType = BulkPlacementTargetTypeInput.Text.Trim();
            }
            if (ApplyBulkTagsCheckBox.IsChecked == true)
            {
                changes.Tags = BulkTagsInput.Text.Trim();
            }
            if (ApplyBulkDescriptionCheckBox.IsChecked == true)
            {
                changes.Description = BulkDescriptionInput.Text.Trim();
            }
            if (ApplyBulkPriceCheckBox.IsChecked == true)
            {
                if (!decimal.TryParse(BulkPriceInput.Text, out decimal price) || price < 0)
                {
                    throw new ArgumentException("Price must be non-negative.");
                }
                changes.Price = price;
            }
            if (ApplyBulkQuantityCheckBox.IsChecked == true)
            {
                changes.Quantity = PositiveInteger(BulkQuantityInput.Text, "Quantity");
            }
            if (ApplyBulkWeightCheckBox.IsChecked == true)
            {
                changes.Weight = PositiveInteger(BulkWeightInput.Text, "Weight");
            }
            if (ApplyBulkShelfWidthCheckBox.IsChecked == true)
            {
                changes.ShelfWidth = PlaceableItemSizes.Read(BulkShelfWidthInput.Text);
            }
            if (ApplyBulkShelfHeightCheckBox.IsChecked == true)
            {
                changes.ShelfHeight = PlaceableItemSizes.Read(BulkShelfHeightInput.Text);
            }
            if (ApplyBulkPlacedWidthCheckBox.IsChecked == true)
            {
                changes.PlacedWidth = PlaceableItemSizes.Read(BulkPlacedWidthInput.Text);
            }
            if (ApplyBulkPlacedHeightCheckBox.IsChecked == true)
            {
                changes.PlacedHeight = PlaceableItemSizes.Read(BulkPlacedHeightInput.Text);
            }
            if (!changes.HasChanges)
            {
                throw new ArgumentException("Check at least one field to apply.");
            }
            save(changes);
            if (!string.IsNullOrWhiteSpace(changes.ItemType))
            {
                types.Remember(changes.ItemType);
            }
            DialogResult = true;
        }
        catch (Exception exception)
        {
            BulkEditErrorText.Text = "Unable to apply changes: " + exception.Message;
        }
    }
}
