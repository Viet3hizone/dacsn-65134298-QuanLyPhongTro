using System.Globalization;
using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Forms;

/// <summary>Thống kê doanh thu theo tháng trong năm: thẻ tổng, biểu đồ cột và bảng chi tiết.</summary>
public class FrmThongKe : Form
{
    static readonly CultureInfo VN = new("vi-VN");
    static readonly Color MauThu = Theme.Chinh;
    static readonly Color MauPhaiThu = Color.FromArgb(170, 196, 228);
    static readonly Color MauNo = Color.FromArgb(170, 35, 35);

    /// <summary>Panel vẽ biểu đồ, bật DoubleBuffered để không nhấp nháy.</summary>
    class KhungVe : Panel { public KhungVe() { DoubleBuffered = true; ResizeRedraw = true; } }

    readonly NumericUpDown nudNam = new() { Minimum = 2000, Maximum = 2100, Width = 100,
        Font = new Font("Segoe UI", 11), Margin = new Padding(0, 6, 0, 0) };
    readonly Label lblPhaiThu = new(), lblDaThu = new(), lblNo = new(), lblNhan = new();
    readonly KhungVe bieuDo = new() { Dock = DockStyle.Top, Height = 250, BackColor = Color.White };
    readonly DataGridView grid = Ui.NewGrid();
    List<ThongKeThang> ds = new();

