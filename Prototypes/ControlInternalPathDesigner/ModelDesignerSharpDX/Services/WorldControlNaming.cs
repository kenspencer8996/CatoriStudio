using System.Text.RegularExpressions;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Services;
public static class WorldControlNaming
{
    public static void Rename(ModelWorldSharpDXUC world, WorldModelInstance model, string name)
    {
        ValidateName(world, model, name);
        string previous = model.Name;
        var paths = world.Paths.Items.Where(path => path.OwnerInstanceId == model.InstanceId && WorldControlPathNames.IsGenerated(path.Name, previous, path.AutoNameFromControl)).ToArray();
        var reserved = world.Paths.Items.Except(paths).Select(path => path.Name).ToList();
        var names = new List<string>();
        foreach (var path in paths)
        {
            string generated = WorldControlPathNames.Next(name, reserved);
            reserved.Add(generated);
            names.Add(generated);
        }
        // Prepare every persisted definition before changing the live scene.
        string associated = RenameDefinition(model.InternalPathDefinitionJson, previous, name);
        var updates = new List<Action>();
        foreach (var path in world.Paths.Items)
        {
            if (path.InternalTraversal is { } link && link.ControlInstanceId == model.InstanceId)
            {
                string json = RenameDefinition(link.DefinitionJson, previous, name);
                updates.Add(() => link.DefinitionJson = json);
            }
            foreach (var connection in new[] { path.StartConnection, path.EndConnection }.OfType<WorldPathControlConnection>().Where(connection => connection.ControlInstanceId == model.InstanceId))
            {
                string json = RenameDefinition(connection.DefinitionJson, previous, name);
                updates.Add(() => connection.DefinitionJson = json);
            }
        }
        world.Playback.Stop();
        model.Name = name;
        for (int index = 0; index < paths.Length; index++)
        {
            paths[index].Name = names[index];
            paths[index].AutoNameFromControl = true;
        }
        model.InternalPathDefinitionJson = associated;
        foreach (var update in updates)
        {
            update();
        }
    }
    public static void ValidateName(ModelWorldSharpDXUC world, WorldModelInstance model, string name)
    {
        if (!world.Models.Items.Contains(model))
        {
            throw new ArgumentException("Select a control in this world.");
        }
        if (!Regex.IsMatch(name, @"^[\p{L}_][\p{L}\p{Nd}_]*$"))
        {
            throw new ArgumentException("Start the name with a letter or underscore, then use letters, digits or underscores.");
        }
        if (world.Models.Items.Any(other => other.InstanceId != model.InstanceId && string.Equals(other.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("Another control already has that name.");
        }
    }
    private static string RenameDefinition(string json, string previous, string name)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return json;
        }
        var definition = ControlInternalPathPersistence.Read(json);
        var generated = definition.Paths.Where(path => WorldControlPathNames.IsGenerated(path.Name, previous, path.AutoNameFromControl)).ToArray();
        var names = definition.Paths.Except(generated).Select(path => path.Name).ToList();
        foreach (var path in generated)
        {
            path.Name = WorldControlPathNames.Next(name, names);
            path.AutoNameFromControl = true;
            names.Add(path.Name);
        }
        if (definition.Name == previous + " internal paths")
        {
            definition.Name = name + " internal paths";
        }
        definition.Control.Name = name;
        return ControlInternalPathPersistence.Write(definition);
    }
}
