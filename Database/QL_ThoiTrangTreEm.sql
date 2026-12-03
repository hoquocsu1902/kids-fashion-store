/* =====================================================================
   ĐỒ ÁN LẬP TRÌNH WEB - WEBSITE QUẢN LÝ MẶT HÀNG THỜI TRANG TRẺ EM
   ---------------------------------------------------------------------
   File     : QL_ThoiTrangTreEm.sql
   Mô tả    : Tạo database + 9 bảng + ràng buộc + chỉ mục + dữ liệu mẫu (ảnh thật CC0)
   Phiên bản: v1.1 (thêm PaymentMethod, ShippingMethod, ShippingFee cho Orders)
   Owner    : Hồ Quốc Sử (2001240412)
   ---------------------------------------------------------------------
   HƯỚNG DẪN : Mở bằng SSMS -> Execute (F5). Script CHẠY LẠI ĐƯỢC:
               database chỉ tạo nếu chưa có, các bảng bị drop theo thứ tự
               phụ thuộc rồi tạo lại + seed lại dữ liệu mẫu.
   LƯU Ý     : Mọi thay đổi schema phải cập nhật file này + changelog trong
               docs/THIET_KE_DATABASE.md
   ===================================================================== */

SET NOCOUNT ON;
GO

/* ---------------------------------------------------------------------
   1. TẠO DATABASE
   --------------------------------------------------------------------- */
IF DB_ID(N'QL_ThoiTrangTreEm') IS NULL
BEGIN
    CREATE DATABASE QL_ThoiTrangTreEm;
END
GO

USE QL_ThoiTrangTreEm;
GO

/* ---------------------------------------------------------------------
   2. DROP BẢNG CŨ (theo thứ tự phụ thuộc khóa ngoại)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.ProductPromotions', N'U') IS NOT NULL DROP TABLE dbo.ProductPromotions;
IF OBJECT_ID(N'dbo.OrderDetails',      N'U') IS NOT NULL DROP TABLE dbo.OrderDetails;
IF OBJECT_ID(N'dbo.Orders',            N'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID(N'dbo.ProductImages',     N'U') IS NOT NULL DROP TABLE dbo.ProductImages;
IF OBJECT_ID(N'dbo.ProductVariants',   N'U') IS NOT NULL DROP TABLE dbo.ProductVariants;
IF OBJECT_ID(N'dbo.Products',          N'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID(N'dbo.Promotions',        N'U') IS NOT NULL DROP TABLE dbo.Promotions;
IF OBJECT_ID(N'dbo.Categories',        N'U') IS NOT NULL DROP TABLE dbo.Categories;
IF OBJECT_ID(N'dbo.Users',             N'U') IS NOT NULL DROP TABLE dbo.Users;
GO

/* ---------------------------------------------------------------------
   3. TẠO BẢNG
   --------------------------------------------------------------------- */

-- 3.1. Users: tài khoản khách hàng / admin
CREATE TABLE dbo.Users
(
    UserId       INT IDENTITY(1,1) NOT NULL,
    Username     NVARCHAR(50)      NOT NULL,
    PasswordHash VARCHAR(64)       NOT NULL,   -- SHA-256 hex (chữ hoa)
    FullName     NVARCHAR(100)     NOT NULL,
    Email        VARCHAR(100)      NOT NULL,
    Phone        VARCHAR(20)       NULL,
    Address      NVARCHAR(255)     NULL,
    Role         VARCHAR(20)       NOT NULL CONSTRAINT DF_Users_Role     DEFAULT ('Customer'),
    IsActive     BIT               NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedDate  DATETIME          NOT NULL CONSTRAINT DF_Users_Created  DEFAULT (GETDATE()),
    CONSTRAINT PK_Users          PRIMARY KEY (UserId),
    CONSTRAINT UQ_Users_Username UNIQUE (Username),
    CONSTRAINT UQ_Users_Email    UNIQUE (Email),
    CONSTRAINT CK_Users_Role     CHECK (Role IN ('Customer', 'Admin'))
);
GO

-- 3.2. Categories: danh mục 2 cấp (ParentId tự tham chiếu)
CREATE TABLE dbo.Categories
(
    CategoryId   INT IDENTITY(1,1) NOT NULL,
    CategoryName NVARCHAR(100)     NOT NULL,
    ParentId     INT               NULL,
    Description  NVARCHAR(255)     NULL,
    IsActive     BIT               NOT NULL CONSTRAINT DF_Categories_IsActive DEFAULT (1),
    CONSTRAINT PK_Categories         PRIMARY KEY (CategoryId),
    CONSTRAINT FK_Categories_Parent  FOREIGN KEY (ParentId) REFERENCES dbo.Categories (CategoryId)
);
GO

-- 3.3. Products
CREATE TABLE dbo.Products
(
    ProductId   INT IDENTITY(1,1) NOT NULL,
    ProductName NVARCHAR(200)     NOT NULL,
    CategoryId  INT               NOT NULL,
    Price       DECIMAL(18,0)     NOT NULL,
    Description NVARCHAR(MAX)     NULL,
    MainImage   VARCHAR(255)      NULL,
    Gender      VARCHAR(10)       NULL,        -- Boy / Girl / Unisex
    CreatedDate DATETIME          NOT NULL CONSTRAINT DF_Products_Created  DEFAULT (GETDATE()),
    IsActive    BIT               NOT NULL CONSTRAINT DF_Products_IsActive DEFAULT (1),
    CONSTRAINT PK_Products          PRIMARY KEY (ProductId),
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories (CategoryId),
    CONSTRAINT CK_Products_Price    CHECK (Price >= 0),
    CONSTRAINT CK_Products_Gender   CHECK (Gender IS NULL OR Gender IN ('Boy', 'Girl', 'Unisex'))
);
GO

-- 3.4. ProductVariants: biến thể size - màu - tồn kho
CREATE TABLE dbo.ProductVariants
(
    VariantId     INT IDENTITY(1,1) NOT NULL,
    ProductId     INT               NOT NULL,
    Size          VARCHAR(10)       NOT NULL,
    Color         NVARCHAR(30)      NOT NULL,
    StockQuantity INT               NOT NULL CONSTRAINT DF_Variants_Stock DEFAULT (0),
    CONSTRAINT PK_ProductVariants       PRIMARY KEY (VariantId),
    CONSTRAINT FK_Variants_Products     FOREIGN KEY (ProductId) REFERENCES dbo.Products (ProductId),
    CONSTRAINT UQ_Variants_ProductSizeColor UNIQUE (ProductId, Size, Color),
    CONSTRAINT CK_Variants_Stock        CHECK (StockQuantity >= 0)
);
GO

-- 3.5. ProductImages: ảnh chính/phụ
CREATE TABLE dbo.ProductImages
(
    ImageId   INT IDENTITY(1,1) NOT NULL,
    ProductId INT               NOT NULL,
    ImageUrl  VARCHAR(255)      NOT NULL,
    SortOrder INT               NOT NULL CONSTRAINT DF_Images_SortOrder DEFAULT (0),
    CONSTRAINT PK_ProductImages      PRIMARY KEY (ImageId),
    CONSTRAINT FK_Images_Products    FOREIGN KEY (ProductId) REFERENCES dbo.Products (ProductId)
);
GO

