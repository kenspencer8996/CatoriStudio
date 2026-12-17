using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace ModelDesignerSharpDX.Models;

public sealed class AttachmentPointCollection : ObservableCollection<AttachmentPointDefinition>
{
    internal WorldModelInstance? Owner { get; set; }
    public event Action? Changed;

    protected override void InsertItem(int index, AttachmentPointDefinition item)
    {
        CheckReentrancy();
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        Verify(item, -1);
        Watch(item);
        base.InsertItem(index, item);
    }

    protected override void SetItem(int index, AttachmentPointDefinition item)
    {
        CheckReentrancy();
        var previous = this[index];
        if (ReferenceEquals(previous, item))
        {
            return;
        }
        Verify(item, index);
        Unwatch(previous);
        Watch(item);
        base.SetItem(index, item);
    }

    protected override void RemoveItem(int index)
    {
        CheckReentrancy();
        Unwatch(this[index]);
        base.RemoveItem(index);
    }

    protected override void ClearItems()
    {
        CheckReentrancy();
        foreach (var point in this)
        {
            Unwatch(point);
        }
        base.ClearItems();
    }

    private void Verify(AttachmentPointDefinition item, int replacing)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Owner is not null || this.Where((_, index) => index != replacing).Any(point => point.Id == item.Id))
        {
            throw new ArgumentException("An attachment point must have a unique ID within its owner and cannot be shared by collections.");
        }
    }

    private void Watch(AttachmentPointDefinition point)
    {
        point.Owner = this;
        point.PropertyChanged += PointChanged;
    }

    private void Unwatch(AttachmentPointDefinition point)
    {
        point.PropertyChanged -= PointChanged;
        point.Owner = null;
    }

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnCollectionChanged(e);
        Changed?.Invoke();
    }

    private void PointChanged(object? sender, PropertyChangedEventArgs e)
    {
        Changed?.Invoke();
    }
}
