using Catori.Studio.Dev.Data.Data;
using System.Windows;

namespace ViewDesignerUserControls.Views;

public partial class RobotConnectionsView : Window
{
    private readonly ViewRelationshipService _service;
    private readonly long _robotLayoutItemId;
    public RobotConnectionsView(long locationId,long robotLayoutItemId,string robotName)
    {
        InitializeComponent();
        _service=new ViewRelationshipService();
        _robotLayoutItemId=robotLayoutItemId;
        RobotNameText.Text=$"Robot: {robotName}";
        var paths=_service.GetPathTargets(locationId,robotLayoutItemId);
        PickupPathComboBox.ItemsSource=paths;
        DropPathComboBox.ItemsSource=paths;
        var parts=new ProductBomDesignerService().GetParts();
        parts.Insert(0,new BomPart { PartId=0,PartName="Same as picked-up part" });
        OutputPartComboBox.ItemsSource=parts;
        var assignment=_service.GetRobotPathAssignment(locationId,robotLayoutItemId);
        PickupPathComboBox.SelectedValue=assignment.PickupPathItemId;
        DropPathComboBox.SelectedValue=assignment.DropPathItemId;
        ReleasePartCheckBox.IsChecked=assignment.ReleasePartAtDrop;
        OutputPartComboBox.SelectedValue=assignment.OutputPartId??0;
        UpdateOutputPartState();
    }
    private void Save_Click(object sender,RoutedEventArgs e)
    {
        try
        {
            _service.SaveRobotPathAssignment(new RobotPathAssignment
            {
                RobotLayoutItemId=_robotLayoutItemId,
                PickupPathItemId=PickupPathComboBox.SelectedValue as long?,
                DropPathItemId=DropPathComboBox.SelectedValue as long?,
                OutputPartId=OutputPartComboBox.SelectedValue is int partId&&partId>0?partId:null,
                ReleasePartAtDrop=ReleasePartCheckBox.IsChecked==true
            });
            DialogResult=true;
        }
        catch(Exception exception)
        {
            StudioMessageBox.Show(this,exception.Message,"Robot Connections",
                MessageBoxButton.OK,MessageBoxImage.Warning);
        }
    }
    private void ReleasePart_Changed(object sender,RoutedEventArgs e)=>UpdateOutputPartState();
    private void UpdateOutputPartState()
    {
        if(OutputPartComboBox!=null)OutputPartComboBox.IsEnabled=ReleasePartCheckBox?.IsChecked==true;
    }
}