-- 3.6. Orders: đơn hàng
CREATE TABLE dbo.Orders
(
    OrderId         INT IDENTITY(1,1) NOT NULL,
    UserId          INT               NOT NULL,
    OrderDate       DATETIME          NOT NULL CONSTRAINT DF_Orders_Date DEFAULT (GETDATE()),
    ReceiverName    NVARCHAR(100)     NOT NULL,
    Phone           VARCHAR(20)       NOT NULL,
    ShippingAddress NVARCHAR(255)     NOT NULL,
    TotalAmount     DECIMAL(18,0)     NOT NULL CONSTRAINT DF_Orders_Total DEFAULT (0),
    Status          VARCHAR(20)       NOT NULL CONSTRAINT DF_Orders_Status DEFAULT ('Pending'),
    Note            NVARCHAR(255)     NULL,
    PaymentMethod   VARCHAR(20)       NOT NULL CONSTRAINT DF_Orders_Payment  DEFAULT ('COD'),
    ShippingMethod  VARCHAR(20)       NOT NULL CONSTRAINT DF_Orders_Shipping DEFAULT ('Standard'),
    ShippingFee     DECIMAL(18,0)     NOT NULL CONSTRAINT DF_Orders_ShipFee  DEFAULT (0),
    CONSTRAINT PK_Orders          PRIMARY KEY (OrderId),
    CONSTRAINT FK_Orders_Users    FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
    CONSTRAINT CK_Orders_Status   CHECK (Status IN ('Pending', 'Confirmed', 'Shipping', 'Completed', 'Cancelled')),
    CONSTRAINT CK_Orders_Total    CHECK (TotalAmount >= 0),
    CONSTRAINT CK_Orders_Payment  CHECK (PaymentMethod IN ('COD', 'BankTransfer')),
    CONSTRAINT CK_Orders_Shipping CHECK (ShippingMethod IN ('Standard', 'Express')),
    CONSTRAINT CK_Orders_ShipFee  CHECK (ShippingFee >= 0)
);
GO

-- 3.7. OrderDetails: chi tiết đơn hàng
CREATE TABLE dbo.OrderDetails
(
    OrderDetailId INT IDENTITY(1,1) NOT NULL,
    OrderId       INT               NOT NULL,
    VariantId     INT               NOT NULL,
    Quantity      INT               NOT NULL,
    UnitPrice     DECIMAL(18,0)     NOT NULL,
    CONSTRAINT PK_OrderDetails        PRIMARY KEY (OrderDetailId),
    CONSTRAINT FK_Details_Orders      FOREIGN KEY (OrderId)   REFERENCES dbo.Orders (OrderId),
    CONSTRAINT FK_Details_Variants    FOREIGN KEY (VariantId) REFERENCES dbo.ProductVariants (VariantId),
    CONSTRAINT CK_Details_Quantity    CHECK (Quantity > 0),
    CONSTRAINT CK_Details_Price       CHECK (UnitPrice >= 0)
);
GO

-- 3.8. Promotions: khuyến mãi
CREATE TABLE dbo.Promotions
(
    PromotionId     INT IDENTITY(1,1) NOT NULL,
    PromotionName   NVARCHAR(150)     NOT NULL,
    DiscountPercent INT               NOT NULL,
    StartDate       DATE              NOT NULL,
    EndDate         DATE              NOT NULL,
    IsActive        BIT               NOT NULL CONSTRAINT DF_Promotions_IsActive DEFAULT (1),
    CONSTRAINT PK_Promotions         PRIMARY KEY (PromotionId),
    CONSTRAINT CK_Promotions_Percent CHECK (DiscountPercent BETWEEN 0 AND 100),
    CONSTRAINT CK_Promotions_Date    CHECK (EndDate >= StartDate)
);
GO

-- 3.9. ProductPromotions: bảng nối N-N
CREATE TABLE dbo.ProductPromotions
(
    ProductId   INT NOT NULL,
    PromotionId INT NOT NULL,
    CONSTRAINT PK_ProductPromotions       PRIMARY KEY (ProductId, PromotionId),
    CONSTRAINT FK_PP_Products             FOREIGN KEY (ProductId)   REFERENCES dbo.Products (ProductId),
    CONSTRAINT FK_PP_Promotions           FOREIGN KEY (PromotionId) REFERENCES dbo.Promotions (PromotionId)
);
GO

/* ---------------------------------------------------------------------
   4. CHỈ MỤC
   --------------------------------------------------------------------- */
CREATE INDEX IX_Products_CategoryId        ON dbo.Products (CategoryId);
CREATE INDEX IX_ProductVariants_ProductId  ON dbo.ProductVariants (ProductId);
CREATE INDEX IX_ProductImages_ProductId    ON dbo.ProductImages (ProductId);
CREATE INDEX IX_Orders_UserId              ON dbo.Orders (UserId);
CREATE INDEX IX_Orders_Status_OrderDate    ON dbo.Orders (Status, OrderDate);
CREATE INDEX IX_OrderDetails_OrderId       ON dbo.OrderDetails (OrderId);
CREATE INDEX IX_ProductPromotions_Promo    ON dbo.ProductPromotions (PromotionId);
GO

/* =====================================================================
   5. DỮ LIỆU MẪU (SEED)
   ---------------------------------------------------------------------
   Ảnh sản phẩm: ảnh chụp thật từ bộ "Clothing dataset" (CC0 1.0 - public domain)
   của Alexey Grigorev, https://github.com/alexeygrigorev/clothing-dataset
   ===================================================================== */

/* 5.1. Users --------------------------------------------------------
   Mật khẩu lưu SHA-256 hex chữ hoa (khớp C# PasswordHelper.Sha256):
     admin -> admin123 ; các tài khoản khách hàng -> 123456
   Chỉ dùng mật khẩu ASCII để SQL và C# băm ra cùng kết quả.          */
INSERT INTO dbo.Users (Username, PasswordHash, FullName, Email, Phone, Address, Role, IsActive, CreatedDate)
VALUES
(N'admin', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'admin123'), 2), N'Quản trị viên', 'admin@kidsfashion.vn', '0900000001', N'TP. Hồ Chí Minh', 'Admin', 1, '2026-06-01'),
(N'khachhang1', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '123456'), 2), N'Nguyễn Minh Anh', 'khach1@example.com', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 'Customer', 1, '2026-06-10'),
(N'khachhang2', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '123456'), 2), N'Trần Bảo Long', 'khach2@example.com', '0900000003', N'45 Võ Văn Ngân, Thủ Đức, TP. Hồ Chí Minh', 'Customer', 1, '2026-06-19'),
(N'lethuha', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '123456'), 2), N'Lê Thu Hà', 'thuha@example.com', '0912345678', N'88 Nguyễn Trãi, Quận 5, TP. Hồ Chí Minh', 'Customer', 1, '2026-06-28'),
(N'phamquocbao', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '123456'), 2), N'Phạm Quốc Bảo', 'quocbao@example.com', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 'Customer', 1, '2026-07-07'),
(N'vongocmai', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '123456'), 2), N'Võ Ngọc Mai', 'ngocmai@example.com', '0905123456', N'15 Trần Phú, Hải Châu, Đà Nẵng', 'Customer', 1, '2026-07-16'),
(N'dangminhkhoa', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '123456'), 2), N'Đặng Minh Khoa', 'minhkhoa@example.com', '0938111222', N'102 Cầu Giấy, Hà Nội', 'Customer', 1, '2026-07-25');
GO

/* 5.2. Categories: 3 danh mục cha + 7 danh mục con (Id cố định) ------ */
SET IDENTITY_INSERT dbo.Categories ON;
INSERT INTO dbo.Categories (CategoryId, CategoryName, ParentId, Description) VALUES
(1, N'Thời trang bé trai', NULL, N'Quần áo dành cho bé trai 1–10 tuổi'),
(2, N'Thời trang bé gái', NULL, N'Quần áo dành cho bé gái 1–10 tuổi'),
(9, N'Đồ sơ sinh', NULL, N'Quần áo cho bé 0–12 tháng'),
(3, N'Áo bé trai', 1, N'Áo thun, áo polo, sơ mi cho bé trai'),
(4, N'Quần bé trai', 1, N'Quần jean, short, jogger, kaki cho bé trai'),
(5, N'Áo khoác bé trai', 1, N'Áo khoác dù, bomber, jean, nỉ cho bé trai'),
(6, N'Váy đầm bé gái', 2, N'Đầm dự tiệc, đầm đi chơi cho bé gái'),
(7, N'Áo bé gái', 2, N'Áo thun, áo nỉ, hoodie, áo hai dây cho bé gái'),
(8, N'Chân váy & quần bé gái', 2, N'Chân váy, quần short, legging cho bé gái'),
(10, N'Body sơ sinh', 9, N'Body chip, bộ liền thân cho bé sơ sinh');
SET IDENTITY_INSERT dbo.Categories OFF;
GO

