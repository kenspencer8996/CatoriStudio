using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using CatoriUCLibrary.Objects.PersonItems;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class PersonItemBuilderWindow : Window
{
    public PersonItemBuilderWindow()
    {
        InitializeComponent();
        RefreshPreview();
    }
    public Action<PersonItem>? SaveItem { get; set; }

    private void SaveItem_Click(object sender, RoutedEventArgs e)
    {
        RefreshPreview();
        if (!PersonItemBuilderPreview.IsEnabled)
        {
            return;
        }
        if (SaveItem == null)
        {
            PersonItemBuilderStatus.Text = "Open the item builder from the design surface to save an item.";
            return;
        }
        SavePersonItemButton.IsEnabled = false;
        try
        {
            SaveItem(PersonItemBuilderPreview.Item);
            Close();
        }
        catch (Exception exception)
        {
            PersonItemBuilderStatus.Text = "Could not save the item: " + exception.Message;
            SavePersonItemButton.IsEnabled = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void BrowseImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Choose item image", Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp" };
        if (dialog.ShowDialog(this) == true)
        {
            PersonItemBuilderImagePath.Text = dialog.FileName;
        }
    }
    private void ItemSettingsChanged(object sender, TextChangedEventArgs e)
    {
        RefreshPreview();
    }
    private void ContainerSettingsChanged(object sender, RoutedEventArgs e)
    {
        RefreshPreview();
    }
    private void RefreshPreview()
    {
        if (PersonItemBuilderPreview == null)
        {
            return;
        }
        PersonItemBuilderPreview.IsEnabled = false;
        SavePersonItemButton.IsEnabled = false;
        if (!int.TryParse(PersonItemBuilderCapacity.Text, out int capacity) || capacity < 0)
        {
            PersonItemBuilderStatus.Text = "Enter a nonnegative capacity.";
            return;
        }
        string image = PersonItemBuilderImagePath.Text.Trim();
        if (string.IsNullOrWhiteSpace(PersonItemBuilderName.Text) || !File.Exists(image))
        {
            PersonItemBuilderStatus.Text = "Enter a name and choose an existing image, then save or drag its preview onto the layout.";
            return;
        }
        try
        {
            PersonItemBuilderPreview.Item = new PersonItem
            {
                ItemName = PersonItemBuilderName.Text.Trim(),
                ImagePath = Path.GetFullPath(image),
                IsContainer = PersonItemBuilderContainer.IsChecked == true,
                Capacity = capacity,
            };
            PersonItemBuilderPreview.IsEnabled = true;
            SavePersonItemButton.IsEnabled = true;
            PersonItemBuilderStatus.Text = "Save & add to layout places the item and closes this window. Or drag the preview to choose its position. Use Save Layout to save the scene.";
        }
        catch (Exception exception) when (exception is IOException or NotSupportedException or ArgumentException)
        {
            PersonItemBuilderStatus.Text = exception.Message;
        }
    }
}

