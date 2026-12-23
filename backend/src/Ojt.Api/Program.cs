using System.Diagnostics;
using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Minio;
using Npgsql;
using Ojt.Api.Common;
using Ojt.Api.Filters;
using Ojt.Api.Middleware;
using Ojt.Application.Audit;
using Ojt.Application.Audit.Dtos;
using Ojt.Application.Audit.Validators;
using Ojt.Application.Auth;
using Ojt.Application.Auth.Dtos;
using Ojt.Application.Auth.Validators;
using Ojt.Application.Common;
using Ojt.Application.Companies;
using Ojt.Application.Companies.Dtos;
using Ojt.Application.Companies.Validators;
using Ojt.Application.DeXuatDoanhNghiep;
using Ojt.Application.DeXuatDoanhNghiep.Dtos;
using Ojt.Application.DeXuatDoanhNghiep.Validators;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Application.Internship.Validators;
using Ojt.Application.Notifications;
using Ojt.Application.Notifications.Dtos;
using Ojt.Application.Notifications.Validators;
using Ojt.Application.Public;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Application.Recruitment.Validators;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Application.Scoring.Validators;
using Ojt.Application.Security;
using Ojt.Application.Storage;
using Ojt.Application.Users;
using Ojt.Application.Users.Dtos;
using Ojt.Application.Users.Validators;
using Ojt.Domain.Constants;
using Ojt.Infrastructure.Audit;
using Ojt.Infrastructure.Auth;
using Ojt.Infrastructure.Companies;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Internship;
using Ojt.Infrastructure.Storage;
using Ojt.Infrastructure.Notifications;
using Ojt.Infrastructure.Public;
using Ojt.Infrastructure.Recruitment;
using Ojt.Infrastructure.Scoring;
using Ojt.Infrastructure.Security;
using Ojt.Infrastructure.Users;

var builder = WebApplication.CreateBuilder(args);

// Render/Vercel/Fly cấp cổng qua biến môi trường PORT; Docker compose dùng ASPNETCORE_URLS.
var congMoiTruong = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(congMoiTruong) && int.TryParse(congMoiTruong, out var cong))
    builder.WebHost.UseUrls($"http://0.0.0.0:{cong}");

// ---------------------------------------------------------------------------
// MVC + validation
// ---------------------------------------------------------------------------
builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>())
    .AddJsonOptions(options =>
    {
        // timestamptz của PostgreSQL chỉ nhận UTC — chuẩn hoá mọi DateTime từ JSON về UTC
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
    });

// Model binding / DataAnnotations lỗi -> vẫn trả response envelope
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(kv => kv.Value is { Errors.Count: > 0 })
            .ToDictionary(
                kv => kv.Key,
                kv => kv.Value!.Errors
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Giá trị không hợp lệ." : e.ErrorMessage)
                    .ToArray());

        var body = new ApiResponse<object>
        {
            Success = false,
            Message = "Dữ liệu không hợp lệ.",
            Errors = errors,
            TraceId = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier
        };

        return new UnprocessableEntityObjectResult(body);
    };
});

// ---------------------------------------------------------------------------
// Swagger
// ---------------------------------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "OJT API",
        Version = "v1",
        Description = "Hệ thống quản lý thực tập sinh tốt nghiệp — Khoa Công nghệ số"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập access token (không cần gõ 'Bearer ')."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// ---------------------------------------------------------------------------
// Database
// ---------------------------------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("Default");

// Hosting cloud (Vercel/Neon, Render, Supabase...) thường cấp DATABASE_URL dạng URI.
// Vercel Postgres (Neon) còn cấp POSTGRES_URL / POSTGRES_URL_NON_POOLING.
// Chuyển sang connection string Npgsql để không phải sửa cấu hình thủ công.
var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL_UNPOOLED")
                  ?? Environment.GetEnvironmentVariable("POSTGRES_URL_NON_POOLING")
                  ?? Environment.GetEnvironmentVariable("DATABASE_URL")
                  ?? Environment.GetEnvironmentVariable("POSTGRES_URL");
