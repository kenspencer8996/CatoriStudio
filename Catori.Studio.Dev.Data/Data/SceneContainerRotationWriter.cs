using Microsoft.Data.Sqlite;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.Data.Data;

public static class SceneContainerRotationWriter
{
    public static void Apply(SqliteConnection connection, SqliteTransaction transaction, long containerId,
        SceneContainerLocation previous, SceneContainerLocation next)
    {
        double delta = next.RotationDegrees - previous.RotationDegrees;
        if (Math.Abs(delta % 360) < 0.0000001)
        {
            return;
        }
        double radians = delta * Math.PI / 180;
        double cosine = Math.Cos(radians);
        double sine = Math.Sin(radians);
        double cx = previous.Width / 2;
        double cy = previous.Height / 2;
        foreach (string table in new[] { "SceneGeometry", "SceneControl" })
        {
            string x = table == "SceneGeometry" ? "X" : "Left";
            string y = table == "SceneGeometry" ? "Y" : "Top";
            using var update = new SqliteCommand($"""
                UPDATE {table} SET
                    {x}=@Cx+(({x}+Width/2.0)-@Cx)*@Cos-(({y}+Height/2.0)-@Cy)*@Sin-Width/2.0,
                    {y}=@Cy+(({x}+Width/2.0)-@Cx)*@Sin+(({y}+Height/2.0)-@Cy)*@Cos-Height/2.0,
                    RotationDegrees=coalesce(RotationDegrees,0)+@Delta
                WHERE SceneContainerId=@Parent;
                """, connection, transaction);
            AddParameters(update, containerId, cx, cy, cosine, sine, delta);
            update.ExecuteNonQuery();
        }
        using var points = new SqliteCommand("""
            UPDATE ViewPoint SET
                X=@Cx+(X-@Cx)*@Cos-(Y-@Cy)*@Sin,
                Y=@Cy+(X-@Cx)*@Sin+(Y-@Cy)*@Cos,
                RotationDegrees=CASE WHEN RotationDegrees IS NULL THEN NULL ELSE RotationDegrees+@Delta END
            WHERE SceneGeometryId IN (SELECT SceneGeometryId FROM SceneGeometry WHERE SceneContainerId=@Parent);
            """, connection, transaction);
        AddParameters(points, containerId, cx, cy, cosine, sine, delta);
        points.ExecuteNonQuery();
    }

    private static void AddParameters(SqliteCommand command, long parent, double cx, double cy, double cosine, double sine, double delta)
    {
        command.Parameters.AddWithValue("@Parent", parent);
        command.Parameters.AddWithValue("@Cx", cx);
        command.Parameters.AddWithValue("@Cy", cy);
        command.Parameters.AddWithValue("@Cos", cosine);
        command.Parameters.AddWithValue("@Sin", sine);
        command.Parameters.AddWithValue("@Delta", delta);
    }
}
