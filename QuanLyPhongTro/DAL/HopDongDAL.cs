using System.Data;
using Microsoft.Data.SqlClient;
using QuanLyPhongTro.Models;
using static QuanLyPhongTro.DAL.Db;

namespace QuanLyPhongTro.DAL;

public static class HopDongDAL
{
    static DateTime Ngay(object v, DateTime macDinh) => v is DateTime d ? d : macDinh;

    // Điều kiện: hợp đồng thuộc phòng của chủ trọ @c
    const string CuaChu = "(SELECT h2.Id FROM HopDong h2 JOIN Phong p2 ON p2.Id = h2.PhongId WHERE p2.ChuTroId=@c)";

    /// <summary>Hợp đồng đang hiệu lực của phòng (kèm khoản thu và người ở chung), null nếu chưa có.</summary>
    public static HopDong? GetHieuLuc(Phong p)
    {
        var dt = Query(@"SELECT h.*, k.HoTen, k.SoCCCD AS KhachCCCD, k.SDT AS KhachSDT
            FROM HopDong h JOIN Khach k ON k.Id = h.KhachId
            WHERE h.PhongId=@p AND h.TrangThai=N'HieuLuc'", P("@p", p.Id));
        if (dt.Rows.Count == 0) return null;
        var r = dt.Rows[0];
        var hd = new HopDong
        {
            Id = (int)r["Id"],
            PhongId = p.Id,
            Phong = p,
            KhachId = (int)r["KhachId"],
            NguoiDaiDien = (string)r["HoTen"],
            DaiDienCCCD = r["KhachCCCD"] as string,
            DaiDienSDT = r["KhachSDT"] as string,
            NgayBatDau = Ngay(r["NgayBatDau"], DateTime.Today),
            NgayKetThuc = Ngay(r["NgayKetThuc"], DateTime.Today),
            TienCoc = (decimal)r["TienCoc"],
            GiaThue = (decimal)r["GiaThue"],
            TrangThai = (string)r["TrangThai"],
            ChiSoDienDau = r["ChiSoDienDau"] is int di ? di : 0,
            ChiSoNuocDau = r["ChiSoNuocDau"] is int ni ? ni : 0
        };

        foreach (DataRow k in Query("SELECT * FROM HopDongKhoanThu WHERE HopDongId=@h ORDER BY ThuTu, Id", P("@h", hd.Id)).Rows)
            hd.KhoanThu.Add(new KhoanThu
            {
                Ten = (string)k["TenKhoan"],
                PhamVi = k["PhamVi"] as string ?? "",
                DonVi = k["DonVi"] as string ?? "",
                DonGia = (decimal)k["DonGia"]
            });

        foreach (DataRow n in Query("SELECT * FROM NguoiO WHERE HopDongId=@h ORDER BY Id", P("@h", hd.Id)).Rows)
            hd.NguoiO.Add(new NguoiO
            {
                Id = (int)n["Id"],
                HopDongId = hd.Id,
                HoTen = (string)n["HoTen"],
                QuanHe = n["QuanHe"] as string ?? "",
                SoCCCD = n["SoCCCD"] as string,
                SDT = n["SDT"] as string,
                NgayVaoO = Ngay(n["NgayVaoO"], hd.NgayBatDau)
            });
        return hd;
    }

    // ---------- Biểu giá mặc định ----------

    static List<KhoanThu> MacDinh() => new()
    {
        new() { Ten = "Điện - bậc 1", PhamVi = "0 - 100 kWh", DonVi = "kWh", DonGia = 3_500 },
        new() { Ten = "Điện - bậc 2", PhamVi = "101 - 200 kWh", DonVi = "kWh", DonGia = 3_900 },
        new() { Ten = "Điện - bậc 3", PhamVi = "Từ 201 kWh", DonVi = "kWh", DonGia = 4_500 },
        new() { Ten = "Nước", PhamVi = "Định mức 4 m³/người, vượt định mức phụ thu 20%", DonVi = "m³", DonGia = 15_000 },
        new() { Ten = "Rác", PhamVi = "Cố định mỗi tháng", DonVi = "tháng", DonGia = 20_000 },
        new() { Ten = "Phí trông giữ xe", PhamVi = "Mỗi xe", DonVi = "xe", DonGia = 50_000 },
    };

    /// <summary>Biểu giá để chốt vào hợp đồng mới: lấy từ bảng DichVu của chủ trọ, chưa có thì dùng mặc định.</summary>
    public static List<KhoanThu> BieuGiaMacDinh(int chuTroId)
    {
        var dt = Query(@"SELECT * FROM DichVu WHERE ChuTroId=@c
            ORDER BY CASE LoaiDichVu WHEN N'Dien' THEN 0 WHEN N'Nuoc' THEN 1 ELSE 2 END, ISNULL(TuMuc, 0), Id",
            P("@c", chuTroId));
        var ds = new List<KhoanThu>();
        foreach (DataRow r in dt.Rows)
        {
            string loai = (string)r["LoaiDichVu"];
            int? tu = r["TuMuc"] as int?, den = r["DenMuc"] as int?;
            decimal phat = Convert.ToDecimal(r["PhanTramPhat"]);
            string pv = loai switch
            {
                "Dien" => den == null ? $"Từ {tu ?? 0} kWh" : $"{tu ?? 0} - {den} kWh",
                "Nuoc" => den == null ? "" : $"Định mức {den} m³/người" + (phat > 0 ? $", vượt định mức phụ thu {phat:0.##}%" : ""),
                _ => ""
            };
            ds.Add(new KhoanThu
            {
                Ten = (string)r["TenDichVu"],
                PhamVi = pv,
                DonVi = r["DonVi"] as string ?? "",
                DonGia = (decimal)r["DonGia"]
            });
        }
        return ds.Count == 0 ? MacDinh() : ds;
    }

    static void GhiKhoanThu(SqlConnection c, SqlTransaction tx, int hopDongId, List<KhoanThu> ds)
    {
        for (int i = 0; i < ds.Count; i++)
            ExecTx(c, tx,
                "INSERT INTO HopDongKhoanThu(HopDongId,ThuTu,TenKhoan,PhamVi,DonVi,DonGia) VALUES(@h,@t,@ten,@pv,@dv,@gia)",
                P("@h", hopDongId), P("@t", i), P("@ten", ds[i].Ten), P("@pv", ds[i].PhamVi),
                P("@dv", ds[i].DonVi), P("@gia", ds[i].DonGia));
    }

    // ---------- Hợp đồng ----------

    /// <summary>Tạo hợp đồng + khoản thu và chuyển phòng sang Đang thuê (một transaction). Trả về Id hợp đồng.</summary>
    public static int Insert(HopDong h, int chuTroId)
    {
        using var c = GetConnection();
        c.Open();
        using var tx = c.BeginTransaction();
        try
        {
            var tt = ScalarTx(c, tx, "SELECT TrangThai FROM Phong WHERE Id=@p AND ChuTroId=@c",
                P("@p", h.PhongId), P("@c", chuTroId));
            if ((tt as string) != "Trong")
                throw new InvalidOperationException("Phòng không ở trạng thái Trống nên không thể lập hợp đồng.");

            int id = Convert.ToInt32(ScalarTx(c, tx,
                @"INSERT INTO HopDong(PhongId,KhachId,SoThang,NgayBatDau,NgayKetThuc,TienCoc,GiaThue,SoNguoi,ChiSoDienDau,ChiSoNuocDau,TrangThai)
                  VALUES(@p,@k,@st,@bd,@kt,@coc,@gia,1,@d,@n,N'HieuLuc'); SELECT SCOPE_IDENTITY();",
                P("@p", h.PhongId), P("@k", h.KhachId), P("@st", h.SoThang), P("@bd", h.NgayBatDau.Date),
                P("@kt", h.NgayKetThuc.Date), P("@coc", h.TienCoc), P("@gia", h.GiaThue),
                P("@d", h.ChiSoDienDau), P("@n", h.ChiSoNuocDau)));

            GhiKhoanThu(c, tx, id, h.KhoanThu);
            ExecTx(c, tx, "UPDATE Phong SET TrangThai=N'DangThue' WHERE Id=@p", P("@p", h.PhongId));
            tx.Commit();
            return id;
        }
        catch { tx.Rollback(); throw; }
    }

    public static void UpdateTienCoc(int id, decimal tienCoc, int chuTroId) => Execute(
        @"UPDATE h SET TienCoc=@coc FROM HopDong h JOIN Phong p ON p.Id = h.PhongId
          WHERE h.Id=@id AND p.ChuTroId=@c", P("@coc", tienCoc), P("@id", id), P("@c", chuTroId));

    /// <summary>Ghi ngày kết thúc mới, chỉ số điện nước đầu kỳ và đơn giá (nếu có đổi).</summary>
    public static void GiaHan(HopDong h, int chuTroId)
    {
        using var c = GetConnection();
        c.Open();
        using var tx = c.BeginTransaction();
        try
        {
            int dong = ExecTx(c, tx,
                @"UPDATE h SET NgayKetThuc=@kt, SoThang=@st, ChiSoDienDau=@d, ChiSoNuocDau=@n
                  FROM HopDong h JOIN Phong p ON p.Id = h.PhongId
                  WHERE h.Id=@id AND p.ChuTroId=@c AND h.TrangThai=N'HieuLuc'",
                P("@kt", h.NgayKetThuc.Date), P("@st", h.SoThang), P("@d", h.ChiSoDienDau), P("@n", h.ChiSoNuocDau),
                P("@id", h.Id), P("@c", chuTroId));
            if (dong == 0) throw new InvalidOperationException("Không tìm thấy hợp đồng hiệu lực để gia hạn.");

            ExecTx(c, tx, "DELETE FROM HopDongKhoanThu WHERE HopDongId=@id", P("@id", h.Id));
            GhiKhoanThu(c, tx, h.Id, h.KhoanThu);
            tx.Commit();
        }
        catch { tx.Rollback(); throw; }
    }

    /// <summary>Kết thúc hợp đồng và trả phòng về Trống.</summary>
    public static void ThanhLy(int id, int chuTroId)
    {
        using var c = GetConnection();
        c.Open();
        using var tx = c.BeginTransaction();
        try
        {
            var pid = ScalarTx(c, tx,
                @"SELECT h.PhongId FROM HopDong h JOIN Phong p ON p.Id = h.PhongId
                  WHERE h.Id=@id AND p.ChuTroId=@c AND h.TrangThai=N'HieuLuc'", P("@id", id), P("@c", chuTroId));
            if (pid == null) { tx.Rollback(); return; }
            ExecTx(c, tx, "UPDATE HopDong SET TrangThai=N'KetThuc' WHERE Id=@id", P("@id", id));
            ExecTx(c, tx, "UPDATE Phong SET TrangThai=N'Trong' WHERE Id=@p", P("@p", Convert.ToInt32(pid)));
            tx.Commit();
        }
        catch { tx.Rollback(); throw; }
    }

    // ---------- Số xe gửi ----------

    public static int GetSoXe(int hopDongId) =>
        Convert.ToInt32(Scalar("SELECT SoXe FROM HopDong WHERE Id=@id", P("@id", hopDongId)));

    public static void SetSoXe(int hopDongId, int soXe, int chuTroId) => Execute(
        @"UPDATE h SET SoXe=@x FROM HopDong h JOIN Phong p ON p.Id = h.PhongId
          WHERE h.Id=@id AND p.ChuTroId=@c", P("@x", soXe), P("@id", hopDongId), P("@c", chuTroId));

    // ---------- Người ở chung ----------

    const string DongBoSoNguoi =
        "UPDATE HopDong SET SoNguoi = 1 + (SELECT COUNT(*) FROM NguoiO WHERE HopDongId=@h) WHERE Id=@h;";

    public static void ThemNguoi(NguoiO n, int chuTroId) => Execute(
        @"INSERT INTO NguoiO(HopDongId,HoTen,SoCCCD,SDT,QuanHe,NgayVaoO)
          SELECT h.Id,@ht,@cccd,@sdt,@qh,@nv FROM HopDong h JOIN Phong p ON p.Id = h.PhongId
          WHERE h.Id=@h AND p.ChuTroId=@c; " + DongBoSoNguoi,
        P("@h", n.HopDongId), P("@c", chuTroId), P("@ht", n.HoTen), P("@cccd", n.SoCCCD), P("@sdt", n.SDT),
        P("@qh", n.QuanHe), P("@nv", n.NgayVaoO.Date));

    public static void SuaNguoi(NguoiO n, int chuTroId) => Execute(
        @"UPDATE NguoiO SET HoTen=@ht, SoCCCD=@cccd, SDT=@sdt, QuanHe=@qh, NgayVaoO=@nv
          WHERE Id=@id AND HopDongId IN " + CuaChu,
        P("@id", n.Id), P("@c", chuTroId), P("@ht", n.HoTen), P("@cccd", n.SoCCCD), P("@sdt", n.SDT),
        P("@qh", n.QuanHe), P("@nv", n.NgayVaoO.Date));

    public static void XoaNguoi(NguoiO n, int chuTroId) => Execute(
        "DELETE FROM NguoiO WHERE Id=@id AND HopDongId IN " + CuaChu + "; " + DongBoSoNguoi,
        P("@id", n.Id), P("@h", n.HopDongId), P("@c", chuTroId));
}