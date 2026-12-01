using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.Data.Entities
{
    public sealed class ScenePartAssignment
    {
        public long SceneGeometryId { get; set; }
        public int PartId { get; set; }
        public string PartName { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
    }
}
