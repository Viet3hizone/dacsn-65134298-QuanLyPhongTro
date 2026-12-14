-- =============================================
-- CSDL: Quản lý phòng trọ (SQL Server 2022 / SSMS)
-- Theo góp ý của thầy:
--   - BỎ ảnh CCCD (chỉ giữ số CCCD dạng chữ)
--   - BỎ luồng khách tự đăng ký / duyệt
--   - BỎ tài khoản người thuê (chỉ chủ trọ đăng nhập)
-- Các bảng AnhNhaTro, AnhPhong, PhuongTien vẫn giữ trong CSDL nhưng KHÔNG làm giao diện.
-- Chạy file này sẽ XÓA và tạo lại toàn bộ database QuanLyPhongTro.
-- =============================================

USE master;
GO
IF DB_ID(N'QuanLyPhongTro') IS NOT NULL
BEGIN
    ALTER DATABASE QuanLyPhongTro SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE QuanLyPhongTro;
END
GO
CREATE DATABASE QuanLyPhongTro;
GO
USE QuanLyPhongTro;
GO

-- 1. Tài khoản (chỉ chủ trọ)
CREATE TABLE TaiKhoan (
    Id           INT IDENTITY PRIMARY KEY,
    TenDangNhap  VARCHAR(50)  NOT NULL UNIQUE,
    MatKhauHash  VARCHAR(256) NOT NULL,          -- băm SHA256 + salt
    Salt         VARCHAR(64)  NOT NULL,
    Role         NVARCHAR(10) NOT NULL CHECK (Role = N'ChuTro'),
    NgayTao      DATETIME     NOT NULL DEFAULT GETDATE()
);

CREATE TABLE ChuTro (
    Id             INT IDENTITY PRIMARY KEY,
    TaiKhoanId     INT NOT NULL UNIQUE REFERENCES TaiKhoan(Id),
    HoTen          NVARCHAR(100) NOT NULL,
    SDT            VARCHAR(15)   NOT NULL,
    MaChuTro       VARCHAR(10)   NOT NULL UNIQUE,   -- ví dụ CT0001
    AnhQR          VARCHAR(260)  NULL,              -- ảnh QR nhận tiền
    TenNganHang    NVARCHAR(50)  NULL,
    SoTaiKhoan     VARCHAR(30)   NULL,
    TenChuTaiKhoan NVARCHAR(100) NULL
);

-- Khách thuê: chỉ là dữ liệu quản lý, không có tài khoản đăng nhập
CREATE TABLE Khach (
    Id           INT IDENTITY PRIMARY KEY,
    HoTen        NVARCHAR(100) NOT NULL,
    SDT          VARCHAR(15)   NOT NULL,
    SoCCCD       VARCHAR(12)   NOT NULL UNIQUE,                 -- chỉ lưu số, KHÔNG lưu ảnh CCCD
    NgaySinh     DATE          NULL,
    QueQuan      NVARCHAR(100) NULL,
    ChuTroId     INT           NULL REFERENCES ChuTro(Id),      -- khách thuộc chủ trọ nào
    TrangThai    NVARCHAR(10)  NOT NULL DEFAULT N'HoatDong'
                 CHECK (TrangThai IN (N'HoatDong'))
);
GO

-- 2. Nhà trọ & phòng
CREATE TABLE NhaTro (
    Id          INT IDENTITY PRIMARY KEY,
    ChuTroId    INT NOT NULL REFERENCES ChuTro(Id),
    TenNhaTro   NVARCHAR(100) NULL,
    Tinh        NVARCHAR(50)  NOT NULL,
    Huyen       NVARCHAR(50)  NOT NULL,             -- huyện / thành phố
    DiaChiCuThe NVARCHAR(200) NOT NULL,
    MoTa        NVARCHAR(500) NULL
);


CREATE TABLE Phong (
    Id           INT IDENTITY PRIMARY KEY,
    NhaTroId     INT NOT NULL REFERENCES NhaTro(Id),
    ChuTroId     INT NOT NULL REFERENCES ChuTro(Id),
    MaPhong      VARCHAR(10) NOT NULL,                 -- ví dụ P101
    TenPhong     NVARCHAR(50) NOT NULL,                -- ví dụ Phòng 101
    ViTri        NVARCHAR(50) NULL,
    DienTich     DECIMAL(6,2) NULL,
    GiaThue      DECIMAL(12,0) NOT NULL CHECK (GiaThue >= 0),
    SoNguoiToiDa INT NOT NULL DEFAULT 2 CHECK (SoNguoiToiDa >= 1),
    TienNghi     NVARCHAR(200) NULL,
    TrangThai    NVARCHAR(10) NOT NULL DEFAULT N'Trong'
                 CHECK (TrangThai IN (N'Trong', N'DangThue', N'BaoTri')),
    MoTa         NVARCHAR(500) NULL,
    CONSTRAINT UQ_Phong_Chu_Ma UNIQUE (ChuTroId, MaPhong)
);

