using Ojt.Application.Common;
using Ojt.Application.Scoring.Dtos;

namespace Ojt.Application.Scoring;

/// <summary>Quản lý bộ rubric chấm điểm theo đợt (P4.1).</summary>
public interface IRubricService
{
    Task<PagedResult<BoRubricResponse>> DanhSachAsync(RubricQuery query, CancellationToken cancellationToken = default);

    Task<BoRubricResponse> ChiTietAsync(string maBoRubric, CancellationToken cancellationToken = default);

    Task<BoRubricResponse> TaoAsync(TaoBoRubricRequest request, CancellationToken cancellationToken = default);

    Task<BoRubricResponse> NhanBanAsync(NhanBanBoRubricRequest request, CancellationToken cancellationToken = default);

    Task<BoRubricResponse> SuaAsync(string maBoRubric, SuaBoRubricRequest request, CancellationToken cancellationToken = default);

    Task<BoRubricResponse> DoiTrangThaiAsync(string maBoRubric, DoiTrangThaiBoRubricRequest request, CancellationToken cancellationToken = default);

    Task XoaAsync(string maBoRubric, CancellationToken cancellationToken = default);

    Task<BoRubricResponse> ThemTieuChiAsync(string maBoRubric, TieuChiRubricRequest request, CancellationToken cancellationToken = default);

    Task<BoRubricResponse> SuaTieuChiAsync(string maBoRubric, string maTieuChi, TieuChiRubricRequest request, CancellationToken cancellationToken = default);

    Task<BoRubricResponse> XoaTieuChiAsync(string maBoRubric, string maTieuChi, CancellationToken cancellationToken = default);
}
