using System.Globalization;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Forms;

public enum ChiTietChe
{
    Xem,      // chỉ xem, mọi ô bị khóa
    Tao,      // xác nhận điều khoản khi ký hợp đồng mới (sửa được)
    GiaHan    // gia hạn: sửa được chỉ số / đơn giá CHỈ KHI hợp đồng đã hết hạn
}

/// <summary>
/// Chi tiết hợp đồng: chỉ số điện nước đầu kỳ và đơn giá dịch vụ đã ký kết.
/// Quy tắc: các giá trị này cố định trong thời hạn hợp đồng, chỉ được điều chỉnh khi hợp đồng hết hạn và gia hạn thêm.
/// Form chỉ ghi vào đối tượng HopDong khi bấm OK; việc lưu xuống CSDL do FrmHopDong gọi HopDongDAL.
/// </summary>
public class FrmChiTietHopDong : Form
{
    static readonly CultureInfo VN = new("vi-VN");
    const int CotDonGia = 3;

    readonly HopDong hd;
    readonly ChiTietChe che;
    readonly bool sua;                          // ô nào sửa được
    readonly List<KhoanThu> ds;                 // bản sao để sửa, chỉ ghi vào hợp đồng khi bấm OK

    readonly TextBox txtDien = new(), txtNuoc = new(), txtNgayChot = new() { ReadOnly = true };
    readonly NumericUpDown nudThang = new() { Minimum = 1, Maximum = 60, Value = 6 };
    readonly Label lblMoi = new() { Dock = DockStyle.Top, Height = 30, ForeColor = Theme.Chinh, Padding = new Padding(0, 6, 0, 0) };
    readonly DataGridView grid = Ui.NewGrid();