-- 3. Hợp đồng, người ở, xe
CREATE TABLE HopDong (
    Id           INT IDENTITY PRIMARY KEY,
    PhongId      INT NOT NULL REFERENCES Phong(Id),
    KhachId      INT NOT NULL REFERENCES Khach(Id),             -- người đại diện
    SoThang      INT NOT NULL CHECK (SoThang >= 6),
    NgayBatDau   DATE NULL,
    NgayKetThuc  DATE NULL,
    TienCoc      DECIMAL(12,0) NOT NULL DEFAULT 0,
    GiaThue      DECIMAL(12,0) NOT NULL DEFAULT 0 CHECK (GiaThue >= 0),
    SoNguoi      INT NOT NULL CHECK (SoNguoi >= 1),
    ChiSoDienDau INT NULL CHECK (ChiSoDienDau >= 0),
    ChiSoNuocDau INT NULL CHECK (ChiSoNuocDau >= 0),
    TrangThai    NVARCHAR(10) NOT NULL DEFAULT N'HieuLuc'
                 CHECK (TrangThai IN (N'HieuLuc', N'KetThuc')),
    NgayTao      DATETIME NOT NULL DEFAULT GETDATE()
);
-- Mỗi phòng chỉ có 1 hợp đồng hiệu lực
CREATE UNIQUE INDEX UX_HopDong_PhongHieuLuc
    ON HopDong(PhongId) WHERE TrangThai = N'HieuLuc';

CREATE TABLE NguoiO (
    Id         INT IDENTITY PRIMARY KEY,
    HopDongId  INT NOT NULL REFERENCES HopDong(Id) ON DELETE CASCADE,
    HoTen      NVARCHAR(100) NOT NULL,
    NgaySinh   DATE NULL,
    SoCCCD     VARCHAR(12) NULL,
    SDT        VARCHAR(15) NULL,
    QuanHe     NVARCHAR(30) NULL,
    NgayVaoO   DATE NULL
);
CREATE UNIQUE INDEX UX_NguoiO_HopDong_CCCD ON NguoiO(HopDongId, SoCCCD) WHERE SoCCCD IS NOT NULL;

CREATE TABLE HopDongKhoanThu (
    Id         INT IDENTITY PRIMARY KEY,
    HopDongId  INT NOT NULL REFERENCES HopDong(Id) ON DELETE CASCADE,
    ThuTu      INT NOT NULL,
    TenKhoan   NVARCHAR(50)  NOT NULL,
    PhamVi     NVARCHAR(100) NULL,
    DonVi      NVARCHAR(20)  NULL,
    DonGia     DECIMAL(12,0) NOT NULL CHECK (DonGia >= 0)
);

CREATE TABLE PhuongTien (
    Id        INT IDENTITY PRIMARY KEY,
    NguoiOId  INT NOT NULL REFERENCES NguoiO(Id) ON DELETE CASCADE,
    BienSoXe  VARCHAR(15) NOT NULL,
    LoaiXe    NVARCHAR(30) NULL
);
GO

-- 4. Dịch vụ, điện nước, hóa đơn, thanh toán
CREATE TABLE DichVu (
    Id           INT IDENTITY PRIMARY KEY,
    ChuTroId     INT NOT NULL REFERENCES ChuTro(Id),
    TenDichVu    NVARCHAR(50) NOT NULL,
    LoaiDichVu   NVARCHAR(10) NOT NULL
                 CHECK (LoaiDichVu IN (N'Dien', N'Nuoc', N'Khac')),
    DonGia       DECIMAL(12,0) NOT NULL CHECK (DonGia >= 0),
    DonVi        NVARCHAR(20) NULL,
    TuMuc        INT NULL,
    DenMuc       INT NULL,
    PhanTramPhat DECIMAL(5,2) NOT NULL DEFAULT 0
                 CHECK (PhanTramPhat >= 0),
    CONSTRAINT UQ_DichVu_Ten UNIQUE (ChuTroId, TenDichVu),
    CONSTRAINT CK_DichVu_Muc CHECK (TuMuc IS NULL OR DenMuc IS NULL OR DenMuc >= TuMuc)
);

CREATE TABLE ChiSoDienNuoc (
    Id       INT IDENTITY PRIMARY KEY,
    PhongId  INT NOT NULL REFERENCES Phong(Id),
    Thang    INT NOT NULL CHECK (Thang BETWEEN 1 AND 12),
    Nam      INT NOT NULL,
    DienCu   INT NOT NULL CHECK (DienCu >= 0),
    DienMoi  INT NOT NULL,
    NuocCu   INT NOT NULL CHECK (NuocCu >= 0),
    NuocMoi  INT NOT NULL,
    CONSTRAINT CK_Dien CHECK (DienMoi >= DienCu),
    CONSTRAINT CK_Nuoc CHECK (NuocMoi >= NuocCu),
    CONSTRAINT UQ_ChiSo_Phong_Thang UNIQUE (PhongId, Nam, Thang)
);

