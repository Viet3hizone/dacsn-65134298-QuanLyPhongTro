namespace QuanLyPhongTro.Models;

public class NhaTro
{
    public int Id { get; set; }
    public string? TenNhaTro { get; set; }
    public string Tinh { get; set; } = "";
    public string Huyen { get; set; } = "";
    public string DiaChiCuThe { get; set; } = "";
    public string? MoTa { get; set; }
    public string Sdt { get; set; } = "";   // SĐT của chủ trọ
}