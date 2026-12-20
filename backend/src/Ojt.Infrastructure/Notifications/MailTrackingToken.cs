using System.Security.Cryptography;
using System.Text;

namespace Ojt.Infrastructure.Notifications;

/// <summary>
/// Token ký HMAC cho pixel mở mail / redirect click (không cần đăng nhập).
/// Định dạng: base64url(maThongBao).base64url(ngayHetHanUnix).base64url(HMAC-SHA256).
/// </summary>
public static class MailTrackingToken
{
    public static string Tao(string maThongBao, string khoaBiMat, DateTime hetHanUtc)
    {
        var payload = $"{maThongBao}|{new DateTimeOffset(DateTime.SpecifyKind(hetHanUtc, DateTimeKind.Utc)).ToUnixTimeSeconds()}";
        var helmet = MaHoa(payload);
        var chuKy = Ky(payload, khoaBiMat);
        return $"{helmet}.{chuKy}";
    }

    public static bool HopLeVaChuaHetHan(string? token, string khoaBiMat, out string maThongBao)
    {
        maThongBao = string.Empty;
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(khoaBiMat)) return false;
        var cacPhan = token.Split('.');
        if (cacPhan.Length != 2) return false;
        var payload = GiaiMa(cacPhan[0]);
        if (payload is null) return false;
        var chuKyDung = Ky(payload, khoaBiMat);
        var choPhep = new string(chuKyDung);
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(choPhep), Encoding.UTF8.GetBytes(cacPhan[1])))
            return false;
        var cacTruong = payload.Split('|');
        if (cacTruong.Length != 2) return false;
        if (!long.TryParse(cacTruong[1], out var hetHan)) return false;
        if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > hetHan) return false;
        maThongBao = cacTruong[0];
        return true;
    }

    private static string Ky(string payload, string khoaBiMat)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(khoaBiMat));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return MaHoaRaw(hash);
    }

    private static string MaHoa(string payload) => MaHoaRaw(Encoding.UTF8.GetBytes(payload));

    private static string MaHoaRaw(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string? GiaiMa(string s)
    {
        try
        {
            var padded = s.Replace('-', '+').Replace('_', '/');
            padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
            return Encoding.UTF8.GetString(Convert.FromBase64String(padded));
        }
        catch
        {
            return null;
        }
    }
}