/* 5.3. Products: 41 sản phẩm, mỗi sản phẩm một ảnh thật ---------------- */
INSERT INTO dbo.Products (ProductName, CategoryId, Price, Description, MainImage, Gender, CreatedDate, IsActive)
VALUES
(N'Áo thun bé trai in ô tô', 3, 129000, N'Áo thun cotton 100% màu xanh dương, in hình ô tô vàng ngộ nghĩnh. Vải mềm, thấm hút mồ hôi, phù hợp mặc hằng ngày.', '~/Content/images/products/ao-thun-be-trai-in-o-to-01.jpg', 'Boy', '2026-07-01', 1),
(N'Áo thun bé trai in khủng long', 3, 139000, N'Áo thun cổ tròn màu xanh cốm, in khủng long đáng yêu. Đường may chắc chắn, giặt máy không phai màu.', '~/Content/images/products/ao-thun-be-trai-in-khung-long-01.jpg', 'Boy', '2026-07-04', 1),
(N'Áo thun bé trai họa tiết cá sấu', 3, 149000, N'Áo thun xám nhạt phủ họa tiết cá sấu xanh, chất cotton co giãn nhẹ, mặc thoải mái khi vận động.', '~/Content/images/products/ao-thun-be-trai-ca-sau-01.jpg', 'Boy', '2026-07-07', 1),
(N'Áo thun sọc bé trai in chim', 3, 129000, N'Áo thun sọc xanh trắng, tay phối xanh, in hình chú chim nhỏ trước ngực. Kiểu dáng năng động cho mùa hè.', '~/Content/images/products/ao-thun-soc-be-trai-in-chim-01.jpg', 'Boy', '2026-07-10', 1),
(N'Áo polo bé trai xanh dương', 3, 189000, N'Áo polo xanh dương phối cổ trắng, vải cotton pique dày dặn, đứng form.', '~/Content/images/products/ao-polo-be-trai-xanh-duong-01.jpg', 'Boy', '2026-07-13', 1),
(N'Áo sơ mi bé trai đỏ đô', 3, 219000, N'Áo sơ mi tay dài màu đỏ đô, chất kaki mềm, có túi ngực. Phù hợp dự tiệc, chụp ảnh gia đình.', '~/Content/images/products/ao-so-mi-be-trai-do-do-01.jpg', 'Boy', '2026-07-16', 1),
(N'Áo thun tay dài bé trai in gấu', 3, 169000, N'Áo thun tay dài xanh navy in chú gấu nâu, cổ tròn bo viền, giữ ấm nhẹ cho bé khi trời se lạnh.', '~/Content/images/products/ao-thun-tay-dai-be-trai-in-gau-01.jpg', 'Boy', '2026-07-19', 1),
(N'Quần jean bé trai', 4, 229000, N'Quần jean xanh lưng thun có dây rút, vải denim mềm co giãn, bé tự mặc dễ dàng.', '~/Content/images/products/quan-jean-be-trai-01.jpg', 'Boy', '2026-07-22', 1),
(N'Quần jean túi hộp bé trai', 4, 249000, N'Quần jean ống suông có túi hộp hai bên, lưng phối đỏ trắng cá tính.', '~/Content/images/products/quan-jean-tui-hop-be-trai-01.jpg', 'Boy', '2026-07-25', 1),
(N'Quần short jean bé trai', 4, 169000, N'Quần short jean qua gối, lưng thun dây rút, mặc mát mùa hè.', '~/Content/images/products/quan-short-jean-be-trai-01.jpg', 'Boy', '2026-07-28', 1),
(N'Quần short kaki bé trai màu cam', 4, 139000, N'Quần short kaki màu cam nổi bật, túi hai bên, lưng thun co giãn.', '~/Content/images/products/quan-short-kaki-be-trai-cam-01.jpg', 'Boy', '2026-07-31', 1),
(N'Quần short sọc bé trai', 4, 119000, N'Quần short thun sọc đen trắng, lưng thun có dây rút, phù hợp mặc nhà và đi biển.', '~/Content/images/products/quan-short-soc-be-trai-01.jpg', 'Boy', '2026-08-03', 1),
(N'Quần jogger bé trai màu xám', 4, 159000, N'Quần jogger nỉ da cá xám than, bo gấu, co giãn bốn chiều cho bé thoải mái chạy nhảy.', '~/Content/images/products/quan-jogger-be-trai-xam-01.jpg', 'Boy', '2026-08-06', 1),
(N'Quần kaki bé trai màu vàng', 4, 179000, N'Quần kaki dài màu vàng mù tạt, bo gấu, chất vải dày vừa phải, dễ phối với áo thun.', '~/Content/images/products/quan-kaki-be-trai-vang-01.jpg', 'Boy', '2026-08-09', 1),
(N'Áo khoác dù bé trai có mũ', 5, 299000, N'Áo khoác dù hai lớp phối màu xanh vàng, có mũ trùm, chống gió và mưa nhẹ.', '~/Content/images/products/ao-khoac-du-be-trai-01.jpg', 'Boy', '2026-08-12', 1),
(N'Áo khoác bomber bé trai', 5, 289000, N'Áo khoác bomber xám phối tay navy, bo chun cổ tay và gấu áo, cài nút bấm.', '~/Content/images/products/ao-khoac-bomber-be-trai-01.jpg', 'Boy', '2026-08-15', 1),
(N'Áo khoác jean bé trai', 5, 319000, N'Áo khoác jean xanh nhạt có mũ, lót cotton mềm, phong cách năng động.', '~/Content/images/products/ao-khoac-jean-be-trai-01.jpg', 'Boy', '2026-08-18', 1),
(N'Áo khoác nỉ có mũ bé trai', 5, 249000, N'Áo khoác nỉ xám có mũ, khóa kéo trước, túi hai bên giữ ấm tay.', '~/Content/images/products/ao-khoac-ni-co-mu-be-trai-01.jpg', 'Boy', '2026-08-21', 1),
(N'Đầm công chúa trắng bé gái', 6, 329000, N'Đầm xòe nhiều lớp voan trắng, thân trên đính nơ, phù hợp dự tiệc, sinh nhật, chụp ảnh.', '~/Content/images/products/dam-cong-chua-trang-be-gai-01.jpg', 'Girl', '2026-08-24', 1),
(N'Đầm voan dự tiệc bé gái', 6, 349000, N'Đầm voan màu kem đính hoa nổi, chân váy bồng nhiều tầng, lót cotton không gây ngứa.', '~/Content/images/products/dam-voan-du-tiec-be-gai-01.jpg', 'Girl', '2026-08-27', 1),
(N'Đầm chấm bi xanh lá bé gái', 6, 259000, N'Đầm sát nách chấm bi xanh lá tươi mát, chất cotton nhẹ, rất hợp đi chơi mùa hè.', '~/Content/images/products/dam-cham-bi-xanh-la-be-gai-01.jpg', 'Girl', '2026-08-30', 1),
(N'Đầm hồng đào đính tim bé gái', 6, 239000, N'Đầm cộc tay màu hồng đào, thân trước đính trái tim kim sa lấp lánh, chân váy xòe nhẹ.', '~/Content/images/products/dam-hong-dao-dinh-tim-be-gai-01.jpg', 'Girl', '2026-09-02', 1),
(N'Đầm hoa nhí đỏ bé gái', 6, 229000, N'Đầm hai dây họa tiết hoa nhí đỏ, dáng xòe nhẹ, vải lanh thoáng mát.', '~/Content/images/products/dam-hoa-nhi-do-be-gai-01.jpg', 'Girl', '2026-09-05', 1),
(N'Đầm hồng chấm bi bé gái', 6, 219000, N'Đầm hai dây hồng chấm bi trắng, gấu váy xếp bèo, chất cotton mềm.', '~/Content/images/products/dam-hong-cham-bi-be-gai-01.jpg', 'Girl', '2026-09-08', 1),
(N'Đầm vàng phối chấm bi bé gái', 6, 249000, N'Đầm cộc tay màu vàng, chân váy chấm bi đen, cổ thêu hoa xinh xắn.', '~/Content/images/products/dam-vang-cham-bi-be-gai-01.jpg', 'Girl', '2026-09-11', 1),
(N'Váy tutu xanh ngọc bé gái', 6, 279000, N'Bộ áo thun và chân váy tutu xanh ngọc kim tuyến, phù hợp biểu diễn, dự tiệc.', '~/Content/images/products/vay-tutu-xanh-ngoc-be-gai-01.jpg', 'Girl', '2026-09-14', 1),
(N'Áo thun tay dài bé gái in cô bé', 7, 159000, N'Áo thun tay dài xanh ngọc in hình cô bé và ngôi sao, chất cotton dày vừa.', '~/Content/images/products/ao-thun-tay-dai-be-gai-in-co-be-01.jpg', 'Girl', '2026-09-17', 1),
(N'Áo nỉ hồng bé gái', 7, 189000, N'Áo nỉ chui đầu màu hồng đào, thêu chữ nhỏ trước ngực, giữ ấm nhẹ.', '~/Content/images/products/ao-ni-hong-be-gai-01.jpg', 'Girl', '2026-09-20', 1),
(N'Áo khoác hoodie hồng bé gái', 7, 229000, N'Áo hoodie khóa kéo màu hồng tím, có mũ, chất nỉ bông mềm mịn.', '~/Content/images/products/ao-hoodie-hong-be-gai-01.jpg', 'Girl', '2026-09-23', 1),
(N'Áo thun bé gái in bướm', 7, 129000, N'Áo thun xanh bạc hà in hình bướm đỏ, vạt sau dài hơn vạt trước.', '~/Content/images/products/ao-thun-be-gai-in-buom-01.jpg', 'Girl', '2026-09-26', 1),
(N'Áo hai dây bé gái họa tiết hoa', 7, 109000, N'Áo hai dây họa tiết hoa xanh tím, dây vai có nơ, mặc mát ngày hè.', '~/Content/images/products/ao-hai-day-be-gai-hoa-01.jpg', 'Girl', '2026-09-29', 1),
(N'Chân váy tutu cam bé gái', 8, 179000, N'Chân váy tutu nhiều lớp lưới mềm màu cam đào, lưng thun kim tuyến.', '~/Content/images/products/chan-vay-tutu-cam-be-gai-01.jpg', 'Girl', '2026-10-02', 1),
(N'Chân váy hoa bé gái', 8, 159000, N'Chân váy cotton in hoa nhiều màu, lưng thun, có quần lót bên trong.', '~/Content/images/products/chan-vay-hoa-be-gai-01.jpg', 'Girl', '2026-10-05', 1),
(N'Chân váy xếp tầng caro bé gái', 8, 169000, N'Chân váy xếp ba tầng kẻ caro, lưng đen có nơ, phong cách học sinh.', '~/Content/images/products/chan-vay-xep-tang-caro-be-gai-01.jpg', 'Girl', '2026-10-08', 1),
(N'Quần short hoa bé gái', 8, 119000, N'Quần short thun họa tiết hoa hồng cam, lưng thun mềm, mặc nhà hay đi chơi đều hợp.', '~/Content/images/products/quan-short-hoa-be-gai-01.jpg', 'Girl', '2026-10-11', 1),
(N'Quần legging sọc bé gái', 8, 99000, N'Quần legging cotton kẻ sọc nhiều màu, co giãn tốt, ôm vừa chân bé.', '~/Content/images/products/quan-legging-soc-be-gai-01.jpg', 'Girl', '2026-10-14', 1),
(N'Body chip sơ sinh họa tiết', 10, 99000, N'Bộ body chip cộc tay họa tiết đỏ, cài nút bấm đáy tiện thay tã, cotton organic an toàn cho da bé.', '~/Content/images/products/body-chip-so-sinh-hoa-tiet-01.jpg', 'Unisex', '2026-10-17', 1),
(N'Body dài tay sơ sinh in mèo', 10, 119000, N'Body dài tay trắng in hình mèo con, viền hồng, nút bấm vai và đáy tiện thay đồ.', '~/Content/images/products/body-dai-tay-so-sinh-in-meo-01.jpg', 'Unisex', '2026-10-20', 1),
(N'Body chấm bi sơ sinh', 10, 99000, N'Body cộc tay trắng chấm bi xám, viền cổ bo mềm, vải cotton thoáng khí.', '~/Content/images/products/body-cham-bi-so-sinh-01.jpg', 'Unisex', '2026-10-23', 1),
(N'Bộ romper polo sọc sơ sinh', 10, 159000, N'Bộ romper cổ polo kẻ sọc xanh trắng, in hình chú cua, cài nút bấm đáy, chất cotton mát.', '~/Content/images/products/bo-romper-polo-soc-so-sinh-01.jpg', 'Boy', '2026-10-26', 1),
(N'Bộ liền thân sọc sơ sinh', 10, 149000, N'Bộ liền thân dài tay kẻ sọc xanh navy, có bao chân, giữ ấm khi ngủ.', '~/Content/images/products/bo-lien-than-soc-so-sinh-01.jpg', 'Unisex', '2026-10-29', 1);
GO

