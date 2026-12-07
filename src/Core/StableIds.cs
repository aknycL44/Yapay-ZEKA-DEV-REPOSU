using System.Security.Cryptography;
using System.Text;

namespace SmartHospital.Core;

/// <summary>
/// JSON'daki okunabilir anahtarlardan (ör. "K23", "H1") her çalıştırmada aynı Guid'i üretir.
/// Böylece SQLite'a yazılan düğüm/sokak/hastane kimlikleri uygulama yeniden açıldığında da geçerli kalır.
/// </summary>
public static class StableIds
{
    public static Guid From(string scope, string key)
    {
        if (string.IsNullOrWhiteSpace(scope) || string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Kimlik kapsamı ve anahtarı boş olamaz.");
        }

        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes($"SmartHospital/{scope}/{key.Trim()}"));
        return new Guid(hash);
    }

    public static Guid Node(string key) => From("node", key);
    public static Guid Street(string key) => From("street", key);
    public static Guid Region(string key) => From("region", key);
    public static Guid Hospital(string key) => From("hospital", key);
    public static Guid Ambulance(string key) => From("ambulance", key);
}
