-- =============================================
-- BỔ SUNG 2 CHỦ TRỌ (chutro02, chutro03) + HÓA ĐƠN T01..T12/2026
-- Chạy trên database đã tạo bằng DataBase.sql. KHÔNG xóa database.
-- Chạy lại nhiều lần được. Đã chạy script cũ rồi cũng dùng file này để sửa.
-- Mật khẩu của cả hai tài khoản: 123456
-- Bấm Execute cho TOÀN BỘ file (không bôi đen từng đoạn).
-- =============================================
USE QuanLyPhongTro;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;      -- lỗi giữa chừng thì hủy toàn bộ
BEGIN TRAN;

DECLARE @Hash2 VARCHAR(64) = '0EE1361E151091B9DB7A4F979A893BAE5AB1875764F075A8628B9D3D46B84E15';
DECLARE @Hash3 VARCHAR(64) = '1EEDEB5944BBCFF28F6A62B15153D0FADED40E21A2CFC39D446A9FDB4E8C7C76';

-- ---------- 0. Đã có dữ liệu chưa? ----------
DECLARE @DaCo INT =
   (SELECT COUNT(*) FROM TaiKhoan t JOIN ChuTro c ON c.TaiKhoanId = t.Id
    WHERE (t.TenDangNhap = 'chutro02' AND c.HoTen = N'Trần Quốc Bảo')
       OR (t.TenDangNhap = 'chutro03' AND c.HoTen = N'Lê Thị Hạnh'));

IF @DaCo <> 2 AND EXISTS (SELECT 1 FROM TaiKhoan WHERE TenDangNhap IN ('chutro02','chutro03'))
    THROW 50001, N'Tên đăng nhập chutro02/chutro03 đã được dùng cho dữ liệu khác. Chưa thay đổi gì.', 1;

