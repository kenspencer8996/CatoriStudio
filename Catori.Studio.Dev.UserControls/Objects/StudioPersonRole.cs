using CatoriUCLibrary.Objects;
using CatoriUCLibrary.Views;
using CatoriUCLibrary.Views.Person;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class StudioPersonRole
{
    public static void Apply(PersonUC person, ControlProperties? properties)
    {
        if (Enum.TryParse<PersonRole>(properties?.GetProperty("Role"), out var assignedRole))
        {
            person.AvatarSettings.PersonRole = assignedRole.ToString();
            person.Role = assignedRole;
        }
    }
}
