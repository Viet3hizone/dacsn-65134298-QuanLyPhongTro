using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;
using System.Globalization;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;

namespace QuanLyPhongTro.Forms;

/// <summary>Danh mục phòng (theo mockup). Thêm / Sửa mở form FrmPhongSua.</summary>
public class FrmPhong : Form
{
    static readonly CultureInfo VN = new("vi-VN");
    const int CotNguoiThue = 4;

    readonly DataGridView grid = Ui.NewGrid();
    readonly TextBox txtTim = new() { Width = 260, Font = new Font("Segoe UI", 11), Margin = new Padding(0, 6, 0, 0) };
    readonly Label lblTong = new() { AutoSize = true };
    readonly Panel khung = new() { Dock = DockStyle.Fill, Padding = new Padding(30, 4, 30, 20) };
    readonly System.Windows.Forms.Timer timTim = new() { Interval = 300 };

    public FrmPhong()
    {
        Text = "Danh mục phòng";
        Font = Theme.Co;
        BackColor = Theme.Nen;

        var title = new Label
        {
            Text = "Danh mục phòng",
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Theme.Chinh
        };

        // Thanh công cụ: Thêm / Sửa / Xóa bên trái, "Tìm phòng:" bên phải
        var btnThem = Cards.NutCongCu("Thêm");
        var btnSua = Cards.NutCongCu("Sửa");
        var btnXoa = Cards.NutCongCu("Xóa");
        var lblTim = new Label { Text = "Tìm phòng:", AutoSize = true, Margin = new Padding(0, 10, 8, 0) };
        var toolbar = Cards.ThanhCongCu(new Control[] { btnThem, btnSua, btnXoa }, new Control[] { lblTim, txtTim });

        // Bảng: header xanh nhạt, dòng cao 46px như mockup
        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 46;
        grid.Dock = DockStyle.None;
        Ui.Col(grid, "MaPhong", "Mã phòng", 14);
        Ui.Col(grid, "TenPhong", "Tên phòng", 16);
        Ui.Col(grid, "GiaThue", "Giá thuê (VNĐ)", 18, "N0");
        Ui.Col(grid, "DienTich", "Diện tích", 14, "0.##' m²'");
        Ui.Col(grid, "NguoiThue", "Người thuê", 20);
        Ui.Col(grid, "TrangThaiText", "Trạng thái", 18);
        grid.Columns[2].DefaultCellStyle.FormatProvider = VN;      // 2.500.000
        grid.Columns[3].DefaultCellStyle.FormatProvider = VN;
        grid.Columns[3].DefaultCellStyle.NullValue = "-";
        grid.CellFormatting += (_, e) =>
        {
            if (e.ColumnIndex == CotNguoiThue && (e.Value is null || (e.Value is string s && s.Length == 0)))
            { e.Value = "-"; e.FormattingApplied = true; }
        };

        khung.Controls.Add(grid);
        khung.Controls.Add(lblTong);

        // Fill add trước, Top add sau (cái add sau nằm trên cùng)
        Controls.Add(khung);
        Controls.Add(toolbar);
        Controls.Add(title);

        // Sự kiện
        Load += (_, _) => LoadData();
        khung.Resize += (_, _) => Xep();
        grid.DataBindingComplete += (_, _) => { grid.CurrentCell = null; grid.ClearSelection(); Xep(); };
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Sua(); };
        txtTim.TextChanged += (_, _) => { timTim.Stop(); timTim.Start(); };   // tìm ngay khi gõ, chờ 0,3 giây
        timTim.Tick += (_, _) => { timTim.Stop(); LoadData(); };
        Disposed += (_, _) => timTim.Dispose();
        btnThem.Click += (_, _) => Them();
        btnSua.Click += (_, _) => Sua();
        btnXoa.Click += (_, _) => Xoa();
    }

    /// <summary>Bảng cao vừa đủ số dòng (không quá khung), dòng tổng nằm ngay dưới bảng.</summary>
    void Xep()
    {
        int x = khung.Padding.Left, w = khung.ClientSize.Width - khung.Padding.Horizontal;
        if (w <= 0) return;
        int can = grid.ColumnHeadersHeight + Math.Max(grid.Rows.Count, 1) * grid.RowTemplate.Height + 2;
        int toiDa = Math.Max(200, khung.ClientSize.Height - khung.Padding.Top - khung.Padding.Bottom - 40);
        grid.SetBounds(x, khung.Padding.Top, w, Math.Min(can, toiDa));
        lblTong.Location = new Point(x, grid.Bottom + 14);
    }

    Phong? Current() => grid.CurrentRow?.DataBoundItem as Phong;

    void LoadData()
    {
        try
        {
            var ds = PhongDAL.GetAll(Session.ChuTroId, txtTim.Text, null);
            grid.DataSource = ds;
            lblTong.Text = $"Tổng: {ds.Count} phòng        Đang thuê: {ds.Count(p => p.TrangThai == TrangThaiPhong.DangThue)}        " +
                           $"Trống: {ds.Count(p => p.TrangThai == TrangThaiPhong.Trong)}        Bảo trì: {ds.Count(p => p.TrangThai == TrangThaiPhong.BaoTri)}";
            Xep();
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Them()
    {
        using var f = new FrmPhongSua(null);
        if (f.ShowDialog(this) == DialogResult.OK) LoadData();
    }

    void Sua()
    {
        if (Current() is not Phong cur) { Ui.Canh("Hãy chọn một phòng trong danh sách."); return; }
        using var f = new FrmPhongSua(cur);
        if (f.ShowDialog(this) == DialogResult.OK) LoadData();
    }

    void Xoa()
    {
        if (Current() is not Phong cur) { Ui.Canh("Hãy chọn một phòng trong danh sách."); return; }
        if (!Ui.Hoi($"Xóa phòng {cur.MaPhong}?")) return;
        try { PhongDAL.Delete(cur.Id, Session.ChuTroId); LoadData(); }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}