-- ---------- 1. Thêm dữ liệu (chỉ khi chưa có) ----------
IF @DaCo = 0
BEGIN
    -- Mã chủ trọ tạm, cuối phần này đổi thành CT + Id giống phần mềm
    INSERT INTO TaiKhoan (TenDangNhap, MatKhauHash, Salt, Role)
    VALUES ('chutro02', @Hash2, 'salt_ct02_2026', N'ChuTro');
    DECLARE @TK2 INT = SCOPE_IDENTITY();

    INSERT INTO ChuTro (TaiKhoanId, HoTen, SDT, MaChuTro, AnhQR, TenNganHang, SoTaiKhoan, TenChuTaiKhoan)
    VALUES (@TK2, N'Trần Quốc Bảo', '0908223344', 'TMP02', '/uploads/qr/ct0002.png',
            N'MBBank', '090822334488', N'TRAN QUOC BAO');
    DECLARE @CT2 INT = SCOPE_IDENTITY();

    INSERT INTO TaiKhoan (TenDangNhap, MatKhauHash, Salt, Role)
    VALUES ('chutro03', @Hash3, 'salt_ct03_2026', N'ChuTro');
    DECLARE @TK3 INT = SCOPE_IDENTITY();

    INSERT INTO ChuTro (TaiKhoanId, HoTen, SDT, MaChuTro, AnhQR, TenNganHang, SoTaiKhoan, TenChuTaiKhoan)
    VALUES (@TK3, N'Lê Thị Hạnh', '0935667788', 'TMP03', '/uploads/qr/ct0003.png',
            N'Techcombank', '190366778899', N'LE THI HANH');
    DECLARE @CT3 INT = SCOPE_IDENTITY();

    INSERT INTO NhaTro (ChuTroId, TenNhaTro, Tinh, Huyen, DiaChiCuThe, MoTa)
    VALUES (@CT2, N'Nhà trọ Hướng Dương', N'Khánh Hòa', N'Nha Trang',
            N'115 Lê Hồng Phong, Phường Phước Hải', N'Khu dân cư yên tĩnh, có sân phơi rộng');
    DECLARE @NT2 INT = SCOPE_IDENTITY();

    INSERT INTO NhaTro (ChuTroId, TenNhaTro, Tinh, Huyen, DiaChiCuThe, MoTa)
    VALUES (@CT3, N'Nhà trọ An Khang', N'Khánh Hòa', N'Nha Trang',
            N'27 Yersin, Phường Phương Sài', N'Gần chợ và bến xe buýt, có hầm xe');
    DECLARE @NT3 INT = SCOPE_IDENTITY();

    INSERT INTO Phong (NhaTroId, ChuTroId, MaPhong, TenPhong, ViTri, DienTich, GiaThue, SoNguoiToiDa, TienNghi, TrangThai, MoTa)
    VALUES
      (@NT2, @CT2, 'P101', N'Phòng 101', N'Tầng 1', 24, 3400000, 2, N'Máy lạnh, tủ lạnh mini, kệ bếp', N'DangThue', N'Phòng đang thuê ổn định'),
      (@NT2, @CT2, 'P102', N'Phòng 102', N'Tầng 1', 21, 2900000, 2, N'Quạt máy, tủ đồ', N'DangThue', N'Phòng đang thuê ổn định'),
      (@NT2, @CT2, 'P201', N'Phòng 201', N'Tầng 2', 26, 3700000, 3, N'Máy lạnh, máy nước nóng', N'Trong', N'Phòng trống'),
      (@NT2, @CT2, 'P202', N'Phòng 202', N'Tầng 2', 22, 3300000, 2, N'Máy lạnh, tủ đồ', N'BaoTri', N'Đang sơn lại tường và thay khóa'),
      (@NT3, @CT3, 'P101', N'Phòng 101', N'Tầng 1', 23, 3500000, 2, N'Máy lạnh, tủ đồ, nước nóng', N'DangThue', N'Phòng đang thuê'),
      (@NT3, @CT3, 'P102', N'Phòng 102', N'Tầng 1', 20, 3000000, 2, N'Quạt máy, kệ bếp', N'DangThue', N'Phòng đang thuê'),
      (@NT3, @CT3, 'P201', N'Phòng 201', N'Tầng 2', 25, 3800000, 3, N'Máy lạnh, ban công', N'Trong', N'Phòng trống'),
      (@NT3, @CT3, 'P202', N'Phòng 202', N'Tầng 2', 22, 3400000, 2, N'Máy lạnh, tủ đồ', N'BaoTri', N'Đang sửa điều hòa');

    INSERT INTO Khach (HoTen, SDT, SoCCCD, NgaySinh, QueQuan, ChuTroId)
    VALUES
      (N'Đỗ Minh Tuấn',      '0914556677', '056197002211', '19970319', N'Khánh Hòa', @CT2),
      (N'Võ Thị Mai',        '0977889900', '056200004433', '20000925', N'Đắk Lắk',   @CT2),
      (N'Nguyễn Hoàng Phúc', '0909334455', '056196006655', '19960712', N'Khánh Hòa', @CT3),
      (N'Phạm Thị Ngọc',     '0944112299', '056201008899', '20011203', N'Bình Định', @CT3);

    INSERT INTO DichVu (ChuTroId, TenDichVu, LoaiDichVu, DonGia, DonVi, PhanTramPhat)
    SELECT c.Id, v.Ten, v.Loai, v.Gia, v.DonVi, v.Phat
    FROM (VALUES (@CT2, 100000), (@CT3, 120000)) c(Id, GiaWifi)
    CROSS APPLY (VALUES
        (N'Điện sinh hoạt', N'Dien', 3800,      N'kWh',   5),
        (N'Nước sinh hoạt', N'Nuoc', 15000,     N'm3',    5),
        (N'Wifi & Rác',     N'Khac', c.GiaWifi, N'Phòng', 0),
        (N'Gửi xe máy',     N'Khac', 100000,    N'xe',    0)
    ) v(Ten, Loai, Gia, DonVi, Phat);

    INSERT INTO HopDong (PhongId, KhachId, SoThang, NgayBatDau, NgayKetThuc, TienCoc, GiaThue, SoNguoi, SoXe, ChiSoDienDau, ChiSoNuocDau)
    SELECT p.Id, k.Id, 12, '20260101', '20261231', p.GiaThue, p.GiaThue, v.SoNguoi, 1, v.Dien0, v.Nuoc0
    FROM (VALUES
        (@CT2, 'P101', '056197002211', 1, 100, 20),
        (@CT2, 'P102', '056200004433', 2,  50, 10),
        (@CT3, 'P101', '056196006655', 2, 200, 40),
        (@CT3, 'P102', '056201008899', 1, 150, 25)
    ) v(ChuTroId, MaPhong, CCCD, SoNguoi, Dien0, Nuoc0)
    JOIN Phong p ON p.ChuTroId = v.ChuTroId AND p.MaPhong = v.MaPhong
    JOIN Khach k ON k.SoCCCD = v.CCCD;

    INSERT INTO HopDongKhoanThu (HopDongId, ThuTu, TenKhoan, PhamVi, DonVi, DonGia)
    SELECT h.Id, v.ThuTu, d.TenDichVu, v.PhamVi, d.DonVi, d.DonGia
    FROM HopDong h
    JOIN Phong p ON p.Id = h.PhongId
    JOIN DichVu d ON d.ChuTroId = p.ChuTroId
    JOIN (VALUES
        (N'Điện sinh hoạt', 1, N'Theo đồng hồ phòng'),
        (N'Nước sinh hoạt', 2, N'Theo đồng hồ phòng'),
        (N'Wifi & Rác',     3, N'Toàn phòng'),
        (N'Gửi xe máy',     4, N'1 xe đăng ký')
    ) v(Ten, ThuTu, PhamVi) ON v.Ten = d.TenDichVu
    WHERE p.ChuTroId IN (@CT2, @CT3);

    INSERT INTO PhuongTien (HopDongId, NguoiOId, BienSoXe, LoaiXe)
    SELECT h.Id, NULL, v.BienSo, v.Loai
    FROM (VALUES
        (@CT2, 'P101', '79H1-11223', N'Xe số'),
        (@CT2, 'P102', '47B1-66778', N'Xe tay ga'),
        (@CT3, 'P101', '79H1-55443', N'Xe tay ga'),
        (@CT3, 'P102', '77C1-99887', N'Xe số')
    ) v(ChuTroId, MaPhong, BienSo, Loai)
    JOIN Phong p ON p.ChuTroId = v.ChuTroId AND p.MaPhong = v.MaPhong
    JOIN HopDong h ON h.PhongId = p.Id AND h.TrangThai = N'HieuLuc';

    -- Chỉ số điện nước 12 tháng
    INSERT INTO ChiSoDienNuoc (PhongId, Thang, Nam, DienCu, DienMoi, NuocCu, NuocMoi)
    SELECT p.Id, t.Thang, 2026,
           h.ChiSoDienDau + (t.Thang - 1) * v.SoDien, h.ChiSoDienDau + t.Thang * v.SoDien,
           h.ChiSoNuocDau + (t.Thang - 1) * v.SoNuoc, h.ChiSoNuocDau + t.Thang * v.SoNuoc
    FROM (VALUES
        (@CT2, 'P101', 50, 6), (@CT2, 'P102', 40, 5),
        (@CT3, 'P101', 55, 7), (@CT3, 'P102', 42, 5)
    ) v(ChuTroId, MaPhong, SoDien, SoNuoc)
    JOIN Phong p ON p.ChuTroId = v.ChuTroId AND p.MaPhong = v.MaPhong
    JOIN HopDong h ON h.PhongId = p.Id AND h.TrangThai = N'HieuLuc'
    CROSS JOIN (VALUES (1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12)) t(Thang);

    -- Hóa đơn: T1..T11 đã thu (T11 của P102 đóng một phần), T12 chưa thu
    INSERT INTO HoaDon (HopDongId, ChiSoId, Thang, Nam, TienPhong, TienDien, TienNuoc, TienDichVuKhac, TongTien, HanDong, TrangThai)
    SELECT h.Id, cs.Id, cs.Thang, cs.Nam, h.GiaThue, x.Dien, x.Nuoc, x.Khac,
           h.GiaThue + x.Dien + x.Nuoc + x.Khac,
           DATEADD(MONTH, 1, DATEFROMPARTS(cs.Nam, cs.Thang, 5)),
           CASE WHEN cs.Thang = 12 THEN N'ChuaDong'
                WHEN cs.Thang = 11 AND p.MaPhong = 'P102' THEN N'DongMotPhan'
                ELSE N'DaDong' END
    FROM HopDong h
    JOIN Phong p ON p.Id = h.PhongId
    JOIN ChiSoDienNuoc cs ON cs.PhongId = p.Id AND cs.Nam = 2026
    CROSS APPLY (SELECT (cs.DienMoi - cs.DienCu) * 3800 AS Dien,
                        (cs.NuocMoi - cs.NuocCu) * 15000 AS Nuoc,
                        CASE WHEN p.ChuTroId = @CT2 THEN 200000 ELSE 220000 END AS Khac) x
    WHERE p.ChuTroId IN (@CT2, @CT3) AND h.TrangThai = N'HieuLuc';

    INSERT INTO ThanhToan (HoaDonId, SoTien, HinhThuc, NgayDong, GhiChu)
    SELECT d.Id,
           CASE WHEN d.TrangThai = N'DaDong' THEN d.TongTien ELSE 1500000 END,
           N'ChuyenKhoan', DATEFROMPARTS(d.Nam, d.Thang, 10),
           CASE WHEN d.TrangThai = N'DaDong' THEN N'Thanh toán đủ hóa đơn tháng '
                ELSE N'Đóng một phần hóa đơn tháng ' END
           + CAST(d.Thang AS NVARCHAR(2)) + N'/2026'
    FROM HoaDon d
    JOIN HopDong h ON h.Id = d.HopDongId
    JOIN Phong p ON p.Id = h.PhongId
    WHERE p.ChuTroId IN (@CT2, @CT3) AND d.TrangThai <> N'ChuaDong';
