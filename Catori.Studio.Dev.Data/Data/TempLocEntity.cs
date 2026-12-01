using System;
using System.Collections.Generic;
using System.Text;

namespace ViewDesignerData.Data
{
    public class TempLocEntity
    {
        public string HorizontalPosition { get; set; } = string.Empty;
        public string VerticalPosition { get; set; } = string.Empty;
        public double X { get; set; }
        public double Y { get; set; }
        public long Index { get; set; } = 0;
    }
}
