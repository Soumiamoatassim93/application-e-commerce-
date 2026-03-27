// Extensions/SessionExtensions.cs
using System.Text.Json;

namespace WebApplication1.Extensions
{
    public static class SessionExtensions
    {
        /// <summary>
        /// Sérialise un objet en JSON et le stocke dans la session
        /// </summary>
        public static void SetObjectAsJson(this ISession session, string key, object value)
        {
            session.SetString(key, JsonSerializer.Serialize(value));
        }

        /// <summary>
        /// Récupère un objet JSON depuis la session et le désérialise
        /// </summary>
        public static T? GetObjectFromJson<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default : JsonSerializer.Deserialize<T>(value);
        }
    }
}