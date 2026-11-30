using System.Drawing.Drawing2D;
using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;
using QuanLyPhongTro.Services;

namespace QuanLyPhongTro.Forms;

/// <summary>Thông tin nhà trọ (hiển thị ở màn hình Tìm phòng trọ).</summary>
public class FrmNhaTro : Form
{
    readonly TextBox txtTen = new(), txtDiaChi = new(), txtSdt = new(), txtMoTa = new();
    readonly TextBox txtMaChu = new() { ReadOnly = true };
    readonly ComboBox cboTinh = new() { DropDownStyle = ComboBoxStyle.DropDown };
    readonly ComboBox cboHuyen = new() { DropDownStyle = ComboBoxStyle.DropDown };
    NhaTro? nhaTro;

    static readonly Font FontNhap = new("Segoe UI", 11);

    public FrmNhaTro()
    {
        Text = "Thông tin nhà trọ";
        Font = Theme.Co;
        BackColor = Theme.Nen;

        var title = new Label
        {
            Text = "Thông tin nhà trọ",
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Theme.Chinh
        };

        // ===== Thẻ trái: Thông tin nhà trọ =====
        // Dock=Top: control add SAU nằm trên cùng, nên add từ dưới lên
        var left = The(new Padding(0, 0, 10, 0));
        left.Controls.Add(Truong("Mô tả ngắn", txtMoTa));
        left.Controls.Add(Truong("Số điện thoại liên hệ", txtSdt));
        left.Controls.Add(Truong("Địa chỉ (số nhà, đường)", txtDiaChi));
        var tinhHuyen = new TableLayoutPanel { Dock = DockStyle.Top, Height = 70, ColumnCount = 2, RowCount = 1 };
        tinhHuyen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tinhHuyen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var pTinh = Truong("Tỉnh / Thành phố", cboTinh); pTinh.Dock = DockStyle.Fill; pTinh.Margin = new Padding(0, 0, 8, 0);
        var pHuyen = Truong("Quận / Huyện", cboHuyen); pHuyen.Dock = DockStyle.Fill; pHuyen.Margin = new Padding(8, 0, 0, 0);
        tinhHuyen.Controls.Add(pTinh, 0, 0); tinhHuyen.Controls.Add(pHuyen, 1, 0);
        left.Controls.Add(tinhHuyen);
        left.Controls.Add(Truong("Tên nhà trọ", txtTen));
        left.Controls.Add(Truong("Mã chủ trọ (đưa cho khách khi đăng ký)", txtMaChu));
        left.Controls.Add(TieuDeThe("Thông tin nhà trọ"));

        // ===== Thẻ phải: Ảnh nhà trọ (giao diện sẵn, chức năng tải ảnh làm sau) =====
        var right = The(new Padding(10, 0, 0, 0));
        var note = new Label
        {
            Text = "Định dạng JPG, PNG, tối đa 5 ảnh, mỗi ảnh dưới 2 MB. Ảnh này hiện trong màn hình tìm phòng. " +
                   "(Chức năng tải ảnh sẽ bổ sung sau.)",
            Dock = DockStyle.Top,
            Height = 56,
            ForeColor = Theme.ChuPhu,
            Padding = new Padding(0, 4, 0, 0)
        };
        var btnChon = new Button { Text = "Chọn ảnh...", Size = new Size(120, 40) };
        var btnDat = new Button { Text = "Đặt làm ảnh đại diện", Size = new Size(190, 40) };
        var btnXoaAnh = new Button { Text = "Xóa ảnh", Size = new Size(90, 40) };
        Theme.NutChinh(btnChon); Theme.NutPhu(btnDat); Theme.NutPhu(btnXoaAnh);
        foreach (var b in new[] { btnChon, btnDat, btnXoaAnh })
            b.Click += (_, _) => Ui.Thong("Chức năng tải ảnh sẽ bổ sung ở bước sau.");
        var hangNut = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 6, 0, 0) };
        hangNut.Controls.AddRange(new Control[] { btnChon, btnDat, btnXoaAnh });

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
        anhLon.Dock = DockStyle.Top; anhLon.Height = 250;

        right.Controls.Add(note);
        right.Controls.Add(hangNut);
        right.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        right.Controls.Add(anhNho);
        right.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        right.Controls.Add(anhLon);
        right.Controls.Add(TieuDeThe("Ảnh nhà trọ"));

        // ===== Nút Lưu / Hủy dưới hai thẻ =====
        var btnLuu = new Button { Text = "Lưu", Size = new Size(90, 40) };
        var btnHuy = new Button { Text = "Hủy", Size = new Size(90, 40) };
        Theme.NutChinh(btnLuu); Theme.NutPhu(btnHuy);
        var btns = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 14, 0, 0) };
        btns.Controls.AddRange(new Control[] { btnLuu, btnHuy });

        // ===== Bố cục: 2 thẻ chia đôi, nút bên dưới =====
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(30, 0, 30, 20),
            AutoScroll = true
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 560));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.Controls.Add(left, 0, 0);
        root.Controls.Add(right, 1, 0);
        root.Controls.Add(btns, 0, 1);
        root.SetColumnSpan(btns, 2);

        Controls.Add(root); Controls.Add(title);
        Load += (_, _) => Nap();
        btnHuy.Click += (_, _) => Nap();
        btnLuu.Click += (_, _) => Luu();
    }

    // ---------- Hàm dựng giao diện ----------

    /// <summary>Thẻ trắng có viền mỏng.</summary>
    static Panel The(Padding margin)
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

    static Label TieuDeThe(string t) => new()
    {
        Text = t,
        Dock = DockStyle.Top,
        Height = 38,
        Font = new Font("Segoe UI", 12, FontStyle.Bold),
        ForeColor = Theme.Chinh
    };

    /// <summary>Nhãn nằm trên, ô nhập ngay dưới nhãn.</summary>
    static Panel Truong(string nhan, Control c)
    {
        c.Font = FontNhap; c.Dock = DockStyle.Top;
        var p = new Panel { Dock = DockStyle.Top, Height = 70 };
        p.Controls.Add(c);
        p.Controls.Add(new Label { Text = nhan, Dock = DockStyle.Top, Height = 24 });
        return p;
    }

    /// <summary>Ô viền nét đứt như mockup.</summary>
    static Panel HopNet(string text)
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

    // ---------- Logic ----------

    void Nap()
    {
        try
        {
            txtMaChu.Text = Session.MaChuTro;
            cboTinh.Items.Clear(); cboHuyen.Items.Clear();
            cboTinh.Items.AddRange(NhaTroDAL.GetTinh().ToArray());
            cboHuyen.Items.AddRange(NhaTroDAL.GetHuyen(null).ToArray());
            nhaTro = NhaTroDAL.GetCuaChu(Session.ChuTroId);
            if (nhaTro == null) { Ui.Canh("Chưa có thông tin nhà trọ."); return; }
            txtTen.Text = nhaTro.TenNhaTro ?? ""; txtSdt.Text = nhaTro.Sdt;
            cboTinh.Text = nhaTro.Tinh; cboHuyen.Text = nhaTro.Huyen;
            txtDiaChi.Text = nhaTro.DiaChiCuThe; txtMoTa.Text = nhaTro.MoTa ?? "";
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Luu()
    {
        if (nhaTro == null) { Ui.Canh("Chưa có thông tin nhà trọ để cập nhật."); return; }
        if (txtTen.Text.Trim().Length == 0 || cboTinh.Text.Trim().Length == 0 ||
            cboHuyen.Text.Trim().Length == 0 || txtDiaChi.Text.Trim().Length == 0)
        { Ui.Canh("Vui lòng nhập đủ tên nhà trọ, tỉnh, huyện và địa chỉ."); return; }
        if (!Validator.Sdt(txtSdt.Text.Trim())) { Ui.Canh("Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0."); return; }

        nhaTro.TenNhaTro = txtTen.Text.Trim(); nhaTro.Sdt = txtSdt.Text.Trim();
        nhaTro.Tinh = cboTinh.Text.Trim(); nhaTro.Huyen = cboHuyen.Text.Trim();
        nhaTro.DiaChiCuThe = txtDiaChi.Text.Trim();
        nhaTro.MoTa = string.IsNullOrWhiteSpace(txtMoTa.Text) ? null : txtMoTa.Text.Trim();
        try { NhaTroDAL.Update(nhaTro, Session.ChuTroId); Ui.Thong("Đã lưu thông tin nhà trọ."); }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}