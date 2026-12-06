using CatoriUCLibrary.Views;
using CatoriUCLibrary.Views.Airliner3D;
using Catori.Studio.Dev.Data.Data;
using CatoriUCLibrary.Views.Person;
using CatoriUCLibrary.Views.VisualParts;
using ViewDesignerUserControls.Views;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace Catori.Studio.Dev.UserControls.Controllers.Helpers
{
    internal class AirplaneUCHelper : ControllerHelperBase
    {
        internal AirplaneUCHelper(ViewDesignerView view)
        {
            _view = view;
        }
        /// <summary>
        /// Attempts to board a dragged avatar/component into an airplane under the pointer; returns whether boarding was handled.
        /// </summary>
        internal async Task<bool> TryBoardAirplaneAsync(PersonUC person, AirplaneUC airplane)
        {
            bool canBoard = person.Role == PersonRole.Pilot && !airplane.HasPilot
                || person.Role == PersonRole.Passenger && airplane.HasPilot && !airplane.HasPassenger;
            if (!canBoard)
            {
                return false;
            }
            if (!airplane.IsDoorOpen)
            {
                await airplane.SetDoorOpenAsync(true, TimeSpan.FromMilliseconds(300));
            }
            if (person.Role == PersonRole.Pilot && !airplane.HasPilot)
            {
                await airplane.SetPilotAsync(person);
            }
            else if (person.Role == PersonRole.Passenger && airplane.HasPilot && !airplane.HasPassenger)
            {
                await airplane.SetPassengerAsync(person);
            }
            else
            {
                return false;
            }
            _boardingHoverAirplane = null;
            FinishBoarding(person, airplane);
            return true;
        }
        /// <summary>
        /// Finalizes boarding after a person has been accepted by an airplane and updates the relevant designer state.
        /// </summary>
        internal void FinishBoarding(PersonUC person, AirplaneUC airplane)
        {
            person.Visibility = Visibility.Collapsed;
            if (airplane.Tag is SceneGeometryViewModel airplaneItem)
                _view.LayoutItemsComboBox.SelectedItem = airplaneItem;
        }
        /// <summary>
        /// Walks up the WPF tree from a hit-tested dependency object to find the containing AirplaneUC.
        /// </summary>
        internal static AirplaneUC? FindAirplane(DependencyObject? source)
        {
            DependencyObject? current = source;
            while (current != null)
            {
                if (current is AirplaneUC airplane) return airplane;
                current = current is Visual || current is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(current)
                    : LogicalTreeHelper.GetParent(current);
            }
            return null;
        }
        /// <summary>
        /// Attempts to board a dragged avatar/component into an airplane under the pointer; returns whether boarding was handled.
        /// </summary>
        internal async Task<bool> TryBoardAirplaneAsync(PersonUC person)
        {
            if (!person.IsVisible || person.ActualWidth <= 0 || person.ActualHeight <= 0) return false;
            Point center = person.TranslatePoint(new Point(person.ActualWidth / 2, person.ActualHeight / 2), _view.DesignCanvas);
            var airplane = FindAirplaneAt(center);
            if (airplane == null)
            {
                return TryBoardAirliner(person, FindAirlinerAt(center));
            }
            return await TryBoardAirplaneAsync(person, airplane);
        }
        /// <summary>
        /// Attempts to board a dragged avatar/component into an airplane under the pointer; returns whether boarding was handled.
        /// </summary>
        internal async Task<bool> TryBoardAirplaneAsync(StudioViewComponentModel component, Point position, DependencyObject? dropSource = null)
        {
            if (!string.Equals(component.ComponentKind, "Avatar", StringComparison.OrdinalIgnoreCase)) return false;
            var airplane = FindAirplane(dropSource) ?? FindAirplaneAt(position);
            if (VisualObjectControlFactory.Create(component.ComponentKind, component.DefinitionPath) is not PersonUC person) return false;
            if (airplane == null)
            {
                return TryBoardAirliner(person, FindAirlinerAt(position, dropSource));
            }
            return await TryBoardAirplaneAsync(person, airplane);
        }
        private bool TryBoardAirliner(PersonUC person, Airplane3DUC? airplane)
        {
            if (airplane is null || !airplane.TryBoardPerson(person))
            {
                return false;
            }
            if (airplane.Tag is SceneGeometryViewModel item)
            {
                _view.LayoutItemsComboBox.SelectedItem = item;
            }
            return true;
        }

        private Airplane3DUC? FindAirlinerAt(Point position, DependencyObject? source = null)
        {
            for (var current = source; current is not null;)
            {
                if (current is Airplane3DUC airliner)
                {
                    return airliner;
                }
                current = current is Visual || current is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current);
            }
            return _view.DesignCanvas.Children.OfType<Airplane3DUC>().Reverse().FirstOrDefault(candidate =>
                candidate.IsVisible && candidate.ActualWidth > 0 && candidate.ActualHeight > 0
                && candidate.TransformToAncestor(_view.DesignCanvas).TransformBounds(new Rect(0, 0, candidate.ActualWidth, candidate.ActualHeight)).Contains(position));
        }

        private AirplaneUC? _boardingHoverAirplane;

        /// <summary>
        /// Updates airplane boarding hover feedback while an avatar/component is dragged across the design canvas.
        /// </summary>
        internal async Task<bool?> UpdateAirplaneBoardingHoverAsync(
            object draggedItem,
            Point position,
            DependencyObject? dragSource = null)
        {
            AirplaneUC? airplane = FindAirplane(dragSource) ?? FindAirplaneAt(position);
            PersonRole? role = PersonHelper.GetPersonRole(draggedItem);
            if (_boardingHoverAirplane != null && !ReferenceEquals(_boardingHoverAirplane, airplane))
            {
                await CloseUnusedBoardingDoorAsync(_boardingHoverAirplane);
                _boardingHoverAirplane = null;
            }
            if (airplane == null)
            {
                var airliner = FindAirlinerAt(position, dragSource);
                return airliner is null ? null : role.HasValue && airliner.CanBoardPerson(role.Value);
            }
            if (role == null)
            {
                return false;
            }
            if (role == PersonRole.Pilot && !airplane.HasPilot)
            {
                _boardingHoverAirplane = airplane;
                if (!airplane.IsDoorOpen)
                {
                    await airplane.SetDoorOpenAsync(true, TimeSpan.FromMilliseconds(300));
                }
                return true;
            }
            return role == PersonRole.Passenger
                && airplane.HasPilot
                && !airplane.HasPassenger
                && airplane.IsDoorOpen;
        }
        /// <summary>
        /// Finds an airplane occupying the supplied canvas position.
        /// </summary>
        internal AirplaneUC? FindAirplaneAt(Point position) => _view.DesignCanvas.Children.OfType<AirplaneUC>()
            .Where(candidate => candidate.IsVisible && candidate.ActualWidth > 0 && candidate.ActualHeight > 0).Reverse().FirstOrDefault(candidate =>
            { var topLeft = candidate.TranslatePoint(new Point(), _view.DesignCanvas); return new Rect(topLeft, new System.Windows.Size(candidate.ActualWidth, candidate.ActualHeight)).Contains(position); });

        /// <summary>
        /// Clears any temporary airplane boarding-hover state.
        /// </summary>
        internal async Task CancelAirplaneBoardingHoverAsync()
        {
            AirplaneUC? airplane = _boardingHoverAirplane;
            _boardingHoverAirplane = null;
            if (airplane != null)
            {
                await CloseUnusedBoardingDoorAsync(airplane);
            }
        }

        /// <summary>
        /// Performs the controller operation 'Close Unused Boarding Door Async'.
        /// </summary>
        internal static async Task CloseUnusedBoardingDoorAsync(AirplaneUC airplane)
        {
            if (!airplane.HasPilot && airplane.IsDoorOpen)
            {
                await airplane.SetDoorOpenAsync(false, TimeSpan.FromMilliseconds(300));
            }
        }


        /// <summary>
        /// Attempts to board a dragged avatar/component into an airplane under the pointer; returns whether boarding was handled.
        /// </summary>
        internal async Task<bool> TryBoardAirplaneAsync(AvatarModel avatar, Point position, DependencyObject? dropSource = null)
        {
            var airplane = FindAirplane(dropSource) ?? FindAirplaneAt(position);
            var person = new PersonUC { AvatarSettingsJson = avatar.SettingsJson, IsDragEnabled = false };
            if (airplane == null)
            {
                return TryBoardAirliner(person, FindAirlinerAt(position, dropSource));
            }
            return await TryBoardAirplaneAsync(person, airplane);
        }
    }
}
