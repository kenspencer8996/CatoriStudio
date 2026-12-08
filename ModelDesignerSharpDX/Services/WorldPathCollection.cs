using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public sealed class WorldPathCollection : IDisposable
{
    public ObservableCollection<WorldPathDefinition> Items { get; } = new();
    public event Action? Changed;
    private readonly HashSet<INotifyPropertyChanged> watched = new();
    private readonly HashSet<INotifyCollectionChanged> collections = new();
    public WorldPathCollection()
    {
        Items.CollectionChanged += CollectionChanged;
    }
    public void Load(IEnumerable<WorldPathDefinition> paths)
    {
        var entries = paths.ToList();
        WorldPathSerialization.Validate(entries);
        Items.CollectionChanged -= CollectionChanged;
        Items.Clear();
        foreach (var path in entries)
        {
            Items.Add(path);
        }
        Items.CollectionChanged += CollectionChanged;
        Rewire();
    }
    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Rewire();
        Changed?.Invoke();
    }
    private void PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is WorldPathKeyframe && e.PropertyName == nameof(WorldPathKeyframe.AvailableActions)) return;
        Changed?.Invoke();
    }
    private void Rewire()
    {
        Unwire();
        foreach (var path in Items)
        {
            Watch(path);
            WatchCollection(path.Points);
            WatchCollection(path.Keyframes);
            foreach (var point in path.Points)
            {
                Watch(point);
            }
            foreach (var frame in path.Keyframes)
            {
                Watch(frame);
            }
        }
    }
    private void Watch(INotifyPropertyChanged item)
    {
        if (watched.Add(item))
        {
            item.PropertyChanged += PropertyChanged;
        }
    }
    private void WatchCollection(INotifyCollectionChanged item)
    {
        if (collections.Add(item))
        {
            item.CollectionChanged += CollectionChanged;
        }
    }
    private void Unwire()
    {
        foreach (var item in watched)
        {
            item.PropertyChanged -= PropertyChanged;
        }
        foreach (var item in collections)
        {
            item.CollectionChanged -= CollectionChanged;
        }
        watched.Clear();
        collections.Clear();
    }
    public void Dispose()
    {
        Items.CollectionChanged -= CollectionChanged;
        Unwire();
    }
}
