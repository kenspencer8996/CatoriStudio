using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class ActionZoneActionController
{
    private readonly ActionZonePanelUC view;
    public ActionZoneActionController(ActionZonePanelUC view)
    {
        this.view = view;
    }
    public void Bind()
    {
        view.ZoneActionTargetSelector.ItemsSource = view.Editor?.World?.Models.Items;
        Select();
    }
    public void Select()
    {
        view.ZoneActionTargetSelector.SelectedValue = view.Editor?.Selected?.ActionTargetInstanceId ?? Guid.Empty;
        RefreshActions();
        view.ZoneActionJsonInput.Text = view.Editor?.Selected?.ActionJson ?? "";
    }
    public void RefreshActions()
    {
        var target = view.ZoneActionTargetSelector.SelectedItem as WorldModelInstance;
        view.ZoneActionSelector.ItemsSource = target is null ? Array.Empty<string>() : view.Editor!.World!.Models.GetControl(target.InstanceId).GetActions().ToArray();
    }
    public void ChooseAction()
    {
        if (view.ZoneActionSelector.SelectedItem is string action)
        {
            view.ZoneActionJsonInput.Text = action;
        }
    }
    public void Apply()
    {
        if (view.Editor?.Selected is not { } zone)
        {
            return;
        }
        var target = view.ZoneActionTargetSelector.SelectedItem as WorldModelInstance;
        string json = view.ZoneActionJsonInput.Text;
        if (!string.IsNullOrWhiteSpace(json))
        {
            if (target is null)
            {
                throw new ArgumentException("Choose an action target.");
            }
            CatoriInterfaces.KeyframeCommands.Validate(view.Editor.World!.Models.GetControl(target.InstanceId), CatoriInterfaces.KeyframeCommands.Read(json));
        }
        zone.ActionTargetInstanceId = target?.InstanceId ?? Guid.Empty;
        zone.ActionJson = json;
    }
    public void Execute()
    {
        Apply();
        if (view.Editor?.Selected is { } zone)
        {
            view.Editor.ExecuteAction(zone);
        }
    }
}
