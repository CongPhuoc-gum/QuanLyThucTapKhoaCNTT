using System.Text.Json;
using Ojt.Application.Common;
using Ojt.Application.Recruitment.Dtos;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>
/// Kiểm thử converter JSON cho DateTime: DB dùng timestamptz nên mọi DateTime phải là UTC.
/// </summary>
public class JsonConverterTests
{
    private static JsonSerializerOptions TaoOptions()
    {
        // Giống cấu hình của API: camelCase + không phân biệt hoa thường
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
        options.Converters.Add(new UtcDateTimeJsonConverter());
        return options;
    }

    [Fact]
    public void Doc_NgayKhongKemMuiGio_CoiLaUtc()
    {
        var json = "{\"ngayPhongVan\":\"2026-11-20T09:00:00\",\"hinhThuc\":\"ONLINE\"}";

        var request = JsonSerializer.Deserialize<MoiPhongVanRequest>(json, TaoOptions());

        Assert.NotNull(request);
        Assert.Equal(DateTimeKind.Utc, request!.NgayPhongVan.Kind);
        Assert.Equal(new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc), request.NgayPhongVan);
    }

    [Fact]
    public void Doc_NgayCoZ_GiuNguyenUtc()
    {
        var json = "{\"ngayPhongVan\":\"2026-11-20T09:00:00Z\"}";

        var request = JsonSerializer.Deserialize<MoiPhongVanRequest>(json, TaoOptions());

        Assert.NotNull(request);
        Assert.Equal(DateTimeKind.Utc, request!.NgayPhongVan.Kind);
        Assert.Equal(new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc), request.NgayPhongVan);
    }

    [Fact]
    public void Ghi_DateTimeKhongXacDinh_XuatKemZ()
    {
        var giaTri = new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Unspecified);

        var json = JsonSerializer.Serialize(giaTri, TaoOptions());

        Assert.Equal("\"2026-11-20T09:00:00Z\"", json);
    }

    [Fact]
    public void Doc_RequestKhongCoNgayMacDinhKhongNemLoi()
    {
        var json = "{\"hinhThuc\":\"ONLINE\"}";

        var request = JsonSerializer.Deserialize<MoiPhongVanRequest>(json, TaoOptions());

        Assert.NotNull(request);
        Assert.Equal(default, request!.NgayPhongVan);
    }
}
