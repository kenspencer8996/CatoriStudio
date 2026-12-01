using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.Data.Entities
{
    public class PlaceableItemBaseEntity
    {
        public string ItemName { get; set; } = string.Empty;

        public string ItemType { get; set; } = string.Empty;

        public int Weight { get; set; } = 1;

        public string Description { get; set; } = string.Empty;

        public string Tags { get; set; } = string.Empty;

        public double ShelfWidth { get; set; }
        public double ShelfHeight { get; set; }
        public double PlacedWidth { get; set; }
        public double PlacedHeight { get; set; }
        public PlaceableItemSize PlacedSize
        {
            get => new(PlacedWidth, PlacedHeight);
            set
            {
                PlacedWidth = value.Width;
                PlacedHeight = value.Height;
            }
        }
        public string PlacedImagePath { get; set; } = string.Empty;
        public string PlacementTargetType { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public string ImagePath { get; set; } = string.Empty;
        // Original authoring image path, used only for Studio catalog duplicate detection.
        public string SourceImagePath { get; set; } = string.Empty;
        public int ItemDefinitionId { get; set; } // Identifies the sunscreen, dress, backpack, etc.

    }
}
