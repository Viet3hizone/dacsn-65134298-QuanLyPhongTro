using System.Globalization;
using System.Text.RegularExpressions;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Services;

/// <summary>Tính hóa đơn theo ĐƠN GIÁ ĐÃ CHỐT trong hợp đồng (không lấy bảng DichVu hiện tại).</summary>
public static class TinhTien
{
    public static List<DongHoaDon> Tinh(decimal giaThue, List<KhoanThu> gia, int dien, int nuoc, int soNguoi, int soXe)
    {
        var ds = new List<DongHoaDon>();
        Them(ds, "Tiền phòng", 1, "tháng", giaThue);

        // Điện bậc thang: bậc có mức trần thấp tính trước, bậc cuối không có trần
        var bac = gia.Where(k => LaDien(k)).Select(k => (k, tran: Tran(k.PhamVi)))
                     .OrderBy(x => x.tran ?? int.MaxValue).ToList();
        int daTinh = 0;
        foreach (var (k, tran) in bac)
        {
            int sl = Math.Min(dien, tran ?? int.MaxValue) - daTinh;
            if (sl <= 0) break;
            Them(ds, k.Ten, sl, k.DonVi, k.DonGia);
            daTinh += sl;
        }
        if (daTinh < dien) throw new InvalidOperationException("Biểu giá điện trong hợp đồng không đủ bậc để tính.");

        var giaNuoc = gia.FirstOrDefault(k => LaNuoc(k));
        if (giaNuoc == null && nuoc > 0) throw new InvalidOperationException("Hợp đồng chưa có đơn giá nước.");
        if (giaNuoc != null)
        {
            // Định mức theo đầu người, phần vượt chịu phụ thu
            var dm = Regex.Match(giaNuoc.PhamVi, @"Định mức (\d+)");
            var pt = Regex.Match(giaNuoc.PhamVi, @"phụ thu ([\d.,]+)%");
            int trong = dm.Success ? Math.Min(nuoc, int.Parse(dm.Groups[1].Value) * soNguoi) : nuoc;
            decimal phat = pt.Success ? decimal.Parse(pt.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture) : 0;
            Them(ds, giaNuoc.Ten, trong, giaNuoc.DonVi, giaNuoc.DonGia);
            Them(ds, $"{giaNuoc.Ten} vượt định mức", nuoc - trong, giaNuoc.DonVi, giaNuoc.DonGia * (1 + phat / 100));
        }

        foreach (var k in gia.Where(k => !LaDien(k) && !LaNuoc(k)))
            Them(ds, k.Ten, k.DonVi == "xe" ? soXe : 1, k.DonVi, k.DonGia);
        return ds;
    }

    static bool LaDien(KhoanThu k) => k.DonVi.Equals("kWh", StringComparison.OrdinalIgnoreCase);
    static bool LaNuoc(KhoanThu k) => k.DonVi is "m³" or "m3";

    /// <summary>"0 - 100 kWh" -> 100; "Từ 201 kWh" -> null.</summary>
    static int? Tran(string phamVi)
    {
        var m = Regex.Match(phamVi, @"-\s*(\d+)");
        return m.Success ? int.Parse(m.Groups[1].Value) : null;
    }

    static void Them(List<DongHoaDon> ds, string ten, int sl, string dv, decimal gia)
    {
        if (sl <= 0) return;
        ds.Add(new DongHoaDon { KhoanMuc = ten, SoLuong = sl, DonVi = dv, DonGia = gia,
            ThanhTien = Math.Round(sl * gia, 0, MidpointRounding.AwayFromZero) });
    }
}
