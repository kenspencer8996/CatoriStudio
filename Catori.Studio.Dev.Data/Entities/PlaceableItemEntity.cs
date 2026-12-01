using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Catori.Studio.Dev.Data.Entities
{
    public class PlaceableItemEntity: PlaceableItemBaseEntity
    {
        public string SceneImagePath { get; set; } = string.Empty;
      public string DestinationType { get; set; } = string.Empty; // Shelf, Table or Rack
        public int DestinationId { get; set; } // Identifies the particular shelf, table or rack
        public int Quantity { get; set; } = 1; // Number of instances to place
        public int PlacementOrder { get; set; } // Determines their arrangement
    }
}

