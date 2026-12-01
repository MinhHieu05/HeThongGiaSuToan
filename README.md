# HỆ THỐNG TÌM KIẾM VÀ QUẢN LÝ THÔNG TIN GIÁO VIÊN – GIA SƯ TOÁN HỌC
## 0. Xem thông tin đăng nhập của dự án
Tài khoản mẫu trong database:
- giaovien01
- giasu01
- quanly01
Không thể khôi phục mật khẩu gốc từ giá trị đã băm. Một số database mẫu dùng giá trị `DEMO_HASH_*`, đây không phải mật khẩu hợp lệ. Tài khoản quản lý đang hoạt động đăng nhập bằng mật khẩu đã đặt; giáo viên/gia sư mới có thể kích hoạt bằng OTP email hoặc chờ quản trị viên duyệt.

## 1. Giới thiệu dự án

**Tên dự án:** Hệ thống tìm kiếm và quản lý thông tin giáo viên – gia sư Toán học.

**Mục đích:** Xây dựng một website hỗ trợ người học tìm kiếm, tra cứu thông tin giáo viên và gia sư Toán học; đồng thời hỗ trợ giáo viên, gia sư quản lý hồ sơ cá nhân, thông tin chuyên môn và tiếp nhận yêu cầu đăng ký học.

Dự án được thực hiện với mục đích học tập, vận dụng kiến thức về phân tích thiết kế hệ thống, cơ sở dữ liệu và lập trình web.

## 2. Mục tiêu hệ thống

- Xây dựng nền tảng tra cứu giáo viên và gia sư Toán học.
- Hỗ trợ tìm kiếm theo tên, khu vực, trình độ, lớp học, hình thức giảng dạy và học phí.
- Cho phép giáo viên, gia sư đăng ký và quản lý hồ sơ.
- Hỗ trợ học viên gửi yêu cầu đăng ký học mà không cần tạo tài khoản.
- Hỗ trợ người quản lý kiểm duyệt hồ sơ và quản lý hoạt động hệ thống.
- Xây dựng website có giao diện thân thiện, dễ sử dụng và tương thích với nhiều thiết bị.

## 3. Công nghệ sử dụng

| Thành phần | Công nghệ |
|---|---|
| Ngôn ngữ lập trình | C# |
| Framework | ASP.NET Core MVC |
| ORM | Entity Framework Core |
| Cơ sở dữ liệu | SQLite |
| Giao diện | HTML, CSS, Bootstrap |
| JavaScript | JavaScript |
| IDE | Visual Studio Code |
| Quản lý cơ sở dữ liệu | DBeaver |
| Quản lý mã nguồn | Git, GitHub |

## 4. Các tác nhân của hệ thống

### 4.1. Khách truy cập

Không cần tài khoản.

- Xem trang chủ.
- Tìm kiếm giáo viên, gia sư.
- Lọc và xem thông tin hồ sơ.
- Xem thông tin chuyên môn.
- Gửi yêu cầu đăng ký học.

### 4.2. Giáo viên

- Đăng ký và chọn kích hoạt bằng OTP email hoặc chờ quản trị viên duyệt quyền truy cập.
- Đăng nhập, đăng xuất.
- Quản lý thông tin cá nhân.
- Quản lý thông tin chuyên môn.
- Cập nhật kinh nghiệm và học phí.
- Lựa chọn lớp học có thể giảng dạy.
- Lựa chọn hình thức giảng dạy.
- Theo dõi yêu cầu đăng ký học liên quan đến hồ sơ của mình.

### 4.3. Gia sư

Có các chức năng tương tự Giáo viên, bao gồm quản lý tài khoản, hồ sơ cá nhân, thông tin chuyên môn và yêu cầu đăng ký học.

### 4.4. Quản lý

- Quản lý tài khoản.
- Khóa và mở khóa tài khoản.
- Quản lý hồ sơ.
- Duyệt hoặc từ chối hồ sơ.
- Quản lý danh sách lớp học.
- Quản lý hình thức giảng dạy.
- Quản lý yêu cầu đăng ký học.

### 4.5. Học viên

Học viên không cần tài khoản. Khi đăng ký học, học viên cung cấp họ tên, số điện thoại, email (nếu có), lớp học và nội dung yêu cầu.

## 5. Các chức năng chính

1. Quản lý tài khoản.
2. Đăng ký, đăng nhập và đăng xuất.
3. Quản lý duyệt hoặc từ chối quyền truy cập tài khoản mới.
4. Quên và đặt lại mật khẩu bằng mã OTP email.
5. Quản lý hồ sơ cá nhân.
6. Quản lý thông tin chuyên môn.
7. Quản lý lớp học có thể giảng dạy.
8. Quản lý hình thức giảng dạy.
9. Tìm kiếm và lọc giáo viên, gia sư.
10. Xem chi tiết hồ sơ.
11. Gửi yêu cầu đăng ký học.
12. Quản lý và kiểm duyệt hồ sơ.
13. Quản lý yêu cầu đăng ký học.

