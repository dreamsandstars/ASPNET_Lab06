# 📚 Secure Bookstore MVC - Lab06 Final Portal

**Secure Bookstore MVC** là hệ thống quản trị danh mục sách và cổng vận hành bán hàng bảo mật cao, được xây dựng trên nền tảng **ASP.NET Core 8.0 MVC** và **Entity Framework Core (SQLite)**. Dự án được phát triển theo cấu trúc chuẩn doanh nghiệp, tích hợp gói bảo mật nâng cao (Identity, CSRF Guard, XSS Encode, SQLi Parameterization, Safe Uploads), hệ thống ghi nhận lịch sử kiểm toán chuyên sâu (Audit Trails), giám sát sức khỏe (Health Checks) và chuẩn hóa API (RFC 7807 Problem Details).

### 📊 Sơ đồ Pipeline Hệ thống (System Request Pipeline Diagram)
![Sơ đồ Pipeline Hệ thống](image/asp_pipeline.png)

---

## 🛠️ Hướng dẫn Khởi chạy (How to Run)

### 1. Yêu cầu Hệ thống (Prerequisites)
*   **.NET 8.0 SDK** trở lên.
*   Công cụ EF Core CLI (`dotnet-ef`).

### 2. Các bước Khởi động (Startup Steps)
1.  Khôi phục các thư viện NuGet phụ thuộc:
    ```bash
    dotnet restore
    ```
2.  Cập nhật cơ sở dữ liệu và tự động Seed dữ liệu mẫu (SQLite):
    ```bash
    dotnet ef database update
    ```
3.  Khởi chạy ứng dụng:
    ```bash
    dotnet run --urls "http://localhost:5035"
    ```
