using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Controls;

namespace ViewDesignerUserControls;
    public class GloalDesigner
    {
        public static string GameAppPath { get; set; } = "C:\\Development\\Gaming\\CatoriApp2027\\CatoriApp.Game";
        public static DragManager GetDragmanager(Canvas canvas)
        {
            var manager = new DragManager(canvas);

            return manager;
        }
    }