    public FrmChiTietHopDong(HopDong hd, ChiTietChe che)
    {
        this.hd = hd; this.che = che;
        sua = che == ChiTietChe.Tao || (che == ChiTietChe.GiaHan && hd.HetHan);
        ds = hd.KhoanThu.Select(k => new KhoanThu { Ten = k.Ten, PhamVi = k.PhamVi, DonVi = k.DonVi, DonGia = k.DonGia }).ToList();

        string tieuDe = che switch
        {
            ChiTietChe.Xem => $"Chi tiết hợp đồng {hd.MaHD} - {hd.Phong.TenPhong}",
            ChiTietChe.Tao => $"Điều khoản ký kết - {hd.Phong.TenPhong}",
            _ => $"Gia hạn hợp đồng {hd.MaHD} - {hd.Phong.TenPhong}"
        };
        Text = che == ChiTietChe.Xem ? "Chi tiết hợp đồng" : che == ChiTietChe.Tao ? "Điều khoản ký kết" : "Gia hạn hợp đồng";
        Font = Theme.Co;
        BackColor = Theme.Nen;
        ClientSize = new Size(960, 720);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;

        var title = new Label
        {
            Text = tieuDe,
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Theme.Chinh
        };

        // ===== Thẻ A: chỉ số điện nước (+ số tháng gia hạn nếu đang gia hạn) =====
        txtDien.Text = hd.ChiSoDienDau.ToString(); txtNuoc.Text = hd.ChiSoNuocDau.ToString();
        txtDien.ReadOnly = !sua; txtNuoc.ReadOnly = !sua;
        txtNgayChot.Text = (che == ChiTietChe.GiaHan ? DateTime.Today : hd.NgayBatDau).ToString("dd/MM/yyyy");

        var o = new List<Panel>
        {
            Cards.Truong(che == ChiTietChe.GiaHan ? "Chỉ số điện đầu kỳ (kWh)" : "Chỉ số điện đầu (kWh)", txtDien),
            Cards.Truong(che == ChiTietChe.GiaHan ? "Chỉ số nước đầu kỳ (m³)" : "Chỉ số nước đầu (m³)", txtNuoc),
            Cards.Truong("Ngày chốt chỉ số", txtNgayChot)
        };
        if (che == ChiTietChe.GiaHan) o.Add(Cards.Truong("Gia hạn thêm (tháng)", nudThang));

        var cardA = Cards.The(Padding.Empty);
        cardA.Dock = DockStyle.Top;
        cardA.Height = 38 + 70 + 36 + 4 + (che == ChiTietChe.GiaHan ? 30 : 0);
        if (che == ChiTietChe.GiaHan) cardA.Controls.Add(lblMoi);            // Dock=Top: add từ dưới lên
        cardA.Controls.Add(Cards.Luoi(o.Count, o.ToArray()));
        cardA.Controls.Add(Cards.TieuDe(che == ChiTietChe.Xem ? "Chỉ số điện nước đã ký kết"
                                      : che == ChiTietChe.Tao ? "Chỉ số điện nước đầu kỳ" : "Chỉ số điện nước và thời hạn gia hạn"));
        void CapNhatMoi() => lblMoi.Text = $"Ngày kết thúc mới: {hd.NgayKetThuc.AddMonths((int)nudThang.Value):dd/MM/yyyy}";
        nudThang.ValueChanged += (_, _) => CapNhatMoi();
        CapNhatMoi();

        // ===== Thẻ B: đơn giá dịch vụ đã ký kết =====
        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 40;
        Ui.Col(grid, "Ten", "Khoản thu", 22);
        Ui.Col(grid, "PhamVi", "Phạm vi áp dụng", 42);
        Ui.Col(grid, "DonVi", "Đơn vị", 10);
        Ui.Col(grid, "DonGia", "Đơn giá (VNĐ)", 18, "N0");
        grid.Columns[CotDonGia].DefaultCellStyle.FormatProvider = VN;
        grid.Columns[CotDonGia].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        grid.Columns[CotDonGia].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        grid.ReadOnly = !sua;
        if (sua)
        {
            for (int i = 0; i < CotDonGia; i++) grid.Columns[i].ReadOnly = true;                 // chỉ sửa cột đơn giá
            grid.Columns[CotDonGia].DefaultCellStyle.BackColor = Color.FromArgb(255, 251, 230);   // nền vàng nhạt = ô sửa được
            grid.EditMode = DataGridViewEditMode.EditOnEnter;
        }
        grid.DataError += (_, e) => { Ui.Canh("Đơn giá phải là số không âm."); e.ThrowException = false; };
        grid.DataSource = ds;
        grid.DataBindingComplete += (_, _) => { grid.CurrentCell = null; grid.ClearSelection(); };

        var note = new Label
        {
            Text = GhiChu(),
            Dock = DockStyle.Bottom,
            Height = 60,
            ForeColor = sua ? Theme.Chinh : Theme.ChuPhu,
            Padding = new Padding(0, 10, 0, 0)
        };
        var cardB = Cards.The(Padding.Empty);
        cardB.Controls.Add(grid);                                  // Fill add trước
        cardB.Controls.Add(note);
        cardB.Controls.Add(Cards.TieuDe("Đơn giá dịch vụ đã ký kết"));

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 0) };
        body.Controls.Add(cardB);
        body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        body.Controls.Add(cardA);

        // ===== Nút =====
        var btns = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 70, Padding = new Padding(30, 14, 0, 0) };
        if (che == ChiTietChe.Xem)
        {
            var btnDong = new Button { Text = "Đóng", Size = new Size(100, 44), DialogResult = DialogResult.Cancel };
            Theme.NutChinh(btnDong);
            btns.Controls.Add(btnDong);
            CancelButton = btnDong; AcceptButton = btnDong;
        }
        else
        {
            var btnOk = new Button { Text = che == ChiTietChe.Tao ? "Ký hợp đồng" : "Gia hạn", Size = new Size(150, 44), Margin = new Padding(0, 0, 10, 0) };
            var btnHuy = new Button { Text = "Hủy", Size = new Size(100, 44), DialogResult = DialogResult.Cancel };
            Theme.NutChinh(btnOk); Theme.NutPhu(btnHuy);
            btns.Controls.AddRange(new Control[] { btnOk, btnHuy });
            btnOk.Click += (_, _) => Ap();
            CancelButton = btnHuy;
        }

        Controls.Add(body); Controls.Add(btns); Controls.Add(title);
    }

    string GhiChu() => che switch
    {
        ChiTietChe.Tao => "Chỉ số và đơn giá sẽ được cố định trong suốt thời hạn hợp đồng. Ô nền vàng là ô nhập được.",
        ChiTietChe.GiaHan when hd.HetHan =>
            "Hợp đồng đã hết hạn: được điều chỉnh chỉ số đầu kỳ mới và đơn giá cho kỳ gia hạn (ô nền vàng). Chỉ số mới không được nhỏ hơn chỉ số cũ.",
        ChiTietChe.GiaHan =>
            $"Hợp đồng chưa hết hạn (đến {hd.NgayKetThuc:dd/MM/yyyy}): chỉ gia hạn thời gian, chỉ số và đơn giá giữ nguyên.",
        _ when hd.HetHan => "Hợp đồng đã hết hạn. Chỉ số và đơn giá chỉ được điều chỉnh khi bấm Gia hạn.",
        _ => $"Chỉ số và đơn giá được cố định đến hết hạn hợp đồng ({hd.NgayKetThuc:dd/MM/yyyy}). " +
             "Chỉ được điều chỉnh khi hợp đồng hết hạn và gia hạn thêm."
    };

    static bool DocSo(string s, out int v) =>
        int.TryParse(s.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out v) && v >= 0;

    void Ap()
    {
        grid.EndEdit();
        int dien = hd.ChiSoDienDau, nuoc = hd.ChiSoNuocDau;

        if (sua)
        {
            if (!DocSo(txtDien.Text, out dien)) { Ui.Canh("Chỉ số điện phải là số nguyên không âm."); return; }
            if (!DocSo(txtNuoc.Text, out nuoc)) { Ui.Canh("Chỉ số nước phải là số nguyên không âm."); return; }
            if (che == ChiTietChe.GiaHan && (dien < hd.ChiSoDienDau || nuoc < hd.ChiSoNuocDau))
            {
                Ui.Canh($"Chỉ số mới không được nhỏ hơn chỉ số cũ (điện {hd.ChiSoDienDau}, nước {hd.ChiSoNuocDau}).");
                return;
            }
            if (ds.Any(k => k.DonGia < 0)) { Ui.Canh("Đơn giá phải là số không âm."); return; }
        }

        if (che == ChiTietChe.GiaHan)
        {
            var moi = hd.NgayKetThuc.AddMonths((int)nudThang.Value);
            if (moi.Date <= DateTime.Today)
            {
                Ui.Canh($"Ngày kết thúc mới ({moi:dd/MM/yyyy}) vẫn nằm trong quá khứ, hãy gia hạn thêm nhiều tháng hơn.");
                return;
            }
            hd.NgayKetThuc = moi;
        }

        if (sua)
        {
            hd.ChiSoDienDau = dien; hd.ChiSoNuocDau = nuoc;
            hd.KhoanThu.Clear(); hd.KhoanThu.AddRange(ds);
        }
        DialogResult = DialogResult.OK;
    }
}