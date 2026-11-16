using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Data;

/// <summary>
/// DbContext ánh xạ entity PascalCase sang bảng/cột snake_case của PostgreSQL.
/// </summary>
public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<SinhVien> SinhViens => Set<SinhVien>();
    public DbSet<GiangVien> GiangViens => Set<GiangVien>();
    public DbSet<GiaoVu> GiaoVus => Set<GiaoVu>();
    public DbSet<DoanhNghiep> DoanhNghieps => Set<DoanhNghiep>();
    public DbSet<NhanVienDn> NhanVienDns => Set<NhanVienDn>();
    public DbSet<NhatKyHeThong> NhatKyHeThongs => Set<NhatKyHeThong>();
    public DbSet<LanImport> LanImports => Set<LanImport>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<NguoiDung>(e =>
        {
            e.ToTable("nguoi_dung");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.HoTen).HasColumnName("ho_ten").HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(150).IsRequired();
            e.Property(x => x.VaiTro).HasColumnName("vai_tro").HasMaxLength(20).IsRequired();
            e.Property(x => x.MatKhauHash).HasColumnName("mat_khau_hash").HasMaxLength(255);
            e.Property(x => x.PhaiDoiMatKhau).HasColumnName("phai_doi_mat_khau");
            e.Property(x => x.GioiTinh).HasColumnName("gioi_tinh").HasMaxLength(10);
            e.Property(x => x.NgaySinh).HasColumnName("ngay_sinh");
            e.Property(x => x.Cccd).HasColumnName("cccd").HasMaxLength(12);
            e.Property(x => x.CccdNgayCap).HasColumnName("cccd_ngay_cap");
            e.Property(x => x.CccdNoiCap).HasColumnName("cccd_noi_cap").HasMaxLength(100);
            e.Property(x => x.SoDienThoai).HasColumnName("so_dien_thoai").HasMaxLength(15);
            e.Property(x => x.AnhDaiDien).HasColumnName("anh_dai_dien").HasMaxLength(255);
            e.Property(x => x.DiaChiThuongTru).HasColumnName("dia_chi_thuong_tru").HasMaxLength(255);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.MaGiaoVuCap).HasColumnName("ma_giao_vu_cap").HasColumnType("char(36)");
            e.Property(x => x.NgayCapTaiKhoan).HasColumnName("ngay_cap_tai_khoan");
            e.Property(x => x.MaNguoiKhoa).HasColumnName("ma_nguoi_khoa").HasColumnType("char(36)");
            e.Property(x => x.NgayKhoa).HasColumnName("ngay_khoa");
            e.Property(x => x.LyDoKhoa).HasColumnName("ly_do_khoa").HasMaxLength(300);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<SinhVien>(e =>
        {
            e.ToTable("sinh_vien");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_sinh_vien").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaSoSinhVien).HasColumnName("ma_so_sinh_vien").HasMaxLength(15).IsRequired();
            e.Property(x => x.Lop).HasColumnName("lop").HasMaxLength(15);
            e.Property(x => x.Khoa).HasColumnName("khoa").HasMaxLength(100);
            e.Property(x => x.NganhHoc).HasColumnName("nganh_hoc").HasMaxLength(100);
            e.Property(x => x.HeDaoTao).HasColumnName("he_dao_tao").HasMaxLength(15);
            e.Property(x => x.DiemTichLuy).HasColumnName("diem_tich_luy").HasPrecision(4, 2);
            e.Property(x => x.UrlCv).HasColumnName("url_cv").HasMaxLength(255);
            e.Property(x => x.UrlAnhThe).HasColumnName("url_anh_the").HasMaxLength(255);
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.NguoiDung).WithOne(n => n.SinhVien)
                .HasForeignKey<SinhVien>(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GiangVien>(e =>
        {
            e.ToTable("giang_vien");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_giang_vien").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaSoGiangVien).HasColumnName("ma_so_giang_vien").HasMaxLength(15).IsRequired();
            e.Property(x => x.HocVi).HasColumnName("hoc_vi").HasMaxLength(30);
            e.Property(x => x.BoMon).HasColumnName("bo_mon").HasMaxLength(100);
            e.Property(x => x.ChuyenMon).HasColumnName("chuyen_mon").HasMaxLength(100);
            e.Property(x => x.SoSinhVienToiDa).HasColumnName("so_sinh_vien_toi_da");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.NguoiDung).WithOne(n => n.GiangVien)
                .HasForeignKey<GiangVien>(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GiaoVu>(e =>
        {
            e.ToTable("giao_vu");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_giao_vu").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaSoCanBo).HasColumnName("ma_so_can_bo").HasMaxLength(15).IsRequired();
            e.Property(x => x.BoPhan).HasColumnName("bo_phan").HasMaxLength(100);
            e.Property(x => x.ChucVu).HasColumnName("chuc_vu").HasMaxLength(100);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.NguoiDung).WithOne(n => n.GiaoVu)
                .HasForeignKey<GiaoVu>(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<DoanhNghiep>(e =>
        {
            e.ToTable("doanh_nghiep");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_doanh_nghiep").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.TenDoanhNghiep).HasColumnName("ten_doanh_nghiep").HasMaxLength(150).IsRequired();
            e.Property(x => x.MaSoThue).HasColumnName("ma_so_thue").HasMaxLength(15).IsRequired();
            e.Property(x => x.LinhVuc).HasColumnName("linh_vuc").HasMaxLength(100);
            e.Property(x => x.Website).HasColumnName("website").HasMaxLength(200);
            e.Property(x => x.EmailLienHe).HasColumnName("email_lien_he").HasMaxLength(100);
            e.Property(x => x.SoDienThoaiLienHe).HasColumnName("so_dien_thoai_lien_he").HasMaxLength(15);
            e.Property(x => x.DiaChiTruSo).HasColumnName("dia_chi_tru_so").HasMaxLength(255);
            e.Property(x => x.DiaChiChiNhanhThucTap).HasColumnName("dia_chi_chi_nhanh_thuc_tap").HasMaxLength(255);
            e.Property(x => x.TinhThanh).HasColumnName("tinh_thanh").HasMaxLength(50);
            e.Property(x => x.AnhLogo).HasColumnName("anh_logo").HasMaxLength(255);
            e.Property(x => x.GioiThieu).HasColumnName("gioi_thieu").HasMaxLength(1000);
            e.Property(x => x.LoaiDoanhNghiep).HasColumnName("loai_doanh_nghiep").HasMaxLength(20);
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayBatDauHopTac).HasColumnName("ngay_bat_dau_hop_tac");
            e.Property(x => x.NgayKetThucHopTac).HasColumnName("ngay_ket_thuc_hop_tac");
            e.Property(x => x.MaGiaoVuPhuTrach).HasColumnName("ma_giao_vu_phu_trach").HasColumnType("char(36)");
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu").HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");
        });

        b.Entity<NhanVienDn>(e =>
        {
            e.ToTable("nhan_vien_dn");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_nhan_vien").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaDoanhNghiep).HasColumnName("ma_doanh_nghiep").HasColumnType("char(36)").IsRequired();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)");
            e.Property(x => x.ChucDanh).HasColumnName("chuc_danh").HasMaxLength(100);
            e.Property(x => x.BoPhan).HasColumnName("bo_phan").HasMaxLength(100);
            e.Property(x => x.NamKinhNghiem).HasColumnName("nam_kinh_nghiem");
            e.Property(x => x.SoSinhVienHuongDanToiDa).HasColumnName("so_sinh_vien_huong_dan_toi_da");
            e.Property(x => x.TrangThaiHuongDan).HasColumnName("trang_thai_huong_dan").HasMaxLength(20);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgaySua).HasColumnName("ngay_sua");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");

            e.HasOne(x => x.DoanhNghiep).WithMany()
                .HasForeignKey(x => x.MaDoanhNghiep);

            e.HasOne(x => x.NguoiDung).WithOne(n => n.NhanVienDn)
                .HasForeignKey<NhanVienDn>(x => x.MaNguoiDung);
        });

        b.Entity<NhatKyHeThong>(e =>
        {
            e.ToTable("nhat_ky_he_thong");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_nhat_ky").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.MaNguoiDung).HasColumnName("ma_nguoi_dung").HasColumnType("char(36)");
            e.Property(x => x.HanhDong).HasColumnName("hanh_dong").HasMaxLength(20).IsRequired();
            e.Property(x => x.TenBang).HasColumnName("ten_bang").HasMaxLength(50).IsRequired();
            e.Property(x => x.MaBanGhi).HasColumnName("ma_ban_ghi").HasMaxLength(64).IsRequired();
            e.Property(x => x.MoTa).HasColumnName("mo_ta").HasMaxLength(500);
            e.Property(x => x.GiaTriCu).HasColumnName("gia_tri_cu").HasColumnType("json");
            e.Property(x => x.GiaTriMoi).HasColumnName("gia_tri_moi").HasColumnType("json");
            e.Property(x => x.DiaChiIp).HasColumnName("dia_chi_ip").HasMaxLength(45);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
        });

        b.Entity<LanImport>(e =>
        {
            e.ToTable("lan_import");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ma_lan_import").HasColumnType("char(36)").ValueGeneratedNever();
            e.Property(x => x.TenFile).HasColumnName("ten_file").HasMaxLength(255).IsRequired();
            e.Property(x => x.LoaiDuLieu).HasColumnName("loai_du_lieu").HasMaxLength(50).IsRequired();
            e.Property(x => x.TongSoDong).HasColumnName("tong_so_dong");
            e.Property(x => x.ThanhCong).HasColumnName("thanh_cong");
            e.Property(x => x.ThatBai).HasColumnName("that_bai");
            e.Property(x => x.FileKetQua).HasColumnName("file_ket_qua").HasMaxLength(255);
            e.Property(x => x.NguoiThucHien).HasColumnName("nguoi_thuc_hien").HasColumnType("char(36)");
            e.Property(x => x.NgayThucHien).HasColumnName("ngay_thuc_hien");
            e.Property(x => x.DaXoa).HasColumnName("da_xoa");
        });

        ApDungSoftDelete(b);
    }

    /// <summary>EF global query filter: bỏ qua bản ghi đã xoá mềm.</summary>
    private static void ApDungSoftDelete(ModelBuilder b)
    {
        foreach (var entityType in b.Model.GetEntityTypes())
        {
            if (!typeof(IDeleteAuditable).IsAssignableFrom(entityType.ClrType)) continue;

            var param = Expression.Parameter(entityType.ClrType, "e");
            var body = Expression.Equal(
                Expression.Property(param, nameof(IDeleteAuditable.DaXoa)),
                Expression.Constant(false));
            b.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(body, param));
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.NgayTao == default) entry.Entity.NgayTao = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.NgaySua = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
