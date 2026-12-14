using System.Data;
using static QuanLyPhongTro.DAL.Db;

namespace QuanLyPhongTro.DAL;

/// <summary>Số liệu một tháng (hoặc dòng tổng cả năm).</summary>
public record ThongKeThang(string Ky, decimal TienPhong, decimal TienDien, decimal TienNuoc, decimal DichVu,
    decimal PhaiThu, decimal DaThu, decimal ThucNhan)
{
    public decimal ConNo => PhaiThu - DaThu;
}

public static class ThongKeDAL
{
    /// <summary>
    /// Đủ 12 tháng của năm. PhaiThu / DaThu / ConNo tính theo KỲ hóa đơn;
    /// ThucNhan là tiền nhận trong tháng theo ngày đóng (kể cả trả nợ kỳ cũ). Chỉ SELECT.
    /// </summary>
    public static List<ThongKeThang> TheoNam(int chuTroId, int nam)
    {
        var hoaDon = Query(@"
            SELECT d.Thang, SUM(d.TienPhong) AS P, SUM(d.TienDien) AS D, SUM(d.TienNuoc) AS N,
                   SUM(d.TienDichVuKhac) AS K, SUM(d.TongTien) AS T,
                   SUM(CASE WHEN d.TrangThai=N'DaDong' THEN d.TongTien ELSE ISNULL(tt.DaThu,0) END) AS DT
            FROM HoaDon d
            JOIN HopDong h ON h.Id=d.HopDongId JOIN Phong p ON p.Id=h.PhongId
            LEFT JOIN (SELECT HoaDonId, SUM(SoTien) AS DaThu FROM ThanhToan GROUP BY HoaDonId) tt ON tt.HoaDonId=d.Id
            WHERE p.ChuTroId=@c AND d.Nam=@n
            GROUP BY d.Thang", P("@c", chuTroId), P("@n", nam)).Rows.Cast<DataRow>().ToDictionary(r => (int)r["Thang"]);

        var nhan = Query(@"
            SELECT MONTH(t.NgayDong) AS Thang, SUM(t.SoTien) AS Tien
            FROM ThanhToan t JOIN HoaDon d ON d.Id=t.HoaDonId
            JOIN HopDong h ON h.Id=d.HopDongId JOIN Phong p ON p.Id=h.PhongId
            WHERE p.ChuTroId=@c AND YEAR(t.NgayDong)=@n
            GROUP BY MONTH(t.NgayDong)", P("@c", chuTroId), P("@n", nam))
            .Rows.Cast<DataRow>().ToDictionary(r => (int)r["Thang"], r => Convert.ToDecimal(r["Tien"]));

        return Enumerable.Range(1, 12).Select(m =>
        {
            hoaDon.TryGetValue(m, out var r);
            decimal So(string cot) => r == null ? 0 : Convert.ToDecimal(r[cot]);
            return new ThongKeThang($"Tháng {m}", So("P"), So("D"), So("N"), So("K"), So("T"), So("DT"),
                nhan.GetValueOrDefault(m));
        }).ToList();
    }
}
