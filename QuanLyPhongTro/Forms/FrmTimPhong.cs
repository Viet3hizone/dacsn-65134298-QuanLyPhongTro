using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Forms;

/// <summary>Màn hình đầu tiên: Tìm phòng trọ (ai cũng xem được) + nút Đăng nhập.</summary>
public class FrmTimPhong : Form
{
    const int CotChiTiet = 6;   // cột nút "Xem chi tiết" (cột cuối)

    readonly ComboBox cboTinh = new() { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 12) };
    readonly ComboBox cboHuyen = new() { Width = 275, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 12) };
    readonly DataGridView grid = Ui.NewGrid();
    readonly Label lblSo = new() { AutoSize = true, Font = Theme.Dam, Margin = new Padding(0, 0, 4, 0) };
    readonly Label lblTai = new() { AutoSize = true, Margin = Padding.Empty };
    bool dangNap;

    public FrmTimPhong()
    {
        Text = "Quản Lý Phòng Trọ - Tìm phòng trọ";
        Font = Theme.Co;
        BackColor = Theme.Nen;
        ClientSize = new Size(1100, 640);
        MinimumSize = new Size(1000, 600);
        StartPosition = FormStartPosition.CenterScreen;

        // ===== Thanh tiêu đề trắng: chữ xanh lớn + nút Đăng nhập bên phải =====
        var header = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Color.White };
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Vien);
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };
        var lblTitle = new Label
        {
            Text = "TÌM PHÒNG TRỌ",
            AutoSize = true,
            Location = new Point(30, 22),
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            ForeColor = Theme.Chinh
        };
        var btnLogin = new Button { Text = "Đăng nhập", Size = new Size(124, 46) };
        Theme.NutChinh(btnLogin);
        header.Controls.Add(lblTitle); header.Controls.Add(btnLogin);
        void DatNutLogin() => btnLogin.Location = new Point(header.ClientSize.Width - btnLogin.Width - 30, 19);
        header.Resize += (_, _) => DatNutLogin();
        Shown += (_, _) => DatNutLogin();

        // ===== Khung lọc: viền mỏng, nhãn nằm TRÊN ô chọn =====
        var filter = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Color.White };
        filter.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Vien);
            e.Graphics.DrawRectangle(pen, 0, 0, filter.Width - 1, filter.Height - 1);
        };
        Label Nhan(string t, int x) => new() { Text = t, AutoSize = true, Location = new Point(x, 14) };
        cboTinh.Location = new Point(20, 44);
        cboHuyen.Location = new Point(288, 44);
        var btnTim = new Button { Text = "Tìm kiếm", Width = 112, Height = cboTinh.PreferredHeight, Location = new Point(580, 44) };
        var btnXoa = new Button { Text = "Xóa lọc", Width = 100, Height = cboTinh.PreferredHeight, Location = new Point(708, 44) };
        Theme.NutChinh(btnTim); Theme.NutPhu(btnXoa);
        filter.Controls.AddRange(new Control[] {
            Nhan("Tỉnh / Thành phố", 20), Nhan("Quận / Huyện / Thành phố", 288), cboTinh, cboHuyen, btnTim, btnXoa });

        // ===== Dòng "Tìm thấy 4 chủ trọ tại ..." (số in đậm) =====
        var ketQua = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            WrapContents = false,
            Padding = new Padding(0, 12, 0, 0)
        };
        ketQua.Controls.Add(new Label { Text = "Tìm thấy", AutoSize = true, Margin = new Padding(0, 0, 4, 0) });
        ketQua.Controls.Add(lblSo);
        ketQua.Controls.Add(lblTai);

        // ===== Bảng =====
        Theme.StyleGrid(grid);
        grid.Dock = DockStyle.Top;   // cao vừa đủ số dòng (Theme.VuaDuDong), không kéo hết form
        Ui.Col(grid, "ChuTro", "Chủ trọ", 14);
        Ui.Col(grid, "TenNhaTro", "Tên nhà trọ", 17);
        Ui.Col(grid, "DiaChi", "Địa chỉ", 11);
        Ui.Col(grid, "PhongTrong", "Phòng trống", 12);
        Ui.Col(grid, "GiaText", "Giá thuê (VNĐ/tháng)", 19);
        Ui.Col(grid, "LienHe", "Liên hệ", 12);
        grid.Columns.Add(new DataGridViewButtonColumn
        {
            HeaderText = "Chi tiết",
            Text = "Xem chi tiết",
            UseColumnTextForButtonValue = true,
            FillWeight = 14
        });
        CanPhai(grid.Columns[3]);   // Phòng trống
        CanPhai(grid.Columns[4]);   // Giá thuê

        // Vẽ lại nút "Xem chi tiết": nhỏ, nền xanh, chữ trắng, có khoảng trống quanh như mockup
        grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != CotChiTiet) return;
            e.Paint(e.ClipBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);
            int w = Math.Min(118, e.CellBounds.Width - 24);
            var r = new Rectangle(e.CellBounds.X + 12, e.CellBounds.Y + (e.CellBounds.Height - 34) / 2, w, 34);
            using (var br = new SolidBrush(Theme.Chinh)) e.Graphics!.FillRectangle(br, r);
            TextRenderer.DrawText(e.Graphics, "Xem chi tiết", Theme.Co, r, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            e.Handled = true;
        };
        grid.CellMouseMove += (_, e) =>
            grid.Cursor = e.RowIndex >= 0 && e.ColumnIndex == CotChiTiet ? Cursors.Hand : Cursors.Default;
        grid.CellMouseLeave += (_, _) => grid.Cursor = Cursors.Default;

        // Sau khi nạp dữ liệu: bỏ dòng tự bôi xanh, co chiều cao bảng vừa số dòng
        grid.DataBindingComplete += (_, _) => { grid.CurrentCell = null; grid.ClearSelection(); Theme.VuaDuDong(grid); };

        // ===== Ghi chú xám ngay dưới bảng =====
        var note = new Label
        {
            Text = "Liên hệ trực tiếp chủ trọ để xem phòng và ký hợp đồng.",
            Dock = DockStyle.Top,
            Height = 40,
            ForeColor = Theme.ChuPhu,
            Padding = new Padding(0, 14, 0, 0)
        };

        // ===== Vùng thân có lề 30px hai bên =====
        // Dock=Top: control add SAU nằm trên cùng, nên add từ dưới lên: note -> grid -> ketQua -> filter
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 20, 30, 20), AutoScroll = true };
        body.Controls.Add(note);
        body.Controls.Add(grid);
        body.Controls.Add(ketQua);
        body.Controls.Add(filter);

        // Fill add trước, Top add sau
        Controls.Add(body);
        Controls.Add(header);

        // ===== Sự kiện (giữ nguyên như bản cũ) =====
        Load += (_, _) => { NapTinh(); TimKiem(); };
        cboTinh.SelectedIndexChanged += (_, _) => { if (!dangNap) NapHuyen(); };
        btnTim.Click += (_, _) => TimKiem();
        btnXoa.Click += (_, _) => { NapTinh(); TimKiem(); };
        btnLogin.Click += (_, _) =>
        {
            using var f = new FrmLogin();
            if (f.ShowDialog(this) == DialogResult.OK) DialogResult = DialogResult.OK;
        };
        grid.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == CotChiTiet && grid.Rows[e.RowIndex].DataBoundItem is KetQuaTim k)
            {
                using var f = new FrmChiTietNhaTro(k);
                f.ShowDialog(this);
            }
        };
    }

    static void CanPhai(DataGridViewColumn c)
    {
        c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
    }

    void NapTinh()
    {
        try
        {
            dangNap = true;
            cboTinh.Items.Clear(); cboTinh.Items.Add("(Tất cả)");
            cboTinh.Items.AddRange(NhaTroDAL.GetTinh().ToArray());
            cboTinh.SelectedIndex = 0;
            dangNap = false;
            NapHuyen();
        }
        catch (Exception ex) { dangNap = false; Ui.Loi(ex); }
    }

    void NapHuyen()
    {
        try
        {
            cboHuyen.Items.Clear(); cboHuyen.Items.Add("(Tất cả)");
            cboHuyen.Items.AddRange(NhaTroDAL.GetHuyen(cboTinh.SelectedIndex > 0 ? cboTinh.Text : null).ToArray());
            cboHuyen.SelectedIndex = 0;
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void TimKiem()
    {
        try
        {
            string? t = cboTinh.SelectedIndex > 0 ? cboTinh.Text : null;
            string? h = cboHuyen.SelectedIndex > 0 ? cboHuyen.Text : null;
            var ds = NhaTroDAL.TimKiem(t, h);
            grid.DataSource = ds;
            lblSo.Text = ds.Count.ToString();
            lblTai.Text = "chủ trọ" + (h != null ? $" tại {h}" : t != null ? $" tại {t}" : "");
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}