    public FrmThongKe()
    {
        Text = "Thống kê doanh thu"; Font = Theme.Co; BackColor = Theme.Nen;
        var title = new Label { Text = Text, Dock = DockStyle.Top, Height = 64, Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Theme.Chinh };
        var toolbar = Cards.ThanhCongCu(new Control[] {
            new Label { Text = "Năm:", AutoSize = true, Margin = new Padding(0, 10, 8, 0) }, nudNam }, Array.Empty<Control>());

        // 4 thẻ tổng cả năm
        var the = new TableLayoutPanel { Dock = DockStyle.Top, Height = 90, ColumnCount = 4, RowCount = 1 };
        var muc = new (string Ten, Label So, Color Mau)[]
        {
            ("Phải thu (VNĐ)", lblPhaiThu, Color.Black), ("Đã thu (VNĐ)", lblDaThu, MauThu),
            ("Còn nợ (VNĐ)", lblNo, MauNo), ("Thực nhận trong năm (VNĐ)", lblNhan, MauThu)
        };
        for (int i = 0; i < muc.Length; i++)
        {
            the.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            var p = Cards.The(new Padding(i == 0 ? 0 : 6, 0, i == 3 ? 0 : 6, 0));
            p.Padding = new Padding(14, 10, 10, 8);
            var so = muc[i].So;
            so.Dock = DockStyle.Fill; so.ForeColor = muc[i].Mau; so.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            p.Controls.Add(so);
            p.Controls.Add(new Label { Text = muc[i].Ten, Dock = DockStyle.Top, Height = 24, ForeColor = Theme.ChuPhu });
            the.Controls.Add(p, i, 0);
        }

        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 32;
        Ui.Col(grid, "Ky", "Kỳ", 10);
        var cot = new (string Prop, string Ten)[]
        {
            ("TienPhong", "Tiền phòng"), ("TienDien", "Điện"), ("TienNuoc", "Nước"), ("DichVu", "Dịch vụ"),
            ("PhaiThu", "Phải thu"), ("DaThu", "Đã thu"), ("ConNo", "Còn nợ"), ("ThucNhan", "Thực nhận")
        };
        foreach (var (prop, ten) in cot)
        {
            Ui.Col(grid, prop, ten, 12, "N0");
            var c = grid.Columns[grid.Columns.Count - 1];
            c.DefaultCellStyle.FormatProvider = VN;
            c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex == 12) e.CellStyle!.Font = Theme.Dam;   // dòng "Cả năm"
        };
        grid.DataBindingComplete += (_, _) => { grid.CurrentCell = null; grid.ClearSelection(); };

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 20) };
        body.Controls.Add(grid);                              // Fill add trước, Top add từ dưới lên
        body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        body.Controls.Add(bieuDo);
        body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        body.Controls.Add(the);
        Controls.Add(body); Controls.Add(toolbar); Controls.Add(title);

        nudNam.Value = DateTime.Today.Year;
        nudNam.ValueChanged += (_, _) => Nap();
        bieuDo.Paint += (_, e) => Ve(e.Graphics);
        Load += (_, _) => Nap();
    }

    static string Tien(decimal v) => v.ToString("N0", VN);

    void Nap()
    {
        try
        {
            ds = ThongKeDAL.TheoNam(Session.ChuTroId, (int)nudNam.Value);
            var tong = new ThongKeThang("Cả năm", ds.Sum(x => x.TienPhong), ds.Sum(x => x.TienDien),
                ds.Sum(x => x.TienNuoc), ds.Sum(x => x.DichVu), ds.Sum(x => x.PhaiThu),
                ds.Sum(x => x.DaThu), ds.Sum(x => x.ThucNhan));
            lblPhaiThu.Text = Tien(tong.PhaiThu); lblDaThu.Text = Tien(tong.DaThu);
            lblNo.Text = Tien(tong.ConNo); lblNhan.Text = Tien(tong.ThucNhan);
            grid.DataSource = ds.Append(tong).ToList();
            bieuDo.Invalidate();
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    /// <summary>Mỗi tháng 2 cột: phải thu (xanh nhạt) và đã thu (xanh đậm).</summary>
    void Ve(Graphics g)
    {
        using var vien = new Pen(Theme.Vien);
        using var nhat = new SolidBrush(MauPhaiThu);
        using var dam = new SolidBrush(MauThu);
        using var chu = new SolidBrush(Theme.ChuPhu);
        using var giua = new StringFormat { Alignment = StringAlignment.Center };
        using var phai = new StringFormat { Alignment = StringAlignment.Far };
        g.DrawRectangle(vien, 0, 0, bieuDo.Width - 1, bieuDo.Height - 1);

        g.FillRectangle(nhat, 16, 14, 12, 12); g.DrawString("Phải thu", Font, chu, 32, 10);
        g.FillRectangle(dam, 120, 14, 12, 12); g.DrawString("Đã thu", Font, chu, 136, 10);

        var vung = new Rectangle(90, 46, bieuDo.Width - 110, bieuDo.Height - 76);
        decimal max = ds.Count == 0 ? 0 : ds.Max(x => x.PhaiThu);
        if (max <= 0)
        {
            g.DrawString("Năm này chưa có hóa đơn.", Font, chu, new RectangleF(0, bieuDo.Height / 2f, bieuDo.Width, 30), giua);
            return;
        }

        // Trục tung: 4 vạch chia
        for (int i = 0; i <= 4; i++)
        {
            int y = vung.Bottom - vung.Height * i / 4;
            g.DrawLine(vien, vung.Left, y, vung.Right, y);
            g.DrawString(Tien(max * i / 4), Font, chu, new RectangleF(0, y - 10, vung.Left - 6, 20), phai);
        }

        float o = vung.Width / 12f, rong = o * 0.3f;
        for (int i = 0; i < ds.Count; i++)
        {
            float x = vung.Left + o * i;
            void Cot(Brush b, float left, decimal v)
            {
                float cao = (float)(v / max) * vung.Height;
                g.FillRectangle(b, left, vung.Bottom - cao, rong, cao);
            }
            Cot(nhat, x + o * 0.18f, ds[i].PhaiThu);
            Cot(dam, x + o * 0.18f + rong, ds[i].DaThu);
            g.DrawString($"T{i + 1}", Font, chu, new RectangleF(x, vung.Bottom + 4, o, 22), giua);
        }
    }
}
