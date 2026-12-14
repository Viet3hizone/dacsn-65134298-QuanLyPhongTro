using System.Globalization;
using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;
using QuanLyPhongTro.Services;

namespace QuanLyPhongTro.Forms;

public class FrmLapHoaDon : Form
{
    static readonly CultureInfo VN = new("vi-VN");
    readonly DataGridView grid = Ui.NewGrid();
    readonly DateTimePicker dtpThang = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "MM/yyyy", ShowUpDown = true, Width = 120 };
    readonly DateTimePicker dtpHan = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Width = 140 };
    readonly ComboBox cboPhong = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, DisplayMember = "MaPhong" };
    readonly Label lblTong = new() { Dock = DockStyle.Bottom, Height = 70, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 14, FontStyle.Bold) };

    public FrmLapHoaDon()
    {
        Text = "Lập hóa đơn"; Font = Theme.Co; BackColor = Theme.Nen;
        var title = new Label { Text = Text, Dock = DockStyle.Top, Height = 64, Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Theme.Chinh };

        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 40;
        Ui.Col(grid, "KhoanMuc", "Khoản mục", 34);
        Ui.Col(grid, "SoLuong", "Số lượng", 14);
        Ui.Col(grid, "DonVi", "Đơn vị", 12);
        Ui.Col(grid, "DonGia", "Đơn giá", 18, "N0");
        Ui.Col(grid, "ThanhTien", "Thành tiền (VNĐ)", 22, "N0");
        foreach (int i in new[] { 3, 4 }) grid.Columns[i].DefaultCellStyle.FormatProvider = VN;

        var btnTinh = Cards.NutCongCu("Tính && lưu hóa đơn", 190);
        Label Nhan(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(8, 10, 4, 0) };
        var toolbar = Cards.ThanhCongCu(new Control[] { Nhan("Tháng:"), dtpThang, Nhan("Phòng:"), cboPhong,
            Nhan("Hạn đóng:"), dtpHan, btnTinh }, Array.Empty<Control>());
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 10) };
        body.Controls.Add(grid);
        body.Controls.Add(lblTong);
        Controls.Add(body); Controls.Add(toolbar); Controls.Add(title);

        Load += (_, _) => NapPhong();
        dtpThang.ValueChanged += (_, _) => NapPhong();
        cboPhong.SelectedIndexChanged += (_, _) => Xem();
        btnTinh.Click += (_, _) => Tinh();
    }

    /// <summary>Chỉ liệt kê phòng đã ghi chỉ số trong tháng.</summary>
    void NapPhong()
    {
        try
        {
            var d = dtpThang.Value;
            dtpHan.Value = new DateTime(d.Year, d.Month, 5).AddMonths(1);
            cboPhong.DataSource = HoaDonDAL.GetChiSo(Session.ChuTroId, d.Month, d.Year).Where(s => s.Id != null).ToList();
            Xem();
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Xem()
    {
        grid.DataSource = null;
        if (cboPhong.SelectedItem is not ChiSo s) { lblTong.Text = "Chưa có phòng nào ghi chỉ số tháng này."; return; }
        string chiSo = $"Điện {s.DienCu} → {s.DienMoi}   |   Nước {s.NuocCu} → {s.NuocMoi}";
        if (s.DienCongThem > 0) chiSo += $"   |   Điện công tơ cũ +{s.DienCongThem}";
        if (s.NuocCongThem > 0) chiSo += $"   |   Nước công tơ cũ +{s.NuocCongThem}";
        try
        {
            if (HoaDonDAL.GetHoaDon(s.Id!.Value) is not { } hd) { lblTong.Text = chiSo + "   |   Chưa lập hóa đơn"; return; }
            grid.DataSource = hd.Dong;
            dtpHan.Value = hd.HanDong;
            string tt = hd.TrangThai == "DaDong" ? "Đã thanh toán" : hd.TrangThai == "DongMotPhan" ? "Đóng một phần" : "Chưa thanh toán";
            lblTong.Text = $"{chiSo}\nTổng cộng: {hd.Dong.Sum(x => x.ThanhTien).ToString("N0", VN)} VNĐ - {tt}";
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Tinh()
    {
        if (cboPhong.SelectedItem is not ChiSo s) { Ui.Canh("Hãy ghi chỉ số điện nước trước."); return; }
        try
        {
            if (HoaDonDAL.GetHoaDon(s.Id!.Value) is { } cu && cu.TrangThai != "ChuaDong") { Ui.Canh("Hóa đơn đã thu tiền, không lập lại."); return; }
            var phong = PhongDAL.GetAll(Session.ChuTroId, null, null).First(p => p.Id == s.PhongId);
            var hd = HopDongDAL.GetHieuLuc(phong) ?? throw new InvalidOperationException("Phòng không còn hợp đồng hiệu lực.");
            var dong = TinhTien.Tinh(hd.GiaThue, hd.KhoanThu, s.DienMoi!.Value - s.DienCu + s.DienCongThem, s.NuocMoi!.Value - s.NuocCu + s.NuocCongThem,
                                     hd.SoNguoiDangO, PhuongTienDAL.Dem(hd.Id));
            HoaDonDAL.LuuHoaDon(s.Id!.Value, s.HopDongId, dtpHan.Value, dong);
            Xem();
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}