## 6. Cơ sở dữ liệu

**Tên database:** `HeThongGiaSuToan.db`

**Hệ quản trị:** SQLite.

**Vị trí database trong dự án:**

`Data/HeThongGiaSuToan.db`

Cơ sở dữ liệu đã được tạo trước bằng DBeaver và có 9 bảng:

| STT | Tên bảng | Mục đích |
|---|---|---|
| 1 | TaiKhoan | Lưu thông tin tài khoản |
| 2 | HoSoCaNhan | Lưu thông tin cá nhân |
| 3 | ThongTinChuyenMon | Lưu thông tin chuyên môn |
| 4 | LopHoc | Danh mục lớp học |
| 5 | HoSo_LopHoc | Liên kết hồ sơ với lớp học |
| 6 | HinhThucGiangDay | Danh mục hình thức giảng dạy |
| 7 | HoSo_HinhThuc | Liên kết hồ sơ với hình thức giảng dạy |
| 8 | DangKyHoc | Lưu yêu cầu đăng ký học |
| 9 | MaXacThuc | Lưu thông tin mã OTP đã được mã hóa |

**Nguyên tắc:** Website phải kết nối và sử dụng database hiện có, không tự tạo database mới hoặc tạo lại các bảng.

## 7. Cấu trúc dự án dự kiến

```text
HeThongGiaSuToan.Web/
├── Controllers/
├── Models/
├── Data/
│   ├── ApplicationDbContext.cs
│   └── HeThongGiaSuToan.db
├── Views/
├── ViewModels/
├── Services/
├── wwwroot/
│   ├── css/
│   ├── js/
│   └── images/
├── Program.cs
├── appsettings.json
└── HeThongGiaSuToan.Web.csproj
```

## 8. Yêu cầu về giao diện

- Sử dụng Bootstrap để xây dựng giao diện.
- Ngôn ngữ hiển thị: Tiếng Việt.
- Thiết kế đơn giản, hiện đại, phù hợp với lĩnh vực giáo dục.
- Có thanh điều hướng và chân trang.
- Có trang chủ, trang tìm kiếm, trang chi tiết hồ sơ.
- Có các giao diện đăng ký, đăng nhập và quản lý.
- Hiển thị thông báo khi thao tác thành công hoặc thất bại.
- Hỗ trợ máy tính, máy tính bảng và điện thoại.

## 9. Yêu cầu bảo mật

- Không lưu mật khẩu dạng văn bản thuần.
- Sử dụng phương pháp hash mật khẩu an toàn.
- OTP phải được hash trước khi lưu.
- Kiểm tra trạng thái tài khoản khi đăng nhập.
- Phân quyền ở phía máy chủ.
- Kiểm tra quyền sở hữu hồ sơ khi cập nhật dữ liệu.
- Kiểm tra dữ liệu đầu vào.
- Không để lộ thông tin SMTP và thông tin nhạy cảm.
- Sử dụng Anti-forgery Token cho các biểu mẫu thay đổi dữ liệu.

## 10. Nguyên tắc phát triển dự án

- Ưu tiên sử dụng cấu trúc MVC.
- Tận dụng các thành phần và thư viện đã có.
- Hạn chế cài đặt package không cần thiết.
- Không xây dựng kiến trúc quá phức tạp.
- Không tự ý thay đổi thiết kế cơ sở dữ liệu.
- Không tạo thêm bảng nếu chưa được chấp thuận.
- Không sử dụng Migration để tự ý thay đổi database.
- Kiểm tra và build dự án sau mỗi giai đoạn phát triển.
- Ưu tiên code rõ ràng, dễ hiểu và dễ bảo trì.

### Quy định đặc biệt về database

Database `Data/HeThongGiaSuToan.db` là database hiện có và phải được giữ nguyên.

Copilot không được tự ý:

- Tạo database SQLite mới.
- Xóa hoặc tạo lại các bảng.
- Xóa dữ liệu mẫu.
- Đổi tên bảng hoặc cột.
- Thay đổi khóa chính, khóa ngoại.
- Chạy lệnh Migration làm thay đổi cấu trúc database.
- Ghi đè file database.

Mọi thay đổi có khả năng ảnh hưởng đến database phải được giải thích, sao lưu và chờ sự đồng ý của người dùng.

## 11. Phạm vi không triển khai

Để phù hợp với quy mô dự án học tập, hệ thống không tập trung vào các chức năng:

