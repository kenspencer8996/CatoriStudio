using System.IO;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class PersonItemRuntimeCompatibility
{
    public static void Apply(string runtimeFolder)
    {
        string activity = Path.Combine(runtimeFolder, "Views", "Person", "PersonActivity.cs");
        if (!File.Exists(activity) || File.ReadAllText(activity).Contains("namespace CatoriUCLibrary.Views.Person;", StringComparison.Ordinal))
        {
            return;
        }
        // Older game libraries kept avatar enums/event arguments in the Views namespace.
        foreach (string relative in new[] { "Views/PersonItems/AvatarMoney.cs", "Views/Tickets/TicketKioskUC.xaml.cs", "Views/Tickets/TicketPurchaseRequestedEventArgs.cs" })
        {
            string path = Path.Combine(runtimeFolder, relative);
            string text = File.ReadAllText(path).Replace("using CatoriUCLibrary.Views.Person;", "")
                .Replace("CatoriUCLibrary.Views.Person.PersonActivity", "CatoriUCLibrary.Views.PersonActivity");
            File.WriteAllText(path, text);
        }
        string person = Path.Combine(runtimeFolder, "Views", "Person", "PersonUC.xaml.cs");
        string source = File.ReadAllText(person);
        if (!source.Contains("using CatoriUCLibrary.Views.Tickets;", StringComparison.Ordinal))
        {
            File.WriteAllText(person, "using CatoriUCLibrary.Views.Tickets;" + Environment.NewLine + source);
        }
    }
}