CREATE TABLE HoaDon (
    Id             INT IDENTITY PRIMARY KEY,
    HopDongId      INT NOT NULL REFERENCES HopDong(Id),
    ChiSoId        INT NOT NULL REFERENCES ChiSoDienNuoc(Id),
    Thang          INT NOT NULL,
    Nam            INT NOT NULL,
    TienPhong      DECIMAL(12,0) NOT NULL,
    TienDien       DECIMAL(12,0) NOT NULL,
    TienNuoc       DECIMAL(12,0) NOT NULL,
    TienDichVuKhac DECIMAL(12,0) NOT NULL DEFAULT 0,
    TongTien       DECIMAL(12,0) NOT NULL,
    HanDong        DATE NOT NULL,
    TrangThai      NVARCHAR(12) NOT NULL DEFAULT N'ChuaDong'
                   CHECK (TrangThai IN (N'ChuaDong', N'DongMotPhan', N'DaDong')),
    CONSTRAINT UQ_HoaDon_HD_Thang UNIQUE (HopDongId, Nam, Thang)
);

CREATE TABLE HoaDonChiTiet(
    Id INT IDENTITY PRIMARY KEY,
    HoaDonId INT NOT NULL REFERENCES HoaDon(Id) ON DELETE CASCADE,
    KhoanMuc NVARCHAR(100) NOT NULL,
    SoLuong INT NOT NULL,
    DonVi NVARCHAR(20) NULL,
    DonGia DECIMAL(18,2) NOT NULL,
    ThanhTien DECIMAL(18,0) NOT NULL
);

CREATE TABLE ThanhToan (
    Id        INT IDENTITY PRIMARY KEY,
    HoaDonId  INT NOT NULL REFERENCES HoaDon(Id),
    SoTien    DECIMAL(12,0) NOT NULL CHECK (SoTien > 0),
    HinhThuc  NVARCHAR(20) NOT NULL CHECK (HinhThuc IN (N'TienMat', N'ChuyenKhoan')),
    NgayDong  DATETIME NOT NULL DEFAULT GETDATE(),
    GhiChu    NVARCHAR(200) NULL
);
GO
-- Thêm cột số xe, KHÔNG xóa dữ liệu. Chạy lại nhiều lần được.
USE QuanLyPhongTro;
GO
IF COL_LENGTH('HopDong', 'SoXe') IS NULL
    ALTER TABLE HopDong ADD SoXe INT NOT NULL DEFAULT 0 CHECK (SoXe BETWEEN 0 AND 20);
GO


-- Gắn phương tiện vào hợp đồng, KHÔNG xóa dữ liệu. Chạy lại nhiều lần được.
USE QuanLyPhongTro;
GO
IF COL_LENGTH('PhuongTien', 'HopDongId') IS NULL
    ALTER TABLE PhuongTien ADD HopDongId INT NULL REFERENCES HopDong(Id);
GO
-- NULL = xe của người đại diện
ALTER TABLE PhuongTien ALTER COLUMN NguoiOId INT NULL;
GO
UPDATE x SET HopDongId = n.HopDongId
FROM PhuongTien x JOIN NguoiO n ON n.Id = x.NguoiOId
WHERE x.HopDongId IS NULL;
GO 

-- Thêm bảng lịch sử thay công tơ. KHÔNG xóa dữ liệu, chạy lại được.
USE QuanLyPhongTro;
GO
IF OBJECT_ID(N'ThayCongTo') IS NULL
CREATE TABLE ThayCongTo (
    Id        INT IDENTITY PRIMARY KEY,
    PhongId   INT NOT NULL REFERENCES Phong(Id),
    HopDongId INT NOT NULL REFERENCES HopDong(Id),
    Thang     INT NOT NULL CHECK (Thang BETWEEN 1 AND 12),
    Nam       INT NOT NULL,
    Loai      NVARCHAR(10) NOT NULL CHECK (Loai IN (N'Dien', N'Nuoc')),
    SoCu      INT NOT NULL CHECK (SoCu >= 0),       -- số đầu kỳ trên công tơ cũ
    SoChotCu  INT NOT NULL,                         -- số lúc tháo công tơ cũ
    SoDauMoi  INT NOT NULL CHECK (SoDauMoi >= 0),   -- số ban đầu của công tơ mới
    LyDo      NVARCHAR(200) NOT NULL,
    NgayGhi   DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT CK_ThayCongTo_Chot CHECK (SoChotCu >= SoCu)
);
GO
 
