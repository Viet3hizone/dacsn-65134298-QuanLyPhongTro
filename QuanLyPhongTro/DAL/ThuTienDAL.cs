using System.Data;
using static QuanLyPhongTro.DAL.Db;

namespace QuanLyPhongTro.DAL;

public record CongNo(int Id, int ChiSoId, int Thang, int Nam, string MaPhong, string Khach,
    DateTime HanDong, decimal TongTien, decimal DaThu)
{
    public string Ky => $"{Thang:00}/{Nam}";
    public decimal ConNo => TongTien - DaThu;
    public bool QuaHan => ConNo > 0 && HanDong.Date < DateTime.Today;
    public string TrangThaiText => ConNo <= 0 ? "Đã thanh toán"
        : (DaThu > 0 ? "Đóng một phần" : "Chưa thanh toán") + (QuaHan ? " (quá hạn)" : "");
}

/// <summary>Một dòng của bảng ThanhToan. HinhThuc lưu không dấu: TienMat / ChuyenKhoan.</summary>
public record ThanhToan(int Id, DateTime NgayDong, decimal SoTien, string HinhThuc, string GhiChu)
{
    public string HinhThucText => HinhThuc == "ChuyenKhoan" ? "Chuyển khoản" : "Tiền mặt";
}

public static class ThuTienDAL
{
    public static List<CongNo> GetCongNo(int chuTroId) =>
        Query(@"SELECT d.Id, d.ChiSoId, d.Thang, d.Nam, d.TongTien, d.HanDong, p.MaPhong, k.HoTen,
                  CASE WHEN d.TrangThai=N'DaDong' THEN d.TongTien
                       ELSE ISNULL((SELECT SUM(SoTien) FROM ThanhToan t WHERE t.HoaDonId=d.Id),0) END AS DaThu
                FROM HoaDon d JOIN HopDong h ON h.Id=d.HopDongId
                JOIN Phong p ON p.Id=h.PhongId JOIN Khach k ON k.Id=h.KhachId
                WHERE p.ChuTroId=@c ORDER BY d.Nam DESC, d.Thang DESC, p.MaPhong", P("@c", chuTroId))
        .Rows.Cast<DataRow>().Select(r => new CongNo((int)r["Id"], (int)r["ChiSoId"],
            Convert.ToInt32(r["Thang"]), Convert.ToInt32(r["Nam"]), (string)r["MaPhong"], (string)r["HoTen"],
            (DateTime)r["HanDong"], Convert.ToDecimal(r["TongTien"]), Convert.ToDecimal(r["DaThu"]))).ToList();

    public static List<ThanhToan> GetThanhToan(int hoaDonId) =>
        Query("SELECT * FROM ThanhToan WHERE HoaDonId=@h ORDER BY NgayDong, Id", P("@h", hoaDonId))
        .Rows.Cast<DataRow>().Select(r => new ThanhToan((int)r["Id"], (DateTime)r["NgayDong"],
            (decimal)r["SoTien"], (string)r["HinhThuc"], r["GhiChu"] as string ?? "")).ToList();

    /// <summary>Ghi vào bảng ThanhToan và cập nhật trạng thái hóa đơn trong một transaction.</summary>
    public static void Thu(int hoaDonId, decimal soTien, DateTime ngay, string hinhThuc, string? ghiChu, int chuTroId)
    {
        using var c = GetConnection();
        c.Open();
        using var tx = c.BeginTransaction();   // lỗi giữa chừng: dispose sẽ tự rollback

        // UPDLOCK: tránh hai lần thu cùng lúc làm thu vượt số nợ
        var con = ScalarTx(c, tx,
            @"SELECT d.TongTien - ISNULL((SELECT SUM(SoTien) FROM ThanhToan WHERE HoaDonId=d.Id),0)
              FROM HoaDon d WITH (UPDLOCK) JOIN HopDong h ON h.Id=d.HopDongId JOIN Phong p ON p.Id=h.PhongId
              WHERE d.Id=@h AND p.ChuTroId=@c AND d.TrangThai<>N'DaDong'", P("@h", hoaDonId), P("@c", chuTroId));
        if (con == null) throw new InvalidOperationException("Hóa đơn không tồn tại hoặc đã thanh toán đủ.");

        decimal conNo = Convert.ToDecimal(con);
        if (soTien <= 0 || soTien > conNo)
            throw new InvalidOperationException($"Số tiền thu phải lớn hơn 0 và không vượt quá {conNo:N0} VNĐ.");

        ExecTx(c, tx, "INSERT INTO ThanhToan(HoaDonId,SoTien,NgayDong,HinhThuc,GhiChu) VALUES(@h,@s,@n,@ht,@g)",
            P("@h", hoaDonId), P("@s", soTien), P("@n", ngay), P("@ht", hinhThuc), P("@g", ghiChu));
        ExecTx(c, tx, "UPDATE HoaDon SET TrangThai=@t WHERE Id=@h",
            P("@t", soTien == conNo ? "DaDong" : "DongMotPhan"), P("@h", hoaDonId));
        tx.Commit();
    }

    /// <summary>Thông tin in trên đầu phiếu thu.</summary>
    public static (string NhaTro, string DiaChi, string Sdt, string NganHang) GetChuTro(int chuTroId)
    {
        var r = Query(@"SELECT TOP 1 n.TenNhaTro, n.DiaChiCuThe, n.Huyen, n.Tinh, c.SDT,
                          c.TenNganHang, c.SoTaiKhoan, c.TenChuTaiKhoan
                        FROM ChuTro c JOIN NhaTro n ON n.ChuTroId=c.Id WHERE c.Id=@c ORDER BY n.Id",
                      P("@c", chuTroId)).Rows[0];
        string nganHang = r["SoTaiKhoan"] is string stk
            ? $"{r["TenNganHang"]} - {stk} - {r["TenChuTaiKhoan"]}" : "";
        return (r["TenNhaTro"] as string ?? "Nhà trọ",
            $"{r["DiaChiCuThe"]}, {r["Huyen"]}, {r["Tinh"]}", r["SDT"] as string ?? "", nganHang);
    }
}
