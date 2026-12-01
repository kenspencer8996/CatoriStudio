using ViewDesignerTool.Objects.Data;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators
{
    public class CodeGeneratorMain
    {
        private ViewModel _location;
        private SceneGeometryRepository viewDesignerRepository = new SceneGeometryRepository();
        private readonly StudioDesignerSettings _designerSettings = StudioDesignerSettingsStore.Load();

        public CodeGeneratorMain(ViewModel location)
        {
            _location = location;
        }
        public void GenerateForView()
        {
            string catoriappmainpath = "C:\\Development\\Gaming\\CatoriApp2027\\CatoriApp2027.App";
            string catorigameappmainpath = "C:\\Development\\Gaming\\CatoriApp2027\\CatoriApp.Game";
            if (_location == null)
                throw new InvalidOperationException("The location has not been saved.");
            //ViewEntity studioView = locationService.Get(_locationId)
            //    ?? throw new InvalidOperationException($"Studio location {_locationId} was not found.");
            bool isStartImage = string.Equals(_location.ViewName, UIHelper.StartImageViewName,
                StringComparison.OrdinalIgnoreCase);

            //CodeGeneratorxaml.SavFiles(studioView);
            CodeGenerator.GenerateCodeForAllLayouts(
                      _location, _designerSettings, catoriappmainpath, catorigameappmainpath, false);
        }
      

    }
}
