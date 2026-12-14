using System.ComponentModel;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Forms;

/// <summary>Khung chính cho chủ trọ: thanh tiêu đề + menu bên trái + vùng nội dung.</summary>
public class FrmMain : Form
{
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool DangXuat { get; private set; }

    readonly Panel content = new() { Dock = DockStyle.Fill, BackColor = Theme.Nen };
    readonly List<Button> navButtons = new();

    static readonly Font FontMenu = new("Segoe UI", 12);
    static readonly Font FontMenuChon = new("Segoe UI", 12, FontStyle.Bold);
    static readonly Color MauHover = Color.FromArgb(46, 110, 186);
    static readonly Color MauDangXuat = Color.FromArgb(24, 72, 132);

    public FrmMain()
    {
        Text = "Quản Lý Phòng Trọ";
        Font = Ui.Base;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1000, 600);

        var header = new Label
        {
            Dock = DockStyle.Top,
            Height = 44,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(20, 0, 0, 0),
            BackColor = Theme.Chinh,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11),
            Text = $"Quản Lý Phòng Trọ - Chủ trọ: {Session.HoTen}"
        };
        var side = new Panel { Dock = DockStyle.Left, Width = 250, BackColor = Theme.Chinh };

        var items = MenuChuTro();
        // Dock=Top: control add sau nằm trên cùng, nên add ngược để mục đầu ở trên
        for (int i = items.Count - 1; i >= 0; i--)
        {
            var (text, make) = items[i];
            var b = NutMenu(text, Theme.Chinh);
            b.Click += (_, _) => Mo(b, make);
            navButtons.Insert(0, b);
            side.Controls.Add(b);
        }

        var btnOut = NutMenu("Đăng xuất", MauDangXuat);
        btnOut.Dock = DockStyle.Bottom;
        btnOut.Click += (_, _) => { if (Ui.Hoi("Đăng xuất khỏi hệ thống?")) { DangXuat = true; Close(); } };
        side.Controls.Add(btnOut);

        Controls.Add(content); Controls.Add(side); Controls.Add(header);
        Load += (_, _) => { if (navButtons.Count > 0) navButtons[0].PerformClick(); };
    }

    static Button NutMenu(string text, Color nen)
    {
        var b = new Button
        {
            Text = text,
            Dock = DockStyle.Top,
            Height = 50,
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(20, 0, 0, 0),
            UseMnemonic = false,
            TabStop = false,
            Cursor = Cursors.Hand,
            Font = FontMenu,
            BackColor = nen,
            ForeColor = Color.White
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = MauHover;
        b.FlatAppearance.MouseDownBackColor = MauHover;
        return b;
    }

    static void Chon(Button b, bool chon)
    {
        b.BackColor = chon ? Color.White : Theme.Chinh;
        b.ForeColor = chon ? Theme.Chinh : Color.White;
        b.Font = chon ? FontMenuChon : FontMenu;
        b.FlatAppearance.MouseOverBackColor = chon ? Color.White : MauHover;
        b.FlatAppearance.MouseDownBackColor = chon ? Color.White : MauHover;
    }

    static List<(string, Func<Form>)> MenuChuTro() => new()
    {
        ("Thông tin nhà trọ", () => new FrmNhaTro()),
        ("Quản lý phòng", () => new FrmPhong()),
        ("Khách thuê", () => new FrmKhachThue()),
        ("Hợp đồng thuê", () => new FrmHopDong()),
        ("Dịch vụ & đơn giá", () => new FrmDichVu()),
        ("Chỉ số điện nước", () => new FrmChiSo()),
        ("Lập hóa đơn", () => new FrmLapHoaDon()),
        ("Thu tiền & công nợ", () => new FrmThuTien()),
        ("Thống kê doanh thu", () => new FrmThongKe()),
    };

    void Mo(Button b, Func<Form> make)
    {
        foreach (var n in navButtons) Chon(n, false);
        Chon(b, true);
        var cu = content.Controls.OfType<Form>().ToList();
        content.Controls.Clear();
        foreach (var f in cu) f.Dispose();

        var form = make();
        form.TopLevel = false;
        form.FormBorderStyle = FormBorderStyle.None;
        form.BackColor = Theme.Nen;
        form.Dock = DockStyle.Fill;
        content.Controls.Add(form);
        form.Show();
    }
}