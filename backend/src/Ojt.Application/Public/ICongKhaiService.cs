namespace Ojt.Application.Public;

/// <summary>
/// Dữ liệu đọc công khai cho trang chủ (trước đăng nhập).
/// Chỉ trả thông tin đã công bố, không trả dữ liệu cá nhân.
/// </summary>
public interface ICongKhaiService
{
    Task<TongQuanCongKhaiResponse> TongQuanAsync(CancellationToken cancellationToken = default);

    Task<List<DotOjtCongKhaiResponse>> DotDangMoAsync(int limit = 6, CancellationToken cancellationToken = default);

    Task<List<BaiTuyenDungCongKhaiResponse>> BaiTuyenDungAsync(int limit = 6, CancellationToken cancellationToken = default);
}
