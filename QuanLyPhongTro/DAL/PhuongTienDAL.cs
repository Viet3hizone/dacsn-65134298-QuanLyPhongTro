using System.Data;
using static QuanLyPhongTro.DAL.Db;

namespace QuanLyPhongTro.DAL;

public record XeGui(int Id, string Chu, string BienSoXe, string LoaiXe);

public static class PhuongTienDAL
{
    public static List<XeGui> GetAll(int hopDongId) =>
        Query(@"SELECT x.*, ISNULL(n.HoTen, k.HoTen) AS Chu FROM PhuongTien x
                JOIN HopDong h ON h.Id = x.HopDongId JOIN Khach k ON k.Id = h.KhachId
                LEFT JOIN NguoiO n ON n.Id = x.NguoiOId
                WHERE x.HopDongId=@h ORDER BY x.Id", P("@h", hopDongId))
        .Rows.Cast<DataRow>().Select(r => new XeGui((int)r["Id"], (string)r["Chu"],
            (string)r["BienSoXe"], r["LoaiXe"] as string ?? "")).ToList();

    public static int Dem(int hopDongId) =>
        Convert.ToInt32(Scalar("SELECT COUNT(*) FROM PhuongTien WHERE HopDongId=@h", P("@h", hopDongId)));

    public static void Them(int hopDongId, int? nguoiOId, string bienSo, string loai) => Execute(
        "INSERT INTO PhuongTien(HopDongId,NguoiOId,BienSoXe,LoaiXe) VALUES(@h,@n,@b,@l)",
        P("@h", hopDongId), P("@n", nguoiOId), P("@b", bienSo), P("@l", loai));

    public static void Xoa(int id, int hopDongId) =>
        Execute("DELETE FROM PhuongTien WHERE Id=@id AND HopDongId=@h", P("@id", id), P("@h", hopDongId));
}
