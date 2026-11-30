using System.Data;
using QuanLyPhongTro.Models;
using static QuanLyPhongTro.DAL.Db;

namespace QuanLyPhongTro.DAL;

public static class DichVuDAL
{
    static DichVu Map(DataRow r) => new()
    {
        Id = (int)r["Id"],
        ChuTroId = (int)r["ChuTroId"],
        TenDichVu = (string)r["TenDichVu"],
        LoaiDichVu = (string)r["LoaiDichVu"],
        DonGia = (decimal)r["DonGia"],
        DonVi = r["DonVi"] as string,
        TuMuc = r["TuMuc"] as int?,
        DenMuc = r["DenMuc"] as int?,
        PhanTramPhat = Convert.ToDecimal(r["PhanTramPhat"])
    };

    /// <summary>Điện (theo bậc) trước, rồi nước, rồi các khoản khác.</summary>
    public static List<DichVu> GetAll(int chuTroId) =>
        Query(@"SELECT * FROM DichVu WHERE ChuTroId=@c
                ORDER BY CASE LoaiDichVu WHEN N'Dien' THEN 0 WHEN N'Nuoc' THEN 1 ELSE 2 END, ISNULL(TuMuc, 0), Id",
            P("@c", chuTroId)).Rows.Cast<DataRow>().Select(Map).ToList();

    public static void Insert(DichVu d) => Execute(
        @"INSERT INTO DichVu(ChuTroId,TenDichVu,LoaiDichVu,DonGia,DonVi,TuMuc,DenMuc,PhanTramPhat)
          VALUES(@c,@ten,@loai,@gia,@dv,@tu,@den,@pt)",
        P("@c", d.ChuTroId), P("@ten", d.TenDichVu), P("@loai", d.LoaiDichVu), P("@gia", d.DonGia),
        P("@dv", d.DonVi), P("@tu", d.TuMuc), P("@den", d.DenMuc), P("@pt", d.PhanTramPhat));

    public static void Update(DichVu d) => Execute(
        @"UPDATE DichVu SET TenDichVu=@ten, LoaiDichVu=@loai, DonGia=@gia, DonVi=@dv,
                TuMuc=@tu, DenMuc=@den, PhanTramPhat=@pt
          WHERE Id=@id AND ChuTroId=@c",
        P("@id", d.Id), P("@c", d.ChuTroId), P("@ten", d.TenDichVu), P("@loai", d.LoaiDichVu), P("@gia", d.DonGia),
        P("@dv", d.DonVi), P("@tu", d.TuMuc), P("@den", d.DenMuc), P("@pt", d.PhanTramPhat));

    public static void Delete(int id, int chuTroId) =>
        Execute("DELETE FROM DichVu WHERE Id=@id AND ChuTroId=@c", P("@id", id), P("@c", chuTroId));

    /// <summary>Thêm biểu giá mẫu (điện 3 bậc, nước, rác, giữ xe). Bỏ qua khoản đã có tên trùng. Trả về số dòng đã thêm.</summary>
    public static int TaoMau(int chuTroId)
    {
        var mau = new (string Ten, string Loai, decimal Gia, string DonVi, int? Tu, int? Den, decimal Pt)[]
        {
            ("Điện - bậc 1", LoaiDV.Dien, 3500, "kWh", 0, 100, 0),
            ("Điện - bậc 2", LoaiDV.Dien, 3900, "kWh", 101, 200, 0),
            ("Điện - bậc 3", LoaiDV.Dien, 4500, "kWh", 201, null, 0),
            ("Nước", LoaiDV.Nuoc, 15000, "m³", null, 4, 20),
            ("Rác", LoaiDV.Khac, 20000, "tháng", null, null, 0),
            ("Phí trông giữ xe", LoaiDV.Khac, 50000, "xe", null, null, 0),
        };
        int them = 0;
        foreach (var m in mau)
            them += Execute(
                @"IF NOT EXISTS (SELECT 1 FROM DichVu WHERE ChuTroId=@c AND TenDichVu=@ten)
                    INSERT INTO DichVu(ChuTroId,TenDichVu,LoaiDichVu,DonGia,DonVi,TuMuc,DenMuc,PhanTramPhat)
                    VALUES(@c,@ten,@loai,@gia,@dv,@tu,@den,@pt)",
                P("@c", chuTroId), P("@ten", m.Ten), P("@loai", m.Loai), P("@gia", m.Gia),
                P("@dv", m.DonVi), P("@tu", m.Tu), P("@den", m.Den), P("@pt", m.Pt)) > 0 ? 1 : 0;
        return them;
    }
}