using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ojt.Application.Common;

/// <summary>
/// Chuẩn hoá <see cref="DateTime"/> của JSON về UTC.
/// <para>
/// DB dùng <c>timestamptz</c> nên Npgsql chỉ chấp nhận <see cref="DateTimeKind.Utc"/>.
/// Client gửi chuỗi không kèm múi giờ (ví dụ <c>2026-11-20T09:00:00</c>) sẽ cho Kind=Unspecified
/// → được coi là UTC thay vì làm request lỗi 500 khi lưu.
/// </para>
/// </summary>
public class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public static DateTime ChuanHoa(DateTime value) => value.Kind switch
    {
        DateTimeKind.Local => value.ToUniversalTime(),
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => value
    };

    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => ChuanHoa(reader.GetDateTime());

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        => writer.WriteStringValue(ChuanHoa(value));
}
