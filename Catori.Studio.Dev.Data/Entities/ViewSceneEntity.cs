using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.Data.Entities
{
    public sealed class ViewSceneEntity
    {
        public bool IsActive { get; set; } = true;
        public long LayoutSceneId { get; set; }
        public long ViewId { get; set; }
        public int Ordinal { get; set; }
        public string SceneName { get; set; } = string.Empty;
        public string BackgroundImagePath { get; set; } = string.Empty;
        public string UserControlXamlPath { get; set; } = string.Empty;
        public string SceneModelPath { get; set; } = string.Empty;
        public string Scene3DJson { get; set; } = string.Empty;
        public bool SceneModelYUp { get; set; } = true;
        public bool AutoTransition { get; set; } = true;
    }
}
