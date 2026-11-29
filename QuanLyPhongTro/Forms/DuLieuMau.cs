namespace QuanLyPhongTro.Forms;

// ============================================================================
// DỮ LIỆU MẪU CHO BẢN THỬ GIAO DIỆN HỢP ĐỒNG (chỉ nằm trong bộ nhớ, tắt app là mất).
// Khi nối CSDL thật: thay các lớp *Mau bằng Model + DAL thật, xóa file này.
// ============================================================================

public class PhongMau
{
    public string MaPhong { get; set; } = "";
    public string TenPhong { get; set; } = "";
    public decimal GiaThue { get; set; }
    public int SoNguoiToiDa { get; set; }
    public string TrangThai { get; set; } = "Trong";     // Trong | DangThue | BaoTri

    public string TrangThaiText => TrangThai switch { "DangThue" => "Đang thuê", "BaoTri" => "Bảo trì", _ => "Trống" };
    public string Hien => $"{MaPhong} - {TenPhong}  ({TrangThaiText})";
}

public class NguoiOMau
{
    public int Id { get; set; }
    public string HoTen { get; set; } = "";
    public string QuanHe { get; set; } = "";
    public string? SoCCCD { get; set; }                  // trẻ em có thể chưa có CCCD
    public string? SDT { get; set; }
    public DateTime NgayVaoO { get; set; } = DateTime.Today;
}

/// <summary>Một khoản thu đã chốt trong hợp đồng (điện bậc thang, nước, rác, giữ xe...).</summary>
public class KhoanThuMau
{
    public string Ten { get; set; } = "";
    public string PhamVi { get; set; } = "";
    public string DonVi { get; set; } = "";
    public decimal DonGia { get; set; }
}

public class HopDongMau
{
    public int Id { get; set; }
    public string MaHD { get; set; } = "";
    public PhongMau Phong { get; set; } = null!;
    public string NguoiDaiDien { get; set; } = "";
    public string? DaiDienCCCD { get; set; }             // lấy từ hồ sơ khách thuê
    public string? DaiDienSDT { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public decimal TienCoc { get; set; }
    public decimal GiaThue { get; set; }                 // chốt giá tại thời điểm ký
    public string TrangThai { get; set; } = "HieuLuc";   // HieuLuc | KetThuc
    public int ChiSoDienDau { get; set; }                // chỉ số điện / nước chốt khi ký (hoặc khi gia hạn kỳ mới)
    public int ChiSoNuocDau { get; set; }
    public List<KhoanThuMau> KhoanThu { get; } = new();  // đơn giá đã chốt trong hợp đồng
    public List<NguoiOMau> NguoiO { get; } = new();

    /// <summary>Hết hạn khi ngày kết thúc đã qua. Chỉ lúc này mới được điều chỉnh chỉ số / đơn giá (khi gia hạn).</summary>
    public bool HetHan => NgayKetThuc.Date < DateTime.Today;

    /// <summary>Tổng số người đang ở = người đại diện + người ở chung.</summary>
    public int SoNguoiDangO => 1 + NguoiO.Count;
}

public static class DuLieuMau
{
    public static readonly List<PhongMau> Phongs = new();
    public static readonly List<string> Khachs = new();
    public static readonly List<HopDongMau> HopDongs = new();
    public static int IdNguoiTiep = 100;

    // Hồ sơ khách thuê mẫu: tên -> (CCCD, SĐT). Khi nối DB thật thì lấy từ bảng Khach.
    public static readonly Dictionary<string, (string Cccd, string Sdt)> ThongTinKhach = new()
    {
        ["Nguyễn Văn An"] = ("048203005678", "0905000215"),
        ["Trần Thị Bình"] = ("048199001111", "0912000222"),
        ["Lê Minh Cường"] = ("048198002222", "0933000333"),
        ["Phạm Quốc Dũng"] = ("048197003333", "0944000444"),
        ["Võ Thị Em"] = ("048200004444", "0966000555"),
    };

