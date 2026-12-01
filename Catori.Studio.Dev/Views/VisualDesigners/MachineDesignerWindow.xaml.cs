using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Views.VisualDesigners;
using CatoriUCLibrary.Views.VisualParts;
using ViewDesignerTool.Objects.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace ViewDesignerTool.Views;

public partial class MachineDesignerWindow:Window
{
    private static readonly string[] AirplaneParts=
    [
        "Body","LeftWing","RightWing","LeftPropeller","RightPropeller","Door",
        "LandingGear","LandingGearLeft","LandingGearRight"
    ];

    private readonly StudioViewComponentService _service;
    private StudioViewComponentModel _machine=new() { ComponentKind="Airplane",InitialWidth=320,InitialHeight=180 };
    private bool _updating;
    private bool _dirty;

    public MachineDesignerWindow():this(new StudioViewComponentService()) { }

    internal MachineDesignerWindow(StudioViewComponentService service)
    {
        InitializeComponent();
        _service=service;
        AirplanePartsList.ItemsSource=AirplaneParts;
        Reload();
        if(MachinesComboBox.Items.Count>0)MachinesComboBox.SelectedIndex=0;
        else NewMachine();
    }

    private IReadOnlyList<StudioViewComponentModel> Airplanes()=>_service.GetAll()
        .Where(machine=>string.Equals(machine.ComponentKind,"Airplane",StringComparison.OrdinalIgnoreCase))
        .OrderBy(machine=>machine.Name,StringComparer.OrdinalIgnoreCase).ToList();

    private void Reload(long selectedId=0)
    {
        var machines=Airplanes();
        MachinesComboBox.ItemsSource=machines;
        if(selectedId>0)MachinesComboBox.SelectedItem=machines.FirstOrDefault(value=>value.StudioLayoutComponentId==selectedId);
    }

    private void NewClick(object sender,RoutedEventArgs e)=>NewMachine();

    private void NewMachine()
    {
        _updating=true;
        try
        {
            _machine=new StudioViewComponentModel
            {
                Name="New Airplane",ComponentKind="Airplane",InitialWidth=320,InitialHeight=180
            };
            MachinesComboBox.SelectedItem=null;
            MachineNameTextBox.Text=_machine.Name;
            DescriptionTextBox.Clear();
            ProjectPathText.Text="No visual-parts project selected.";
            AirplanePreview.Content=null;
            StatusText.Text="Create the airplane in Visual Part Designer, then save it here.";
        }
        finally {_updating=false;}
        _dirty=true;
    }

    private void MachineChanged(object sender,SelectionChangedEventArgs e)
    {
        if(_updating||MachinesComboBox.SelectedItem is not StudioViewComponentModel selected)return;
        _updating=true;
        try
        {
            _machine=Copy(selected);
            MachineNameTextBox.Text=_machine.Name;
            DescriptionTextBox.Text=_machine.Description;
            ProjectPathText.Text=string.IsNullOrWhiteSpace(_machine.DefinitionPath)
                ?"No visual-parts project selected.":_machine.DefinitionPath;
            RefreshPreview();
            StatusText.Text="";
            _dirty=false;
        }
        finally {_updating=false;}
    }

    private void EditorChanged(object sender,TextChangedEventArgs e)
    {
        if(!_updating)_dirty=true;
    }

    private void SaveClick(object sender,RoutedEventArgs e)=>SaveMachine(true);

    private bool SaveMachine(bool showConfirmation)
    {
        string name=MachineNameTextBox.Text;
        if(string.IsNullOrWhiteSpace(name))
        {
            StudioMessageBox.Show(this,"Machine name is required.",Title,MessageBoxButton.OK,MessageBoxImage.Information);
            return false;
        }
        if(string.IsNullOrWhiteSpace(_machine.DefinitionPath)||!File.Exists(_machine.DefinitionPath))
        {
            StudioMessageBox.Show(this,"Open Visual Part Designer and save the airplane project before saving the machine.",Title,MessageBoxButton.OK,MessageBoxImage.Information);
            return false;
        }
        try
        {
            RefreshProjectMetadata();
            _machine.Name=name;
            _machine.Description=DescriptionTextBox.Text.Trim();
            _machine.ComponentKind="Airplane";
            long id=_service.Save(_machine);
            Reload(id);
            _dirty=false;
            StatusText.Text=$"'{_machine.Name}' saved.";
            if(showConfirmation)StudioMessageBox.Show(this,"Airplane saved to Machine Designer and Layout Components.",Title);
            return true;
        }
        catch(Exception ex)
        {
            StudioMessageBox.Show(this,ex.Message,Title,MessageBoxButton.OK,MessageBoxImage.Error);
            return false;
        }
    }

