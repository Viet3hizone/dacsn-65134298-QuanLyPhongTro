using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Services;

public static class AuthService
{
    /// <summary>Đăng nhập chủ trọ. Thành công thì nạp Session.</summary>
    public static bool DangNhap(string user, string matKhau, out string loi)
    {
        loi = "";
        var tk = AuthDAL.GetTaiKhoan(user);
        if (tk == null || !PasswordHasher.Verify(matKhau, tk.Salt, tk.MatKhauHash))
        { loi = "Sai tên đăng nhập hoặc mật khẩu."; return false; }

        var c = AuthDAL.LayChuTro(tk.Id);
        if (c == null) { loi = "Không tìm thấy hồ sơ chủ trọ của tài khoản này."; return false; }

        Session.Clear();
        Session.ChuTroId = c.Value.Id; Session.HoTen = c.Value.HoTen;
        Session.NhaTroId = c.Value.NhaTroId; Session.MaChuTro = c.Value.MaChuTro;
        Session.TaiKhoan = tk;
        return true;
    }
}