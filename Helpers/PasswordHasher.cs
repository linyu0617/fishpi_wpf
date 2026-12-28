using System.Security.Cryptography;
using System.Text;

namespace FishPi.Desktop.Helpers;

public static class PasswordHasher
{
    public static string ToFishPiMd5(string password)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}