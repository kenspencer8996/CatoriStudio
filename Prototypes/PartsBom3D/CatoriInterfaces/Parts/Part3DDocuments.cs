using System.Text.Json;
namespace CatoriInterfaces.Parts;
public static class Part3DDocuments
{
    public static Part3DProgram Read(string json)
    {
        var program = JsonSerializer.Deserialize(json, Part3DJsonContext.Default.Part3DProgram)
            ?? throw new ArgumentException("A part program is required.");
        Validate(program);
        return program;
    }
    public static string Write(Part3DProgram program)
    {
        Validate(program);
        return JsonSerializer.Serialize(program, Part3DJsonContext.Default.Part3DProgram);
    }
    public static void Validate(Part3DProgram program)
    {
        if (program.Version != 1 || program.Recipes is null || program.Assignments is null || program.Stock is null)
        {
            throw new ArgumentException("Unsupported or incomplete 3D part program.");
        }
        var recipes = program.Recipes.ToDictionary(recipe => recipe.PartKey);
        foreach (var recipe in program.Recipes)
        {
            if (recipe.PartKey == Guid.Empty || string.IsNullOrWhiteSpace(recipe.Name) || string.IsNullOrWhiteSpace(recipe.Unit) || recipe.CostPerUnit < 0)
            {
                throw new ArgumentException("Parts require stable keys, names, units and non-negative costs.");
            }
            if (recipe.Visual is { } visual && (string.IsNullOrWhiteSpace(visual.ModelPath) || new[] { visual.LengthFeet, visual.WidthFeet, visual.HeightFeet }.Any(size => !double.IsFinite(size) || size <= 0)))
            {
                throw new ArgumentException("3D assets require a model and positive dimensions in feet.");
            }
            if (recipe.Requirements is null || recipe.Placements is null || recipe.Requirements.Select(item => item.PartKey).Distinct().Count() != recipe.Requirements.Count)
            {
                throw new ArgumentException("Part requirements must be unique.");
            }
            foreach (var requirement in recipe.Requirements)
            {
                if (!recipes.TryGetValue(requirement.PartKey, out var child) || requirement.Quantity <= 0 || requirement.ScrapFactor < 0 || requirement.ScrapFactor > 1
                    || !child.IsMeasured && (requirement.Quantity != decimal.Truncate(requirement.Quantity)))
                {
                    throw new ArgumentException("Discrete requirements use whole quantities; measured requirements allow fractions. Scrap factors range from zero to one.");
                }
            }
            if (recipe.Placements.Select(item => item.OccurrenceId).Distinct().Count() != recipe.Placements.Count)
            {
                throw new ArgumentException("Assembly occurrences require unique identities.");
            }
            foreach (var placement in recipe.Placements)
            {
                if (placement.OccurrenceId == Guid.Empty || !recipes.TryGetValue(placement.ChildPartKey, out var child) || child.IsMeasured
                    || !recipe.Requirements.Any(item => item.PartKey == placement.ChildPartKey)
                    || new[] { placement.X, placement.Y, placement.Z, placement.RotationX, placement.RotationY, placement.RotationZ }.Any(value => !double.IsFinite(value)))
                {
                    throw new ArgumentException("Assembly placements require discrete BOM children and finite local transforms.");
                }
            }
            foreach (var group in recipe.Placements.GroupBy(item => item.ChildPartKey))
            {
                if (group.Count() > recipe.Requirements.Single(item => item.PartKey == group.Key).Quantity)
                {
                    throw new ArgumentException("Assembly placements cannot exceed the BOM quantity.");
                }
            }

        }
        foreach (var recipe in program.Recipes)
        {
            Visit(recipe.PartKey, recipes, new HashSet<Guid>(), new HashSet<Guid>());
        }
        if (program.Stock.Select(item => (item.ControlInstanceId, item.PartKey)).Distinct().Count() != program.Stock.Count)
        {
            throw new ArgumentException("Material balances must be unique per control and part.");
        }
        if (program.Assignments.Select(item => item.ControlInstanceId).Distinct().Count() != program.Assignments.Count)
        {
            throw new ArgumentException("Each control has one independent production assignment.");
        }
        foreach (var assignment in program.Assignments)
        {
            if (assignment.ControlInstanceId == Guid.Empty || assignment.Capacity < 0 || assignment.Capacity != decimal.Truncate(assignment.Capacity)
                || assignment.OutputPartKey != Guid.Empty && !recipes.ContainsKey(assignment.OutputPartKey)
                || assignment.ProcessOnSequenceCompleted && (assignment.SequenceId == Guid.Empty || assignment.OutputPartKey == Guid.Empty)
                || new[] { assignment.OutputX, assignment.OutputY, assignment.OutputZ }.Any(value => !double.IsFinite(value)))
            {
                throw new ArgumentException("Invalid production assignment, capacity or output transform.");
            }
        }
        if (program.Stock.Any(item => item.Quantity < 0 || !recipes.TryGetValue(item.PartKey, out var part) || !part.IsMeasured || !program.Assignments.Any(assignment => assignment.ControlInstanceId == item.ControlInstanceId)))
        {
            throw new ArgumentException("Material balances require a measured part, assigned control and non-negative quantity.");
        }
    }
    private static void Visit(Guid key, IReadOnlyDictionary<Guid, Part3DRecipe> recipes, HashSet<Guid> visiting, HashSet<Guid> visited)
    {
        if (visited.Contains(key))
        {
            return;
        }
        if (!visiting.Add(key))
        {
            throw new ArgumentException("A BOM cannot contain an indirect cycle.");
        }
        foreach (var requirement in recipes[key].Requirements)
        {
            Visit(requirement.PartKey, recipes, visiting, visited);
        }
        visiting.Remove(key);
        visited.Add(key);
    }
}
