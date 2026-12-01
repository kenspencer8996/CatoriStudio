
using System.IO;
using System.Text.RegularExpressions;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public class CodeGeneratorBase
{
    public static string TemplateFolder { get; set; } = @"C:\Development\CodeGenerationTemplates";
    public static string GameProjectFolder => ViewDesignerUserControls.GloalDesigner.GameAppPath;
    public static List<CodeTemplateEntity> templates = [];

    public static void LoadTemplatesFromFolder()
    {
        templates = Directory.GetFiles(TemplateFolder, "*Template.txt")
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Select(path => new CodeTemplateEntity
            {
                Name = Path.GetFileNameWithoutExtension(path),
                FilePath = path,
                TemplateContent = File.ReadAllText(path)
            }).ToList();
    }

    public static CodeTemplateEntity GetTemplateFor(string name)
    {
        CodeTemplateEntity foundTemplate = new();
        if (name.EndsWith("Template") == false)
        {
            name += "Template";
        }
        foreach (var template in templates)
        {
            if (string.Equals(template.Name, name, StringComparison.OrdinalIgnoreCase))
            { 
                foundTemplate = template;
                break;
            }
        }
        //var template = templates.SingleOrDefault(value => string.Equals(value.Name, name, StringComparison.OrdinalIgnoreCase))
        //    ?? throw new InvalidOperationException($"Required template '{name}' is missing in '{TemplateFolder}'.");
        //if (string.IsNullOrWhiteSpace(template.TemplateContent))
        //    throw new InvalidOperationException($"Required template '{template.FilePath}' is empty.");
        return foundTemplate;
    }

    public static string RenderTemplate(string name, params (string Key, string Value)[] values)
    {
        try
        {
            var replacements = values.ToDictionary(value => value.Key, value => value.Value, StringComparer.Ordinal);
            // A single pass prevents token-like user data from being substituted again.
            return Regex.Replace(GetTemplateFor(name + "Template").TemplateContent,
                @"\{\{([A-Za-z][A-Za-z0-9]*)\}\}", match =>
                    replacements.TryGetValue(match.Groups[1].Value, out string? value)
                        ? value
                        : throw new InvalidOperationException($"Template '{name}' requires '{match.Groups[1].Value}'."));
            }
        catch (Exception exception)
        {
            exception.Data["Template"] = Path.Combine(TemplateFolder, name + "Template.txt");
            throw;
        }
    }
}