    private void DeleteClick(object sender,RoutedEventArgs e)
    {
        if(_machine.StudioLayoutComponentId<=0)return;
        if(StudioMessageBox.Show(this,$"Delete airplane '{_machine.Name}'?",Title,MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
        _service.Delete(_machine.StudioLayoutComponentId);
        Reload();
        if(MachinesComboBox.Items.Count>0)MachinesComboBox.SelectedIndex=0;else NewMachine();
    }

    private void OpenVisualPartEditorClick(object sender,RoutedEventArgs e)
    {
        string initialProject=File.Exists(_machine.DefinitionPath)?_machine.DefinitionPath:string.Empty;
        var editor=new VisualPartEditorWindow(
            string.IsNullOrWhiteSpace(MachineNameTextBox.Text)?"New Airplane":MachineNameTextBox.Text.Trim(),
            folder=>Dispatcher.Invoke(()=>StatusText.Text=$"Airplane visual parts exported to {folder}"),
            AirplaneParts,
            visualObjectType:"Airplane",
            initialProjectPath:initialProject,
            projectPathChanged:path=>Dispatcher.Invoke(()=>
            {
                bool isNewMachine=_machine.StudioLayoutComponentId<=0;
                _machine.DefinitionPath=path;
                ProjectPathText.Text=path;
                RefreshProjectMetadata();
                RefreshPreview();
                _dirty=true;
                if(isNewMachine&&IsGenericMachineName(MachineNameTextBox.Text))
                {
                    AvatarProject project=AvatarProject.Load(path);
                    string projectName=IsGenericMachineName(project.Name)
                        ?ProjectNameFromPath(path):project.Name.Trim();
                    _updating=true;
                    MachineNameTextBox.Text=projectName;
                    _updating=false;
                }
                if(SaveMachine(false))
                    StatusText.Text=$"'{_machine.Name}' registered in Machine Designer.";
            })) {Owner=this};
        editor.Closed+=(_,_)=>
        {
            RefreshProjectMetadata();
            RefreshPreview();
        };
        editor.Show();
    }

    private void RefreshProjectMetadata()
    {
        if(string.IsNullOrWhiteSpace(_machine.DefinitionPath)||!File.Exists(_machine.DefinitionPath))return;
        AvatarProject project=AvatarProject.Load(_machine.DefinitionPath);
        if(!string.Equals(project.VisualObjectType,"Airplane",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The selected visual-parts project is not an airplane project.");
        string image=project.SourceImagePath;
        if(string.IsNullOrWhiteSpace(image)||!File.Exists(image))
            image=project.Parts.Values.Select(part=>part.CleanedImagePath).FirstOrDefault(File.Exists)??string.Empty;
        if(!string.IsNullOrWhiteSpace(image))_machine.ImagePath=image;
        ProjectPathText.Text=_machine.DefinitionPath;
    }

    private void RefreshPreview()
    {
        AirplanePreview.Content=File.Exists(_machine.DefinitionPath)
            ?VisualObjectControlFactory.Create("Airplane",_machine.DefinitionPath):null;
    }

    private static bool IsGenericMachineName(string? name)=>string.IsNullOrWhiteSpace(name)
        ||string.Equals(name,"New Airplane",StringComparison.OrdinalIgnoreCase)
        ||string.Equals(name,"New Visual Object",StringComparison.OrdinalIgnoreCase);

    private static string ProjectNameFromPath(string path)
    {
        string name=Path.GetFileNameWithoutExtension(path);
        const string suffix=".visualparts";
        return name.EndsWith(suffix,StringComparison.OrdinalIgnoreCase)
            ?name[..^suffix.Length]:name;
    }

    private static StudioViewComponentModel Copy(StudioViewComponentModel value)=>new()
    {
        StudioLayoutComponentId=value.StudioLayoutComponentId,Name=value.Name,Description=value.Description,
        ImagePath=value.ImagePath,InitialWidth=value.InitialWidth,InitialHeight=value.InitialHeight,
        ComponentKind=value.ComponentKind,DefinitionPath=value.DefinitionPath
    };
}