/* 5.4. ProductVariants: size - màu - tồn kho (vài biến thể tồn kho 0 để test) */
INSERT INTO dbo.ProductVariants (ProductId, Size, Color, StockQuantity)
SELECT p.ProductId, v.Size, v.Color, v.StockQuantity
FROM (VALUES
    (N'Áo thun bé trai in ô tô', '1-2T', N'Xanh dương', 20),
    (N'Áo thun bé trai in ô tô', '3-4T', N'Xanh dương', 3),
    (N'Áo thun bé trai in ô tô', '5-6T', N'Xanh dương', 25),
    (N'Áo thun bé trai in ô tô', '7-8T', N'Xanh dương', 15),
    (N'Áo thun bé trai in khủng long', '1-2T', N'Xanh cốm', 20),
    (N'Áo thun bé trai in khủng long', '3-4T', N'Xanh cốm', 18),
    (N'Áo thun bé trai in khủng long', '5-6T', N'Xanh cốm', 25),
    (N'Áo thun bé trai in khủng long', '7-8T', N'Xanh cốm', 0),
    (N'Áo thun bé trai họa tiết cá sấu', '1-2T', N'Xám', 3),
    (N'Áo thun bé trai họa tiết cá sấu', '3-4T', N'Xám', 3),
    (N'Áo thun bé trai họa tiết cá sấu', '5-6T', N'Xám', 18),
    (N'Áo thun bé trai họa tiết cá sấu', '7-8T', N'Xám', 8),
    (N'Áo thun sọc bé trai in chim', '1-2T', N'Xanh trắng', 12),
    (N'Áo thun sọc bé trai in chim', '3-4T', N'Xanh trắng', 12),
    (N'Áo thun sọc bé trai in chim', '5-6T', N'Xanh trắng', 20),
    (N'Áo thun sọc bé trai in chim', '7-8T', N'Xanh trắng', 12),
    (N'Áo polo bé trai xanh dương', '1-2T', N'Xanh dương', 20),
    (N'Áo polo bé trai xanh dương', '3-4T', N'Xanh dương', 18),
    (N'Áo polo bé trai xanh dương', '5-6T', N'Xanh dương', 25),
    (N'Áo polo bé trai xanh dương', '7-8T', N'Xanh dương', 12),
    (N'Áo sơ mi bé trai đỏ đô', '1-2T', N'Đỏ đô', 15),
    (N'Áo sơ mi bé trai đỏ đô', '3-4T', N'Đỏ đô', 25),
    (N'Áo sơ mi bé trai đỏ đô', '5-6T', N'Đỏ đô', 3),
    (N'Áo sơ mi bé trai đỏ đô', '7-8T', N'Đỏ đô', 25),
    (N'Áo thun tay dài bé trai in gấu', '1-2T', N'Xanh navy', 15),
    (N'Áo thun tay dài bé trai in gấu', '3-4T', N'Xanh navy', 10),
    (N'Áo thun tay dài bé trai in gấu', '5-6T', N'Xanh navy', 25),
    (N'Áo thun tay dài bé trai in gấu', '7-8T', N'Xanh navy', 18),
    (N'Quần jean bé trai', '1-2T', N'Xanh jean', 0),
    (N'Quần jean bé trai', '3-4T', N'Xanh jean', 5),
    (N'Quần jean bé trai', '5-6T', N'Xanh jean', 20),
    (N'Quần jean bé trai', '7-8T', N'Xanh jean', 3),
    (N'Quần jean túi hộp bé trai', '1-2T', N'Xanh jean', 15),
    (N'Quần jean túi hộp bé trai', '3-4T', N'Xanh jean', 18),
    (N'Quần jean túi hộp bé trai', '5-6T', N'Xanh jean', 3),
    (N'Quần jean túi hộp bé trai', '7-8T', N'Xanh jean', 18),
    (N'Quần short jean bé trai', '1-2T', N'Xanh jean', 20),
    (N'Quần short jean bé trai', '3-4T', N'Xanh jean', 15),
    (N'Quần short jean bé trai', '5-6T', N'Xanh jean', 10),
    (N'Quần short jean bé trai', '7-8T', N'Xanh jean', 20),
    (N'Quần short kaki bé trai màu cam', '1-2T', N'Cam', 15),
    (N'Quần short kaki bé trai màu cam', '3-4T', N'Cam', 10),
    (N'Quần short kaki bé trai màu cam', '5-6T', N'Cam', 0),
    (N'Quần short kaki bé trai màu cam', '7-8T', N'Cam', 0),
    (N'Quần short sọc bé trai', '1-2T', N'Đen trắng', 25),
    (N'Quần short sọc bé trai', '3-4T', N'Đen trắng', 20),
    (N'Quần short sọc bé trai', '5-6T', N'Đen trắng', 12),
    (N'Quần short sọc bé trai', '7-8T', N'Đen trắng', 10),
    (N'Quần jogger bé trai màu xám', '1-2T', N'Xám than', 18),
    (N'Quần jogger bé trai màu xám', '3-4T', N'Xám than', 18),
    (N'Quần jogger bé trai màu xám', '5-6T', N'Xám than', 20),
    (N'Quần jogger bé trai màu xám', '7-8T', N'Xám than', 0),
    (N'Quần kaki bé trai màu vàng', '1-2T', N'Vàng', 12),
    (N'Quần kaki bé trai màu vàng', '3-4T', N'Vàng', 3),
    (N'Quần kaki bé trai màu vàng', '5-6T', N'Vàng', 20),
    (N'Quần kaki bé trai màu vàng', '7-8T', N'Vàng', 5),
    (N'Áo khoác dù bé trai có mũ', '1-2T', N'Xanh phối vàng', 18),
    (N'Áo khoác dù bé trai có mũ', '3-4T', N'Xanh phối vàng', 10),
    (N'Áo khoác dù bé trai có mũ', '5-6T', N'Xanh phối vàng', 12),
    (N'Áo khoác dù bé trai có mũ', '7-8T', N'Xanh phối vàng', 15),
    (N'Áo khoác bomber bé trai', '1-2T', N'Xám navy', 0),
    (N'Áo khoác bomber bé trai', '3-4T', N'Xám navy', 18),
    (N'Áo khoác bomber bé trai', '5-6T', N'Xám navy', 3),
    (N'Áo khoác bomber bé trai', '7-8T', N'Xám navy', 8),
    (N'Áo khoác jean bé trai', '1-2T', N'Xanh jean', 25),
    (N'Áo khoác jean bé trai', '3-4T', N'Xanh jean', 0),
    (N'Áo khoác jean bé trai', '5-6T', N'Xanh jean', 10),
    (N'Áo khoác jean bé trai', '7-8T', N'Xanh jean', 12),
    (N'Áo khoác nỉ có mũ bé trai', '1-2T', N'Xám', 12),
    (N'Áo khoác nỉ có mũ bé trai', '3-4T', N'Xám', 25),
    (N'Áo khoác nỉ có mũ bé trai', '5-6T', N'Xám', 18),
    (N'Áo khoác nỉ có mũ bé trai', '7-8T', N'Xám', 5),
    (N'Đầm công chúa trắng bé gái', '1-2T', N'Trắng', 18),
    (N'Đầm công chúa trắng bé gái', '3-4T', N'Trắng', 25),
    (N'Đầm công chúa trắng bé gái', '5-6T', N'Trắng', 20),
    (N'Đầm công chúa trắng bé gái', '7-8T', N'Trắng', 15),
    (N'Đầm voan dự tiệc bé gái', '1-2T', N'Kem', 5),
    (N'Đầm voan dự tiệc bé gái', '3-4T', N'Kem', 25),
    (N'Đầm voan dự tiệc bé gái', '5-6T', N'Kem', 15),
    (N'Đầm voan dự tiệc bé gái', '7-8T', N'Kem', 5),
    (N'Đầm chấm bi xanh lá bé gái', '1-2T', N'Xanh lá', 8),
    (N'Đầm chấm bi xanh lá bé gái', '3-4T', N'Xanh lá', 3),
    (N'Đầm chấm bi xanh lá bé gái', '5-6T', N'Xanh lá', 3),
    (N'Đầm chấm bi xanh lá bé gái', '7-8T', N'Xanh lá', 0),
    (N'Đầm hồng đào đính tim bé gái', '1-2T', N'Hồng đào', 12),
    (N'Đầm hồng đào đính tim bé gái', '3-4T', N'Hồng đào', 0),
    (N'Đầm hồng đào đính tim bé gái', '5-6T', N'Hồng đào', 0),
    (N'Đầm hồng đào đính tim bé gái', '7-8T', N'Hồng đào', 10),
    (N'Đầm hoa nhí đỏ bé gái', '1-2T', N'Đỏ hoa', 3),
    (N'Đầm hoa nhí đỏ bé gái', '3-4T', N'Đỏ hoa', 18),
    (N'Đầm hoa nhí đỏ bé gái', '5-6T', N'Đỏ hoa', 5),
    (N'Đầm hoa nhí đỏ bé gái', '7-8T', N'Đỏ hoa', 20),
    (N'Đầm hồng chấm bi bé gái', '1-2T', N'Hồng', 25),
    (N'Đầm hồng chấm bi bé gái', '3-4T', N'Hồng', 25),
    (N'Đầm hồng chấm bi bé gái', '5-6T', N'Hồng', 3),
    (N'Đầm hồng chấm bi bé gái', '7-8T', N'Hồng', 0),
    (N'Đầm vàng phối chấm bi bé gái', '1-2T', N'Vàng', 5),
    (N'Đầm vàng phối chấm bi bé gái', '3-4T', N'Vàng', 0),
    (N'Đầm vàng phối chấm bi bé gái', '5-6T', N'Vàng', 0),
    (N'Đầm vàng phối chấm bi bé gái', '7-8T', N'Vàng', 8),
    (N'Váy tutu xanh ngọc bé gái', '1-2T', N'Xanh ngọc', 0),
    (N'Váy tutu xanh ngọc bé gái', '3-4T', N'Xanh ngọc', 20),
    (N'Váy tutu xanh ngọc bé gái', '5-6T', N'Xanh ngọc', 20),
    (N'Váy tutu xanh ngọc bé gái', '7-8T', N'Xanh ngọc', 5),
    (N'Áo thun tay dài bé gái in cô bé', '1-2T', N'Xanh ngọc', 5),
    (N'Áo thun tay dài bé gái in cô bé', '3-4T', N'Xanh ngọc', 15),
    (N'Áo thun tay dài bé gái in cô bé', '5-6T', N'Xanh ngọc', 3),
    (N'Áo thun tay dài bé gái in cô bé', '7-8T', N'Xanh ngọc', 5),
    (N'Áo nỉ hồng bé gái', '1-2T', N'Hồng đào', 10),
    (N'Áo nỉ hồng bé gái', '3-4T', N'Hồng đào', 15),
    (N'Áo nỉ hồng bé gái', '5-6T', N'Hồng đào', 5),
    (N'Áo nỉ hồng bé gái', '7-8T', N'Hồng đào', 18),
    (N'Áo khoác hoodie hồng bé gái', '1-2T', N'Hồng tím', 20),
    (N'Áo khoác hoodie hồng bé gái', '3-4T', N'Hồng tím', 10),
    (N'Áo khoác hoodie hồng bé gái', '5-6T', N'Hồng tím', 8),
    (N'Áo khoác hoodie hồng bé gái', '7-8T', N'Hồng tím', 3),
    (N'Áo thun bé gái in bướm', '1-2T', N'Xanh bạc hà', 12),
    (N'Áo thun bé gái in bướm', '3-4T', N'Xanh bạc hà', 5),
    (N'Áo thun bé gái in bướm', '5-6T', N'Xanh bạc hà', 12),
    (N'Áo thun bé gái in bướm', '7-8T', N'Xanh bạc hà', 12),
    (N'Áo hai dây bé gái họa tiết hoa', '1-2T', N'Xanh tím', 25),
    (N'Áo hai dây bé gái họa tiết hoa', '3-4T', N'Xanh tím', 8),
    (N'Áo hai dây bé gái họa tiết hoa', '5-6T', N'Xanh tím', 10),
    (N'Áo hai dây bé gái họa tiết hoa', '7-8T', N'Xanh tím', 25),
    (N'Chân váy tutu cam bé gái', '1-2T', N'Cam đào', 25),
    (N'Chân váy tutu cam bé gái', '3-4T', N'Cam đào', 10),
    (N'Chân váy tutu cam bé gái', '5-6T', N'Cam đào', 5),
    (N'Chân váy tutu cam bé gái', '7-8T', N'Cam đào', 10),
    (N'Chân váy hoa bé gái', '1-2T', N'Trắng hoa', 15),
    (N'Chân váy hoa bé gái', '3-4T', N'Trắng hoa', 0),
    (N'Chân váy hoa bé gái', '5-6T', N'Trắng hoa', 5),
    (N'Chân váy hoa bé gái', '7-8T', N'Trắng hoa', 3),
    (N'Chân váy xếp tầng caro bé gái', '1-2T', N'Caro xám', 10),
    (N'Chân váy xếp tầng caro bé gái', '3-4T', N'Caro xám', 3),
    (N'Chân váy xếp tầng caro bé gái', '5-6T', N'Caro xám', 12),
    (N'Chân váy xếp tầng caro bé gái', '7-8T', N'Caro xám', 10),
    (N'Quần short hoa bé gái', '1-2T', N'Hồng hoa', 0),
    (N'Quần short hoa bé gái', '3-4T', N'Hồng hoa', 10),
    (N'Quần short hoa bé gái', '5-6T', N'Hồng hoa', 0),
    (N'Quần short hoa bé gái', '7-8T', N'Hồng hoa', 0),
    (N'Quần legging sọc bé gái', '1-2T', N'Sọc màu', 10),
    (N'Quần legging sọc bé gái', '3-4T', N'Sọc màu', 20),
    (N'Quần legging sọc bé gái', '5-6T', N'Sọc màu', 12),
    (N'Quần legging sọc bé gái', '7-8T', N'Sọc màu', 18),
    (N'Body chip sơ sinh họa tiết', '0-3M', N'Trắng đỏ', 25),
    (N'Body chip sơ sinh họa tiết', '3-6M', N'Trắng đỏ', 0),
    (N'Body chip sơ sinh họa tiết', '6-12M', N'Trắng đỏ', 25),
    (N'Body dài tay sơ sinh in mèo', '0-3M', N'Trắng hồng', 18),
    (N'Body dài tay sơ sinh in mèo', '3-6M', N'Trắng hồng', 3),
    (N'Body dài tay sơ sinh in mèo', '6-12M', N'Trắng hồng', 20),
    (N'Body chấm bi sơ sinh', '0-3M', N'Trắng', 10),
    (N'Body chấm bi sơ sinh', '3-6M', N'Trắng', 12),
    (N'Body chấm bi sơ sinh', '6-12M', N'Trắng', 0),
    (N'Bộ romper polo sọc sơ sinh', '0-3M', N'Xanh trắng', 0),
    (N'Bộ romper polo sọc sơ sinh', '3-6M', N'Xanh trắng', 12),
    (N'Bộ romper polo sọc sơ sinh', '6-12M', N'Xanh trắng', 3),
    (N'Bộ liền thân sọc sơ sinh', '0-3M', N'Xanh navy', 15),
    (N'Bộ liền thân sọc sơ sinh', '3-6M', N'Xanh navy', 0),
    (N'Bộ liền thân sọc sơ sinh', '6-12M', N'Xanh navy', 12)
) AS v(ProductName, Size, Color, StockQuantity)
JOIN dbo.Products p ON p.ProductName = v.ProductName;
GO

