using System.Text.Json;

namespace AmbientZero.Data.Constants
{
    public static class JsonSerializerOptionsConstants
    {
        public static JsonSerializerOptions CaseInsensitiveOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
    }
}