END

-- ---------- 2. Sửa lỗi (cũng áp dụng cho dữ liệu đã chạy từ script cũ) ----------
DECLARE @Ids TABLE (Id INT PRIMARY KEY);
INSERT INTO @Ids
SELECT c.Id FROM ChuTro c JOIN TaiKhoan t ON t.Id = c.TaiKhoanId
WHERE t.TenDangNhap IN ('chutro02','chutro03');

-- 2.1 Mật khẩu: chỉ sửa chuỗi băm sai của script cũ, không ghi đè mật khẩu đã đổi
UPDATE TaiKhoan SET MatKhauHash = @Hash2
WHERE TenDangNhap = 'chutro02' AND MatKhauHash = 'a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3';
UPDATE TaiKhoan SET MatKhauHash = @Hash3
WHERE TenDangNhap = 'chutro03' AND MatKhauHash = 'ef2d127de37b942baad06145e54b0c619a1f22327b2ebbcfbec78f5564afe39d';

-- 2.2 Mã chủ trọ = CT + Id (đúng quy tắc của phần mềm, tránh trùng khi đăng ký mới)
UPDATE c SET MaChuTro = 'CT' + RIGHT('0000' + CAST(c.Id AS VARCHAR(10)), 4)
FROM ChuTro c
WHERE c.Id = (SELECT MIN(Id) FROM @Ids)
  AND NOT EXISTS (SELECT 1 FROM ChuTro o WHERE o.Id <> c.Id
                  AND o.MaChuTro = 'CT' + RIGHT('0000' + CAST(c.Id AS VARCHAR(10)), 4));
