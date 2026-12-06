using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.ViewModels
{
    public class ViewSceneViewModel
    {
        public ViewSceneViewModel(ViewSceneEntity entity = null)
        {
            if (entity != null)
            {
                UserControlXamlPath = entity.UserControlXamlPath;
                SceneModelPath = entity.SceneModelPath;
                Scene3DJson = entity.Scene3DJson;
                SceneModelYUp = entity.SceneModelYUp;
                UseUserControl = !string.IsNullOrWhiteSpace(entity.UserControlXamlPath);
                AutoTransition = entity.AutoTransition;
                IsActive = entity.IsActive;
                LayoutSceneId = entity.LayoutSceneId;
                ViewId = entity.ViewId;
                Ordinal = entity.Ordinal;
                SceneName = entity.SceneName ?? string.Empty;
                BackgroundImagePath = entity.BackgroundImagePath ?? string.Empty;
            }
        }
        public ViewSceneEntity ToEntity()
        {
            ViewSceneEntity entity = new ViewSceneEntity
            {
                UserControlXamlPath = UseUserControl ? UserControlXamlPath : string.Empty,
                SceneModelPath = SceneModelPath,
                Scene3DJson = Scene3DJson,
                SceneModelYUp = SceneModelYUp,
                AutoTransition = AutoTransition,
                IsActive = IsActive,
                LayoutSceneId = LayoutSceneId,
                ViewId = ViewId,
                Ordinal = Ordinal,
                SceneName = SceneName ?? string.Empty,
                BackgroundImagePath = BackgroundImagePath ?? string.Empty
            };
            return entity;
        }
        public string UserControlXamlPath { get; set; } = string.Empty;
        public string SceneModelPath { get; set; } = string.Empty;
        public string Scene3DJson { get; set; } = string.Empty;
        public bool SceneModelYUp { get; set; } = true;
        public bool UseUserControl { get; set; }
        public bool AutoTransition { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public long LayoutSceneId { get; set; }
        public long ViewId { get; set; }
        public int Ordinal { get; set; }
        public string SceneName { get; set; } = string.Empty;
        public string BackgroundImagePath { get; set; } = string.Empty;

        public static ViewSceneViewModel FromEntity(Catori.Studio.Dev.Data.Entities.ViewSceneEntity entity)
        {
            if (entity == null) return new ViewSceneViewModel();
            return new ViewSceneViewModel
            {
                UserControlXamlPath = entity.UserControlXamlPath,
                SceneModelPath = entity.SceneModelPath,
                Scene3DJson = entity.Scene3DJson,
                SceneModelYUp = entity.SceneModelYUp,
                UseUserControl = !string.IsNullOrWhiteSpace(entity.UserControlXamlPath),
                AutoTransition = entity.AutoTransition,
                IsActive = entity.IsActive,
                LayoutSceneId = entity.LayoutSceneId,
                ViewId = entity.ViewId,
                Ordinal = entity.Ordinal,
                SceneName = entity.SceneName ?? string.Empty,
                BackgroundImagePath = entity.BackgroundImagePath ?? string.Empty
            };
        }

    }
}
