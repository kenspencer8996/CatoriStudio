using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.UserControls.Objects.Args
{
    internal class RobotAddedMessage
    {
        internal RobotAddedMessage(SceneGeometryViewModel viewModel,
            bool newItem)
        {
            ViewModel = viewModel;
            this.newItem = newItem;
        }   
        public bool newItem { get; set; }
        public SceneGeometryViewModel ViewModel { get; set; }
    }
}
