using Ojt.Application.Common;
using Ojt.Application.Users.Dtos;

namespace Ojt.Application.Users;

public interface IUserService
{
    Task<PagedResult<NguoiDungResponse>> DanhSachAsync(NguoiDungQuery query, CancellationToken cancellationToken = default);

    Task<NguoiDungResponse> ChiTietAsync(string maNguoiDung, CancellationToken cancellationToken = default);

    Task<TaoNguoiDungResponse> TaoAsync(TaoNguoiDungRequest request, CancellationToken cancellationToken = default);

    Task<TaoNguoiDungResponse> DatLaiMatKhauAsync(string maNguoiDung, CancellationToken cancellationToken = default);
    Task<TaoNguoiDungResponse> DatLaiMatKhauChoSinhVienAsync(string maNguoiDung, CancellationToken cancellationToken = default);

    Task<NguoiDungResponse> SuaAsync(string maNguoiDung, SuaNguoiDungRequest request, CancellationToken cancellationToken = default);

    Task KhoaAsync(string maNguoiDung, KhoaTaiKhoanRequest request, CancellationToken cancellationToken = default);

    Task MoKhoaAsync(string maNguoiDung, CancellationToken cancellationToken = default);

    Task XoaAsync(string maNguoiDung, CancellationToken cancellationToken = default);

    Task<ImportNguoiDungResponse> ImportAsync(ImportNguoiDungRequest request, CancellationToken cancellationToken = default);
}