UPDATE c SET MaChuTro = 'CT' + RIGHT('0000' + CAST(c.Id AS VARCHAR(10)), 4)
FROM ChuTro c
WHERE c.Id = (SELECT MAX(Id) FROM @Ids)
  AND NOT EXISTS (SELECT 1 FROM ChuTro o WHERE o.Id <> c.Id
                  AND o.MaChuTro = 'CT' + RIGHT('0000' + CAST(c.Id AS VARCHAR(10)), 4));

-- 2.3 Đơn vị 'Xe' -> 'xe' để TinhTien.cs tính đúng số xe
UPDATE DichVu SET DonVi = N'xe' WHERE DonVi = N'xe' AND ChuTroId IN (SELECT Id FROM @Ids);
UPDATE k SET DonVi = N'xe'
FROM HopDongKhoanThu k
JOIN HopDong h ON h.Id = k.HopDongId
JOIN Phong p ON p.Id = h.PhongId
WHERE k.DonVi = N'xe' AND p.ChuTroId IN (SELECT Id FROM @Ids);

-- 2.4 Thêm người ở chung cho hợp đồng ghi 2 người (dữ liệu mẫu)
INSERT INTO NguoiO (HopDongId, HoTen, QuanHe, NgayVaoO)
SELECT h.Id,
       CASE k.SoCCCD WHEN '056200004433' THEN N'Võ Thị Lan' ELSE N'Nguyễn Hoàng Long' END,
       N'Anh/Chị/Em', h.NgayBatDau
