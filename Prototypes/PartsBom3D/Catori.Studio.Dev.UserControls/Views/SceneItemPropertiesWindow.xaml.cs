using System.Windows;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneItemPropertiesWindow : Window
{
    private readonly PlaceableItemEntity item;
    private readonly MasterPlaceableItemsStore imageStore;
    private readonly Action<PlaceableItemEntity> save;
    private readonly PlaceableItemTypesStore itemTypes;

    public SceneItemPropertiesWindow(PlaceableItemEntity source, string sceneName, Action<PlaceableItemEntity> save, MasterPlaceableItemsStore? store = null)
    {
        imageStore = store ?? new MasterPlaceableItemsStore();
        InitializeComponent();
        item = MasterPlaceableItemsStore.CopyItem(source);
        this.save = save;
        itemTypes = new PlaceableItemTypesStore(imageStore);
        SceneItemTypeComboBox.ItemsSource = itemTypes.Load();
        SceneItemTypeComboBox.Text = item.ItemType;
        ScenePropertiesTitle.Text = sceneName;
        SceneItemNameBox.Text = item.ItemName;
        SceneItemDescriptionBox.Text = item.Description;
        SceneItemTagsBox.Text = item.Tags;
        SceneItemPlacementTargetTypeBox.Text = item.PlacementTargetType;
        SceneItemPlacedImagePathBox.Text = item.PlacedImagePath;
        SceneItemShelfWidthBox.Text = item.ShelfWidth > 0 ? item.ShelfWidth.ToString() : "";
        SceneItemShelfHeightBox.Text = item.ShelfHeight > 0 ? item.ShelfHeight.ToString() : "";
        SceneItemPlacedWidthBox.Text = item.PlacedWidth > 0 ? item.PlacedWidth.ToString() : "";
        SceneItemPlacedHeightBox.Text = item.PlacedHeight > 0 ? item.PlacedHeight.ToString() : "";

        SceneItemPriceBox.Text = item.Price.ToString();
        SceneItemQuantityBox.Text = item.Quantity.ToString();
        SceneItemWeightBox.Text = item.Weight.ToString();
        SceneItemSizePreview.ImagePath = imageStore.ResolvePath(item.ImagePath);
        Activated += (_, _) => SceneItemSizePreview.ReloadImage();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        string? importedPlacedImage = null;
        try
        {
            string name = SceneItemNameBox.Text;
            if (string.IsNullOrWhiteSpace(name) || !decimal.TryParse(SceneItemPriceBox.Text, out decimal price) || price < 0
                || !int.TryParse(SceneItemQuantityBox.Text, out int quantity) || quantity < 1
                || !int.TryParse(SceneItemWeightBox.Text, out int weight) || weight < 1)
            {
                throw new ArgumentException("Enter a name, a non-negative price, and positive whole-number quantity and weight.");
            }
            item.ItemName = name;
            item.Description = SceneItemDescriptionBox.Text.Trim();
            item.Tags = SceneItemTagsBox.Text.Trim();
            PlaceableItemSizes.Apply(item, SceneItemShelfWidthBox.Text, SceneItemShelfHeightBox.Text, SceneItemPlacedWidthBox.Text, SceneItemPlacedHeightBox.Text);
            item.ItemType = SceneItemTypeComboBox.Text.Trim();
            item.Price = price;
            item.Quantity = quantity;
            item.Weight = weight;
            importedPlacedImage = Catori.Studio.Dev.UserControls.Objects.PlacementDeploymentEditing.Apply(item, SceneItemPlacedImagePathBox.Text, SceneItemPlacementTargetTypeBox.Text, imageStore);
            save(item);
            itemTypes.Remember(item.ItemType);
            DialogResult = true;
        }
        catch (Exception exception)
        {
            if (importedPlacedImage != null)
            {
                Catori.Studio.Dev.UserControls.Objects.PlacementDeploymentEditing.RemoveUnusedImage(imageStore, importedPlacedImage);
            }
            ScenePropertiesError.Text = exception.Message;
        }
    }
}
