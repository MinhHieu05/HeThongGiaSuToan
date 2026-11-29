using HeThongGiaSuToan.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HeThongGiaSuToan.Web.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<TaiKhoan> TaiKhoans => Set<TaiKhoan>();
    public DbSet<AccessRole> AccessRoles => Set<AccessRole>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<AccountRole> AccountRoles => Set<AccountRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<HoSoCaNhan> HoSoCaNhans => Set<HoSoCaNhan>();
    public DbSet<ThongTinChuyenMon> ThongTinChuyenMons => Set<ThongTinChuyenMon>();
    public DbSet<LopHoc> LopHocs => Set<LopHoc>();
    public DbSet<HoSoLopHoc> HoSoLopHocs => Set<HoSoLopHoc>();
    public DbSet<HinhThucGiangDay> HinhThucGiangDays => Set<HinhThucGiangDay>();
    public DbSet<HoSoHinhThuc> HoSoHinhThucs => Set<HoSoHinhThuc>();
    public DbSet<DangKyHoc> DangKyHocs => Set<DangKyHoc>();
    public DbSet<MaXacThuc> MaXacThucs => Set<MaXacThuc>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaiKhoan>(entity =>
        {
            entity.ToTable("TaiKhoan");
            entity.HasKey(e => e.MaTaiKhoan);
            entity.Property(e => e.MaTaiKhoan).ValueGeneratedOnAdd();
            entity.Property(e => e.TenDangNhap).IsRequired();
            entity.Property(e => e.MatKhau).IsRequired();
            entity.Property(e => e.Email).IsRequired();
            entity.Property(e => e.VaiTro).IsRequired();
            entity.Property(e => e.TrangThai).IsRequired();
            entity.Property(e => e.NgayTao).IsRequired();
            entity.HasIndex(e => e.TenDangNhap).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasMany(e => e.AccountRoles)
                .WithOne(e => e.TaiKhoan)
                .HasForeignKey(e => e.MaTaiKhoan)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AccessRole>(entity =>
        {
            entity.ToTable("VaiTro");
            entity.HasKey(e => e.MaVaiTro);
            entity.Property(e => e.TenVaiTro).IsRequired();
            entity.Property(e => e.MoTa).IsRequired();
            entity.Property(e => e.LaHeThong).IsRequired();
            entity.HasIndex(e => e.TenVaiTro).IsUnique();
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("Quyen");
            entity.HasKey(e => e.MaQuyen);
            entity.Property(e => e.MaQuyenCode).IsRequired();
            entity.Property(e => e.TenQuyen).IsRequired();
            entity.Property(e => e.MoTa).IsRequired();
            entity.HasIndex(e => e.MaQuyenCode).IsUnique();
        });

        modelBuilder.Entity<AccountRole>(entity =>
        {
            entity.ToTable("TaiKhoan_VaiTro");
            entity.HasKey(e => new { e.MaTaiKhoan, e.MaVaiTro });
            entity.HasOne(e => e.AccessRole)
                .WithMany(e => e.AccountRoles)
                .HasForeignKey(e => e.MaVaiTro)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("VaiTro_Quyen");
            entity.HasKey(e => new { e.MaVaiTro, e.MaQuyen });
            entity.HasOne(e => e.AccessRole)
                .WithMany(e => e.RolePermissions)
                .HasForeignKey(e => e.MaVaiTro)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Permission)
                .WithMany(e => e.RolePermissions)
                .HasForeignKey(e => e.MaQuyen)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<HoSoCaNhan>(entity =>
        {
            entity.ToTable("HoSoCaNhan");
            entity.HasKey(e => e.MaHoSo);
            entity.Property(e => e.MaHoSo).ValueGeneratedOnAdd();
            entity.Property(e => e.HoTen).IsRequired();
            entity.Property(e => e.KhuVuc).IsRequired();
            entity.Property(e => e.TrangThaiDuyet).IsRequired();
            entity.Property(e => e.NgayTao).IsRequired();
            entity.HasIndex(e => e.MaTaiKhoan).IsUnique();
            entity.HasOne(e => e.TaiKhoan)
                .WithOne(e => e.HoSoCaNhan)
                .HasForeignKey<HoSoCaNhan>(e => e.MaTaiKhoan)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ThongTinChuyenMon>(entity =>
        {
            entity.ToTable("ThongTinChuyenMon");
            entity.HasKey(e => e.MaChuyenMon);
            entity.Property(e => e.MaChuyenMon).ValueGeneratedOnAdd();
            entity.Property(e => e.TrinhDo).IsRequired();
            entity.Property(e => e.HocPhi).IsRequired();
            entity.Property(e => e.DonViHocPhi).IsRequired();
            entity.HasIndex(e => e.MaHoSo).IsUnique();
            entity.HasOne(e => e.HoSoCaNhan)
                .WithOne(e => e.ThongTinChuyenMon)
                .HasForeignKey<ThongTinChuyenMon>(e => e.MaHoSo)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LopHoc>(entity =>
        {
            entity.ToTable("LopHoc");
            entity.HasKey(e => e.MaLopHoc);
            entity.Property(e => e.MaLopHoc).ValueGeneratedOnAdd();
            entity.Property(e => e.TenLop).IsRequired();
            entity.HasIndex(e => e.TenLop).IsUnique();
        });

        modelBuilder.Entity<HoSoLopHoc>(entity =>
        {
            entity.ToTable("HoSo_LopHoc");
            entity.HasKey(e => new { e.MaHoSo, e.MaLopHoc });
            entity.HasOne(e => e.HoSoCaNhan)
                .WithMany(e => e.HoSoLopHocs)
                .HasForeignKey(e => e.MaHoSo)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.LopHoc)
                .WithMany(e => e.HoSoLopHocs)
                .HasForeignKey(e => e.MaLopHoc)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<HinhThucGiangDay>(entity =>
        {
            entity.ToTable("HinhThucGiangDay");
            entity.HasKey(e => e.MaHinhThuc);
            entity.Property(e => e.MaHinhThuc).ValueGeneratedOnAdd();
            entity.Property(e => e.TenHinhThuc).IsRequired();
            entity.HasIndex(e => e.TenHinhThuc).IsUnique();
        });

        modelBuilder.Entity<HoSoHinhThuc>(entity =>
        {
            entity.ToTable("HoSo_HinhThuc");
            entity.HasKey(e => new { e.MaHoSo, e.MaHinhThuc });
            entity.HasOne(e => e.HoSoCaNhan)
                .WithMany(e => e.HoSoHinhThucs)
                .HasForeignKey(e => e.MaHoSo)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.HinhThucGiangDay)
                .WithMany(e => e.HoSoHinhThucs)
                .HasForeignKey(e => e.MaHinhThuc)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DangKyHoc>(entity =>
        {
            entity.ToTable("DangKyHoc");
            entity.HasKey(e => e.MaDangKy);
            entity.Property(e => e.MaDangKy).ValueGeneratedOnAdd();
            entity.Property(e => e.HoTenHocVien).IsRequired();
            entity.Property(e => e.SoDienThoai).IsRequired();
            entity.Property(e => e.NgayDangKy).IsRequired();
            entity.Property(e => e.TrangThai).IsRequired();
            entity.HasOne(e => e.HoSoCaNhan)
                .WithMany(e => e.DangKyHocs)
                .HasForeignKey(e => e.MaHoSo)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.LopHoc)
                .WithMany(e => e.DangKyHocs)
                .HasForeignKey(e => e.MaLopHoc)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MaXacThuc>(entity =>
        {
            entity.ToTable("MaXacThuc");
            entity.HasKey(e => e.MaXacThucId);
            entity.Property(e => e.MaXacThucId)
                .HasColumnName("MaXacThuc")
                .ValueGeneratedOnAdd();
            entity.Property(e => e.MaOTPHash).IsRequired();
            entity.Property(e => e.MucDich).IsRequired();
            entity.Property(e => e.ThoiGianTao).IsRequired();
            entity.Property(e => e.ThoiGianHetHan).IsRequired();
            entity.Property(e => e.TrangThai).IsRequired();
            entity.HasOne(e => e.TaiKhoan)
                .WithMany(e => e.MaXacThucs)
                .HasForeignKey(e => e.MaTaiKhoan)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
