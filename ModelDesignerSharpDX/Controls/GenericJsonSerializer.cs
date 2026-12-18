using Newtonsoft.Json;

namespace ModelDesignerSharpDX.Controls
{
    public class GenericJsonSerializer
    {/// <summary>
     /// Serializes an object to a JSON string.
     /// </summary>
     /// <typeparam name="T">Type of the object.</typeparam>
     /// <param name="obj">The object to serialize.</param>
     /// <param name="indented">Whether to format the JSON with indentation.</param>
     /// <returns>JSON string or null if serialization fails.</returns>
        public static string? Serialize<T>(T obj, bool indented = false)
        {
            try
            {
                var formatting = indented ? Formatting.Indented : Formatting.None;
                return JsonConvert.SerializeObject(obj, formatting);
            }
            catch (JsonException ex)
            {
                Console.Error.WriteLine($"Serialization error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Deserializes a JSON string to an object of type T.
        /// </summary>
        /// <typeparam name="T">Target type.</typeparam>
        /// <param name="json">JSON string.</param>
        /// <returns>Deserialized object or default(T) if deserialization fails.</returns>
        public static T? Deserialize<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                Console.Error.WriteLine("Deserialization error: JSON string is null or empty.");
                return default;
            }

            try
            {
                return JsonConvert.DeserializeObject<T>(json);
            }
            catch (JsonException ex)
            {
                Console.Error.WriteLine($"Deserialization error: {ex.Message}");
                return default;
            }
        }

        /// <summary>
        /// Checks if a string is valid JSON.
        /// </summary>
        /// <param name="json">JSON string.</param>
        /// <returns>True if valid JSON, otherwise false.</returns>
        public static bool IsValidJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return false;

            json = json.Trim();
            if ((!json.StartsWith("{") || !json.EndsWith("}")) &&
                (!json.StartsWith("[") || !json.EndsWith("]")))
                return false;

            try
            {
                var obj = JsonConvert.DeserializeObject(json);
                return obj != null;
            }
            catch
            {
                return false;
            }
        }
    }
}
