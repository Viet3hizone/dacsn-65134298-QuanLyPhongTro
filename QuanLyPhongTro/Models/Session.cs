namespace QuanLyPhongTro.Models;

/// <summary>Thông tin chủ trọ đang đăng nhập.</summary>
public static class Session
{
    public static TaiKhoan? TaiKhoan;
    public static int ChuTroId;
    public static int NhaTroId;
    public static string MaChuTro = "";
    public static string HoTen = "";

    public static void Clear()
    {
        TaiKhoan = null; ChuTroId = 0; NhaTroId = 0; MaChuTro = ""; HoTen = "";
    }
}