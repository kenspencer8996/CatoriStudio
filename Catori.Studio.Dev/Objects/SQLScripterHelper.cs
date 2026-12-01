using System.Globalization;
using System.Text;
using ViewDesignerUserControls.Models;
namespace ViewDesignerTool.Objects
{
    public class SQLScripterHelper
    {
       public async Task SaveSqlScriptAsync(
       string outputPath,
       string layoutName,
       string? backgroundImagePath,
       double canvasWidth,
       double canvasHeight,
       IEnumerable<DesignerLayoutElement> elements)
        {
            var sql = GenerateSqlScript(layoutName, backgroundImagePath, canvasWidth, canvasHeight, elements);
            await System.IO.File.WriteAllTextAsync(outputPath, sql);
        }

        public string GenerateSqlScript(
            string layoutName,
            string? backgroundImagePath,
            double canvasWidth,
            double canvasHeight,
            IEnumerable<DesignerLayoutElement> elements)
        {
            var elementList = elements.ToList();
            var script = new StringBuilder();


            script.AppendLine();
            script.AppendLine("INSERT INTO ImageLayouts (layout_name, background_image_path, canvas_width, canvas_height)");
            script.AppendLine($"VALUES ({SqlText(layoutName)}, {SqlNullableText(backgroundImagePath)}, {SqlNumber(canvasWidth)}, {SqlNumber(canvasHeight)});");
            script.AppendLine();
            script.AppendLine("CREATE TEMP TABLE IF NOT EXISTS _layout_designer_layout_id (image_layout_id INTEGER NOT NULL);");
            script.AppendLine("DELETE FROM _layout_designer_layout_id;");
            script.AppendLine("INSERT INTO _layout_designer_layout_id (image_layout_id) VALUES (last_insert_rowid());");
            script.AppendLine();
            script.AppendLine("CREATE TEMP TABLE IF NOT EXISTS _layout_designer_ids (element_key TEXT PRIMARY KEY, image_layout_element_id INTEGER NOT NULL);");
            script.AppendLine("DELETE FROM _layout_designer_ids;");
            script.AppendLine();
            foreach (var element in elementList)
            {
                var elementKey = element.DesignerId.ToString("N");
                var metadata = element is DesignerConveyorPath ? "{\"designer\":\"conveyor-path\"}" : null;

                script.AppendLine("INSERT INTO ImageLayoutElements");
                script.AppendLine("    (image_layout_id, element_key, element_name, element_type, x, y, rotation_degrees, z_index, metadata_json)");
                script.AppendLine("VALUES");
                script.AppendLine($"    ((SELECT image_layout_id FROM _layout_designer_layout_id), {SqlText(elementKey)}, {SqlText(element.Name)}, {SqlText(element.ElementType.ToString())}, {SqlNumber(element.X)}, {SqlNumber(element.Y)},  {SqlNumber(element.RotationDegrees)}, {element.ZIndex}, {SqlNullableText(metadata)});");
                script.AppendLine();
                script.AppendLine($"INSERT INTO _layout_designer_ids (element_key, image_layout_element_id) VALUES ({SqlText(elementKey)}, last_insert_rowid());");
                script.AppendLine();

                if (element is DesignerConveyorPath conveyor)
                {
                    for (var index = 0; index < conveyor.Points.Count; index++)
                    {
                        var point = conveyor.Points[index];
                        var role = index == 0 ? "Start" : "Path";

                        script.AppendLine("INSERT INTO ImageLayoutPoints (image_layout_element_id, point_index, point_role, x, y, segment_kind)");
                        script.AppendLine($"VALUES ((SELECT image_layout_element_id FROM _layout_designer_ids WHERE element_key = {SqlText(elementKey)}), {index}, {SqlText(role)}, {SqlNumber(point.X)}, {SqlNumber(point.Y)}, 'Line');");
                        script.AppendLine();
                    }
                }
            }

            //script.AppendLine("DROP TABLE _layout_designer_layout_id;");
            //script.AppendLine("DROP TABLE _layout_designer_ids;");

            return script.ToString();
        }

        private static string SqlNullableText(string? value)
            => string.IsNullOrWhiteSpace(value) ? "NULL" : SqlText(value);

        private static string SqlText(string value)
            => "'" + value.Replace("'", "''") + "'";

        private static string SqlNumber(double value)
            => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
