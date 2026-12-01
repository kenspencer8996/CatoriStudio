using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using Microsoft.Win32;
using ViewDesignerTool.Services;

namespace ViewDesignerTool.Views;

public partial class MasterPlaceableItemEditWindow : Window
{
    private readonly PlaceableItemEntity item;
    private readonly MasterPlaceableItemsStore store;
    private readonly Action<PlaceableItemEntity> save;
    private string? selectedImagePath;
    private bool importingFolder;
    private readonly PlaceableItemTypesStore itemTypes;

    public MasterPlaceableItemEditWindow(PlaceableItemEntity item, MasterPlaceableItemsStore store, Action<PlaceableItemEntity> save)
    {
        this.item = item;
        this.store = store;
        this.save = save;
        InitializeComponent();
        itemTypes = new PlaceableItemTypesStore(store);
        MasterItemTypeComboBox.ItemsSource = itemTypes.Load();
        MasterItemTypeComboBox.Text = item.ItemType;
        Closing += Editor_Closing;
        Activated += (_, _) => MasterItemSizePreview.ReloadImage();
        MasterItemIdText.Text = "Item ID: " + item.ItemDefinitionId;
        MasterItemNameBox.Text = item.ItemName;
        MasterItemDescriptionBox.Text = item.Description;
        MasterItemTagsBox.Text = item.Tags;
        MasterItemPlacementTargetTypeBox.Text = item.PlacementTargetType;
        MasterItemPlacedImagePathBox.Text = item.PlacedImagePath;
        MasterItemShelfWidthBox.Text = item.ShelfWidth > 0 ? item.ShelfWidth.ToString() : "";
        MasterItemShelfHeightBox.Text = item.ShelfHeight > 0 ? item.ShelfHeight.ToString() : "";
        MasterItemPlacedWidthBox.Text = item.PlacedWidth > 0 ? item.PlacedWidth.ToString() : "";
        MasterItemPlacedHeightBox.Text = item.PlacedHeight > 0 ? item.PlacedHeight.ToString() : "";

        MasterItemPriceBox.Text = item.Price.ToString(CultureInfo.CurrentCulture);
        MasterItemImagePathBox.Text = item.ImagePath;
        if (!string.IsNullOrWhiteSpace(item.ImagePath))
        {
            TryPreview(store.ResolvePath(item.ImagePath));
        }
    }

    private bool TryPreview(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            MasterItemSizePreview.ImagePath = path;
            MasterItemSizePreview.ReloadImage();
            MasterItemEditorStatusText.Text = "";
            return true;
        }
        catch (Exception exception)
        {
            StudioFileLogger.WriteException("Preview master item image", exception);
            MasterItemEditorStatusText.Text = "Cannot preview image: " + exception.Message;
            return false;
        }
    }

    private void ChooseImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose master item image",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == true && TryPreview(dialog.FileName))
        {
            selectedImagePath = dialog.FileName;
            MasterItemImagePathBox.Text = dialog.FileName;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        string? importedImage = null;
        string? importedPlacedImage = null;
        try
        {
            if (!decimal.TryParse(MasterItemPriceBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal price) || price < 0)
            {
                throw new ArgumentException("Enter a non-negative price.");
            }
            string name = MasterItemNameBox.Text;
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Enter an item name.");
            }
            if (string.IsNullOrWhiteSpace(MasterItemImagePathBox.Text))
            {
                throw new ArgumentException("Choose an image so the item can be visualized.");
            }
            string imagePath = selectedImagePath ?? store.ResolvePath(item.ImagePath);
            if (!File.Exists(imagePath))
            {
                throw new FileNotFoundException("The item image is missing. Choose an image before saving.", imagePath);
            }
            var edited = MasterPlaceableItemsStore.CopyItem(item);
            edited.ItemName = name;
            edited.Description = MasterItemDescriptionBox.Text.Trim();
            edited.Tags = MasterItemTagsBox.Text.Trim();
            PlaceableItemSizes.Apply(edited, MasterItemShelfWidthBox.Text, MasterItemShelfHeightBox.Text, MasterItemPlacedWidthBox.Text, MasterItemPlacedHeightBox.Text);
            edited.ItemType = MasterItemTypeComboBox.Text.Trim();
            edited.Price = price;
            if (selectedImagePath != null)
            {
                importedImage = store.ImportImage(selectedImagePath);
                edited.ImagePath = importedImage;
                edited.SourceImagePath = Path.GetFullPath(selectedImagePath);
            }
            importedPlacedImage = Catori.Studio.Dev.UserControls.Objects.PlacementDeploymentEditing.Apply(edited, MasterItemPlacedImagePathBox.Text, MasterItemPlacementTargetTypeBox.Text, store);
            save(edited);
            itemTypes.Remember(edited.ItemType);
            DialogResult = true;
        }
        catch (Exception exception)
        {
            StudioFileLogger.WriteException("Save master placeable item", exception);
            MasterItemEditorStatusText.Text = "Unable to save: " + exception.Message;
            if (importedPlacedImage != null)
            {
                Catori.Studio.Dev.UserControls.Objects.PlacementDeploymentEditing.RemoveUnusedImage(store, importedPlacedImage);
            }
            if (importedImage != null)
            {
                try
                {
                    File.Delete(store.ResolvePath(importedImage));
                }
                catch (Exception cleanupException)
                {
                    StudioFileLogger.WriteException("Remove unused master item image", cleanupException);
                }
            }
        }
    }

    private async void ImportFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose folder containing master item images", Multiselect = false };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        bool includeSubfolders = IncludeMasterItemSubfoldersCheckBox.IsChecked == true;
        importingFolder = true;
        ImportMasterItemsFolderButton.IsEnabled = false;
        IncludeMasterItemSubfoldersCheckBox.IsEnabled = false;
        SaveMasterItemButton.IsEnabled = false;
        CancelMasterItemButton.IsEnabled = false;
        MasterItemEditorStatusText.Text = "Importing folder images…";
        try
        {
            var importer = new MasterPlaceableItemsFolderImporter(store);
            var result = await Task.Run(() => importer.Import(dialog.FolderName, includeSubfolders));
            MasterItemEditorStatusText.Text = $"Added {result.Added} items; skipped {result.Skipped} existing paths; failed {result.Errors.Count}.";
            if (result.Errors.Count > 0)
            {
                MasterItemEditorStatusText.Text += "\nFirst error: " + result.Errors[0] + "\nDetails: " + StudioFileLogger.LogFilePath;
            }
        }
        catch (Exception exception)
        {
            StudioFileLogger.WriteException("Import master items folder", exception);
            MasterItemEditorStatusText.Text = "Folder import failed: " + exception.Message;
        }
        finally
        {
            importingFolder = false;
            ImportMasterItemsFolderButton.IsEnabled = true;
            IncludeMasterItemSubfoldersCheckBox.IsEnabled = true;
            SaveMasterItemButton.IsEnabled = true;
            CancelMasterItemButton.IsEnabled = true;
        }
    }

    private void Editor_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (importingFolder)
        {
            e.Cancel = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