FROM HopDong h JOIN Khach k ON k.Id = h.KhachId
WHERE k.SoCCCD IN ('056200004433','056196006655') AND h.SoNguoi = 2
  AND k.ChuTroId IN (SELECT Id FROM @Ids)
  AND NOT EXISTS (SELECT 1 FROM NguoiO n WHERE n.HopDongId = h.Id);

-- 2.5 Chi tiết hóa đơn (phần mềm đọc bảng này để hiển thị)
INSERT INTO HoaDonChiTiet (HoaDonId, KhoanMuc, SoLuong, DonVi, DonGia, ThanhTien)
SELECT hd.Id, v.KhoanMuc, v.SoLuong, v.DonVi, v.DonGia, v.SoLuong * v.DonGia
FROM HoaDon hd
JOIN HopDong h ON h.Id = hd.HopDongId
JOIN Phong p ON p.Id = h.PhongId
JOIN ChiSoDienNuoc cs ON cs.Id = hd.ChiSoId
CROSS APPLY (
    SELECT 0 AS ThuTu, CAST(N'Tiền phòng' AS NVARCHAR(100)) AS KhoanMuc, 1 AS SoLuong,
           CAST(N'tháng' AS NVARCHAR(20)) AS DonVi, hd.TienPhong AS DonGia
    UNION ALL
    SELECT k.ThuTu, k.TenKhoan,
           CASE k.DonVi WHEN N'kWh' THEN cs.DienMoi - cs.DienCu
                        WHEN N'm3'  THEN cs.NuocMoi - cs.NuocCu
                        WHEN N'xe'  THEN h.SoXe
                        ELSE 1 END,
           k.DonVi, k.DonGia
    FROM HopDongKhoanThu k WHERE k.HopDongId = h.Id
) v
WHERE p.ChuTroId IN (SELECT Id FROM @Ids) AND v.SoLuong > 0
  AND NOT EXISTS (SELECT 1 FROM HoaDonChiTiet x WHERE x.HoaDonId = hd.Id)
ORDER BY hd.Id, v.ThuTu;

COMMIT;

-- ---------- 3. Kiểm tra ----------
SELECT t.TenDangNhap, c.MaChuTro, c.HoTen,
       COUNT(DISTINCT p.Id) AS SoPhong,
       COUNT(DISTINCT hd.Id) AS SoHoaDon,
       COUNT(ct.Id) AS SoDongChiTiet
FROM TaiKhoan t
JOIN ChuTro c ON c.TaiKhoanId = t.Id
JOIN Phong p ON p.ChuTroId = c.Id
LEFT JOIN HopDong h ON h.PhongId = p.Id
LEFT JOIN HoaDon hd ON hd.HopDongId = h.Id
LEFT JOIN HoaDonChiTiet ct ON ct.HoaDonId = hd.Id
WHERE t.TenDangNhap IN ('chutro02','chutro03')
GROUP BY t.TenDangNhap, c.MaChuTro, c.HoTen;
GO