if (!string.IsNullOrWhiteSpace(databaseUrl))
{
    connectionString = databaseUrl.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
                       || databaseUrl.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
        ? ChuyenDatabaseUrl(databaseUrl)
        : databaseUrl;
}

if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Thiếu ConnectionStrings:Default (hoặc biến môi trường DATABASE_URL).");

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

// ---------------------------------------------------------------------------
// Services
// ---------------------------------------------------------------------------
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IDoanhNghiepService, DoanhNghiepService>();
builder.Services.AddScoped<IDeXuatDoanhNghiepService, DeXuatDoanhNghiepService>();
builder.Services.AddScoped<IAuditLogger, AuditLogger>();
builder.Services.AddSingleton<ILoginAttemptTracker, RedisLoginAttemptTracker>();

// P2 — đợt thực tập, tuyển dụng, ứng tuyển
builder.Services.AddScoped<IDotOjtService, DotOjtService>();
builder.Services.AddScoped<IDangKyMonService, DangKyMonService>();
builder.Services.AddScoped<IBaiTuyenDungService, BaiTuyenDungService>();
builder.Services.AddScoped<INganhService, NganhService>();
builder.Services.AddScoped<ICongKhaiService, CongKhaiService>();
builder.Services.AddScoped<IUngTuyenService, UngTuyenService>();
builder.Services.AddScoped<IHoSoCaNhanService, HoSoCaNhanService>();
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();

// P3 — phiên thực tập, nhật ký tuần, lịch & bài nộp, doanh nghiệp ngoài, hồ sơ sinh viên
builder.Services.AddScoped<IPhienOjtService, PhienOjtService>();
builder.Services.AddScoped<INhatKyTuanService, NhatKyTuanService>();
builder.Services.AddScoped<ILichBaoCaoService, LichBaoCaoService>();
builder.Services.AddScoped<IBaiNopService, BaiNopService>();

// Lưu trữ file: mặc định bytea trong DB; đặt Storage__Provider=Minio (+Endpoint/AccessKey/SecretKey/Bucket) để chuyển sang MinIO/S3.
if (string.Equals(builder.Configuration["Storage:Provider"], "Minio", StringComparison.OrdinalIgnoreCase))
{
    var minioClient = new Minio.MinioClient()
        .WithEndpoint(builder.Configuration["Storage:Endpoint"] ?? string.Empty)
        .WithCredentials(builder.Configuration["Storage:AccessKey"] ?? string.Empty, builder.Configuration["Storage:SecretKey"] ?? string.Empty)
        .WithSSL(builder.Configuration.GetValue("Storage:UseSSL", true))
        .Build();
    builder.Services.AddSingleton<IFileStorage>(new MinioFileStorage(minioClient, builder.Configuration["Storage:Bucket"] ?? "ojt-files"));
}
else
{
    builder.Services.AddSingleton<IFileStorage, DatabaseFileStorage>();
}
builder.Services.AddScoped<IToTrinhDnNgoaiService, ToTrinhDnNgoaiService>();
builder.Services.AddScoped<IHoSoSinhVienService, HoSoSinhVienService>();

// P4 — rubric & chấm điểm
builder.Services.AddScoped<IRubricService, RubricService>();
builder.Services.AddScoped<IDanhGiaThucTapService, DanhGiaThucTapService>();
builder.Services.AddScoped<IDanhGiaSanPhamService, DanhGiaSanPhamService>();
builder.Services.AddScoped<IDiemTongKetService, DiemTongKetService>();

// P5 — thông báo, nhật ký hệ thống, job nhắc hạn nộp
builder.Services.AddScoped<IThongBaoNotifier>(sp => new ThongBaoNotifier(
    sp.GetRequiredService<IAppDbContext>(),
    sp.GetRequiredService<IEmailSender>(),
    sp.GetRequiredService<ILogger<ThongBaoNotifier>>(),
    builder.Configuration["Smtp:PublicBaseUrl"],
    builder.Configuration["Jwt:Key"]));
builder.Services.AddScoped<IThongBaoService>(sp => new ThongBaoService(
    sp.GetRequiredService<IAppDbContext>(),
    sp.GetRequiredService<ICurrentUser>(),
    sp.GetRequiredService<IThongBaoNotifier>(),
    sp.GetService<IEmailSender>(),
    builder.Configuration["Smtp:PublicBaseUrl"]));