/* 5.5. ProductImages: ảnh chính của từng sản phẩm (SortOrder = 1) ------ */
INSERT INTO dbo.ProductImages (ProductId, ImageUrl, SortOrder)
SELECT ProductId, MainImage, 1 FROM dbo.Products;
GO

/* 5.6. Promotions + ProductPromotions ------------------------------- */
INSERT INTO dbo.Promotions (PromotionName, DiscountPercent, StartDate, EndDate, IsActive)
VALUES
(N'Ưu đãi mùa đông', 10, '2026-11-15', '2027-01-15', 1),
(N'Black Friday 2026', 20, '2026-11-27', '2026-12-02', 1),
(N'Giáng sinh an lành', 15, '2026-12-01', '2026-12-31', 1),
(N'Chào hè 2026', 10, '2026-06-01', '2026-08-31', 1);
GO

INSERT INTO dbo.ProductPromotions (ProductId, PromotionId)
SELECT p.ProductId, m.PromotionId
FROM (VALUES
    (N'Áo khoác dù bé trai có mũ', 1),
    (N'Áo khoác bomber bé trai', 1),
    (N'Áo khoác jean bé trai', 1),
    (N'Áo khoác nỉ có mũ bé trai', 1),
    (N'Áo nỉ hồng bé gái', 1),
    (N'Áo khoác hoodie hồng bé gái', 1),
    (N'Áo thun tay dài bé trai in gấu', 1),
    (N'Bộ liền thân sọc sơ sinh', 1),
    (N'Đầm công chúa trắng bé gái', 2),
    (N'Đầm voan dự tiệc bé gái', 2),
    (N'Quần jean bé trai', 2),
    (N'Áo polo bé trai xanh dương', 2),
    (N'Váy tutu xanh ngọc bé gái', 2),
    (N'Đầm công chúa trắng bé gái', 3),
    (N'Áo sơ mi bé trai đỏ đô', 3),
    (N'Đầm hoa nhí đỏ bé gái', 3),
    (N'Chân váy tutu cam bé gái', 3),
    (N'Quần jean túi hộp bé trai', 3),
    (N'Quần short sọc bé trai', 4),
    (N'Đầm chấm bi xanh lá bé gái', 4),
    (N'Áo hai dây bé gái họa tiết hoa', 4)
) AS m(ProductName, PromotionId)
JOIN dbo.Products p ON p.ProductName = m.ProductName;
GO

