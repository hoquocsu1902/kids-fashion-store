# KidsFashionStore — Website quản lý mặt hàng thời trang trẻ em

> Đồ án môn **Lập trình Web** — Trường ĐH Công Thương TP.HCM (HUIT), Khoa Công nghệ Thông tin.
> Phiên bản kế hoạch: 1.0 · Baseline: 15/09/2026

Website bán và quản lý mặt hàng thời trang trẻ em gồm 2 khu vực:

- **Khách hàng:** xem danh mục, tìm kiếm/lọc/sắp xếp sản phẩm, xem chi tiết (size – màu – tồn kho),
  giỏ hàng, đăng ký/đăng nhập, đặt hàng, xem lịch sử đơn.
- **Admin:** CRUD danh mục/sản phẩm/biến thể/hình ảnh, quản lý đơn hàng và trạng thái,
  khuyến mãi, thống kê doanh thu, Web API sản phẩm.

## Thành viên & phân công

| Thành viên | MSSV | GitHub | Module chính |
|---|---|---|---|
| Trần Nhật Huy | 2001240182 | *(cập nhật)* | Customer UI: layout, home, product list/search/filter, product detail, account UI, CSS |
| Hồ Quốc Sử | 2001240412 | [@hoquocsu1902](https://github.com/hoquocsu1902) | Database/ERD, EF Model, Auth + Session, Cart, Checkout/Order, Integration |
| Võ Ngọc Tú | 2001240534 | *(cập nhật)* | Admin: layout/dashboard, CRUD Category/Product/Variant/Image, Order management, Promotion, Revenue, Web API |

Chi tiết phân công, ma trận trách nhiệm và điểm giao tiếp: [`docs/PHAN_CONG.md`](docs/PHAN_CONG.md).

## Chức năng đã cài đặt

**Khách hàng:** trang chủ (danh mục nổi bật, khuyến mãi, sản phẩm mới) · menu danh mục 2 cấp từ CSDL ·
tìm kiếm không phân biệt dấu · lọc bé trai/bé gái, khoảng giá · sắp xếp · phân trang · chi tiết sản phẩm
(ảnh, size – màu – tồn kho, sản phẩm liên quan) · giỏ hàng Session (cộng dồn, kiểm tra tồn kho, tự cập nhật giá)
· Mua ngay · đặt hàng 4 bước: chọn giao hàng (tiêu chuẩn miễn phí / nhanh 30.000 ₫) và thanh toán
(COD / chuyển khoản) → **xác nhận đơn** → lưu trong transaction (trừ tồn kho) · lịch sử, chi tiết, hủy đơn · đăng ký, đăng nhập,
hồ sơ cá nhân, đổi mật khẩu · trang 404 thân thiện.

**Giao diện khách hàng:** tông pastel hồng – xanh, font Nunito (có đủ dấu tiếng Việt, nhúng sẵn trong
`Content/fonts`, không cần Internet) · banner ảnh sản phẩm thật · thanh lọc bên trái · chọn size – màu dạng ô bấm ·
giỏ hàng và đặt hàng 3 bước · khu vực tài khoản có menu riêng · icon SVG nhúng (`Helpers/Icon.cs`) · responsive cho điện thoại.

**Quản trị (`/Admin`, tài khoản `admin`):** tổng quan · CRUD danh mục · CRUD sản phẩm, biến thể, hình ảnh ·
quản lý đơn hàng theo luồng trạng thái · khuyến mãi · thống kê doanh thu · Web API `/api/products`.

## Công nghệ

| Thành phần | Lựa chọn |
|---|---|
| Mô hình | ASP.NET MVC 5 — .NET Framework |
| Ngôn ngữ | C# |
| Giao diện | Razor (.cshtml) + Bootstrap + CSS + JavaScript/jQuery |
| CSDL | Microsoft SQL Server |
| ORM | Entity Framework (Database First) + LINQ |
| Trạng thái | Session cho User / Role / Cart |
| API | ASP.NET Web API — Product API (GET/POST/PUT/DELETE) |
| Quản lý source | Git + GitHub |

## Cấu trúc repository

```
kids-fashion-store/
├── README.md                  # file này
├── CONTRIBUTING.md            # quy trình git, branch, commit, review
├── .gitignore / .gitattributes / .editorconfig
├── .github/                   # issue template, pull request template, CODEOWNERS
├── Database/
│   ├── QL_ThoiTrangTreEm.sql  # script tạo DB + dữ liệu mẫu (chạy lại được)
│   └── README.md              # hướng dẫn import database
├── docs/
│   ├── CHARTER.md             # project charter (deliverable Tuần 1)
│   ├── KE_HOACH_DU_AN.md      # tóm tắt kế hoạch đồ án (baseline v1.0)
│   ├── PHAN_CONG.md           # phân công chi tiết + ma trận trách nhiệm
│   ├── THIET_KE_DATABASE.md   # thiết kế CSDL, ERD, quy ước dữ liệu, change log
│   └── KIEM_THU.md            # smoke test, test biên, checklist, kịch bản demo
└── src/                       # solution Visual Studio (nhóm tạo trên máy Windows)
    └── KidsFashionStore/
        ├── KidsFashionStore.sln
        ├── App_Start/  Controllers/  Models/  Views/
        ├── Content/    Scripts/      Global.asax  Web.config
```

> **Lưu ý:** cần Visual Studio trên Windows để build (.NET Framework 4.8). Xem [`src/README.md`](src/README.md).
