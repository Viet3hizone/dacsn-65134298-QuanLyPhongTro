using System.Data;
using QuanLyPhongTro.Models;
using static QuanLyPhongTro.DAL.Db;

namespace QuanLyPhongTro.DAL;

public static class HoaDonDAL
{
    public static List<ChiSo> GetChiSo(int chuTroId, int thang, int nam) =>
        Query(@"SELECT h.Id AS HopDongId, p.Id AS PhongId, p.MaPhong, cs.Id, cs.DienMoi, cs.NuocMoi,
              ISNULL(cs.DienCu, CASE WHEN tr.DienMoi > ISNULL(h.ChiSoDienDau,0) THEN tr.DienMoi ELSE ISNULL(h.ChiSoDienDau,0) END) AS DienCu,
              ISNULL(cs.NuocCu, CASE WHEN tr.NuocMoi > ISNULL(h.ChiSoNuocDau,0) THEN tr.NuocMoi ELSE ISNULL(h.ChiSoNuocDau,0) END) AS NuocCu,
              CASE WHEN EXISTS(SELECT 1 FROM HoaDon d WHERE d.ChiSoId=cs.Id AND (d.TrangThai<>N'ChuaDong' OR d.HopDongId<>h.Id))
                     OR EXISTS(SELECT 1 FROM ChiSoDienNuoc s WHERE s.PhongId=p.Id AND s.Nam*12+s.Thang>@k) THEN 1 ELSE 0 END AS Khoa
            FROM HopDong h JOIN Phong p ON p.Id=h.PhongId
            LEFT JOIN ChiSoDienNuoc cs ON cs.PhongId=p.Id AND cs.Nam*12+cs.Thang=@k
            OUTER APPLY (SELECT TOP 1 DienMoi, NuocMoi FROM ChiSoDienNuoc x
                         WHERE x.PhongId=p.Id AND x.Nam*12+x.Thang<@k ORDER BY x.Nam DESC, x.Thang DESC) tr
            WHERE p.ChuTroId=@c AND h.TrangThai=N'HieuLuc' AND YEAR(h.NgayBatDau)*12+MONTH(h.NgayBatDau)<=@k
            ORDER BY p.MaPhong", P("@c", chuTroId), P("@k", nam * 12 + thang))
        .Rows.Cast<DataRow>().Select(r => new ChiSo
        {
            Id = r["Id"] as int?, HopDongId = (int)r["HopDongId"], PhongId = (int)r["PhongId"],
            MaPhong = (string)r["MaPhong"], DienCu = (int)r["DienCu"], DienMoi = r["DienMoi"] as int?,
            NuocCu = (int)r["NuocCu"], NuocMoi = r["NuocMoi"] as int?, Khoa = (int)r["Khoa"] == 1
        }).ToList();

    /// <summary>Lưu chỉ số đã thay đổi; hóa đơn chưa thu của dòng đó bị xóa để tính lại. ds phải lấy từ GetChiSo.</summary>
    public static int LuuChiSo(IEnumerable<ChiSo> ds, int thang, int nam)
    {
        using var c = GetConnection();
        c.Open();
        using var tx = c.BeginTransaction();
        int dem = 0;
        foreach (var s in ds)
            dem += ExecTx(c, tx, @"
                IF NOT EXISTS(SELECT 1 FROM ChiSoDienNuoc WHERE PhongId=@p AND Thang=@t AND Nam=@n AND DienMoi=@dm AND NuocMoi=@nm)
                BEGIN
                    DELETE d FROM HoaDon d JOIN ChiSoDienNuoc x ON x.Id=d.ChiSoId
                      WHERE x.PhongId=@p AND x.Thang=@t AND x.Nam=@n AND d.TrangThai=N'ChuaDong';
                    UPDATE ChiSoDienNuoc SET DienMoi=@dm, NuocMoi=@nm WHERE PhongId=@p AND Thang=@t AND Nam=@n;
                    IF @@ROWCOUNT=0 INSERT INTO ChiSoDienNuoc(PhongId,Thang,Nam,DienCu,DienMoi,NuocCu,NuocMoi)
                                    VALUES(@p,@t,@n,@dc,@dm,@nc,@nm);
                END",
                P("@p", s.PhongId), P("@t", thang), P("@n", nam), P("@dc", s.DienCu), P("@dm", s.DienMoi),
                P("@nc", s.NuocCu), P("@nm", s.NuocMoi)) > 0 ? 1 : 0;
        tx.Commit();   // lỗi giữa chừng: tx bị dispose và tự rollback
        return dem;
    }

    public static (DateTime HanDong, string TrangThai, List<DongHoaDon> Dong)? GetHoaDon(int chiSoId)
    {
        var h = Query("SELECT * FROM HoaDon WHERE ChiSoId=@s", P("@s", chiSoId));
        if (h.Rows.Count == 0) return null;
        var r = h.Rows[0];
        var dong = Query("SELECT * FROM HoaDonChiTiet WHERE HoaDonId=@h ORDER BY Id", P("@h", r["Id"]))
            .Rows.Cast<DataRow>().Select(x => new DongHoaDon
            {
                KhoanMuc = (string)x["KhoanMuc"], SoLuong = (int)x["SoLuong"], DonVi = x["DonVi"] as string ?? "",
                DonGia = (decimal)x["DonGia"], ThanhTien = (decimal)x["ThanhTien"]
            }).ToList();
        return ((DateTime)r["HanDong"], (string)r["TrangThai"], dong);
    }

    /// <summary>Lập (hoặc lập lại) hóa đơn. chiSoId và hopDongId phải lấy từ GetChiSo.</summary>
    public static void LuuHoaDon(int chiSoId, int hopDongId, DateTime han, List<DongHoaDon> dong)
    {
        decimal phong = dong.Where(d => d.KhoanMuc == "Tiền phòng").Sum(d => d.ThanhTien);
        decimal dien = dong.Where(d => d.DonVi.Equals("kWh", StringComparison.OrdinalIgnoreCase)).Sum(d => d.ThanhTien);
        decimal nuoc = dong.Where(d => d.DonVi is "m³" or "m3").Sum(d => d.ThanhTien);
        decimal tong = dong.Sum(d => d.ThanhTien);

        using var c = GetConnection();
        c.Open();
        using var tx = c.BeginTransaction();
        ExecTx(c, tx, "DELETE FROM HoaDon WHERE ChiSoId=@s AND HopDongId=@hd AND TrangThai=N'ChuaDong'",
            P("@s", chiSoId), P("@hd", hopDongId));
        if (Convert.ToInt32(ScalarTx(c, tx, "SELECT COUNT(*) FROM HoaDon WHERE ChiSoId=@s", P("@s", chiSoId))) > 0)
            throw new InvalidOperationException("Chỉ số tháng này đã có hóa đơn đã thu hoặc thuộc hợp đồng khác.");

        int id = Convert.ToInt32(ScalarTx(c, tx,
            @"INSERT INTO HoaDon(HopDongId,ChiSoId,Thang,Nam,TienPhong,TienDien,TienNuoc,TienDichVuKhac,TongTien,HanDong)
              SELECT @hd,Id,Thang,Nam,@p,@d,@n,@k,@t,@h FROM ChiSoDienNuoc WHERE Id=@s;
              SELECT SCOPE_IDENTITY();",
            P("@hd", hopDongId), P("@s", chiSoId), P("@p", phong), P("@d", dien), P("@n", nuoc),
            P("@k", tong - phong - dien - nuoc), P("@t", tong), P("@h", han.Date)));
        foreach (var d in dong)
            ExecTx(c, tx, "INSERT INTO HoaDonChiTiet(HoaDonId,KhoanMuc,SoLuong,DonVi,DonGia,ThanhTien) VALUES(@h,@k,@sl,@dv,@g,@tt)",
                P("@h", id), P("@k", d.KhoanMuc), P("@sl", d.SoLuong), P("@dv", d.DonVi), P("@g", d.DonGia), P("@tt", d.ThanhTien));
        tx.Commit();
    }
}
