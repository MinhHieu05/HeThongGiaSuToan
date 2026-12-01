using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace HeThongGiaSuToan.Web.Data;

public sealed class AuthorizationSchemaInitializer
{
    private static readonly (string Code, string Name, string Description)[] Permissions =
    [
        ("Dashboard.View", "Xem bảng điều khiển", "Truy cập bảng điều khiển quản lý."),
        ("Accounts.Manage", "Quản lý tài khoản", "Duyệt, khóa và mở khóa tài khoản."),
        ("Profiles.Manage", "Quản lý hồ sơ", "Xem và duyệt hồ sơ giáo viên, gia sư."),
        ("Catalogs.Manage", "Quản lý danh mục", "Thêm hoặc xóa lớp học và hình thức giảng dạy."),
        ("Enrollments.Manage", "Quản lý yêu cầu học", "Xem và cập nhật trạng thái yêu cầu học."),
        ("Roles.Manage", "Quản lý vai trò và quyền", "Tạo vai trò, gán quyền và phân vai trò cho tài khoản.")
    ];

    private static readonly (string Name, string Description)[] SystemRoles =
    [
        ("QuanLy", "Vai trò quản lý hệ thống."),
        ("GiaoVien", "Vai trò giáo viên."),
        ("GiaSu", "Vai trò gia sư.")
    ];

    private readonly ApplicationDbContext _dbContext;

    public AuthorizationSchemaInitializer(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var connection = _dbContext.Database.GetDbConnection();

        await ExecuteAsync(connection, transaction, """
            CREATE TABLE IF NOT EXISTS VaiTro (
                MaVaiTro INTEGER PRIMARY KEY AUTOINCREMENT,
                TenVaiTro TEXT NOT NULL UNIQUE,
                MoTa TEXT NOT NULL DEFAULT '',
                LaHeThong INTEGER NOT NULL DEFAULT 0 CHECK (LaHeThong IN (0, 1))
            )
            """, cancellationToken);
        await ExecuteAsync(connection, transaction, """
            CREATE TABLE IF NOT EXISTS Quyen (
                MaQuyen INTEGER PRIMARY KEY AUTOINCREMENT,
                MaQuyenCode TEXT NOT NULL UNIQUE,
                TenQuyen TEXT NOT NULL,
                MoTa TEXT NOT NULL DEFAULT ''
            )
            """, cancellationToken);
        await ExecuteAsync(connection, transaction, """
            CREATE TABLE IF NOT EXISTS VaiTro_Quyen (
                MaVaiTro INTEGER NOT NULL,
                MaQuyen INTEGER NOT NULL,
                PRIMARY KEY (MaVaiTro, MaQuyen),
                FOREIGN KEY (MaVaiTro) REFERENCES VaiTro(MaVaiTro) ON DELETE CASCADE,
                FOREIGN KEY (MaQuyen) REFERENCES Quyen(MaQuyen) ON DELETE CASCADE
            )
            """, cancellationToken);
        await ExecuteAsync(connection, transaction, """
            CREATE TABLE IF NOT EXISTS TaiKhoan_VaiTro (
                MaTaiKhoan INTEGER NOT NULL,
                MaVaiTro INTEGER NOT NULL,
                PRIMARY KEY (MaTaiKhoan, MaVaiTro),
                FOREIGN KEY (MaTaiKhoan) REFERENCES TaiKhoan(MaTaiKhoan) ON DELETE CASCADE,
                FOREIGN KEY (MaVaiTro) REFERENCES VaiTro(MaVaiTro) ON DELETE CASCADE
            )
            """, cancellationToken);

        foreach (var role in SystemRoles)
        {
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT OR IGNORE INTO VaiTro (TenVaiTro, MoTa, LaHeThong)
                VALUES ($name, $description, 1)
                """,
                cancellationToken,
                ("$name", role.Name),
                ("$description", role.Description));
        }

        foreach (var permission in Permissions)
        {
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT OR IGNORE INTO Quyen (MaQuyenCode, TenQuyen, MoTa)
                VALUES ($code, $name, $description)
                """,
                cancellationToken,
                ("$code", permission.Code),
                ("$name", permission.Name),
                ("$description", permission.Description));
        }

        await ExecuteAsync(connection, transaction, """
            INSERT OR IGNORE INTO TaiKhoan_VaiTro (MaTaiKhoan, MaVaiTro)
            SELECT account.MaTaiKhoan, role.MaVaiTro
            FROM TaiKhoan account
            JOIN VaiTro role ON role.TenVaiTro = account.VaiTro
            """, cancellationToken);
        await ExecuteAsync(connection, transaction, """
            INSERT OR IGNORE INTO VaiTro_Quyen (MaVaiTro, MaQuyen)
            SELECT role.MaVaiTro, permission.MaQuyen
            FROM VaiTro role
            CROSS JOIN Quyen permission
            WHERE role.TenVaiTro = 'QuanLy'
            """, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        await _dbContext.Database.CloseConnectionAsync();
    }

    private static async Task ExecuteAsync(
        System.Data.Common.DbConnection connection,
        IDbContextTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
