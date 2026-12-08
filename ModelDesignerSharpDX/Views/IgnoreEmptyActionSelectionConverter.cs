using System.Globalization;
using System.Windows;
using System.Windows.Data;
namespace ModelDesignerSharpDX.Views;
public sealed class IgnoreEmptyActionSelectionConverter : IValueConverter
{
 public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>value;
 public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>value is string text && !string.IsNullOrWhiteSpace(text)?text:Binding.DoNothing;
}
