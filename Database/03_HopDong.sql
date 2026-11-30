
USE QuanLyPhongTro;
GO

-- 1. HopDong: giá thuê chốt tại thời điểm ký
IF COL_LENGTH('HopDong','GiaThue') IS NULL
    ALTER TABLE HopDong ADD GiaThue DECIMAL(12,0) NOT NULL CONSTRAINT DF_HopDong_Gia DEFAULT 0;
GO
UPDATE h SET GiaThue = p.GiaThue FROM HopDong h JOIN Phong p ON p.Id = h.PhongId WHERE h.GiaThue = 0;
GO

-- 2. NguoiO: quan hệ, ngày vào ở; CCCD cho phép trống (trẻ em)
IF COL_LENGTH('NguoiO','QuanHe') IS NULL ALTER TABLE NguoiO ADD QuanHe NVARCHAR(30) NULL;
IF COL_LENGTH('NguoiO','NgayVaoO') IS NULL ALTER TABLE NguoiO ADD NgayVaoO DATE NULL;
GO
IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UQ_NguoiO_HopDong_CCCD')
    ALTER TABLE NguoiO DROP CONSTRAINT UQ_NguoiO_HopDong_CCCD;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NguoiO_CCCD' AND object_id = OBJECT_ID('NguoiO'))
    DROP INDEX IX_NguoiO_CCCD ON NguoiO;
GO
ALTER TABLE NguoiO ALTER COLUMN SoCCCD VARCHAR(12) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NguoiO_CCCD' AND object_id = OBJECT_ID('NguoiO'))
    CREATE INDEX IX_NguoiO_CCCD ON NguoiO(SoCCCD);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_NguoiO_HopDong_CCCD' AND object_id = OBJECT_ID('NguoiO'))
    CREATE UNIQUE INDEX UX_NguoiO_HopDong_CCCD ON NguoiO(HopDongId, SoCCCD) WHERE SoCCCD IS NOT NULL;
GO

-- 3. Đơn giá dịch vụ đã chốt trong từng hợp đồng
IF OBJECT_ID('HopDongKhoanThu') IS NULL
CREATE TABLE HopDongKhoanThu (
    Id        INT IDENTITY PRIMARY KEY,
    HopDongId INT NOT NULL REFERENCES HopDong(Id) ON DELETE CASCADE,
    ThuTu     INT NOT NULL DEFAULT 0,
    TenKhoan  NVARCHAR(50)  NOT NULL,
    PhamVi    NVARCHAR(200) NULL,
    DonVi     NVARCHAR(20)  NULL,
    DonGia    DECIMAL(12,0) NOT NULL CHECK (DonGia >= 0)
);
GO

-- 4. Phòng đang "Đang thuê" nhưng chưa có hợp đồng thì trả về "Trống" (vd P101 trong dữ liệu mẫu)
UPDATE Phong SET TrangThai = N'Trong'
WHERE TrangThai = N'DangThue'
  AND NOT EXISTS (SELECT 1 FROM HopDong h WHERE h.PhongId = Phong.Id AND h.TrangThai = N'HieuLuc');
GO