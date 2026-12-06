using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace Catori.Studio.Dev.UserControls.Controllers.Helpers
{
    public class VisualHelper
    {
        public static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
            {
                var child = VisualTreeHelper.GetChild(parent, index);
                if (child is T match) yield return match;
                foreach (var descendant in FindVisualChildren<T>(child)) yield return descendant;
            }
        }
        /// <summary>
        /// Performs the controller operation 'Normalize Canvas Coordinate'.
        /// </summary>
        public static double NormalizeCanvasCoordinate(double value)
        {
            return double.IsNaN(value) ? 0 : value;
        }
    }
}