builder.Services.AddScoped<INhacHanNopService, NhacHanNopService>();
builder.Services.AddScoped<INhatKyHeThongService, NhatKyHeThongService>();
builder.Services.AddHostedService<NhacHanNopHostedService>();

// FluentValidation (đăng ký tường minh, không cần package auto-validation)
builder.Services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
builder.Services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
builder.Services.AddScoped<IValidator<TaoNguoiDungRequest>, TaoNguoiDungRequestValidator>();
builder.Services.AddScoped<IValidator<SuaNguoiDungRequest>, SuaNguoiDungRequestValidator>();

// P2 — validators
builder.Services.AddScoped<IValidator<TaoDotOjtRequest>, TaoDotOjtRequestValidator>();
builder.Services.AddScoped<IValidator<SuaDotOjtRequest>, SuaDotOjtRequestValidator>();
builder.Services.AddScoped<IValidator<DoiTrangThaiDotRequest>, DoiTrangThaiDotRequestValidator>();
builder.Services.AddScoped<IValidator<TaoBaiTuyenDungRequest>, TaoBaiTuyenDungRequestValidator>();
builder.Services.AddScoped<IValidator<SuaBaiTuyenDungRequest>, SuaBaiTuyenDungRequestValidator>();
builder.Services.AddScoped<IValidator<TraVeBaiTuyenDungRequest>, TraVeBaiTuyenDungRequestValidator>();
builder.Services.AddScoped<IValidator<NopHoSoRequest>, NopHoSoRequestValidator>();
builder.Services.AddScoped<IValidator<MoiPhongVanRequest>, MoiPhongVanRequestValidator>();
builder.Services.AddScoped<IValidator<KetQuaPhongVanRequest>, KetQuaPhongVanRequestValidator>();

// P3 — validators
builder.Services.AddScoped<IValidator<TaoPhienOjtRequest>, TaoPhienOjtRequestValidator>();
builder.Services.AddScoped<IValidator<SuaPhienOjtRequest>, SuaPhienOjtRequestValidator>();
builder.Services.AddScoped<IValidator<DoiTrangThaiPhienRequest>, DoiTrangThaiPhienRequestValidator>();
builder.Services.AddScoped<IValidator<TaoNhatKyTuanRequest>, TaoNhatKyTuanRequestValidator>();
builder.Services.AddScoped<IValidator<SuaNhatKyTuanRequest>, SuaNhatKyTuanRequestValidator>();
builder.Services.AddScoped<IValidator<DuyetNhatKyRequest>, DuyetNhatKyRequestValidator>();
builder.Services.AddScoped<IValidator<DuyetThayNhatKyRequest>, DuyetThayNhatKyRequestValidator>();
builder.Services.AddScoped<IValidator<DanhGiaGiangVienRequest>, DanhGiaGiangVienRequestValidator>();
builder.Services.AddScoped<IValidator<TaoLichBaoCaoRequest>, TaoLichBaoCaoRequestValidator>();
builder.Services.AddScoped<IValidator<SuaLichBaoCaoRequest>, SuaLichBaoCaoRequestValidator>();
builder.Services.AddScoped<IValidator<DoiKhoaLichBaoCaoRequest>, DoiKhoaLichBaoCaoRequestValidator>();
builder.Services.AddScoped<IValidator<TaoBaiNopRequest>, TaoBaiNopRequestValidator>();
builder.Services.AddScoped<IValidator<ChamBaiNopRequest>, ChamBaiNopRequestValidator>();
builder.Services.AddScoped<IValidator<TaoToTrinhDnNgoaiRequest>, TaoToTrinhDnNgoaiRequestValidator>();
builder.Services.AddScoped<IValidator<SuaToTrinhDnNgoaiRequest>, SuaToTrinhDnNgoaiRequestValidator>();
builder.Services.AddScoped<IValidator<DuyetToTrinhRequest>, DuyetToTrinhRequestValidator>();
builder.Services.AddScoped<IValidator<TaoChungChiRequest>, TaoChungChiRequestValidator>();
builder.Services.AddScoped<IValidator<SuaChungChiRequest>, SuaChungChiRequestValidator>();
builder.Services.AddScoped<IValidator<XacMinhChungChiRequest>, XacMinhChungChiRequestValidator>();
builder.Services.AddScoped<IValidator<TaoKyNangRequest>, TaoKyNangRequestValidator>();
builder.Services.AddScoped<IValidator<SuaKyNangRequest>, SuaKyNangRequestValidator>();
builder.Services.AddScoped<IValidator<TaoKinhNghiemRequest>, TaoKinhNghiemRequestValidator>();
builder.Services.AddScoped<IValidator<SuaKinhNghiemRequest>, SuaKinhNghiemRequestValidator>();

