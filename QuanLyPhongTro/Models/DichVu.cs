namespace QuanLyPhongTro.Models;

/// <summary>Loại dịch vụ: giá trị lưu trong CSDL không dấu, hiển thị có dấu.</summary>
public static class LoaiDV
{
    public const string Dien = "Dien";
    public const string Nuoc = "Nuoc";
    public const string Khac = "Khac";
    public static readonly string[] Texts = { "Điện", "Nước", "Khác" };

    public static string Text(string v) => v switch { Dien => "Điện", Nuoc => "Nước", _ => "Khác" };
    public static string FromText(string t) => t switch { "Điện" => Dien, "Nước" => Nuoc, _ => Khac };
}

public class DichVu
{
    public int Id { get; set; }
    public int ChuTroId { get; set; }
    public string TenDichVu { get; set; } = "";
    public string LoaiDichVu { get; set; } = LoaiDV.Khac;
    public decimal DonGia { get; set; }
    public string? DonVi { get; set; }
    public int? TuMuc { get; set; }
    public int? DenMuc { get; set; }
    public decimal PhanTramPhat { get; set; }

    public string LoaiText => LoaiDV.Text(LoaiDichVu);

    /// <summary>Mô tả phạm vi áp dụng để hiển thị trong bảng (cùng cách ghi với biểu giá chốt trong hợp đồng).</summary>
    public string PhamVi => LoaiDichVu switch
    {
        LoaiDV.Dien => DenMuc == null ? $"Từ {TuMuc ?? 0} kWh" : $"{TuMuc ?? 0} - {DenMuc} kWh",
        LoaiDV.Nuoc => DenMuc == null ? "" : $"Định mức {DenMuc} m³/người" +
                       (PhanTramPhat > 0 ? $", vượt định mức phụ thu {PhanTramPhat:0.##}%" : ""),
        _ => ""
    };
}