using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class StoreContentsWindow : Window
{
    readonly PlaceableItemCollection collection;
    readonly Action<PlaceableItemCollection> apply;

    public StoreContentsWindow(string name, PlaceableItemCollection collection, IReadOnlyList<PlaceableItemEntity> sources, Action<PlaceableItemCollection> apply)
    {
        InitializeComponent();
        this.collection = collection;
        this.apply = apply;
        DestinationTitle.Text = name;
        DestinationTypeSelector.ItemsSource = new[] { "Shelf", "Table", "Rack" };
        DestinationTypeSelector.SelectedItem = collection.DestinationType;
        ContentsModeSelector.ItemsSource = Enum.GetValues<ModeType>();
        ContentsModeSelector.SelectedItem = collection.Mode;
        MinimumContentsCount.Text = collection.MinimumCount.ToString();
        MaximumContentsCount.Text = collection.MaximumCount.ToString();
        ContentsSeed.Text = collection.Seed.ToString();
        AllowDuplicateContents.IsChecked = collection.AllowDuplicates;
        ContentsSourceSelector.ItemsSource = sources;
        ContentsSourceSelector.SelectedIndex = sources.Count > 0 ? 0 : -1;
        ContentsPoolGrid.ItemsSource = collection.Items;
        ContentsStatus.Text = sources.Count == 0 ? "Place a dress or carryable item in this scene first to use it as a source." : "Apply saves the configuration and generated stock. Reopening the scene preserves it.";
    }

    private void AddSource_Click(object sender, RoutedEventArgs e)
    {
        if (ContentsSourceSelector.SelectedItem is not PlaceableItemEntity source)
        {
            return;
        }
        var item = JsonSerializer.Deserialize<PlaceableItemEntity>(JsonSerializer.Serialize(source))!;
        item.PlacementOrder = collection.Items.Count;
        collection.Items.Add(item);
        ContentsPoolGrid.Items.Refresh();
    }

    private void RemoveSource_Click(object sender, RoutedEventArgs e)
    {
        if (ContentsPoolGrid.SelectedItem is PlaceableItemEntity item)
        {
            collection.Items.Remove(item);
            ContentsPoolGrid.Items.Refresh();
        }
    }

    private bool ApplyContents(bool reroll)
    {
        try
        {
            if (!ContentsPoolGrid.CommitEdit(DataGridEditingUnit.Cell, true) || !ContentsPoolGrid.CommitEdit(DataGridEditingUnit.Row, true))
            {
                throw new ArgumentException("Complete the pool edit with whole-number quantities, orders and weights.");
            }
            if (!int.TryParse(MinimumContentsCount.Text, out int minimum) || !int.TryParse(MaximumContentsCount.Text, out int maximum)
                || !int.TryParse(ContentsSeed.Text, out int seed))
            {
                throw new ArgumentException("Count limits and seed must be whole numbers.");
            }
            collection.DestinationType = DestinationTypeSelector.SelectedItem as string ?? "Shelf";
            collection.Mode = (ModeType)ContentsModeSelector.SelectedItem;
            if (reroll && collection.Mode != ModeType.Random)
            {
                throw new ArgumentException("Choose Random mode to reroll contents.");
            }
            collection.MinimumCount = minimum;
            collection.MaximumCount = maximum;
            collection.Seed = reroll ? Random.Shared.Next() : seed;
            collection.AllowDuplicates = AllowDuplicateContents.IsChecked == true;
            apply(collection);
            ContentsSeed.Text = collection.Seed.ToString();
            ContentsStatus.Text = $"Saved {collection.GeneratedSceneItemIds.Count} generated items. Seed {collection.Seed}. Use Save Layout after moving items.";
            return true;
        }
        catch (Exception exception)
        {
            ContentsStatus.Text = exception.Message;
            return false;
        }
    }

    private void Preview_Click(object sender, RoutedEventArgs e)
    {
        ApplyContents(false);
    }

    private void Reroll_Click(object sender, RoutedEventArgs e)
    {
        ApplyContents(true);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (ApplyContents(false))
        {
            Close();
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