- Thanh toán trực tuyến.
- Chat thời gian thực.
- Gọi video trực tuyến.
- Hệ thống thông báo phức tạp.
- Ứng dụng di động riêng biệt.

## 12. Định hướng phát triển

Dự án được triển khai theo từng giai đoạn:

1. Kiểm tra dự án và cơ sở dữ liệu.
2. Kết nối SQLite với ASP.NET Core MVC.
3. Xây dựng giao diện cơ bản.
4. Xây dựng chức năng tìm kiếm.
5. Xây dựng chức năng tài khoản và xác thực.
6. Xây dựng chức năng quản lý hồ sơ.
7. Xây dựng chức năng đăng ký học.
8. Xây dựng khu vực quản lý.
9. Kiểm thử và sửa lỗi.
10. Hoàn thiện và viết tài liệu hướng dẫn.

---

**Trạng thái:** Các chức năng thuộc 10 giai đoạn đã được triển khai trên database hiện có. Việc gửi email đầu-cuối vẫn cần SMTP hợp lệ; hướng dẫn cấu hình ở trên.

## 13. Chạy ứng dụng

Yêu cầu .NET SDK 10.0 trở lên. Từ thư mục dự án, chạy:

```bash
dotnet run --project HeThongGiaSuToan.Web/HeThongGiaSuToan.Web.csproj
```

Ứng dụng mặc định sử dụng database tại `HeThongGiaSuToan.Web/Data/HeThongGiaSuToan.db`. Khi khởi động, ứng dụng tạo bổ sung các bảng vai trò/quyền nếu chưa có và ánh xạ các tài khoản hiện hữu vào vai trò tương ứng. Các bảng nghiệp vụ hiện có không bị dựng lại. Có thể đặt đường dẫn database khác bằng biến môi trường `Database__Path`.

### Vai trò và phân quyền

- Quản lý vai trò tại `/Roles`; mỗi vai trò có thể được gán một hoặc nhiều quyền có sẵn của hệ thống.
- Gán vai trò trong trang quản lý tài khoản. Thay đổi quyền được đọc trực tiếp từ database nên có hiệu lực ngay ở yêu cầu tiếp theo.
- Các quyền quản trị khả dụng gồm xem bảng điều khiển, quản lý tài khoản, hồ sơ, danh mục, yêu cầu học và vai trò. Nhóm tài khoản gốc (`GiaoVien`/`GiaSu`/`QuanLy`) vẫn được giữ cho các chức năng nghiệp vụ hiện có.
- Các vai trò hệ thống `QuanLy`, `GiaoVien`, `GiaSu` được tạo sẵn; không thể xóa hoặc đổi tên.
- Người quản lý hiện hữu được cấp toàn bộ quyền quản trị khi cập nhật database lần đầu.
- Không thể tự sửa vai trò của tài khoản đang đăng nhập hoặc xóa/thu hồi quyền quản lý vai trò cuối cùng đang hoạt động.

Để tạo tài khoản quản lý đầu tiên hoặc bổ sung quản lý, dừng ứng dụng rồi chạy công cụ cục bộ:

```bash
dotnet run --project tools/AdminBootstrap -- <email> <username>
```

Công cụ yêu cầu nhập mật khẩu mới hai lần bằng dấu `*` (không hiển thị mật khẩu), tối thiểu 12 ký tự, băm bằng ASP.NET Identity và gán vai trò quản lý. Không truyền mật khẩu qua tham số dòng lệnh. Vì mật khẩu đã gửi trong cuộc trò chuyện, hãy chọn mật khẩu mới thay vì dùng lại mật khẩu đó.

Các tài khoản mẫu có giá trị `DEMO_HASH_*` trong cột mật khẩu không có mật khẩu đăng nhập hợp lệ. Không thể dùng chính chuỗi hash làm mật khẩu hoặc khôi phục mật khẩu gốc. Dừng ứng dụng, rồi đặt mật khẩu mới cho một tài khoản hiện có bằng tiện ích cục bộ:

```bash
dotnet run --project tools/AdminBootstrap -- reset-password <username-or-email>
```

Tiện ích chỉ thay mật khẩu sau khi nhập lại xác nhận trong terminal; giữ nguyên trạng thái và vai trò của tài khoản. Có thể dùng cách này để khôi phục tài khoản quản lý hiện hữu hoặc đặt mật khẩu cho tài khoản mẫu. Các tài khoản `GiaoVien`/`GiaSu` vẫn cần ở trạng thái được quản lý duyệt mới có thể đăng nhập.

### Cấu hình gửi email

