using System.Data;
using QuanLyPhongTro.Models;
using static QuanLyPhongTro.DAL.Db;

namespace QuanLyPhongTro.DAL;

public static class KhachDAL
{
    static KhachThue Map(DataRow r) => new()
    {
        Id = (int)r["Id"],
        HoTen = (string)r["HoTen"],
        SDT = (string)r["SDT"],
        SoCCCD = (string)r["SoCCCD"],
        NgaySinh = r["NgaySinh"] as DateTime?,
        QueQuan = r["QueQuan"] as string,
        ChuTroId = r["ChuTroId"] as int?
    };

    public static List<KhachThue> GetAll(int chuTroId, string? keyword)
    {
        keyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        var dt = Query(@"SELECT * FROM Khach
            WHERE ChuTroId=@c AND (@kw IS NULL OR HoTen LIKE @like OR SoCCCD LIKE @like OR SDT LIKE @like)
            ORDER BY HoTen",
            P("@c", chuTroId), P("@kw", keyword), P("@like", "%" + keyword + "%"));
        return dt.Rows.Cast<DataRow>().Select(Map).ToList();
    }

    public static int Insert(KhachThue k) => Convert.ToInt32(Scalar(
        @"INSERT INTO Khach(HoTen,SDT,SoCCCD,NgaySinh,QueQuan,ChuTroId)
          VALUES(@ht,@sdt,@cccd,@ns,@que,@ct); SELECT SCOPE_IDENTITY();",
        P("@ht", k.HoTen), P("@sdt", k.SDT), P("@cccd", k.SoCCCD), P("@ns", k.NgaySinh),
        P("@que", k.QueQuan), P("@ct", k.ChuTroId)));

    public static void Update(KhachThue k, int chuTroId) => Execute(
        @"UPDATE Khach SET HoTen=@ht, SDT=@sdt, SoCCCD=@cccd, NgaySinh=@ns, QueQuan=@que
          WHERE Id=@id AND ChuTroId=@c",
        P("@id", k.Id), P("@c", chuTroId), P("@ht", k.HoTen), P("@sdt", k.SDT), P("@cccd", k.SoCCCD),
        P("@ns", k.NgaySinh), P("@que", k.QueQuan));

    /// <summary>Lỗi 547 nếu khách còn hợp đồng (Ui.Loi đã xử lý).</summary>
    public static void Delete(int id, int chuTroId) =>
        Execute("DELETE FROM Khach WHERE Id=@id AND ChuTroId=@c", P("@id", id), P("@c", chuTroId));
}