using Catori.Studio.Dev.UserControls.Objects.Args;
using Catori.Studio.Dev.UserControls.Objects;
using CommunityToolkit.Mvvm.Messaging;
using ViewDesignerTool.Objects.Data;
using System.Windows;
using System.Text.Json;
using CatoriShared.Hotspots;
using ViewDesignerUserControls.Views.Shared;

namespace ViewDesignerUserControls.Views
{
    public partial class SceneGeometryEditView : Window
    {
        private readonly IReadOnlyCollection<SceneGeometryViewModel> _existingItems;
        private string _editedHotspotImagePath = string.Empty;
        private bool _loadingHotspotAction;
        public bool DeleteRequested { get; private set; }
        public static readonly DependencyProperty LayoutItemProperty =
            DependencyProperty.Register(
                nameof(sceneGeometryModel),
                typeof(SceneGeometryViewModel),
                typeof(SceneGeometryEditView),
                new PropertyMetadata(new SceneGeometryViewModel()));

        private readonly SceneGeometryRepository geometryRepository;

        public SceneGeometryEditView()
            : this(new SceneGeometryViewModel(), Array.Empty<SceneGeometryViewModel>())
        {
        }

        public SceneGeometryEditView(
            SceneGeometryViewModel sceneModel,
            IEnumerable<SceneGeometryViewModel>? existingItems = null,
            IEnumerable<Catori.Studio.Dev.Data.Entities.ViewSceneEntity>? targetScenes = null,
            SceneGeometryRepository? repository = null)
        {
            geometryRepository = repository ?? new SceneGeometryRepository();
            SceneItemSessionDefaults.Apply(sceneModel);
            sceneGeometryModel = sceneModel;
            _existingItems = (existingItems ?? Array.Empty<SceneGeometryViewModel>()).ToArray();
            InitializeComponent();
            MajorItemTypes = Enum.GetNames<MajorGeometryEnum>().ToList();
            MajorItemTypes.Add("ArrivalPoint");
            ItemTypes = Enum.GetNames<GeometryTypeEnum>().ToList();
            AddLegacyValue(MajorItemTypes,sceneGeometryModel.MajorItemType);
            AddLegacyValue(ItemTypes,sceneGeometryModel.ItemType);
            MajorItemTypeComboBox.ItemsSource = MajorItemTypes;
            ItemTypeComboBox.ItemsSource = ItemTypes;

            SetCurrentListsSelectedItems();
            HotspotSceneTargetComboBox.ItemsSource = (targetScenes
                ?? new ViewSceneRepository().GetForView(sceneModel.ViewId))
                .OrderBy(scene => scene.SceneName).ToList();
            HotspotViewTargetComboBox.ItemsSource = new ViewRepository().GetAll().OrderBy(view => view.ViewName).ToList();
            HotspotActionComboBox.ItemsSource = Enum.GetNames<HotspotActionType>().Append("ChangeView").ToArray();
            LoadHotspotAction();
            CarHeadingComboBox.ItemsSource = Enum.GetNames<CatoriUCLibrary.Views.CarHeading>();
            var carMetadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(sceneGeometryModel);
            bool isCar = carMetadata?.DefinitionPath == "builtin://SimpleCar";
            SimpleCarPropertiesPanel.Visibility = isCar ? Visibility.Visible : Visibility.Collapsed;
            CarHeadingComboBox.SelectedItem = carMetadata?.Heading ?? "Right";
            CarFollowPathDirectionCheckBox.IsChecked = carMetadata?.FollowPathDirection ?? true;
            bool isAirliner = sceneGeometryModel.ControlType == "Airplane3DUC"
                || carMetadata?.DefinitionPath == "builtin://Airplane3DUC";
            AirlinerLandingGearPropertiesPanel.Visibility = isAirliner ? Visibility.Visible : Visibility.Collapsed;
            AirlinerLandingGearPositionComboBox.SelectedValue = AirlinerScenePresentation.ParseSetting(
                sceneGeometryModel.ControlProperties?.GetProperty("InitialLandingGearRetracted"), false) ? "true" : "false";
            UpdateHotspotEditor();
            ValidateItemName();
        }

        public SceneGeometryViewModel sceneGeometryModel
        {
            get => (SceneGeometryViewModel)GetValue(LayoutItemProperty);
            set => SetValue(LayoutItemProperty, value);
        }
       
