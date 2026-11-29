using System.Drawing.Drawing2D;

namespace QuanLyPhongTro.Forms;

/// <summary>Các hàm dựng giao diện dùng chung theo mockup: thẻ trắng, ô nhập có nhãn trên, khung ảnh, thanh công cụ.</summary>
public static class Cards
{
    static readonly Font FontNhap = new("Segoe UI", 11);

    /// <summary>Thẻ trắng có viền mỏng.</summary>
    public static Panel The(Padding margin)
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(18), Margin = margin };
        p.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Vien);
            e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        };
        p.Resize += (_, _) => p.Invalidate();
        return p;
    }

    public static Label TieuDe(string t) => new()
    {
        Text = t, Dock = DockStyle.Top, Height = 38, Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Theme.Chinh
    };

    /// <summary>Nhãn nằm trên, ô nhập ngay dưới nhãn (cao 70px).</summary>
    public static Panel Truong(string nhan, Control c)
    {
        c.Font = FontNhap; c.Dock = DockStyle.Top;
        var p = new Panel { Dock = DockStyle.Top, Height = 70 };
        p.Controls.Add(c);
        p.Controls.Add(new Label { Text = nhan, Dock = DockStyle.Top, Height = 24 });
        return p;
    }

    /// <summary>Xếp các ô nhập thành lưới "cot" cột bằng nhau (2 cột: Mã phòng | Tên phòng...).</summary>
    public static TableLayoutPanel Luoi(int cot, params Panel[] o)
    {
        int hang = (o.Length + cot - 1) / cot;
        var t = new TableLayoutPanel { Dock = DockStyle.Top, Height = 70 * hang, ColumnCount = cot, RowCount = hang };
        for (int i = 0; i < cot; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cot));
        for (int i = 0; i < hang; i++) t.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        for (int i = 0; i < o.Length; i++)
        {
            int c = i % cot;
            o[i].Dock = DockStyle.Fill;
            o[i].Margin = new Padding(c == 0 ? 0 : 8, 0, c == cot - 1 ? 0 : 8, 0);
            t.Controls.Add(o[i], c, i / cot);
        }
        return t;
    }

    /// <summary>Ô viền nét đứt như mockup (khung ảnh).</summary>
    public static Panel HopNet(string text)
    {
        var p = new Panel { BackColor = Color.FromArgb(243, 243, 243), Padding = new Padding(2) };
        p.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(150, 150, 150)) { DashStyle = DashStyle.Dash };
            e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        };
        p.Resize += (_, _) => p.Invalidate();
        p.Controls.Add(new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.ChuPhu });
        return p;
    }

    /// <summary>Thẻ "Ảnh ..." gồm khung ảnh đại diện, 4 ô nhỏ và 3 nút. Chức năng tải ảnh chưa làm nên bấm nút chỉ báo thông tin.</summary>
    public static Panel TheAnh(string tieuDe, string ghiChu, Padding margin)
    {
        var the = The(margin);
        var note = new Label
        {
            Text = ghiChu, Dock = DockStyle.Top, Height = 56, ForeColor = Theme.ChuPhu, Padding = new Padding(0, 4, 0, 0)
        };
        var btnChon = new Button { Text = "Chọn ảnh...", Size = new Size(120, 40) };
        var btnDat = new Button { Text = "Đặt làm ảnh đại diện", Size = new Size(190, 40) };
        var btnXoa = new Button { Text = "Xóa ảnh", Size = new Size(90, 40) };
        Theme.NutChinh(btnChon); Theme.NutPhu(btnDat); Theme.NutPhu(btnXoa);
        foreach (var b in new[] { btnChon, btnDat, btnXoa })
            b.Click += (_, _) => Ui.Thong("Chức năng tải ảnh sẽ bổ sung ở bước sau.");
        var hangNut = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 6, 0, 0) };
        hangNut.Controls.AddRange(new Control[] { btnChon, btnDat, btnXoa });

        var anhNho = new TableLayoutPanel { Dock = DockStyle.Top, Height = 100, ColumnCount = 4, RowCount = 1 };
        for (int i = 0; i < 4; i++) anhNho.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        string[] nhan = { "Ảnh 2", "Ảnh 3", "Ảnh 4", "+ Thêm" };
        for (int i = 0; i < 4; i++)
        {
            var hn = HopNet(nhan[i]);
            hn.Dock = DockStyle.Fill; hn.Margin = new Padding(0, 0, i < 3 ? 8 : 0, 0);
            anhNho.Controls.Add(hn, i, 0);
        }
        var anhLon = HopNet("Ảnh đại diện\n(hiển thị đầu tiên khi khách xem)");
        anhLon.Dock = DockStyle.Top; anhLon.Height = 220;

        // Dock=Top: control add SAU nằm trên cùng, nên add từ dưới lên
        the.Controls.Add(note);
        the.Controls.Add(hangNut);
        the.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        the.Controls.Add(anhNho);
        the.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        the.Controls.Add(anhLon);
        the.Controls.Add(TieuDe(tieuDe));
        return the;
    }

    /// <summary>Thanh công cụ: nút bên trái, ô tìm kiếm bên phải.</summary>
    public static TableLayoutPanel ThanhCongCu(Control[] trai, Control[] phai)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Top, Height = 56, ColumnCount = 2, RowCount = 1, Padding = new Padding(30, 4, 30, 4) };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var l = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        l.Controls.AddRange(trai);
        var r = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        r.Controls.AddRange(phai);
        t.Controls.Add(l, 0, 0); t.Controls.Add(r, 1, 0);
        return t;
    }

    /// <summary>Nút xám cùng cỡ cho thanh công cụ.</summary>
    public static Button NutCongCu(string text, int width = 90)
    {
        var b = new Button { Text = text, Size = new Size(width, 40), Margin = new Padding(0, 0, 8, 0) };
        Theme.NutPhu(b);
        return b;
    }
}
