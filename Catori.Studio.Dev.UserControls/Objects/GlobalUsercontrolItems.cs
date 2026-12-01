using Catori.Studio.Dev.UserControls.Objects;
using System.Text;
namespace ViewDesignerUserControls.Objects
{
    public class GlobalUsercontrolItems
    {
        public static ViewDesignerSettings AppSettings { get; set; } = new();
        internal static string ToCamelIdentifier(string value)
        {
            string identifier = ToIdentifier(value);
            return identifier.Length == 0
                ? "product"
                : char.ToLowerInvariant(identifier[0]) + identifier[1..];
        }
        public static string ToIdentifier(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "LayoutItem";
            var builder = new StringBuilder();
            foreach (char character in value)
                builder.Append(char.IsLetterOrDigit(character) || character == '_' ? character : '_');
            if (char.IsDigit(builder[0])) builder.Insert(0, '_');
            return builder.ToString();
        }
        internal static string ToSafeCSharpFilename(string value)
        {
             if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"");
        }
    
        internal static string ToStringLiteral(string? value)
        {
            string escaped = (value ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n");
            return $"\"{escaped}\"";
        }
       

      
    }

}
