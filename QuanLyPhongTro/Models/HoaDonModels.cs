namespace QuanLyPhongTro.Models;

public class ChiSo
{
    public int? Id { get; set; }          // null = tháng này chưa ghi
    public int HopDongId { get; set; }
    public int PhongId { get; set; }
    public string MaPhong { get; set; } = "";
    public int DienCu { get; set; }
    public int? DienMoi { get; set; }
    public int NuocCu { get; set; }
    public int? NuocMoi { get; set; }
    public int DienCongThem { get; set; }  // tiêu thụ trên công tơ cũ đã thay
    public int NuocCongThem { get; set; }
    public bool Khoa { get; set; }        // đã thu tiền hoặc đã có tháng sau
}

public class DongHoaDon
{
    public string KhoanMuc { get; set; } = "";
    public int SoLuong { get; set; }
    public string DonVi { get; set; } = "";
    public decimal DonGia { get; set; }
    public decimal ThanhTien { get; set; }
}