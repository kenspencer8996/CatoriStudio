using CatoriUCLibrary.Views;
using Catori.Studio.Dev.Data.Data;
using CatoriUCLibrary.Views.Person;
using CatoriUCLibrary.Views.VisualParts;
using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.UserControls.Controllers.Helpers
{
    internal class PersonHelper
    {/// <summary>
     /// Returns person role.
     /// </summary>
        internal static PersonRole? GetPersonRole(object draggedItem)
        {
            if (draggedItem is AvatarModel avatar)
            {
                return Enum.TryParse(PersonAvatarSettings.FromJson(avatar.SettingsJson).PersonRole, true, out PersonRole role)
                    ? role
                    : PersonRole.Avatar;
            }
            if (draggedItem is StudioViewComponentModel component
                && string.Equals(component.ComponentKind, "Avatar", StringComparison.OrdinalIgnoreCase)
                && VisualObjectControlFactory.Create(component.ComponentKind, component.DefinitionPath) is PersonUC person)
            {
                return person.Role;
            }
            return null;
        }
    }
}
