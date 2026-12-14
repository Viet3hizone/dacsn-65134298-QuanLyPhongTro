namespace QuanLyPhongTro.Models;

/// <summary>Khách thuê chỉ là dữ liệu quản lý của chủ trọ, không có tài khoản đăng nhập.</summary>
public class KhachThue
{
    public int Id { get; set; }
    public string HoTen { get; set; } = "";
    public string SDT { get; set; } = "";
    public string SoCCCD { get; set; } = "";     // chỉ lưu số, không lưu ảnh
    public DateTime? NgaySinh { get; set; }
    public string? QueQuan { get; set; }
    public int? ChuTroId { get; set; }
}