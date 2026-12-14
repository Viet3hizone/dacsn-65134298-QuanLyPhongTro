using System.Drawing.Printing;
using System.Globalization;
using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Forms;

/// <summary>Thu tiền và theo dõi công nợ hóa đơn.</summary>
public class FrmThuTien : Form
{
    static readonly CultureInfo VN = new("vi-VN");
    static readonly Color Do = Color.FromArgb(170, 35, 35);

    readonly DataGridView grid = Ui.NewGrid();
    readonly DateTimePicker dtpThang = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "MM/yyyy",
        ShowUpDown = true, ShowCheckBox = true, Width = 130, Margin = new Padding(0, 6, 12, 0) };
    readonly ComboBox cboLoc = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170, Margin = new Padding(0, 6, 12, 0) };
    readonly TextBox txtTim = new() { Width = 200, Margin = new Padding(0, 6, 0, 0), PlaceholderText = "Mã phòng, tên khách" };
    readonly Label lblTong = new() { Dock = DockStyle.Bottom, Height = 44, TextAlign = ContentAlignment.MiddleRight,
        Font = new Font("Segoe UI", 12, FontStyle.Bold) };
    readonly Button btnThu = Cards.NutCongCu("Ghi nhận thu tiền", 170);
    readonly Button btnIn = Cards.NutCongCu("In phiếu thu", 130);
    List<CongNo> ds = new();

    public FrmThuTien()
    {
        Text = "Thu tiền & công nợ"; Font = Theme.Co; BackColor = Theme.Nen;
        var title = new Label { Text = Text, UseMnemonic = false, Dock = DockStyle.Top, Height = 64,
            Padding = new Padding(30, 14, 0, 0), Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Theme.Chinh };

        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 46;
        Ui.Col(grid, "MaPhong", "Phòng", 9);
        Ui.Col(grid, "Khach", "Người đại diện", 19);
        Ui.Col(grid, "Ky", "Kỳ", 9);
        Ui.Col(grid, "HanDong", "Hạn đóng", 12, "dd/MM/yyyy");
        Ui.Col(grid, "TongTien", "Tổng tiền", 12, "N0");
        Ui.Col(grid, "DaThu", "Đã thu", 12, "N0");
        Ui.Col(grid, "ConNo", "Còn nợ", 12, "N0");
        Ui.Col(grid, "TrangThaiText", "Trạng thái", 21);
        foreach (int i in new[] { 4, 5, 6 })
        {
            grid.Columns[i].DefaultCellStyle.FormatProvider = VN;
            grid.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && grid.Rows[e.RowIndex].DataBoundItem is CongNo { QuaHan: true })
                e.CellStyle!.ForeColor = e.CellStyle.SelectionForeColor = Do;
        };

        cboLoc.Items.AddRange(new object[] { "Tất cả", "Còn nợ", "Quá hạn", "Đã thanh toán" });
        cboLoc.SelectedIndex = 1;
        dtpThang.Checked = false;   // mặc định xem nợ của mọi tháng

        Theme.NutChinh(btnThu);
        Label Nhan(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(0, 10, 6, 0) };
        var toolbar = Cards.ThanhCongCu(
            new Control[] { Nhan("Tháng:"), dtpThang, Nhan("Lọc:"), cboLoc, txtTim },
            Array.Empty<Control>());
        var nut = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(0, 12, 0, 0) };
        nut.Controls.AddRange(new Control[] { btnThu, btnIn });

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 10) };
        body.Controls.Add(grid);
        body.Controls.Add(lblTong);
        body.Controls.Add(nut);
        Controls.Add(body); Controls.Add(toolbar); Controls.Add(title);

        Load += (_, _) => Nap();
        dtpThang.ValueChanged += (_, _) => Loc();
        cboLoc.SelectedIndexChanged += (_, _) => Loc();
        txtTim.TextChanged += (_, _) => Loc();
        grid.SelectionChanged += (_, _) => CapNhatNut();
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Thu(); };
        btnThu.Click += (_, _) => Thu();
        btnIn.Click += (_, _) => In();
    }

    CongNo? Chon() => grid.CurrentRow?.DataBoundItem as CongNo;

    void CapNhatNut()
    {
        btnThu.Enabled = Chon() is { ConNo: > 0 };
        btnIn.Enabled = Chon() is { DaThu: > 0 };
    }

    void Nap()
    {
        try { ds = ThuTienDAL.GetCongNo(Session.ChuTroId); Loc(); }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Loc()
    {
        string tim = txtTim.Text.Trim();
        var kq = ds.Where(x =>
            (!dtpThang.Checked || (x.Thang == dtpThang.Value.Month && x.Nam == dtpThang.Value.Year)) &&
            (cboLoc.SelectedIndex switch { 1 => x.ConNo > 0, 2 => x.QuaHan, 3 => x.ConNo <= 0, _ => true }) &&
            (x.MaPhong.Contains(tim, StringComparison.OrdinalIgnoreCase) ||
             x.Khach.Contains(tim, StringComparison.CurrentCultureIgnoreCase))).ToList();
        grid.DataSource = kq;
        string Tien(decimal v) => v.ToString("N0", VN);
        lblTong.Text = $"Phải thu: {Tien(kq.Sum(x => x.TongTien))}     Đã thu: {Tien(kq.Sum(x => x.DaThu))}     " +
                       $"Còn nợ: {Tien(kq.Sum(x => x.ConNo))} VNĐ     Quá hạn: {kq.Count(x => x.QuaHan)} hóa đơn";
        CapNhatNut();
    }

    void Thu()
    {
        if (Chon() is not { ConNo: > 0 } x) return;
        using var f = new Form { Text = $"Thu tiền - {x.MaPhong} kỳ {x.Ky}", Font = Theme.Co, BackColor = Theme.Nen,
            ClientSize = new Size(420, 370), StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var txtTien = new TextBox { Text = x.ConNo.ToString("N0", VN) };
        var cboHt = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        cboHt.Items.AddRange(new object[] { "Tiền mặt", "Chuyển khoản" });
        cboHt.SelectedIndex = 0;
        var dtp = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", MaxDate = DateTime.Today };
        var txtGhi = new TextBox { MaxLength = 200 };

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 10, 20, 0) };
        body.Controls.Add(Cards.Truong("Ghi chú", txtGhi));   // Dock=Top: add từ dưới lên
        body.Controls.Add(Cards.Truong("Ngày thu", dtp));
        body.Controls.Add(Cards.Truong("Hình thức", cboHt));
        body.Controls.Add(Cards.Truong($"Số tiền thu (còn nợ {x.ConNo.ToString("N0", VN)} VNĐ)", txtTien));

        var ok = new Button { Text = "Xác nhận đã thu", Size = new Size(160, 40) };
        var huy = new Button { Text = "Hủy", Size = new Size(90, 40), DialogResult = DialogResult.Cancel };
        Theme.NutChinh(ok); Theme.NutPhu(huy);
        var btns = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 64, Padding = new Padding(20, 8, 0, 0) };
        btns.Controls.AddRange(new Control[] { ok, huy });
        f.Controls.Add(body); f.Controls.Add(btns);
        f.AcceptButton = ok; f.CancelButton = huy;

        ok.Click += (_, _) =>
        {
            // chấp nhận 2.500.000 hoặc 2500000, không nhận số âm / số lẻ
            if (!decimal.TryParse(txtTien.Text.Trim(), NumberStyles.AllowThousands, VN, out var tien) || tien <= 0 || tien > x.ConNo)
            { Ui.Canh("Số tiền phải lớn hơn 0 và không vượt quá số còn nợ."); return; }
            try
            {
                ThuTienDAL.Thu(x.Id, tien, dtp.Value, cboHt.SelectedIndex == 1 ? "ChuyenKhoan" : "TienMat",
                    string.IsNullOrWhiteSpace(txtGhi.Text) ? null : txtGhi.Text.Trim(), Session.ChuTroId);
                f.DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { Ui.Loi(ex); }
        };
        if (f.ShowDialog(this) == DialogResult.OK) { Nap(); Ui.Thong("Đã ghi nhận thu tiền."); }
    }

    void In()
    {
        if (Chon() is not { DaThu: > 0 } x) return;
        try
        {
            var chu = ThuTienDAL.GetChuTro(Session.ChuTroId);
            var phieu = ThuTienDAL.GetThanhToan(x.Id);
            var dong = HoaDonDAL.GetHoaDon(x.ChiSoId)?.Dong ?? new();

            using var doc = new PrintDocument { DocumentName = $"PhieuThu_{x.MaPhong}_{x.Thang:00}-{x.Nam}" };
            doc.PrintPage += (_, e) =>
            {
                var g = e.Graphics!;
                var m = e.MarginBounds;
                using var thuong = new Font("Segoe UI", 11);
                using var dam = new Font("Segoe UI", 11, FontStyle.Bold);
                using var lon = new Font("Segoe UI", 18, FontStyle.Bold);
                using var giua = new StringFormat { Alignment = StringAlignment.Center };
                using var phai = new StringFormat { Alignment = StringAlignment.Far };
                float y = m.Top;

                void Viet(string s, Font font, StringFormat? sf = null)
                {
                    var h = g.MeasureString(s, font, m.Width).Height;
                    g.DrawString(s, font, Brushes.Black, new RectangleF(m.Left, y, m.Width, h), sf);
                    y += h + 4;
                }
                void Hang(string trai, decimal tien, Font font)
                {
                    g.DrawString(trai, font, Brushes.Black, m.Left, y);
                    g.DrawString(tien.ToString("N0", VN), font, Brushes.Black, new RectangleF(m.Left, y, m.Width, 24), phai);
                    y += 26;
                }
                void Ke() { g.DrawLine(Pens.Gray, m.Left, y + 2, m.Right, y + 2); y += 10; }

                Viet(chu.NhaTro, dam);
                Viet($"{chu.DiaChi}\nSĐT: {chu.Sdt}", thuong);
                y += 12;
                Viet("PHIẾU THU TIỀN PHÒNG", lon, giua);
                Viet($"Kỳ {x.Ky}", thuong, giua);
                Viet($"Phòng: {x.MaPhong}\nNgười nộp: {x.Khach}", thuong);
                Ke();
                foreach (var d in dong) Hang($"{d.KhoanMuc} ({d.SoLuong} {d.DonVi})", d.ThanhTien, thuong);
                Ke();
                Hang("Tổng cộng (VNĐ)", x.TongTien, dam);
                foreach (var p in phieu) Hang($"Đã thu {p.NgayDong:dd/MM/yyyy} ({p.HinhThucText})", p.SoTien, thuong);
                Hang("Còn nợ", x.ConNo, dam);
                if (x.ConNo > 0 && chu.NganHang.Length > 0) Viet($"Chuyển khoản: {chu.NganHang}", thuong);
                y += 30;
                g.DrawString("Người nộp tiền", dam, Brushes.Black, m.Left, y);
                g.DrawString("Người thu tiền", dam, Brushes.Black, new RectangleF(m.Left, y, m.Width, 24), phai);
                g.DrawString(Session.HoTen, thuong, Brushes.Black, new RectangleF(m.Left, y + 90, m.Width, 24), phai);
            };

            using var xem = new PrintPreviewDialog { Document = doc, Width = 900, Height = 800, UseAntiAlias = true };
            // Nút máy in trên thanh công cụ sẽ in ra máy in mặc định (chọn "Microsoft Print to PDF" để lưu PDF)
            xem.ShowDialog(this);
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}
