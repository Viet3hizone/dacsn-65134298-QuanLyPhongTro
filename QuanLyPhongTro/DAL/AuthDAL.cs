using QuanLyPhongTro.Models;
using static QuanLyPhongTro.DAL.Db;

namespace QuanLyPhongTro.DAL;

public static class AuthDAL
{
    public static TaiKhoan? GetTaiKhoan(string user)
    {
        var dt = Query("SELECT * FROM TaiKhoan WHERE TenDangNhap=@u", P("@u", user));
        if (dt.Rows.Count == 0) return null;
        var r = dt.Rows[0];
        return new TaiKhoan
        {
            Id = (int)r["Id"],
            TenDangNhap = (string)r["TenDangNhap"],
            MatKhauHash = (string)r["MatKhauHash"],
            Salt = (string)r["Salt"],
            Role = (string)r["Role"]
        };
    }

    public static (int Id, string HoTen, int NhaTroId, string MaChuTro)? LayChuTro(int taiKhoanId)
    {
        var dt = Query(@"SELECT c.Id, c.HoTen, c.MaChuTro,
                ISNULL((SELECT TOP 1 n.Id FROM NhaTro n WHERE n.ChuTroId = c.Id ORDER BY n.Id), 0) AS NhaTroId
            FROM ChuTro c WHERE c.TaiKhoanId=@t", P("@t", taiKhoanId));
        if (dt.Rows.Count == 0) return null;
        var r = dt.Rows[0];
        return ((int)r["Id"], (string)r["HoTen"], (int)r["NhaTroId"], (string)r["MaChuTro"]);
    }

    public static (int Id, string HoTen, string TrangThai)? LayKhach(int taiKhoanId)
    {
        var dt = Query("SELECT Id, HoTen, TrangThai FROM Khach WHERE TaiKhoanId=@t", P("@t", taiKhoanId));
        if (dt.Rows.Count == 0) return null;
        var r = dt.Rows[0];
        return ((int)r["Id"], (string)r["HoTen"], (string)r["TrangThai"]);
    }

    /// <summary>Tạo TaiKhoan + ChuTro + NhaTro trong một transaction.</summary>
    public static void DangKyChuTro(string hoTen, string sdt, string tenNhaTro, string tinh, string huyen, string diaChi,
        string? nganHang, string? soTK, string? chuTK, string user, string hash, string salt)
    {
        using var c = GetConnection();
        c.Open();
        using var tx = c.BeginTransaction();
        try
        {
            int tk = Convert.ToInt32(ScalarTx(c, tx,
                "INSERT INTO TaiKhoan(TenDangNhap,MatKhauHash,Salt,Role) VALUES(@u,@h,@s,N'ChuTro'); SELECT SCOPE_IDENTITY();",
                P("@u", user), P("@h", hash), P("@s", salt)));

            int ct = Convert.ToInt32(ScalarTx(c, tx,
                @"INSERT INTO ChuTro(TaiKhoanId,HoTen,SDT,MaChuTro,TenNganHang,SoTaiKhoan,TenChuTaiKhoan)
                  VALUES(@tk,@ht,@sdt,LEFT(CONVERT(VARCHAR(36),NEWID()),10),@nh,@stk,@ctk); SELECT SCOPE_IDENTITY();",
                P("@tk", tk), P("@ht", hoTen), P("@sdt", sdt), P("@nh", nganHang), P("@stk", soTK), P("@ctk", chuTK)));

            ExecTx(c, tx, "UPDATE ChuTro SET MaChuTro = 'CT' + RIGHT('0000' + CAST(Id AS VARCHAR(10)), 4) WHERE Id=@id", P("@id", ct));

            ExecTx(c, tx, @"INSERT INTO NhaTro(ChuTroId,TenNhaTro,Tinh,Huyen,DiaChiCuThe) VALUES(@ct,@ten,@t,@h,@dc)",
                P("@ct", ct), P("@ten", tenNhaTro), P("@t", tinh), P("@h", huyen), P("@dc", diaChi));
            tx.Commit();
        }
        catch { tx.Rollback(); throw; }
    }

    /// <summary>Khách đăng ký bằng mã "MaChuTro+MaPhong" (vd CT0001+P101). Trả về lỗi, hoặc null nếu thành công.</summary>
    public static string? DangKyKhach(KhachThue k, string maDangKy, string user, string hash, string salt)
    {
        var phan = maDangKy.Trim().Split(new[] { '+', '-' }, 2);
        string mct = phan[0].Trim(), ma = phan.Length > 1 ? phan[1].Trim() : "";
        if (mct.Length == 0 || ma.Length == 0)
            return "Mã đăng ký phải gồm mã chủ trọ và mã phòng, ví dụ CT0001+P101.";

        var dt = Query(@"SELECT p.ChuTroId, p.MaPhong, p.TrangThai FROM Phong p
                         JOIN ChuTro c ON c.Id = p.ChuTroId
                         WHERE c.MaChuTro=@mct AND p.MaPhong=@ma",
            P("@mct", mct), P("@ma", ma));

        if (dt.Rows.Count == 0)
        {
            bool coChu = Convert.ToInt32(Scalar("SELECT COUNT(*) FROM ChuTro WHERE MaChuTro=@mct", P("@mct", mct))) > 0;
            return coChu ? $"Chủ trọ {mct} không có phòng {ma}. Hãy kiểm tra lại mã phòng."
                         : $"Không tìm thấy chủ trọ có mã {mct}.";
        }

        var r = dt.Rows[0];
        if ((string)r["TrangThai"] != "Trong") return "Phòng này hiện không còn trống nên chưa thể đăng ký.";

        k.ChuTroId = (int)r["ChuTroId"];
        k.MaPhongDangKy = (string)r["MaPhong"];
        k.TrangThai = "ChoDuyet";
        KhachDAL.Insert(k, user, hash, salt);
        return null;
    }
}