        public List<string> MajorItemTypes;
        public List<string> ItemTypes;
        private static void AddLegacyValue(List<string> values,string? value)
        {
            if(!string.IsNullOrWhiteSpace(value)
                &&!values.Contains(value,StringComparer.OrdinalIgnoreCase))values.Add(value);
        }
        private void OKButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateItemName(showMessage: true)) return;
            if (HotspotActionComboBox.SelectedItem?.ToString() == "ChangeView"
                && HotspotViewTargetComboBox.SelectedItem == null)
            {
                StudioMessageBox.Show(this, "Choose a target view before saving.", "Change View", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            SaveHotspotAction();
            var carMetadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(sceneGeometryModel);
            if (carMetadata?.DefinitionPath == "builtin://SimpleCar")
            {
                sceneGeometryModel.MetadataJson = JsonSerializer.Serialize(carMetadata with
                {
                    Heading = CarHeadingComboBox.SelectedItem?.ToString() ?? "Right",
                    FollowPathDirection = CarFollowPathDirectionCheckBox.IsChecked == true
                });
            }
            if (AirlinerLandingGearPropertiesPanel.Visibility == Visibility.Visible
                && sceneGeometryModel.ControlProperties is { } airlinerProperties)
            {
                airlinerProperties.Properties["InitialLandingGearRetracted"] =
                    AirlinerLandingGearPositionComboBox.SelectedValue as string ?? "false";
            }
            try
            {
                if (sceneGeometryModel.SceneGeometryId == 0)
                {
                    geometryRepository.InsertSceneGeometry(sceneGeometryModel);
                }
                else if (!geometryRepository.UpdateSceneGeometry(sceneGeometryModel))
                {
                    throw new InvalidOperationException("The geometry no longer exists.");
                }
            }
            catch (Exception exception)
            {
                StudioMessageBox.Show(this, exception.Message, "Save Scene Geometry",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            SceneItemSessionDefaults.Remember(sceneGeometryModel);
            this.DialogResult = true;
        }
        private void SetCurrentListsSelectedItems()
        {
            MajorItemTypeComboBox.SelectedItem = MajorItemTypes.FirstOrDefault(value =>
                string.Equals(value, sceneGeometryModel.MajorItemType, StringComparison.OrdinalIgnoreCase));
            ItemTypeComboBox.SelectedItem = ItemTypes.FirstOrDefault(value =>
                string.Equals(value, sceneGeometryModel.ItemType, StringComparison.OrdinalIgnoreCase));
        }
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult= false;
            this.Hide();
        }

        private void ItemNameTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
            => ValidateItemName();

        private bool ValidateItemName(bool showMessage = false)
        {
            if (OKButton == null || ItemNameValidationText == null) return true;

            string name = sceneGeometryModel.ItemName ?? string.Empty;
            string? message = null;
            if (string.IsNullOrWhiteSpace(name))
            {
                message = "Item name cannot be blank.";
            }
            else if (_existingItems.Any(item =>
                         !ReferenceEquals(item, sceneGeometryModel)
                         && (sceneGeometryModel.SceneGeometryId == 0
                             || item.SceneGeometryId != sceneGeometryModel.SceneGeometryId)
                         && string.Equals(item.ItemName, name,
                             StringComparison.OrdinalIgnoreCase)))
            {
                message = $"The name '{name}' is already used in this location.";
            }

            ItemNameValidationText.Text = message ?? string.Empty;
            ItemNameTextBox.ToolTip = message;
            OKButton.IsEnabled = message == null;
            if (showMessage && message != null)
                StudioMessageBox.Show(this, message, "Layout Item Name",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            return message == null;
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            string name = string.IsNullOrWhiteSpace(sceneGeometryModel.ItemName)
                ? "this layout item"
                : $"'{sceneGeometryModel.ItemName}'";
            var result = StudioMessageBox.Show(this,
                $"Delete {name}?\n\nIts path points, part assignment, and robot connections will also be removed.",
                "Delete Layout Item", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes)
                return;

            DeleteRequested = true;
            DialogResult = true;
        }

        private void MajorItemTypeComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (MajorItemTypeComboBox.SelectedItem is not string selected)
                return;
            sceneGeometryModel.MajorItemType = selected;
            if (string.Equals(selected, "ArrivalPoint", StringComparison.Ordinal))
            {
                SelectItemType("Rectangle");
                if (sceneGeometryModel.Width <= 0)
                {
                    sceneGeometryModel.Width = 120;
                }
                if (sceneGeometryModel.Height <= 0)
                {
                    sceneGeometryModel.Height = 160;
                }
            }
            if (string.Equals(sceneGeometryModel.MajorItemType, "Robot", StringComparison.OrdinalIgnoreCase))
            {
                SelectItemType("Robot");
            }
            else if (string.Equals(sceneGeometryModel.MajorItemType, "Conveyor", StringComparison.OrdinalIgnoreCase))
            {
                SelectItemType("Path");
            }
            else if(string.Equals(sceneGeometryModel.MajorItemType,"Hotspot",StringComparison.OrdinalIgnoreCase))
            {
                ItemTypeComboBox.ItemsSource=new[]{"Polygon","Rectangle"};
                if(sceneGeometryModel.ItemType is not ("Polygon" or "Rectangle"))SelectItemType("Polygon");
            }
            else ItemTypeComboBox.ItemsSource=ItemTypes;
            UpdateHotspotEditor();

        }

        private void UpdateHotspotEditor() => HotspotPanel.Visibility=
            string.Equals(sceneGeometryModel.MajorItemType,"Hotspot",StringComparison.OrdinalIgnoreCase)
                ?Visibility.Visible:Visibility.Collapsed;

        private void LoadHotspotAction()
        {
            _loadingHotspotAction=true;
            HotspotActionDefinition action=new();
            if(!string.IsNullOrWhiteSpace(sceneGeometryModel.MetadataJson))
                try{action=JsonSerializer.Deserialize<HotspotActionDefinition>(sceneGeometryModel.MetadataJson,new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??new();}catch(JsonException){}
            HotspotActionComboBox.SelectedItem = action.ActionType == HotspotActionType.OpenWindow
                && FindHotspotTargetView(action.Target) != null ? "ChangeView" : action.ActionType.ToString();
            HotspotTargetTextBox.Text=action.Target??string.Empty;
            _editedHotspotImagePath=action.ImagePath??string.Empty;
            HotspotImageTextBox.Text=_editedHotspotImagePath;
            HotspotTitleTextBox.Text=action.Title??string.Empty;HotspotMessageTextBox.Text=action.Message??action.ToolTip??string.Empty;
            _loadingHotspotAction=false;
            UpdateHotspotTargetControl();
        }

        private void SaveHotspotAction()
        {
            if(!string.Equals(sceneGeometryModel.MajorItemType,"Hotspot",StringComparison.OrdinalIgnoreCase))return;
            Enum.TryParse(HotspotActionComboBox.SelectedItem?.ToString(),out HotspotActionType type);
            if (HotspotActionComboBox.SelectedItem?.ToString() == "ChangeView")
            {
                type = HotspotActionType.OpenWindow;
            }
            sceneGeometryModel.MetadataJson=JsonSerializer.Serialize(new HotspotActionDefinition{ActionType=type,
                Target=HotspotTargetTextBox.Text.Trim(),ImagePath=_editedHotspotImagePath.Trim(),Title=HotspotTitleTextBox.Text.Trim(),
                Message=HotspotMessageTextBox.Text.Trim(),ToolTip=HotspotMessageTextBox.Text.Trim()});
        }

        private void BrowseHotspotImage_Click(object sender,RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog dialog=new(){Filter="Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*"};
            if(dialog.ShowDialog(this)==true)
            {
                _editedHotspotImagePath=dialog.FileName;
                HotspotImageTextBox.Text=dialog.FileName;
            }
        }
        private void HotspotImageTextBox_TextChanged(object sender,System.Windows.Controls.TextChangedEventArgs e)
        {
            if(!_loadingHotspotAction&&HotspotImageTextBox!=null)
                _editedHotspotImagePath=HotspotImageTextBox.Text;
        }
        private void EditMetadataJson_Click(object sender,RoutedEventArgs e)
        {
            if(!StudioJsonEditor.TryEdit(this,sceneGeometryModel.MetadataJson,out string edited,"Layout Item Metadata"))return;
            sceneGeometryModel.MetadataJson=edited;
            LoadHotspotAction();
        }
        private void SelectItemType(string itemTypeName)
        {
            for (int i = 0; i < ItemTypeComboBox.Items.Count; i++)
            {
                if (ItemTypeComboBox.Items[i] is string item
                    && string.Equals(item,itemTypeName,StringComparison.OrdinalIgnoreCase))
                {
                    ItemTypeComboBox.SelectedIndex=i;
                    sceneGeometryModel.ItemType=item;
                    return;
                }
            }
        }
        private void ItemTypeComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (ItemTypeComboBox.SelectedItem == null)
            {
                return;
            }
            sceneGeometryModel.ItemType = (string)ItemTypeComboBox.SelectedItem;
        }
    }
}


