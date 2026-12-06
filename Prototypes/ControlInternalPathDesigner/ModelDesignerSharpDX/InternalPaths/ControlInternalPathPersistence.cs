using System.IO;
using System.Text.Json;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathPersistence
{
    public static string Write(ControlInternalPathDefinition definition)
    {
        Validate(definition);
        return JsonSerializer.Serialize(definition, ControlInternalPathJsonContext.Default.ControlInternalPathDefinition);
    }
    public static ControlInternalPathDefinition Read(string json)
    {
        var definition = JsonSerializer.Deserialize(json, ControlInternalPathJsonContext.Default.ControlInternalPathDefinition)
            ?? throw new ArgumentException("The file does not contain an internal path definition.");
        Validate(definition);
        return definition;
    }
    public static void Save(string filename, ControlInternalPathDefinition definition)
    {
        string json = Write(definition);
        string full = Path.GetFullPath(filename);
        string temporary = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, json);
            File.Move(temporary, full, true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }
    public static ControlInternalPathDefinition Open(string filename)
    {
        return Read(File.ReadAllText(filename));
    }
    public static void Validate(ControlInternalPathDefinition definition)
    {
        if (definition.Version != 1 || definition.DefinitionId == Guid.Empty || string.IsNullOrWhiteSpace(definition.Name)
            || definition.Control is null || string.IsNullOrWhiteSpace(definition.Control.ModelPath)
            || definition.Paths is null || definition.Sequences is null)
        {
            throw new ArgumentException("Unsupported or incomplete internal path definition.");
        }
        if (new[] { definition.ReferenceScaleX, definition.ReferenceScaleY, definition.ReferenceScaleZ }.Any(value => !double.IsFinite(value) || value <= 0))
        {
            throw new ArgumentException("Reference scales must be finite and greater than zero.");
        }
        if (definition.Paths.Any(path => path is null || path.PathId == Guid.Empty || string.IsNullOrWhiteSpace(path.Name) || path.Points is null || path.Keyframes is null)
            || definition.Paths.Select(path => path.PathId).Distinct().Count() != definition.Paths.Count
            || definition.Sequences.Any(sequence => sequence is null || sequence.SequenceId == Guid.Empty || sequence.Steps is null || sequence.Events is null)
            || definition.Sequences.Select(sequence => sequence.SequenceId).Distinct().Count() != definition.Sequences.Count)
        {
            throw new ArgumentException("Paths and sequences must have unique nonempty identifiers and valid collections.");
        }
        foreach (var path in definition.Paths)
        {
            if (!double.IsFinite(path.Seconds) || path.Seconds <= 0 || path.Seconds > 86400)
            {
                throw new ArgumentException("Path preview duration must be positive and at most 86,400 seconds.");
            }
            foreach (var frame in path.Keyframes)
            {
                _ = CatoriInterfaces.KeyframeCommands.Read(frame.Json);
            }
            if (path.Points.Any(point => point is null || !double.IsFinite(point.X) || !double.IsFinite(point.Y) || !double.IsFinite(point.Z)))
            {
                throw new ArgumentException("Path coordinates must be finite.");
            }
        }
        foreach (var sequence in definition.Sequences)
        {
            ControlInternalPathActions.Validate(sequence.Events, null);
            if (sequence.Steps.Any(step => step is null || step.StepId == Guid.Empty || step.Events is null || step.Keyframes is null)
                || sequence.Steps.Select(step => step.StepId).Distinct().Count() != sequence.Steps.Count)
            {
                throw new ArgumentException("Steps require unique identifiers and valid event/keyframe collections.");
            }
            if (sequence.Entrance is not null || sequence.Exit is not null)
            {
                ControlInternalPathConnections.Validate(definition, sequence);
            }
            foreach (var step in sequence.Steps)
            {
                ControlInternalPathActions.Validate(step.Events, step);
                foreach (var frame in step.Keyframes)
                {
                    _ = CatoriInterfaces.KeyframeCommands.Read(frame.Json);
                }
            }
        }
    }
}
