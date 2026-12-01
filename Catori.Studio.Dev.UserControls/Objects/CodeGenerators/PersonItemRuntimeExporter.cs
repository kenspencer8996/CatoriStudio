using System.IO;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class PersonItemRuntimeExporter
{
    private static readonly string[] Files =
    [
        "Objects/Economy/MasterGameConfiguration.cs",
        "Objects/Economy/EconomySave.cs",
        "Objects/Economy/MoneyTransaction.cs",
        "Objects/Economy/GameEconomy.cs",
        "Objects/Economy/EconomyKeyboardShortcuts.cs",
        "Views/Person/PersonUC.Money.cs",
        "Views/Person/PersonUC.xaml",
        "Views/Person/PersonUC.Keyframes.cs",
        "Views/Airplane/AirplaneUC.Trip.cs",
        "Views/Airplane/AirplaneUC.Parking.cs",
        "Views/PersonItems/AvatarMoney.cs",
        "Views/PersonItems/AvatarMoneyWindow.xaml",
        "Views/PersonItems/AvatarMoneyWindow.xaml.cs",
        "Views/PersonItems/AvatarMoneyWindowController.cs",
        "Views/PersonItems/ItemPurchase.cs",
        "Views/PersonItems/AvatarBalanceView.xaml",
        "Views/PersonItems/AvatarBalanceView.xaml.cs",
        "Views/Tickets/PurchasedTicketRegistry.cs",
        "Views/Tickets/TicketKioskProperties.cs",
        "Views/Tickets/TicketKioskUC.Properties.cs",
        "Views/Tickets/TicketKioskUC.xaml",
        "Views/Tickets/TicketKioskUC.xaml.cs",
        "Views/Tickets/TicketPurchasedMessage.cs",
        "Views/Tickets/TicketPurchaseRequestedEventArgs.cs",
        "Objects/PersonItems/ItemAction.cs",
        "Views/Person/PersonUC.Items.cs",
        "Views/Person/PersonUC.TicketPresentation.cs",
        "Views/PersonItems/PersonCarriedItems.xaml",
        "Views/PersonItems/PersonCarriedItems.xaml.cs",
        "Views/PersonItems/ItemSceneSurface.xaml",
        "Views/PersonItems/ItemSceneSurface.xaml.cs",
        "Views/PersonItems/SceneDroppedItem.cs",
        "Views/PersonItems/ItemUC.xaml",
        "Views/PersonItems/ItemUC.xaml.cs",
        "Views/PersonItems/ItemDragPreviewWindow.xaml",
        "Views/PersonItems/ItemDragPreviewWindow.xaml.cs",
        "Views/PersonItems/ItemCursorPoint.cs",
        "Views/PersonItems/ItemDropTarget.cs",
        "Views/PersonItems/ItemContainerUC.xaml",
        "Views/PersonItems/ItemContainerUC.xaml.cs",
        "Views/PersonItems/ItemContentsWindow.xaml",
        "Views/PersonItems/ItemContentsWindow.xaml.cs",
        "Objects/UserControlWithProperties.cs",
        "Objects/ControlProperties.cs",
        "Objects/PersonItems/PersonItem.cs",
        "Objects/PersonItems/ItemDisplaySizing.cs",
        "Objects/PersonItems/PersonItemDrag.cs",
        "Objects/PersonItems/PersonItemInventory.cs",
        "Views/PersonItems/PersonItemUC.xaml",
        "Views/PersonItems/PersonItemUC.xaml.cs",
        "Views/PersonItems/PersonItemContentsWindow.xaml",
        "Views/PersonItems/PersonItemContentsWindow.xaml.cs"
    ];

    public static void Ensure(string gameFolder, IEnumerable<string> sourceFolders)
    {
        string project = Directory.EnumerateFiles(gameFolder, "*.csproj").Single();
        var document = XDocument.Load(project);
        string reference = document.Descendants().Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => (string?)element.Attribute("Include") ?? "")
            .SingleOrDefault(include => string.Equals(Path.GetFileName(include), "CatoriUCLibrary.csproj", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("The generated game must reference CatoriUCLibrary to host placed products.");
        string destination = Path.GetDirectoryName(Path.GetFullPath(Path.Combine(gameFolder, reference)))!;
        var missing = Files.Where(file => !File.Exists(Path.Combine(destination, file))).ToList();

        string source = FindSource(sourceFolders, destination);
        // These placement runtime files are generated dependencies, so fixes must refresh existing copies too.
        var refresh = missing.Concat(Files.Where(file => !file.EndsWith("UserControlWithProperties.cs", StringComparison.Ordinal)
            && !file.EndsWith("ControlProperties.cs", StringComparison.Ordinal)
            && !Path.GetFileName(file).StartsWith("PersonItemUC", StringComparison.Ordinal)
            && !Path.GetFileName(file).StartsWith("PersonItemContentsWindow", StringComparison.Ordinal))).Distinct();
        foreach (string file in refresh)
        {
            string target = Path.Combine(destination, file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            if (file.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
            {
                XDocument.Load(Path.Combine(source, file)).Save(target);
            }
            else
            {
                File.Copy(Path.Combine(source, file), target, true);
            }
        }
        PersonItemRuntimeCompatibility.Apply(destination);
        PassengerTicketRuntimeExporter.Ensure(destination);
        AirplaneBoardingRuntimeExporter.Apply(destination);
        AirplaneParkingRuntimeExporter.Ensure(destination);
        string personView = Path.Combine(destination, "Views", "Person", "PersonUC.xaml");
        if (File.Exists(personView))
        {
            var personDocument = XDocument.Load(personView);
            XNamespace presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
            XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
            XNamespace views = "clr-namespace:CatoriUCLibrary.Views";
            var held = personDocument.Descendants().FirstOrDefault(element => (string?)element.Attribute(x + "Name") == "HeldPersonItemControl");
            if (held != null)
            {
                held.Name = views + "ItemUC";
            }
            else if (!personDocument.Descendants(views + "PersonCarriedItems").Any())
            {
                var grid = personDocument.Root?.Element(presentation + "Grid")
                    ?? throw new InvalidOperationException("The avatar view needs its root Grid to display carried items.");
                grid.Add(new XElement(views + "PersonCarriedItems",
                    new XAttribute(x + "Name", "RuntimeCarriedItems"),
                    new XAttribute("Width", "96"),
                    new XAttribute("HorizontalAlignment", "Right"),
                    new XAttribute("VerticalAlignment", "Center"),
                    new XAttribute("Panel.ZIndex", "1000")));
            }
            if (!personDocument.Descendants(views + "AvatarBalanceView").Any())
            {
                personDocument.Root!.Element(presentation + "Grid")!.Add(new XElement(views + "AvatarBalanceView",
                    new XAttribute(x + "Name", "AvatarMoneyBalance"),
                    new XAttribute("HorizontalAlignment", "Center"),
                    new XAttribute("VerticalAlignment", "Bottom"),
                    new XAttribute("Panel.ZIndex", "1001")));
            }
            personDocument.Save(personView);
        }
    }

    private static string FindSource(IEnumerable<string> folders, string destination)
    {
        foreach (string folder in folders.Where(folder => !string.IsNullOrWhiteSpace(folder)))
        {
            var directory = new DirectoryInfo(Path.GetFullPath(folder));
            for (int level = 0; directory != null && level < 7; level++, directory = directory.Parent)
            {
                if (!directory.Exists || directory.Parent == null)
                {
                    continue;
                }
                var candidates = new[] { directory.FullName, Path.Combine(directory.FullName, "CatoriUCLibrary") }
                    .Concat(Directory.EnumerateDirectories(directory.FullName).Select(child => Path.Combine(child, "CatoriUCLibrary")));
                foreach (string candidate in candidates)
                {
                    if (!string.Equals(Path.GetFullPath(candidate), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase)
                        && File.Exists(Path.Combine(candidate, "CatoriUCLibrary.csproj"))
                        && Files.All(file => File.Exists(Path.Combine(candidate, file))))
                    {
                        return candidate;
                    }
                }
            }
        }
        throw new InvalidOperationException("Cannot find the Studio PersonItemUC runtime sources required by placed products.");
    }
}