/* 5.7. Orders: 48 đơn từ 07/2026 đến 11/2026, đủ các trạng thái ----- */
INSERT INTO dbo.Orders (UserId, OrderDate, ReceiverName, Phone, ShippingAddress, TotalAmount, Status, Note)
VALUES
(2, '2026-07-05 13:35:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(6, '2026-07-07 07:43:00', N'Võ Ngọc Mai', '0905123456', N'15 Trần Phú, Hải Châu, Đà Nẵng', 0, 'Completed', N'Gói quà giúp shop'),
(3, '2026-07-10 02:25:00', N'Trần Bảo Long', '0900000003', N'45 Võ Văn Ngân, Thủ Đức, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(5, '2026-07-12 11:59:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(2, '2026-07-14 15:34:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', N'Gọi trước khi giao'),
(5, '2026-07-17 23:49:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(7, '2026-07-20 14:18:00', N'Đặng Minh Khoa', '0938111222', N'102 Cầu Giấy, Hà Nội', 0, 'Completed', N'Giao giờ hành chính'),
(5, '2026-07-23 16:02:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Completed', N'Gói quà giúp shop'),
(4, '2026-07-26 18:48:00', N'Lê Thu Hà', '0912345678', N'88 Nguyễn Trãi, Quận 5, TP. Hồ Chí Minh', 0, 'Completed', N'Gói quà giúp shop'),
(5, '2026-07-29 22:50:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Completed', N'Gọi trước khi giao'),
(6, '2026-07-31 17:37:00', N'Võ Ngọc Mai', '0905123456', N'15 Trần Phú, Hải Châu, Đà Nẵng', 0, 'Completed', NULL),
(5, '2026-08-03 07:45:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Completed', N'Gói quà giúp shop'),
(3, '2026-08-05 20:19:00', N'Trần Bảo Long', '0900000003', N'45 Võ Văn Ngân, Thủ Đức, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(5, '2026-08-07 18:39:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Completed', N'Gói quà giúp shop'),
(5, '2026-08-09 18:01:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Cancelled', NULL),
(7, '2026-08-12 05:17:00', N'Đặng Minh Khoa', '0938111222', N'102 Cầu Giấy, Hà Nội', 0, 'Completed', NULL),
(3, '2026-08-14 17:28:00', N'Trần Bảo Long', '0900000003', N'45 Võ Văn Ngân, Thủ Đức, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(4, '2026-08-17 12:45:00', N'Lê Thu Hà', '0912345678', N'88 Nguyễn Trãi, Quận 5, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(2, '2026-08-19 14:20:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', N'Gọi trước khi giao'),
(7, '2026-08-22 03:26:00', N'Đặng Minh Khoa', '0938111222', N'102 Cầu Giấy, Hà Nội', 0, 'Completed', N'Giao giờ hành chính'),
(4, '2026-08-24 06:26:00', N'Lê Thu Hà', '0912345678', N'88 Nguyễn Trãi, Quận 5, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(2, '2026-08-27 04:47:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(3, '2026-08-30 08:31:00', N'Trần Bảo Long', '0900000003', N'45 Võ Văn Ngân, Thủ Đức, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(6, '2026-09-02 05:44:00', N'Võ Ngọc Mai', '0905123456', N'15 Trần Phú, Hải Châu, Đà Nẵng', 0, 'Completed', N'Gói quà giúp shop'),
(2, '2026-09-04 15:10:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', N'Gói quà giúp shop'),
(4, '2026-09-07 04:03:00', N'Lê Thu Hà', '0912345678', N'88 Nguyễn Trãi, Quận 5, TP. Hồ Chí Minh', 0, 'Completed', N'Giao giờ hành chính'),
(5, '2026-09-09 12:56:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(6, '2026-09-12 13:29:00', N'Võ Ngọc Mai', '0905123456', N'15 Trần Phú, Hải Châu, Đà Nẵng', 0, 'Completed', NULL),
(3, '2026-09-14 06:58:00', N'Trần Bảo Long', '0900000003', N'45 Võ Văn Ngân, Thủ Đức, TP. Hồ Chí Minh', 0, 'Completed', N'Gọi trước khi giao'),
(7, '2026-09-17 09:37:00', N'Đặng Minh Khoa', '0938111222', N'102 Cầu Giấy, Hà Nội', 0, 'Completed', NULL),
(7, '2026-09-19 19:11:00', N'Đặng Minh Khoa', '0938111222', N'102 Cầu Giấy, Hà Nội', 0, 'Completed', N'Giao giờ hành chính'),
(7, '2026-09-21 20:37:00', N'Đặng Minh Khoa', '0938111222', N'102 Cầu Giấy, Hà Nội', 0, 'Completed', N'Gọi trước khi giao'),
(5, '2026-09-24 22:42:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Completed', N'Giao giờ hành chính'),
(2, '2026-09-27 20:42:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', N'Gọi trước khi giao'),
(3, '2026-09-29 22:57:00', N'Trần Bảo Long', '0900000003', N'45 Võ Văn Ngân, Thủ Đức, TP. Hồ Chí Minh', 0, 'Completed', N'Giao giờ hành chính'),
(4, '2026-10-02 18:26:00', N'Lê Thu Hà', '0912345678', N'88 Nguyễn Trãi, Quận 5, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(7, '2026-10-05 09:11:00', N'Đặng Minh Khoa', '0938111222', N'102 Cầu Giấy, Hà Nội', 0, 'Completed', NULL),
(5, '2026-10-07 14:08:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(4, '2026-10-10 00:01:00', N'Lê Thu Hà', '0912345678', N'88 Nguyễn Trãi, Quận 5, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(6, '2026-10-12 21:25:00', N'Võ Ngọc Mai', '0905123456', N'15 Trần Phú, Hải Châu, Đà Nẵng', 0, 'Completed', NULL),
(2, '2026-10-15 07:27:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(2, '2026-10-17 19:35:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(2, '2026-10-19 14:22:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', N'Gọi trước khi giao'),
(4, '2026-10-22 12:37:00', N'Lê Thu Hà', '0912345678', N'88 Nguyễn Trãi, Quận 5, TP. Hồ Chí Minh', 0, 'Completed', N'Giao giờ hành chính'),
(2, '2026-10-25 08:49:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', N'Gọi trước khi giao'),
(5, '2026-10-27 03:22:00', N'Phạm Quốc Bảo', '0987654321', N'20 Phan Văn Trị, Gò Vấp, TP. Hồ Chí Minh', 0, 'Completed', NULL),
(7, '2026-10-29 23:17:00', N'Đặng Minh Khoa', '0938111222', N'102 Cầu Giấy, Hà Nội', 0, 'Completed', NULL),
(2, '2026-10-31 23:08:00', N'Nguyễn Minh Anh', '0900000002', N'12 Lê Lợi, Quận 1, TP. Hồ Chí Minh', 0, 'Completed', N'Giao giờ hành chính');
GO

INSERT INTO dbo.OrderDetails (OrderId, VariantId, Quantity, UnitPrice)
SELECT d.OrderId, v.VariantId, d.Quantity, d.UnitPrice
FROM (VALUES
    (1, N'Bộ romper polo sọc sơ sinh', '0-3M', 1, 159000),
    (2, N'Đầm voan dự tiệc bé gái', '3-4T', 1, 349000),
    (2, N'Áo thun bé trai in khủng long', '7-8T', 2, 139000),
    (2, N'Áo nỉ hồng bé gái', '7-8T', 1, 189000),
    (3, N'Áo thun bé trai in khủng long', '7-8T', 1, 139000),
    (3, N'Quần short hoa bé gái', '3-4T', 1, 119000),
    (3, N'Quần legging sọc bé gái', '1-2T', 1, 99000),
    (4, N'Bộ liền thân sọc sơ sinh', '6-12M', 1, 149000),
    (5, N'Đầm hồng đào đính tim bé gái', '5-6T', 1, 239000),
    (5, N'Bộ liền thân sọc sơ sinh', '6-12M', 1, 149000),
    (6, N'Chân váy hoa bé gái', '5-6T', 1, 159000),
    (6, N'Quần short jean bé trai', '5-6T', 1, 169000),
    (6, N'Váy tutu xanh ngọc bé gái', '3-4T', 1, 279000),
    (7, N'Body dài tay sơ sinh in mèo', '0-3M', 2, 119000),
    (7, N'Đầm voan dự tiệc bé gái', '3-4T', 2, 349000),
    (7, N'Quần jogger bé trai màu xám', '1-2T', 1, 159000),
    (8, N'Áo sơ mi bé trai đỏ đô', '5-6T', 1, 219000),
    (9, N'Áo thun bé trai in khủng long', '3-4T', 1, 139000),
    (10, N'Quần short kaki bé trai màu cam', '1-2T', 1, 139000),
    (10, N'Chân váy hoa bé gái', '7-8T', 1, 159000),
    (10, N'Áo thun tay dài bé trai in gấu', '5-6T', 1, 169000),
    (11, N'Đầm công chúa trắng bé gái', '5-6T', 1, 329000),
    (12, N'Áo thun bé trai in ô tô', '7-8T', 1, 129000),
    (12, N'Body chấm bi sơ sinh', '6-12M', 1, 99000),
    (12, N'Áo hai dây bé gái họa tiết hoa', '1-2T', 1, 109000),
    (13, N'Áo thun bé trai in ô tô', '5-6T', 1, 129000),
    (13, N'Đầm hồng chấm bi bé gái', '3-4T', 1, 219000),
    (13, N'Áo polo bé trai xanh dương', '3-4T', 1, 189000),
    (14, N'Đầm vàng phối chấm bi bé gái', '5-6T', 1, 249000),
    (15, N'Chân váy xếp tầng caro bé gái', '7-8T', 1, 169000),
    (15, N'Áo khoác bomber bé trai', '1-2T', 1, 289000),
    (15, N'Đầm hoa nhí đỏ bé gái', '1-2T', 2, 229000),
    (16, N'Chân váy hoa bé gái', '5-6T', 1, 159000),
    (16, N'Quần legging sọc bé gái', '7-8T', 2, 99000),
    (17, N'Đầm hoa nhí đỏ bé gái', '7-8T', 1, 229000),
    (17, N'Áo thun tay dài bé gái in cô bé', '3-4T', 2, 159000),
    (17, N'Body dài tay sơ sinh in mèo', '6-12M', 1, 119000),
    (18, N'Áo khoác hoodie hồng bé gái', '3-4T', 1, 229000),
    (18, N'Áo khoác jean bé trai', '3-4T', 1, 319000),
    (19, N'Bộ liền thân sọc sơ sinh', '3-6M', 1, 149000),
    (19, N'Váy tutu xanh ngọc bé gái', '5-6T', 2, 279000),
    (20, N'Bộ liền thân sọc sơ sinh', '0-3M', 2, 149000),
    (20, N'Quần short hoa bé gái', '5-6T', 1, 119000),
    (20, N'Chân váy xếp tầng caro bé gái', '1-2T', 2, 169000),
    (21, N'Đầm hồng đào đính tim bé gái', '7-8T', 2, 239000),
    (22, N'Quần jean bé trai', '1-2T', 1, 229000),
    (22, N'Áo khoác nỉ có mũ bé trai', '7-8T', 1, 249000),
    (22, N'Đầm chấm bi xanh lá bé gái', '5-6T', 1, 259000),
    (23, N'Quần short jean bé trai', '5-6T', 1, 169000),
    (24, N'Áo sơ mi bé trai đỏ đô', '7-8T', 1, 219000),
    (24, N'Body chip sơ sinh họa tiết', '0-3M', 1, 99000),
    (25, N'Áo khoác dù bé trai có mũ', '5-6T', 1, 299000),
    (25, N'Áo hai dây bé gái họa tiết hoa', '5-6T', 2, 109000),
    (25, N'Đầm hồng đào đính tim bé gái', '5-6T', 2, 239000),
    (26, N'Áo thun bé trai in khủng long', '7-8T', 1, 139000),
    (27, N'Váy tutu xanh ngọc bé gái', '1-2T', 2, 279000),
    (27, N'Đầm voan dự tiệc bé gái', '1-2T', 1, 349000),
    (27, N'Quần kaki bé trai màu vàng', '7-8T', 1, 179000),
    (28, N'Đầm hồng đào đính tim bé gái', '1-2T', 1, 239000),
    (28, N'Đầm hồng chấm bi bé gái', '5-6T', 2, 219000),
    (28, N'Quần short sọc bé trai', '1-2T', 1, 119000),
    (29, N'Quần jean túi hộp bé trai', '5-6T', 2, 249000),
    (29, N'Chân váy hoa bé gái', '3-4T', 1, 159000),
    (29, N'Quần kaki bé trai màu vàng', '5-6T', 2, 179000),
    (30, N'Quần legging sọc bé gái', '1-2T', 1, 99000),
    (30, N'Quần short jean bé trai', '5-6T', 1, 169000),
    (30, N'Quần jean túi hộp bé trai', '3-4T', 1, 249000),
    (31, N'Quần short sọc bé trai', '1-2T', 1, 119000),
    (32, N'Đầm voan dự tiệc bé gái', '3-4T', 1, 349000),
    (33, N'Đầm chấm bi xanh lá bé gái', '3-4T', 1, 259000),
    (34, N'Áo khoác jean bé trai', '3-4T', 1, 319000),
    (34, N'Đầm hồng đào đính tim bé gái', '1-2T', 2, 239000),
    (34, N'Áo thun bé trai in khủng long', '7-8T', 1, 139000),
    (35, N'Đầm hồng chấm bi bé gái', '3-4T', 2, 219000),
    (36, N'Áo khoác hoodie hồng bé gái', '7-8T', 1, 229000),
    (36, N'Quần legging sọc bé gái', '3-4T', 1, 99000),
    (36, N'Body chấm bi sơ sinh', '0-3M', 1, 99000),
    (37, N'Quần short sọc bé trai', '3-4T', 2, 119000),
    (38, N'Bộ liền thân sọc sơ sinh', '6-12M', 1, 149000),
    (38, N'Áo khoác nỉ có mũ bé trai', '7-8T', 1, 249000),
    (38, N'Đầm công chúa trắng bé gái', '7-8T', 2, 329000),
    (39, N'Quần short jean bé trai', '3-4T', 1, 169000),
    (40, N'Quần legging sọc bé gái', '1-2T', 2, 99000),
    (40, N'Đầm chấm bi xanh lá bé gái', '7-8T', 1, 259000),
    (40, N'Áo khoác jean bé trai', '1-2T', 1, 319000),
    (41, N'Áo khoác hoodie hồng bé gái', '7-8T', 2, 229000),
    (41, N'Body chip sơ sinh họa tiết', '6-12M', 2, 99000),
    (41, N'Áo thun tay dài bé trai in gấu', '1-2T', 1, 169000),
    (42, N'Quần short hoa bé gái', '5-6T', 1, 119000),
    (43, N'Đầm hồng đào đính tim bé gái', '3-4T', 1, 239000),
    (44, N'Áo khoác bomber bé trai', '5-6T', 2, 289000),
    (44, N'Váy tutu xanh ngọc bé gái', '1-2T', 2, 279000),
    (44, N'Chân váy hoa bé gái', '3-4T', 1, 159000),
    (45, N'Áo hai dây bé gái họa tiết hoa', '1-2T', 2, 109000),
    (45, N'Chân váy xếp tầng caro bé gái', '3-4T', 2, 169000),
    (46, N'Chân váy xếp tầng caro bé gái', '5-6T', 1, 169000),
    (47, N'Chân váy xếp tầng caro bé gái', '5-6T', 1, 169000),
    (47, N'Quần short kaki bé trai màu cam', '1-2T', 1, 139000),
    (47, N'Quần jean bé trai', '7-8T', 2, 229000),
    (48, N'Áo thun bé trai in ô tô', '3-4T', 1, 129000),
    (48, N'Áo khoác bomber bé trai', '5-6T', 1, 289000)
) AS d(OrderId, ProductName, Size, Quantity, UnitPrice)
JOIN dbo.Products p        ON p.ProductName = d.ProductName
JOIN dbo.ProductVariants v ON v.ProductId = p.ProductId AND v.Size = d.Size;

-- Phương thức thanh toán / giao hàng mẫu (mặc định COD + giao tiêu chuẩn miễn phí)
UPDATE dbo.Orders SET PaymentMethod = 'BankTransfer' WHERE OrderId % 3 = 0;
UPDATE dbo.Orders SET ShippingMethod = 'Express', ShippingFee = 30000 WHERE OrderId % 4 = 0;

-- Đồng bộ TotalAmount = tổng tiền hàng + phí giao hàng (nhất quán dữ liệu)
UPDATE o
SET o.TotalAmount = x.Total + o.ShippingFee
FROM dbo.Orders o
JOIN (SELECT OrderId, SUM(Quantity * UnitPrice) AS Total
      FROM dbo.OrderDetails GROUP BY OrderId) x ON x.OrderId = o.OrderId;
GO

/* ---------------------------------------------------------------------
   6. KIỂM TRA NHANH SAU KHI CHẠY
   ---------------------------------------------------------------------
   SELECT COUNT(*) AS Users    FROM dbo.Users;            -- 7
   SELECT COUNT(*) AS Cats     FROM dbo.Categories;       -- 10
   SELECT COUNT(*) AS Products FROM dbo.Products;         -- 41
   SELECT COUNT(*) AS Variants FROM dbo.ProductVariants;  -- 159
   SELECT COUNT(*) AS Images   FROM dbo.ProductImages;    -- 41
   SELECT COUNT(*) AS Orders   FROM dbo.Orders;           -- 48
   --------------------------------------------------------------------- */
