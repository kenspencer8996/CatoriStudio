using CatoriUCLibrary.Views.FactoryControls;
using CatoriUCLibrary.Views.Person;
using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.UserControls.Objects
{
    public record LayoutComponentMetadata(
         long StudioLayoutComponentId,
        string ImagePath,
        string? ComponentKind = null,
        FactoryControlPanelMode PanelMode = FactoryControlPanelMode.Lever,
        string AnimationTargetName = "",
        string TargetPersonName = "PersonActive",
        double ActivationRadius = 65,
        PersonActivity StartActivity = PersonActivity.Idle,
        bool PersonIsDragEnabled = true,
        bool PersonArmEditingEnabled = true,
        string AvatarSettingsJson = "",
        PersonRole Role = PersonRole.Avatar,
        string DefinitionPath = "",
        long? TaxiPathLayoutItemId = null,
        bool IsFacingRight = false,
        string TicketDestination = "Beach",
        decimal TicketCost = 0m,
        CatoriUCLibrary.Objects.ControlProperties? ControlProperties = null,
        string Heading = "Right",
        bool FollowPathDirection = true);
    }

