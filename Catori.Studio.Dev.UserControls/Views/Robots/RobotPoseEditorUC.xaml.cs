using CatoriUCLibrary.Views;
using CatoriUCLibrary;
using CatoriUCLibrary.Views.RobotArm;
using Catori.Studio.Dev.UserControls.Objects;
using ViewDesignerTool.Objects.Data;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Catori.Studio.Dev.UserControls.Views
{
    public partial class RobotPoseEditorUC : UserControl
    {
        private RoboticArmUC? _robotArm;

        public RobotPoseEditorUC()
        {
            InitializeComponent();
            DataContext = this;
        }

        public ObservableCollection<RobotPoseEntity> Poses { get; } = new();
        public RobotPoseEntity? SelectedPose { get; set; }
        public string StatusMessage { get; private set; } = string.Empty;
        public event EventHandler? SaveRequested;

        public void AttachRobot(RoboticArmUC robotArm)
        {
            _robotArm = robotArm;
            RobotPositionLeftTextBox.Text = Canvas.GetLeft(robotArm).ToString("0.##");
            RobotPositionTopTextBox.Text = Canvas.GetTop(robotArm).ToString("0.##");
            UpdateInteractionModeDisplay();
        }

        public void RefreshInteractionModeDisplay()
        {
            UpdateInteractionModeDisplay();
        }

        private void InteractionModeButton_Click(object sender, RoutedEventArgs e)
        {
            if (_robotArm == null)
            {
                SetStatus("Select a robot first.");
                return;
            }

            _robotArm.IsDragEnabled = !_robotArm.IsDragEnabled;
            UpdateInteractionModeDisplay();
            SetStatus(_robotArm.IsDragEnabled
                ? "Move mode: drag the robot on the layout."
                : "Design mode: drag an arm segment to change its angle.");
        }

        private void UpdateInteractionModeDisplay()
        {
            bool moveMode = _robotArm?.IsDragEnabled == true;
            InteractionModeButton.Content = moveMode ? "Design Arm" : "Move Robot";
            InteractionModeText.Text = moveMode ? "Move mode" : "Design mode";
        }

        private void ArmSelectorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_robotArm == null || ArmSelectorComboBox.SelectedItem is not ComboBoxItem item)
                return;
            if (Enum.TryParse(item.Content?.ToString(), true, out RobotColorEnum color))
                _robotArm.SetupRobot(color);
        }

        private void RobotPositionLeftTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_robotArm != null && double.TryParse(RobotPositionLeftTextBox.Text, out var value))
                Canvas.SetLeft(_robotArm, value);
        }

        private void RobotPositionTopTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_robotArm != null && double.TryParse(RobotPositionTopTextBox.Text, out var value))
                Canvas.SetTop(_robotArm, value);
        }

        private void AddPose_Click(object sender, RoutedEventArgs e)
        {
            if (_robotArm == null)
            {
                SetStatus("Select a robot before adding a pose.");
                return;
            }
            var pose = _robotArm.GetCurrentPose();
            Poses.Add(new RobotPoseEntity
            {
                RobotPoseId = Poses.Count + 1,
                PoseName = $"Pose {Poses.Count + 1}",
                Pose = JsonSerializer.Serialize(RobotPoseHelper.Normalize(pose))
            });
            SetStatus("Pose added.");
        }

        private void DeletePose_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedPose != null)
                Poses.Remove(SelectedPose);
            RenumberPoses();
        }

        private void MovePoseUp_Click(object sender, RoutedEventArgs e) => MoveSelectedPose(-1);
        private void MovePoseDown_Click(object sender, RoutedEventArgs e) => MoveSelectedPose(1);

        private void MoveSelectedPose(int offset)
        {
            if (SelectedPose == null)
                return;
            var oldIndex = Poses.IndexOf(SelectedPose);
            var newIndex = oldIndex + offset;
            if (newIndex < 0 || newIndex >= Poses.Count)
                return;
            Poses.Move(oldIndex, newIndex);
            RenumberPoses();
        }

        private async void StatusListbox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedPose != null)
                await ApplyPoseAsync(SelectedPose);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (Poses.Any(pose => string.IsNullOrWhiteSpace(pose.PoseName)))
            {
                SetStatus("Each pose needs a name.");
                return;
            }
            SaveRequested?.Invoke(this, EventArgs.Empty);
            SetStatus("Pose changes ready to save.");
        }

        private async void PlaySequence_Click(object sender, RoutedEventArgs e)
        {
            foreach (var pose in Poses)
                await ApplyPoseAsync(pose);
        }

        private async Task ApplyPoseAsync(RobotPoseEntity pose)
        {
            if (_robotArm == null)
                return;
            await _robotArm.MoveToPoseAsync(RobotPoseHelper.Deserialize(pose.Pose),
                RobotPoseHelper.MoveDurationMilliseconds);
        }

        private void RenumberPoses()
        {
            for (var index = 0; index < Poses.Count; index++)
                Poses[index].RobotPoseId = index + 1;
        }

        private void SetStatus(string message)
        {
            StatusMessage = message;
            StatusListbox.Items.Add(message);
        }
    }
}
