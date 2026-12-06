using System.Text.RegularExpressions;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

/// <summary>Converts a display name only when emitting a source-code identifier.</summary>
public static class GeneratedIdentifier
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
        "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum",
        "event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto",
        "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace",
        "new", "null", "object", "operator", "out", "override", "params", "private", "protected", "public",
        "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string",
        "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked",
        "unsafe", "ushort", "using", "virtual", "void", "volatile", "while"
    };

    public static string FromName(string name)
    {
        string result = Regex.Replace(name, @"[^A-Za-z0-9_]", "_");
        if (string.IsNullOrEmpty(result))
        {
            result = "Generated";
        }
        if (char.IsDigit(result[0]) || Keywords.Contains(result))
        {
            result = "_" + result;
        }
        return result;
    }
}