// P4 — validators
builder.Services.AddScoped<IValidator<TaoBoRubricRequest>, TaoBoRubricRequestValidator>();
builder.Services.AddScoped<IValidator<SuaBoRubricRequest>, SuaBoRubricRequestValidator>();
builder.Services.AddScoped<IValidator<DoiTrangThaiBoRubricRequest>, DoiTrangThaiBoRubricRequestValidator>();
builder.Services.AddScoped<IValidator<TieuChiRubricRequest>, TieuChiRubricRequestValidator>();
builder.Services.AddScoped<IValidator<ChamDiemRequest>, ChamDiemRequestValidator>();
builder.Services.AddScoped<IValidator<SuaDiemRequest>, SuaDiemRequestValidator>();
builder.Services.AddScoped<IValidator<XacNhanDanhGiaRequest>, XacNhanDanhGiaRequestValidator>();
builder.Services.AddScoped<IValidator<ChotDiemRequest>, ChotDiemRequestValidator>();
builder.Services.AddScoped<IValidator<DieuChinhDiemRequest>, DieuChinhDiemRequestValidator>();
builder.Services.AddScoped<IValidator<KhoaDiemRequest>, KhoaDiemRequestValidator>();
builder.Services.AddScoped<IValidator<DiemTongKetQuery>, DiemTongKetQueryValidator>();
builder.Services.AddScoped<IValidator<DashboardDiemQuery>, DashboardDiemQueryValidator>();

// P5 — validators
builder.Services.AddScoped<IValidator<ThongBaoQuery>, ThongBaoQueryValidator>();
builder.Services.AddScoped<IValidator<GuiThongBaoRequest>, GuiThongBaoRequestValidator>();
builder.Services.AddScoped<IValidator<NhatKyHeThongQuery>, NhatKyHeThongQueryValidator>();
builder.Services.AddScoped<IValidator<TaoDeXuatDoanhNghiepRequest>, TaoDeXuatDoanhNghiepRequestValidator>();
builder.Services.AddScoped<IValidator<TuChoiDeXuatDoanhNghiepRequest>, TuChoiDeXuatDoanhNghiepRequestValidator>();
builder.Services.AddScoped<IValidator<ThemNhanVienDnRequest>, ThemNhanVienDnRequestValidator>();
builder.Services.AddScoped<IValidator<LuuThanhPhanDiemRequest>, LuuThanhPhanDiemRequestValidator>();
builder.Services.AddScoped<IBieuMauService, BieuMauService>();
builder.Services.AddScoped<IValidator<TaoBieuMauRequest>, TaoBieuMauRequestValidator>();
builder.Services.AddScoped<IValidator<SuaBieuMauRequest>, SuaBieuMauRequestValidator>();
builder.Services.AddScoped<IValidator<TaoLichCaNhanRequest>, TaoLichCaNhanRequestValidator>();
builder.Services.AddScoped<IPhanCongService, PhanCongService>();
builder.Services.AddScoped<IDonSvService, DonSvService>();
builder.Services.AddScoped<IValidator<TaoYeuCauThemSlotRequest>, TaoYeuCauThemSlotRequestValidator>();
builder.Services.AddScoped<IValidator<PhanHoiYeuCauRequest>, PhanHoiYeuCauRequestValidator>();
builder.Services.AddScoped<IValidator<TaoDonSvRequest>, TaoDonSvRequestValidator>();
builder.Services.AddScoped<IValidator<TuChoiDonSvRequest>, TuChoiDonSvRequestValidator>();
builder.Services.AddScoped<IValidator<NhapThanhPhanRequest>, NhapThanhPhanRequestValidator>();
builder.Services.AddScoped<IThuDoanhNghiepService, ThuDoanhNghiepService>();
builder.Services.AddScoped<IValidator<GuiThuDoanhNghiepRequest>, GuiThuDoanhNghiepRequestValidator>();
builder.Services.AddScoped<IHoiDongService, HoiDongService>();
builder.Services.AddScoped<IFeedbackDnService, FeedbackDnService>();
builder.Services.AddScoped<IValidator<TaoHoiDongRequest>, TaoHoiDongRequestValidator>();
builder.Services.AddScoped<IValidator<TaoHangLoatHoiDongRequest>, TaoHangLoatHoiDongRequestValidator>();
builder.Services.AddScoped<IValidator<SuaHoiDongRequest>, SuaHoiDongRequestValidator>();
builder.Services.AddScoped<IValidator<GanSinhVienHoiDongRequest>, GanSinhVienHoiDongRequestValidator>();
builder.Services.AddScoped<IValidator<NhapDiemHoiDongRequest>, NhapDiemHoiDongRequestValidator>();
builder.Services.AddScoped<IValidator<TaoFeedbackDnRequest>, TaoFeedbackDnRequestValidator>();