SMTP được dùng để gửi OTP khi người đăng ký chọn cách kích hoạt bằng email và khi đặt lại mật khẩu. OTP đăng ký hợp lệ kích hoạt tài khoản ngay; lựa chọn quản trị viên duyệt không yêu cầu OTP. Việc xác thực dùng các trạng thái và bảng hiện có, không thay đổi cấu trúc database. Mã OTP có hiệu lực 5 phút và có giới hạn gửi lại. Cấu hình bằng biến môi trường, không ghi mật khẩu SMTP vào mã nguồn, `appsettings.json` hoặc commit:

| Biến môi trường | Mô tả |
|---|---|
| `Email__SmtpHost` | Máy chủ SMTP |
| `Email__SmtpPort` | Cổng SMTP |
| `Email__UserName` | Tài khoản SMTP |
| `Email__Password` | Mật khẩu hoặc app password SMTP |
| `Email__FromAddress` | Địa chỉ gửi |
| `Email__FromName` | Tên hiển thị người gửi (tùy chọn) |
| `Email__UseSsl` | `false` dùng STARTTLS (cổng 587); `true` dùng SSL ngay khi kết nối (cổng 465) |

#### Gmail / Google Workspace

1. Bật Xác minh 2 bước cho tài khoản Google gửi thư.
2. Tạo App Password trong phần bảo mật tài khoản Google; dùng App Password, không dùng mật khẩu đăng nhập Google.
3. Trong terminal macOS dùng để chạy ứng dụng, cấu hình SMTP (thay email người gửi bằng địa chỉ Gmail của bạn):

```zsh
export Email__SmtpHost=smtp.gmail.com
export Email__SmtpPort=587
export Email__UserName='your-account@gmail.com'
export Email__FromAddress='your-account@gmail.com'
export Email__FromName='Gia Su Toan'
export Email__UseSsl=false
read -s 'Email__Password?Nhap Gmail App Password (khong khoang trang): '
printf '\n'
export Email__Password
dotnet run --project HeThongGiaSuToan.Web/HeThongGiaSuToan.Web.csproj
```

Trên cổng 587, ứng dụng dùng STARTTLS. Nếu dùng cổng 465, đặt `Email__SmtpPort=465` và `Email__UseSsl=true`. Các biến chỉ tồn tại trong phiên terminal hiện tại; cần cấu hình lại khi mở terminal mới. Không gửi App Password qua chat hoặc lưu vào repository.

### Chức năng đã triển khai

- Khách truy cập có thể tìm/lọc gia sư đã duyệt, xem hồ sơ và gửi yêu cầu học.
- Khi đăng ký, giáo viên/gia sư chọn OTP để kích hoạt ngay sau xác thực hoặc chờ quản trị viên duyệt/từ chối; cả hai cách dùng trạng thái và bảng hiện có, không yêu cầu migration.
- Trang đăng nhập/đăng ký và khôi phục tài khoản có bố cục riêng; thanh điều hướng sau đăng nhập hiển thị chức năng theo vai trò.
- Sau khi đăng nhập, tài khoản `QuanLy` được chuyển thẳng đến trang chủ; các tài khoản khác có quyền quản trị được chuyển đến chức năng quản lý đầu tiên có quyền truy cập; giáo viên/gia sư được chuyển đến trang hồ sơ và các chức năng tài khoản.
- Nút **Đăng xuất** luôn hiển thị trên thanh điều hướng khi đã đăng nhập; thao tác đăng xuất dùng POST có Anti-forgery Token.
- Giáo viên/gia sư có thể quản lý hồ sơ, chuyên môn, học phí, lớp và hình thức dạy; ảnh đại diện hỗ trợ JPG, PNG, WebP tối đa 2 MB.
- Yêu cầu học được lưu ở trạng thái `ChoXacNhan`; gia sư có thể xác nhận hoặc từ chối yêu cầu thuộc hồ sơ của mình.
- Quản lý có thể duyệt/từ chối tài khoản mới, khóa/mở khóa tài khoản, duyệt/từ chối hồ sơ, quản lý danh mục và cập nhật trạng thái yêu cầu học.
- Khi tài khoản bị khóa, phiên đăng nhập hiện tại bị thu hồi ở lần xác thực cookie kế tiếp; hồ sơ của tài khoản không hoạt động không xuất hiện công khai.
- Mọi thay đổi hồ sơ cá nhân, chuyên môn hoặc lựa chọn dạy đưa trạng thái duyệt về `ChoDuyet`.

Các quyền quản trị được kiểm tra ở phía máy chủ. Các thao tác ghi dùng Anti-forgery Token. Cập nhật vai trò thêm bốn bảng `VaiTro`, `Quyen`, `VaiTro_Quyen` và `TaiKhoan_VaiTro`; các bảng nghiệp vụ hiện có không bị sửa đổi.
