using System.Globalization;
using System.Windows;
using Catori.Studio.Dev.UserControls.Objects;
using CatoriUCLibrary.Objects.Economy;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class MasterGameConfigurationWindow : Window
{
    private readonly MasterGameConfiguration configuration;
    public MasterGameConfigurationWindow()
    {
        InitializeComponent();
        configuration = MasterGameConfigurationStore.Load();
        DefaultBalanceBox.Text = configuration.DefaultBalance.ToString(CultureInfo.CurrentCulture);
        ConfigurationPathText.Text = MasterGameConfigurationStore.FilePath;
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!decimal.TryParse(DefaultBalanceBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal balance))
            {
                throw new ArgumentException("Enter a valid starting balance.");
            }
            configuration.DefaultBalance = balance;
            MasterGameConfigurationStore.Save(configuration);
            DialogResult = true;
        }
        catch (Exception exception)
        {
            ConfigurationErrorText.Text = exception.Message;
        }
    }
}