    /// <summary>Gán chỉ số điện nước đầu kỳ và biểu giá mặc định (sao chép sang hợp đồng, sau này đổi giá chung cũng không ảnh hưởng).</summary>
    public static void GanDieuKhoan(HopDongMau h, int dien, int nuoc)
    {
        h.ChiSoDienDau = dien; h.ChiSoNuocDau = nuoc;
        h.KhoanThu.Clear();
        h.KhoanThu.AddRange(new[]
        {
            new KhoanThuMau { Ten = "Điện - bậc 1", PhamVi = "0 - 100 kWh", DonVi = "kWh", DonGia = 3_500 },
            new KhoanThuMau { Ten = "Điện - bậc 2", PhamVi = "101 - 200 kWh", DonVi = "kWh", DonGia = 3_900 },
            new KhoanThuMau { Ten = "Điện - bậc 3", PhamVi = "Từ 201 kWh", DonVi = "kWh", DonGia = 4_500 },
            new KhoanThuMau { Ten = "Nước", PhamVi = "Định mức 4 m³/người, vượt định mức phụ thu 20%", DonVi = "m³", DonGia = 15_000 },
            new KhoanThuMau { Ten = "Rác", PhamVi = "Cố định mỗi tháng", DonVi = "tháng", DonGia = 20_000 },
            new KhoanThuMau { Ten = "Phí trông giữ xe", PhamVi = "Mỗi xe", DonVi = "xe", DonGia = 50_000 },
        });
    }

    /// <summary>Gán CCCD / SĐT của người đại diện vào hợp đồng.</summary>
    public static void GanThongTin(HopDongMau h)
    {
        if (ThongTinKhach.TryGetValue(h.NguoiDaiDien, out var t)) { h.DaiDienCCCD = t.Cccd; h.DaiDienSDT = t.Sdt; }
    }

    public static HopDongMau? HieuLuc(PhongMau p) =>
        HopDongs.FirstOrDefault(h => h.Phong == p && h.TrangThai == "HieuLuc");

    public static string MaHDTiep() => "HD" + (HopDongs.Max(h => h.Id) + 1).ToString("000");

    static DuLieuMau()
    {
        var p101 = new PhongMau { MaPhong = "P101", TenPhong = "Phòng 101", GiaThue = 2_500_000, SoNguoiToiDa = 3, TrangThai = "DangThue" };
        var p102 = new PhongMau { MaPhong = "P102", TenPhong = "Phòng 102", GiaThue = 2_500_000, SoNguoiToiDa = 2, TrangThai = "DangThue" };
        var p103 = new PhongMau { MaPhong = "P103", TenPhong = "Phòng 103", GiaThue = 2_800_000, SoNguoiToiDa = 3, TrangThai = "Trong" };
        var p201 = new PhongMau { MaPhong = "P201", TenPhong = "Phòng 201", GiaThue = 3_000_000, SoNguoiToiDa = 4, TrangThai = "DangThue" };
        var p202 = new PhongMau { MaPhong = "P202", TenPhong = "Phòng 202", GiaThue = 3_000_000, SoNguoiToiDa = 4, TrangThai = "BaoTri" };
        Phongs.AddRange(new[] { p101, p102, p103, p201, p202 });

        Khachs.AddRange(new[] { "Nguyễn Văn An", "Trần Thị Bình", "Lê Minh Cường", "Phạm Quốc Dũng", "Võ Thị Em" });

        var hd1 = new HopDongMau
        {
            Id = 1,
            MaHD = "HD001",
            Phong = p101,
            NguoiDaiDien = "Nguyễn Văn An",
            NgayBatDau = new DateTime(2026, 9, 1),
            NgayKetThuc = new DateTime(2027, 9, 1),
            TienCoc = 2_500_000,
            GiaThue = 2_500_000
        };
        hd1.NguoiO.Add(new NguoiOMau { Id = 1, HoTen = "Nguyễn Thị Hoa", QuanHe = "Vợ", SoCCCD = "048200003517", SDT = "0905000214", NgayVaoO = new DateTime(2026, 9, 1) });
        hd1.NguoiO.Add(new NguoiOMau { Id = 2, HoTen = "Nguyễn Minh Khôi", QuanHe = "Con", NgayVaoO = new DateTime(2026, 9, 1) });

        var hd2 = new HopDongMau
        {
            Id = 2,
            MaHD = "HD002",
            Phong = p102,
            NguoiDaiDien = "Trần Thị Bình",
            NgayBatDau = new DateTime(2026, 4, 1),
            NgayKetThuc = new DateTime(2026, 10, 1),
            TienCoc = 2_500_000,
            GiaThue = 2_500_000
        };
        var hd3 = new HopDongMau
        {
            Id = 3,
            MaHD = "HD003",
            Phong = p201,
            NguoiDaiDien = "Lê Minh Cường",
            NgayBatDau = new DateTime(2026, 6, 1),
            NgayKetThuc = new DateTime(2027, 6, 1),
            TienCoc = 3_000_000,
            GiaThue = 3_000_000
        };
        HopDongs.AddRange(new[] { hd1, hd2, hd3 });
        foreach (var h in HopDongs) GanThongTin(h);
        GanDieuKhoan(hd1, 1000, 250);
        GanDieuKhoan(hd2, 500, 120);
        GanDieuKhoan(hd3, 2000, 400);
    }
}
