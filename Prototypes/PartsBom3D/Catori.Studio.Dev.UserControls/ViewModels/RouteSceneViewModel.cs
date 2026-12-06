using Catori.Studio.Dev.Data.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.UserControls.ViewModels
{
    public class RouteSceneViewModel
    {
        public RouteSceneViewModel(RouteSceneEntity entity = null)
        {
            if (entity == null)
                return;
            RouteSceneId = entity.RouteSceneId;
            RouteId = entity.RouteId;
            LayoutSceneId = entity.LayoutSceneId;
            Sequence = entity.Sequence;
        }
        public long RouteSceneId { get; set; }
        public long RouteId { get; set; }
        public long LayoutSceneId { get; set; }
        public long Sequence { get; set; }
    }
}
