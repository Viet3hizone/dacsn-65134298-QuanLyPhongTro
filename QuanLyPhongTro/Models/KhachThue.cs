namespace QuanLyPhongTro.Models;

public class KhachThue
{
    public int Id { get; set; }
    public int TaiKhoanId { get; set; }
    public string HoTen { get; set; } = "";
    public string SDT { get; set; } = "";
    public string SoCCCD { get; set; } = "";
    public DateTime? NgaySinh { get; set; }
    public string? QueQuan { get; set; }
    public int? ChuTroId { get; set; }
    public string TenDangNhap { get; set; } = "";
    public string? TenChuTro { get; set; }
}