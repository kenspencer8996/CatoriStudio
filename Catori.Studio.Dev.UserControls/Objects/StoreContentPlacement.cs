using System.Windows;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public sealed record StoreContentPlacement(PlaceableItemEntity Item, Rect Bounds, double RotationDegrees = 0);