// ---------------------------------------------------------------------------
// Authentication / Authorization
// ---------------------------------------------------------------------------
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException("Jwt:Key phải có ít nhất 32 ký tự.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
            NameClaimType = System.Security.Claims.ClaimTypes.Name,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // Chặn ở tầng authentication/authorization vẫn phải trả response envelope
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                await ApiErrorWriter.WriteAsync(
                    context.HttpContext,
                    StatusCodes.Status401Unauthorized,
                    "Bạn chưa đăng nhập hoặc phiên đã hết hạn.");
            },
            OnForbidden = async context =>
            {
                await ApiErrorWriter.WriteAsync(
                    context.HttpContext,
                    StatusCodes.Status403Forbidden,
                    "Bạn không có quyền thực hiện thao tác này.");
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("QuanLyTaiKhoan", p => p.RequireRole(VaiTro.Admin, VaiTro.GiaoVu));
});

// ---------------------------------------------------------------------------
// CORS cho frontend Vite (React)
// ---------------------------------------------------------------------------
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? new[] { "http://localhost:5173", "http://localhost:3000" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("Default", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

var app = builder.Build();

// ---------------------------------------------------------------------------
// Pipeline
// ---------------------------------------------------------------------------
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "OJT API v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseCors("Default");

app.UseAuthentication();
app.UseMiddleware<MustChangePasswordMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/health", () => new { status = "ok", service = "ojt-api", time = DateTime.UtcNow })
   .AllowAnonymous();

app.Run();

static string ChuyenDatabaseUrl(string databaseUrl)
{
    var uri = new Uri(databaseUrl);
    var userInfo = uri.UserInfo.Split(':', 2);

    // Tôn trọng ?sslmode=... nếu có; mặc định Prefer để chạy được cả Postgres
    // local (không SSL) và cloud (Neon/Render/Supabase có SSL).
    var sslMode = SslMode.Prefer;
    foreach (var cap in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
    {
        var phan = cap.Split('=', 2);
        if (phan.Length == 2 && phan[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase))
        {
            sslMode = Uri.UnescapeDataString(phan[1]).ToLowerInvariant() switch
            {
                "disable" => SslMode.Disable,
                "allow" => SslMode.Allow,
                "prefer" => SslMode.Prefer,
                "require" => SslMode.Require,
                "verify-ca" => SslMode.VerifyCA,
                "verify-full" => SslMode.VerifyFull,
                _ => SslMode.Prefer,
            };
        }
    }

    var builder = new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
        Username = Uri.UnescapeDataString(userInfo[0]),
        Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
        SslMode = sslMode,
    };

    return builder.ConnectionString;
}
