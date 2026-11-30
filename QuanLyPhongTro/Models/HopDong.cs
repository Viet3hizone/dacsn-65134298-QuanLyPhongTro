namespace QuanLyPhongTro.Models;

/// <summary>Một khoản thu đã chốt trong hợp đồng (điện bậc thang, nước, rác, giữ xe...).</summary>
public class KhoanThu
{
    public string Ten { get; set; } = "";
    public string PhamVi { get; set; } = "";
    public string DonVi { get; set; } = "";
    public decimal DonGia { get; set; }
}

/// <summary>Người ở chung trong hợp đồng (không có tài khoản đăng nhập).</summary>
public class NguoiO
{
    public int Id { get; set; }
    public int HopDongId { get; set; }
    public string HoTen { get; set; } = "";
    public string QuanHe { get; set; } = "";
    public string? SoCCCD { get; set; }                  // trẻ em có thể chưa có CCCD
    public string? SDT { get; set; }
    public DateTime NgayVaoO { get; set; } = DateTime.Today;
}

public class HopDong
{
    public int Id { get; set; }
    public int PhongId { get; set; }
    public Phong Phong { get; set; } = null!;
    public int KhachId { get; set; }
    public string NguoiDaiDien { get; set; } = "";
    public string? DaiDienCCCD { get; set; }
    public string? DaiDienSDT { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public decimal TienCoc { get; set; }
    public decimal GiaThue { get; set; }                 // chốt giá tại thời điểm ký
    public string TrangThai { get; set; } = "HieuLuc";   // HieuLuc | KetThuc
    public int ChiSoDienDau { get; set; }
    public int ChiSoNuocDau { get; set; }
    public List<KhoanThu> KhoanThu { get; } = new();
    public List<NguoiO> NguoiO { get; } = new();

    public string MaHD => "HD" + Id.ToString("000");

    /// <summary>Hết hạn khi ngày kết thúc đã qua. Chỉ lúc này mới được điều chỉnh chỉ số / đơn giá (khi gia hạn).</summary>
    public bool HetHan => NgayKetThuc.Date < DateTime.Today;

    /// <summary>Tổng số người đang ở = người đại diện + người ở chung.</summary>
    public int SoNguoiDangO => 1 + NguoiO.Count;

    public int SoThang => TinhSoThang(NgayBatDau, NgayKetThuc);

    public static int TinhSoThang(DateTime bd, DateTime kt)
    {
        int m = (kt.Year - bd.Year) * 12 + kt.Month - bd.Month;
        if (kt.Day < bd.Day) m--;
        return m;
    }
}