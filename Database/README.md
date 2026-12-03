# Database — QL_ThoiTrangTreEm

Script chuẩn: [`QL_ThoiTrangTreEm.sql`](QL_ThoiTrangTreEm.sql) · Schema v1.0 · Owner: **Sử**

## 1. Import database

**Cách 1 — SSMS (khuyến nghị):**

1. Mở SQL Server Management Studio, kết nối SQL Server (`.`, `.\SQLEXPRESS` hoặc `localhost`).
2. `File → Open → File...` chọn `QL_ThoiTrangTreEm.sql`.
3. Nhấn `Execute (F5)`. Script tự tạo database, bảng, ràng buộc, chỉ mục và dữ liệu mẫu.
4. Kiểm tra: chạy các câu `SELECT COUNT(*)` ở cuối file (đã ghi kết quả mong đợi trong comment).

**Cách 2 — sqlcmd:**

```powershell
sqlcmd -S .\SQLEXPRESS -E -i "Database\QL_ThoiTrangTreEm.sql"
```

## 2. Đặc điểm script

- **Chạy lại được nhiều lần**: database chỉ tạo nếu chưa có; các bảng bị drop theo thứ tự phụ thuộc
  rồi tạo lại và seed lại. Phù hợp khi cần reset dữ liệu demo.
- Có đầy đủ **PK/FK, UNIQUE, CHECK, DEFAULT, INDEX**.
- Dữ liệu mẫu: 7 users, 10 categories (3 cha + 7 con), 41 products, 159 variants, 41 images, 4 promotions, 48 orders
  (07–11/2026, đủ 5 trạng thái) để trang doanh thu có số liệu theo tháng.

## 3. Tài khoản demo (seed)

| Vai trò | Username | Password | Ghi chú |
|---|---|---|---|
| Admin | `admin` | `admin123` | Role = Admin |
| Khách hàng | `khachhang1` | `123456` | Có đơn ở nhiều trạng thái |
| Khách hàng | `khachhang2` | `123456` | Có đơn ở nhiều trạng thái |
| Khách hàng | `lethuha`, `phamquocbao`, `vongocmai`, `dangminhkhoa` | `123456` | Khách hàng khác |

Mật khẩu lưu dạng SHA-256 hex chữ hoa. SQL sinh bằng `CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'admin123'), 2)`.
Code C# phải dùng đúng cách băm tương ứng:

```csharp
public static string ToSha256(string input)
{
    using (var sha = System.Security.Cryptography.SHA256.Create())
    {
        var bytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
        return BitConverter.ToString(bytes).Replace("-", ""); // hex CHỮ HOA
    }
}
```

## 4. Connection string (Web.config)

```xml
<connectionStrings>
  <add name="QL_ThoiTrangTreEmEntities"
       connectionString="metadata=res://*/Models.QL_ThoiTrangTreEm.csdl|res://*/Models.QL_ThoiTrangTreEm.ssdl|res://*/Models.QL_ThoiTrangTreEm.msl;provider=System.Data.SqlClient;provider connection string=&quot;data source=.;initial catalog=QL_ThoiTrangTreEm;integrated security=True;trustservercertificate=True;MultipleActiveResultSets=True;App=EntityFramework&quot;"
       providerName="System.Data.EntityClient" />
</connectionStrings>
```

- SQL Server Express: đổi `data source=.` thành `data source=.\SQLEXPRESS`.
- Đây là chuỗi kết nối **EF Database First** (dạng `metadata=res://...`). Không thay bằng chuỗi `System.Data.SqlClient` thường, nếu không sẽ lỗi `UnintentionalCodeFirstException`.

- **Không** commit connection string có mật khẩu thật / tài khoản cá nhân lên repo public.

## 5. Ảnh sản phẩm

- 41 ảnh **chụp thật** đã cắt vuông 800×800 nằm sẵn trong `src/KidsFashionStore/Content/images/products/`
  (tên file `<slug>-01.jpg`, khớp cột `MainImage` trong script).
- Nguồn: bộ dữ liệu **Clothing dataset** của Alexey Grigorev, giấy phép **CC0 1.0 (public domain)** –
  https://github.com/alexeygrigorev/clothing-dataset (chỉ chọn ảnh quần áo trẻ em, bỏ ảnh có nhân vật bản quyền).
- Admin upload thêm ảnh ở trang Quản lý sản phẩm; file lưu cùng thư mục.

## 6. Quy trình đổi schema

1. Tạo issue mô tả thay đổi.
2. Sử cập nhật `QL_ThoiTrangTreEm.sql` (giữ khả năng chạy lại từ đầu).
3. Ghi changelog tại [`../docs/THIET_KE_DATABASE.md`](../docs/THIET_KE_DATABASE.md) mục 6.
4. Cập nhật EF model (`.edmx`) + ViewModel và thông báo nhóm trước khi merge.

> Trước khi merge thay đổi DB: backup schema + build lại solution (quy tắc nhóm).
