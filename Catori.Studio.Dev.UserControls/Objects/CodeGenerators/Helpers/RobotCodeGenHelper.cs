using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators.Helpers
{
    public class RobotCodeGenHelper
    {
        public static IReadOnlyList<RobotLayoutTask> BuildRobotTasks(IEnumerable<SceneGeometryViewModel> geometryItems)
        {
            var items = geometryItems.ToList();
            var itemsById = items.Where(item => item.SceneGeometryId > 0).GroupBy(item => item.SceneGeometryId)
                .ToDictionary(group => group.Key, group => group.First());
            var tasks = new List<RobotLayoutTask>();
            foreach (var robot in items.Where(item => string.Equals(item.MajorItemType, "Robot", StringComparison.OrdinalIgnoreCase)))
            {
                SceneGeometryViewModel? Resolve(string role)
                {
                    var connection = robot.RobotConnections.FirstOrDefault(item => item.IsEnabled &&
                        (string.Equals(item.RelationshipType, role, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(item.Role, role, StringComparison.OrdinalIgnoreCase)));
                    return connection != null && itemsById.TryGetValue(connection.TargetLayoutItemId, out var path) ? path : null;
                }
                tasks.Add(new RobotLayoutTask(robot, Resolve("Pickup"), Resolve("Drop"), robot.RobotPoses.ToList()));
            }
            return tasks;
        }
    }
}