4.  Truy cập hệ thống tại: **[http://localhost:5035](http://localhost:5035)**

---

## 🔑 Tài khoản Demo & Phân quyền (Demo Accounts & Authorization Matrix)

Hệ thống được cấu hình tự động tạo sẵn 3 tài khoản demo ứng với 3 vai trò khác nhau trên startup ([DbInitializer.cs](file:///home/ho-minh-quan/Documents/ASPNET-Lab06/Data/DbInitializer.cs#L29-L53)):

| Tài khoản (Email) | Mật khẩu (Password) | Vai trò (Role) | Phạm vi Quyền hạn (Permissions) |
| :--- | :--- | :--- | :--- |
| **admin@bookstore.test** | `Admin@123` | **Admin** | Toàn quyền hệ thống: CRUD danh mục, xem/xuất Audit Logs, thay đổi ảnh bìa, hủy đơn hàng, phục hồi thùng rác. |
| **staff@bookstore.test** | `Staff@123` | **Staff** | Quyền vận hành: Xem danh mục, điều chỉnh số lượng tồn kho (Adjust Stock), hủy đơn hàng. Bị chặn sửa giá sách, xóa/khôi phục sách và xem logs hệ thống. |
| **user@bookstore.test** | `User@123` | **User** | Người dùng đã đăng nhập: Xem catalog sách, thực hiện giao dịch mua sách. Bị chặn khỏi tất cả các trang quản trị. |

---

## 🔄 Chuyển đổi Bài toán (Domain Mapping Details)

Để đáp ứng yêu cầu chuyển đổi bài toán so với mẫu mặc định (Mini Shop / Products), toàn bộ thực thể và các chức năng đã được đổi tên tương ứng với hệ thống Nhà sách bảo mật:
*   `Product` (Sản phẩm) $\rightarrow$ **[Book.cs](file:///home/ho-minh-quan/Documents/ASPNET-Lab06/Models/Book.cs)**
*   `SKU` (Mã sản phẩm) $\rightarrow$ **`ISBN`** (Mã tiêu chuẩn quốc tế của sách)
*   `Price` (Giá) $\rightarrow$ **`Price`** (Giá bán sách)
*   `StockQuantity` (Số lượng tồn kho) $\rightarrow$ **`StockQuantity`** (Số lượng sách còn lại)
*   `Product Image` (Ảnh sản phẩm) $\rightarrow$ **`ImageUrl`** (Ảnh bìa sách)
*   `CanManageProduct` $\rightarrow$ **`CanManageBook`** (Policy quản lý danh mục sách dành riêng cho Admin)

---

## 🛡️ Hệ thống Bảo mật & Gói Cộng điểm (Security Pack & Extra Features)

### 1. Cơ chế Xác thực & Lockout (Identity Security)
*   **Cookie Authentication**: Cấu hình phiên HttpOnly bảo mật cao, Same-Site cookie và chuyển hướng an toàn về đường dẫn chỉ định khi chưa đăng nhập.
*   **[ĐIỂM CỘNG] Khóa tài khoản (Account Lockout)**: Thiết lập tối đa **5 lần đăng nhập sai** liên tiếp sẽ tự động khóa tài khoản trong **15 phút**. Sự kiện khóa tài khoản được tự động lưu vết vào hệ thống Audit Log (`Action: AccountLockout`).

### 2. Phân quyền Dựa trên Policy (Policy-Based Authorization)
Hệ thống sử dụng 4 chính sách bảo mật độc lập được khai báo tại [Program.cs:L45-54](file:///home/ho-minh-quan/Documents/ASPNET-Lab06/Program.cs#L45-L54):
*   `CanViewBook`: Cho phép mọi người dùng đã xác thực xem thông tin.
*   `CanManageBook`: Chỉ cho phép **Admin** thêm, sửa, xóa mềm, khôi phục sách.
*   `CanAdjustStock`: Cho phép **Admin & Staff** cộng/trừ số lượng tồn kho của sách.
*   `CanUploadBookCover`: Chỉ cho phép **Admin** tải lên ảnh bìa mới thay thế.

### 3. [ĐIỂM CỘNG] Xuất Audit Log ra CSV an toàn (Authorized Audit Log Export)
*   Cổng Audit Log (`/AuditLogs`) được bảo vệ nghiêm ngặt chỉ Admin mới có quyền xem.
*   Trang bị tính năng **Export CSV** màu Teal nổi bật, tự động áp dụng bộ lọc hiện tại của Admin (Username, Action, Result, Date Range) và tải về tệp tin `.csv` an toàn, đồng thời ghi vết kiểm toán hành vi xuất dữ liệu (`Action: ExportAuditLogs`).

### 4. [ĐIỂM CỘNG] Giao dịch Hủy đơn và Hoàn trả tồn kho (Order Cancellation Transaction)
*   Khi đơn hàng bị hủy bởi Admin hoặc Staff thông qua phương thức POST tại `/Orders/Cancel/{id}`, hệ thống sẽ kích hoạt một **EF Core Transaction** (`Database.BeginTransactionAsync`).
*   Hệ thống tự động cộng ngược số lượng sách đã mua vào `StockQuantity` của từng cuốn sách tương ứng, đổi tên khách hàng của Order thành `[Cancelled] CustomerName` để lưu giữ thông tin trạng thái đơn hàng an toàn, ghi nhận log và thực hiện Commit. Nếu có bất kỳ lỗi nào xảy ra trong quá trình hoàn kho, giao dịch sẽ tự động Rollback để tránh sai lệch số lượng tồn kho thực tế.

### 5. Thay ảnh sản phẩm an toàn (Safe Image Replacement)
*   Action `ReplaceBookCover` chỉ cho phép lưu file mới khi thỏa mãn định dạng whitelist (`.jpg, .jpeg, .png, .webp`) và nhỏ hơn 2MB. Tên file được đổi ngẫu nhiên dạng `Guid.NewGuid()`.
*   File ảnh cũ chỉ bị xóa khỏi ổ đĩa **sau khi** database lưu thành công. Nếu ghi DB lỗi, tệp ảnh mới tải lên sẽ tự động bị xóa bỏ để tránh rác ổ đĩa và dữ liệu sách được phục hồi trạng thái ảnh cũ (Rollback File).
*   Trang bị kiểm tra Path Traversal để đảm bảo tệp tin không ghi đè vào các thư mục hệ thống nhạy cảm.

### 6. Chống CSRF, XSS và SQL Injection
*   **Anti-CSRF**: Mọi form gửi dữ liệu thay đổi trạng thái (như Đăng xuất, Xóa sách, Phục hồi, Đặt hàng, Hủy đơn) đều bắt buộc đính kèm token ẩn qua Tag Helpers và kiểm tra bằng attribute `[ValidateAntiForgeryToken]` trên server.
*   **Anti-XSS**: Tất cả các trường dữ liệu do người dùng nhập hiển thị lại trên View đều sử dụng cơ chế HTML-encoding tự động của Razor. Tránh tuyệt đối việc sử dụng `@Html.Raw` trên input người dùng.
*   **Anti-SQLi**: Sử dụng các biểu thức LINQ chuyển dịch thành Parameterized Queries, triệt tiêu nguy cơ tiêm mã SQL.

---

## 📊 Giám sát Hệ thống & Chuẩn hóa API (Observability & API)

### 1. Endpoint Health Check
*   `/health/live`: Kiểm tra tiến trình ứng dụng có hoạt động ổn định hay không (Liveness).
*   `/health/ready`: Thực thi kiểm tra trực tiếp kết nối cơ sở dữ liệu SQLite (Readiness).

### 2. Chuẩn hóa API (RFC 7807 Problem Details)
*   GET `/api/books/{id}`: Trả về chi tiết sách. Nếu ID không tồn tại, trả về Problem Details lỗi 404 có mã `BOOK_NOT_FOUND` kèm `traceId`.
*   GET `/api/books/search?keyword=...`: Tìm kiếm sách. Nếu keyword trống hoặc dài quá 100 ký tự $\rightarrow$ Trả về **`ValidationProblemDetails` (HTTP 400)**. Nếu không có kết quả $\rightarrow$ Trả về **`ProblemDetails` (HTTP 404)** có `errorCode: "NO_BOOKS_FOUND"`.

### 3. Che giấu thông tin nội bộ (Exception Shielding)
*   Khi chạy ứng dụng ở môi trường Production (`ASPNETCORE_ENVIRONMENT = Production`), mọi ngoại lệ unhandled 500 sẽ được chuyển hướng về trang lỗi thân thiện chứa mã định danh sự kiện `RequestId` để liên hệ admin đối soát, đảm bảo che giấu hoàn toàn ConnectionString, StackTrace hay các lỗi câu lệnh SQL thô.
