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

namespace ViewDesignerUserControls.Views;

public partial class RobotPosesView : Window
{
    private readonly RoboticArmUC _robot;
    public ObservableCollection<RobotPoseEntity> Poses { get; }

    public RobotPosesView(RoboticArmUC robot,SceneGeometryViewModel layoutItem)
    {
        InitializeComponent();
        _robot=robot;
        RobotNameText.Text=$"Robot: {layoutItem.ItemName}";
        Poses=new ObservableCollection<RobotPoseEntity>(layoutItem.RobotPoses.Select(Clone));
        DataContext=this;
        Renumber();
    }

    private static RobotPoseEntity Clone(RobotPoseEntity pose)=>new()
    {
        RobotPoseId=pose.RobotPoseId,
        SceneGeometryId=pose.SceneGeometryId,
        PoseName=pose.PoseName,
        Pose=pose.Pose
    };

    private void RemovePose_Click(object sender,RoutedEventArgs e)
    {
        if(sender is Button { Tag: RobotPoseEntity pose })Poses.Remove(pose);
        Renumber();
    }

    private void MoveUp_Click(object sender,RoutedEventArgs e)=>MoveSelected(-1);
    private void MoveDown_Click(object sender,RoutedEventArgs e)=>MoveSelected(1);

    private void MoveSelected(int offset)
    {
        if(PosesList.SelectedItem is not RobotPoseEntity pose)return;
        int oldIndex=Poses.IndexOf(pose),newIndex=oldIndex+offset;
        if(newIndex<0||newIndex>=Poses.Count)return;
        Poses.Move(oldIndex,newIndex);Renumber();PosesList.SelectedItem=pose;
    }

    private async void Preview_Click(object sender,RoutedEventArgs e)
    {
        if(PosesList.SelectedItem is RobotPoseEntity pose)await ApplyPoseAsync(pose);
    }

    private async void PlaySequence_Click(object sender,RoutedEventArgs e)
    {
        if(Poses.Count==0)
        {
            StudioMessageBox.Show(this,"This robot has no saved poses.","Play Robot Poses",
                MessageBoxButton.OK,MessageBoxImage.Warning);
            return;
        }
        if(Poses.Count==1)
            StudioMessageBox.Show(this,"This robot has only one saved pose. Playback will move to that pose and stop.",
                "Play Robot Poses",MessageBoxButton.OK,MessageBoxImage.Information);
        for(int index=0;index<Poses.Count;index++)
        {
            await ApplyPoseAsync(Poses[index]);
            if(index<Poses.Count-1)await Task.Delay(RobotPoseHelper.PauseDurationMilliseconds);
        }
    }

    private async Task ApplyPoseAsync(RobotPoseEntity pose)
    {
        await _robot.MoveToPoseAsync(RobotPoseHelper.Deserialize(pose.Pose),
            RobotPoseHelper.MoveDurationMilliseconds);
    }

    private void Renumber()
    {
        for(int index=0;index<Poses.Count;index++)Poses[index].RobotPoseId=index+1;
        PosesList?.Items.Refresh();
    }

    private void Save_Click(object sender,RoutedEventArgs e)
    {
        if (Poses.Any(pose => string.IsNullOrWhiteSpace(pose.PoseName)))
        {
            StudioMessageBox.Show(this, "Each pose needs a name.", "Save Robot Poses", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        Renumber();
        DialogResult = true;
    }
}
