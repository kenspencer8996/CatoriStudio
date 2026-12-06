using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ViewDesignerTool.Views;
public sealed class QuantityEditWindow : Window
{
    private readonly TextBox _value;
    public decimal Quantity { get; private set; }
    public QuantityEditWindow(decimal quantity)
    {
        Title="Edit Quantity"; Width=320;Height=155;WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;
        var panel=new StackPanel { Margin=new Thickness(16) }; panel.Children.Add(new TextBlock { Text="Quantity:" });
        _value=new TextBox { Text=quantity.ToString(CultureInfo.CurrentCulture),Margin=new Thickness(0,5,0,12) }; panel.Children.Add(_value);
        var save=new Button { Content="Save",Width=80,HorizontalAlignment=HorizontalAlignment.Right }; save.Click+=Save_Click; panel.Children.Add(save); Content=panel;
    }
    private void Save_Click(object sender,RoutedEventArgs e)
    { if(decimal.TryParse(_value.Text,out var value)&&value>0){Quantity=value;DialogResult=true;} else StudioMessageBox.Show("Enter a quantity greater than zero."); }
}
