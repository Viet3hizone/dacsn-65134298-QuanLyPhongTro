using System.Globalization;

namespace QuanLyPhongTro.Forms;

/// <summary>
/// Hợp đồng thuê (theo mockup). BẢN THỬ GIAO DIỆN: dùng dữ liệu mẫu trong bộ nhớ (DuLieuMau), chưa nối CSDL.
/// </summary>
public class FrmHopDong : Form
{
    static readonly CultureInfo VN = new("vi-VN");
    const int CotCccd = 2, CotSdt = 3;

    readonly ComboBox cboPhong = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 340,
        Font = new Font("Segoe UI", 11),
        Margin = new Padding(0, 6, 12, 0),
        DisplayMember = "Hien"
    };
    readonly Button btnTaoMoi = Cards.NutCongCu("Tạo hợp đồng mới", 170);
    readonly Button btnHuyTao = Cards.NutCongCu("Hủy tạo", 90);
    readonly Label lblTitle = new()
    {
        Dock = DockStyle.Top,
        Height = 64,
        Padding = new Padding(30, 14, 0, 0),
        Font = new Font("Segoe UI", 18, FontStyle.Bold),
        ForeColor = Theme.Chinh
    };

    // Thông tin hợp đồng
    readonly TextBox txtMa = new() { ReadOnly = true };
    // Người đại diện: xem hợp đồng -> hiện tên trong ô chữ chỉ-đọc; tạo mới -> chọn trong ComboBox (hai ô nằm chung một khung)
    readonly ComboBox cboDaiDien = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly TextBox txtDaiDien = new() { ReadOnly = true };
    readonly Panel hostDaiDien = new() { Height = 32 };
    readonly DateTimePicker dtpBd = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" };
    readonly DateTimePicker dtpKt = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" };
    readonly TextBox txtCoc = new();
    readonly TextBox txtGia = new() { ReadOnly = true };
    readonly TextBox txtToiDa = new() { ReadOnly = true };
    readonly TextBox txtTrangThai = new() { ReadOnly = true };

    // Người ở chung
    readonly Label lblNguoiO = Cards.TieuDe("Người ở chung");
    readonly DataGridView grid = Ui.NewGrid();
    readonly Button btnThem = Cards.NutCongCu("Thêm người ở chung", 200);
    readonly Button btnSua = Cards.NutCongCu("Sửa", 80);
    readonly Button btnXoa = Cards.NutCongCu("Xóa", 80);

    // Nút dưới cùng
    readonly Button btnLuu = new() { Text = "Lưu hợp đồng", Size = new Size(170, 44) };
    readonly Button btnChiTiet = new() { Text = "Chi tiết hợp đồng", Size = new Size(180, 44) };
    readonly Button btnGiaHan = new() { Text = "Gia hạn", Size = new Size(120, 44) };
    readonly Button btnThanhLy = new() { Text = "Thanh lý hợp đồng", Size = new Size(180, 44) };

    bool dangTao, dangNap;

    public FrmHopDong()
    {
        Text = "Hợp đồng thuê";
        Font = Theme.Co;
        BackColor = Theme.Nen;

        // ===== Thanh chọn phòng =====
        var lblPhong = new Label { Text = "Chọn phòng:", AutoSize = true, Margin = new Padding(0, 10, 8, 0) };
        btnHuyTao.Visible = false;
        var toolbar = Cards.ThanhCongCu(new Control[] { lblPhong, cboPhong, btnTaoMoi, btnHuyTao }, Array.Empty<Control>());

        cboDaiDien.Dock = DockStyle.Fill; txtDaiDien.Dock = DockStyle.Fill;
        hostDaiDien.Controls.Add(cboDaiDien); hostDaiDien.Controls.Add(txtDaiDien);

        // ===== Thẻ 1: Thông tin hợp đồng (lưới 4 cột x 2 hàng) =====
        var card1 = Cards.The(Padding.Empty);
        card1.Dock = DockStyle.Top; card1.Height = 222;
        card1.Controls.Add(Cards.Luoi(4,
            Cards.Truong("Mã HĐ", txtMa), Cards.Truong("Người đại diện", hostDaiDien),
            Cards.Truong("Ngày bắt đầu", dtpBd), Cards.Truong("Ngày kết thúc", dtpKt),
            Cards.Truong("Tiền cọc (VNĐ)", txtCoc), Cards.Truong("Giá thuê (VNĐ)", txtGia),
            Cards.Truong("Số người tối đa", txtToiDa), Cards.Truong("Trạng thái", txtTrangThai)));
        card1.Controls.Add(Cards.TieuDe("Thông tin hợp đồng"));

        // ===== Thẻ 2: Người ở chung =====
        var card2 = Cards.The(Padding.Empty);
        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 46;
        Ui.Col(grid, "HoTen", "Họ và tên", 24);
        Ui.Col(grid, "QuanHe", "Quan hệ với người đại diện", 24);
        Ui.Col(grid, "SoCCCD", "CCCD", 20);
        Ui.Col(grid, "SDT", "SĐT", 16);
        Ui.Col(grid, "NgayVaoO", "Ngày vào ở", 16, "dd/MM/yyyy");
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && grid.Rows[e.RowIndex].DataBoundItem is NguoiOMau { Id: 0 })
            { e.CellStyle.BackColor = Color.FromArgb(240, 246, 253); e.CellStyle.Font = Theme.Dam; }
            if (e.Value is null || (e.Value is string s && s.Length == 0))
            {
                if (e.ColumnIndex == CotCccd) { e.Value = "Chưa có"; e.FormattingApplied = true; }
                else if (e.ColumnIndex == CotSdt) { e.Value = "-"; e.FormattingApplied = true; }
            }
        };
        grid.DataBindingComplete += (_, _) => { grid.CurrentCell = null; grid.ClearSelection(); };

        var note = new Label
        {
            Text = "Người ở chung không có tài khoản đăng nhập. Tài khoản của người đại diện sẽ xem hóa đơn của cả phòng.",
            Dock = DockStyle.Bottom,
            Height = 34,
            ForeColor = Theme.ChuPhu,
            Padding = new Padding(0, 10, 0, 0)
        };
        var hangNut = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 6, 0, 0) };
        hangNut.Controls.AddRange(new Control[] { btnThem, btnSua, btnXoa });
        card2.Controls.Add(grid);        // Fill add trước
        card2.Controls.Add(note);
        card2.Controls.Add(hangNut);
        card2.Controls.Add(lblNguoiO);

        // ===== Nút dưới cùng: Lưu hợp đồng | Gia hạn | Thanh lý hợp đồng =====
        Theme.NutChinh(btnLuu); Theme.NutPhu(btnChiTiet); Theme.NutPhu(btnGiaHan); Theme.NutPhu(btnThanhLy);
        btnThanhLy.ForeColor = Color.FromArgb(160, 30, 30);
        foreach (var b in new[] { btnLuu, btnChiTiet, btnGiaHan, btnThanhLy }) b.Margin = new Padding(0, 0, 10, 0);
        var hangDuoi = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 70, Padding = new Padding(0, 14, 0, 0) };
        hangDuoi.Controls.AddRange(new Control[] { btnLuu, btnChiTiet, btnGiaHan, btnThanhLy });

        // ===== Thân trang có lề 30px (Fill add trước, Top/Bottom add sau) =====
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 10), AutoScroll = true };
        body.AutoScrollMinSize = new Size(900, 640);
        body.Controls.Add(card2);
        body.Controls.Add(hangDuoi);
        body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        body.Controls.Add(card1);

        Controls.Add(body); Controls.Add(toolbar); Controls.Add(lblTitle);

        // ===== Sự kiện =====
        Load += (_, _) => { NapPhong(null); HienThi(); };
        cboPhong.SelectedIndexChanged += (_, _) => { if (!dangNap) { dangTao = false; HienThi(); } };
        btnTaoMoi.Click += (_, _) => { dangTao = true; HienThi(); };
        btnHuyTao.Click += (_, _) => { dangTao = false; HienThi(); };
        btnLuu.Click += (_, _) => Luu();
        btnChiTiet.Click += (_, _) => XemChiTiet();
        btnGiaHan.Click += (_, _) => GiaHan();
        btnThanhLy.Click += (_, _) => ThanhLy();
        btnThem.Click += (_, _) => ThemNguoi();
        btnSua.Click += (_, _) => SuaNguoi();
        btnXoa.Click += (_, _) => XoaNguoi();
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) SuaNguoi(); };
    }

    // ---------- Nạp và hiển thị ----------

    void NapPhong(PhongMau? chon)
    {
        dangNap = true;
        var cur = chon ?? cboPhong.SelectedItem as PhongMau;
        cboPhong.DataSource = null;
        cboPhong.DisplayMember = "Hien";
        cboPhong.DataSource = DuLieuMau.Phongs.ToList();
        if (cur != null) cboPhong.SelectedItem = cur;
        if (cboPhong.SelectedIndex < 0 && cboPhong.Items.Count > 0) cboPhong.SelectedIndex = 0;
        dangNap = false;
    }

    HopDongMau? HienTai() => cboPhong.SelectedItem is PhongMau p ? DuLieuMau.HieuLuc(p) : null;

    void NapDaiDien(IEnumerable<string> ds, string? chon)
    {
        cboDaiDien.Items.Clear();
        foreach (var s in ds) cboDaiDien.Items.Add(s);
        cboDaiDien.SelectedIndex = chon == null ? -1 : cboDaiDien.Items.IndexOf(chon);
    }

    /// <summary>Đổ dữ liệu của phòng đang chọn lên form và bật / tắt các nút cho phù hợp.</summary>
    void HienThi()
    {
        if (cboPhong.SelectedItem is not PhongMau p) return;
        var hd = dangTao ? null : DuLieuMau.HieuLuc(p);
        bool coHD = hd != null;

        lblTitle.Text = $"Hợp đồng thuê - {p.TenPhong}";

        if (coHD)
        {
            txtMa.Text = hd!.MaHD;
            txtDaiDien.Text = hd.NguoiDaiDien;
            NapDaiDien(Array.Empty<string>(), null);
            dtpBd.Value = hd.NgayBatDau; dtpKt.Value = hd.NgayKetThuc;
            txtCoc.Text = hd.TienCoc.ToString("N0", VN);
            txtGia.Text = hd.GiaThue.ToString("N0", VN);
            txtToiDa.Text = p.SoNguoiToiDa.ToString();
            txtTrangThai.Text = hd.HetHan ? "Hết hạn" : "Hiệu lực";
        }
        else if (dangTao)
        {
            txtMa.Text = "(tự sinh khi lưu)";
            NapDaiDien(DuLieuMau.Khachs, null);
            dtpBd.Value = DateTime.Today; dtpKt.Value = DateTime.Today.AddMonths(12);
            txtCoc.Text = p.GiaThue.ToString("N0", VN);          // gợi ý: cọc = 1 tháng tiền phòng
            txtGia.Text = p.GiaThue.ToString("N0", VN);
            txtToiDa.Text = p.SoNguoiToiDa.ToString();
            txtTrangThai.Text = "Đang soạn";
        }
        else
        {
            txtMa.Clear(); txtDaiDien.Clear(); NapDaiDien(Array.Empty<string>(), null);
            dtpBd.Value = DateTime.Today; dtpKt.Value = DateTime.Today;
            txtCoc.Clear(); txtGia.Clear(); txtToiDa.Text = p.SoNguoiToiDa.ToString();
            txtTrangThai.Text = p.TrangThai == "Trong" ? "Chưa có hợp đồng" : p.TrangThaiText;
        }

        // Ô nào sửa được: đang tạo mới thì sửa được người đại diện + ngày; hợp đồng hiệu lực chỉ sửa tiền cọc (ngày kết thúc dùng Gia hạn)
        cboDaiDien.Visible = dangTao; txtDaiDien.Visible = !dangTao;
        dtpBd.Enabled = dangTao; dtpKt.Enabled = dangTao;
        txtCoc.Enabled = coHD || dangTao;

        btnLuu.Visible = coHD || dangTao;
        btnChiTiet.Enabled = coHD; btnGiaHan.Enabled = coHD; btnThanhLy.Enabled = coHD;
        btnThem.Enabled = coHD; btnSua.Enabled = coHD; btnXoa.Enabled = coHD;
        btnTaoMoi.Enabled = !coHD && !dangTao && p.TrangThai == "Trong";
        btnHuyTao.Visible = dangTao;

        grid.DataSource = hd == null ? new List<NguoiOMau>() : DongHienThi(hd);
        lblNguoiO.Text = coHD
            ? $"Người ở chung ({hd!.SoNguoiDangO}/{p.SoNguoiToiDa} người, gồm cả người đại diện)"
            : dangTao ? "Người ở chung (lưu hợp đồng trước, sau đó mới thêm người ở chung)" : "Người ở chung";
    }

    // ---------- Hợp đồng ----------

    static int SoThang(DateTime bd, DateTime kt)
    {
        int m = (kt.Year - bd.Year) * 12 + kt.Month - bd.Month;
        if (kt.Day < bd.Day) m--;
        return m;
    }

    void Luu()
    {
        if (cboPhong.SelectedItem is not PhongMau p) return;
        string coc = new string(txtCoc.Text.Where(char.IsDigit).ToArray());
        if (coc.Length == 0 || coc.Length > 12) { Ui.Canh("Tiền cọc phải là số hợp lệ (không âm)."); return; }
        decimal tienCoc = decimal.Parse(coc, CultureInfo.InvariantCulture);

        if (dangTao)
        {
            if (cboDaiDien.SelectedIndex < 0) { Ui.Canh("Hãy chọn người đại diện."); return; }
            var bd = dtpBd.Value.Date; var kt = dtpKt.Value.Date;
            if (SoThang(bd, kt) < 6) { Ui.Canh("Thời hạn hợp đồng tối thiểu 6 tháng."); return; }
            if (p.TrangThai != "Trong") { Ui.Canh("Phòng không ở trạng thái Trống."); return; }

            var hd = new HopDongMau
            {
                Id = DuLieuMau.HopDongs.Max(h => h.Id) + 1,
                MaHD = DuLieuMau.MaHDTiep(),
                Phong = p,
                NguoiDaiDien = (string)cboDaiDien.SelectedItem!,
                NgayBatDau = bd,
                NgayKetThuc = kt,
                TienCoc = tienCoc,
                GiaThue = p.GiaThue
            };
            DuLieuMau.GanThongTin(hd);
            DuLieuMau.GanDieuKhoan(hd, 0, 0);          // biểu giá mặc định, chủ trọ nhập chỉ số đầu ở bước xác nhận
            using (var ct = new FrmChiTietHopDong(hd, ChiTietChe.Tao))
                if (ct.ShowDialog(this) != DialogResult.OK) return;   // chưa xác nhận điều khoản thì chưa tạo hợp đồng
            DuLieuMau.HopDongs.Add(hd);
            p.TrangThai = "DangThue";
            dangTao = false;
            NapPhong(p); HienThi();
            Ui.Thong($"Đã tạo hợp đồng {hd.MaHD}. Phòng {p.MaPhong} chuyển sang Đang thuê.");
        }
        else if (DuLieuMau.HieuLuc(p) is HopDongMau hd2)
        {
            hd2.TienCoc = tienCoc;
            Ui.Thong("Đã lưu hợp đồng.");
        }
    }

    void XemChiTiet()
    {
        if (HienTai() is not HopDongMau hd) return;
        using var f = new FrmChiTietHopDong(hd, ChiTietChe.Xem);
        f.ShowDialog(this);
    }

    /// <summary>Gia hạn: chỉ số điện nước và đơn giá chỉ sửa được khi hợp đồng đã hết hạn (xem FrmChiTietHopDong).</summary>
    void GiaHan()
    {
        if (HienTai() is not HopDongMau hd) return;
        using var f = new FrmChiTietHopDong(hd, ChiTietChe.GiaHan);
        if (f.ShowDialog(this) != DialogResult.OK) return;
        HienThi();
        Ui.Thong($"Đã gia hạn. Ngày kết thúc mới: {hd.NgayKetThuc:dd/MM/yyyy}.");
    }

    void ThanhLy()
    {
        if (HienTai() is not HopDongMau hd) return;
        if (!Ui.Hoi($"Thanh lý hợp đồng {hd.MaHD}?\nPhòng {hd.Phong.MaPhong} sẽ chuyển sang Trống.")) return;
        hd.TrangThai = "KetThuc";
        hd.Phong.TrangThai = "Trong";
        NapPhong(hd.Phong); HienThi();
        Ui.Thong($"Đã thanh lý hợp đồng {hd.MaHD}.");
    }

    // ---------- Người ở chung ----------

    /// <summary>Dòng đầu là người đại diện (Id = 0, không sửa/xóa ở đây), tiếp theo là các người ở chung.</summary>
    static List<NguoiOMau> DongHienThi(HopDongMau hd)
    {
        var ds = new List<NguoiOMau>
        {
            new() { Id = 0, HoTen = hd.NguoiDaiDien, QuanHe = "Người đại diện",
                    SoCCCD = hd.DaiDienCCCD, SDT = hd.DaiDienSDT, NgayVaoO = hd.NgayBatDau }
        };
        ds.AddRange(hd.NguoiO);
        return ds;
    }

    NguoiOMau? ChonNguoi() => grid.CurrentRow?.DataBoundItem as NguoiOMau;

    static IEnumerable<string> CccdDaCo(HopDongMau hd, NguoiOMau? boQua) =>
        hd.NguoiO.Where(n => n != boQua && !string.IsNullOrEmpty(n.SoCCCD)).Select(n => n.SoCCCD!)
            .Concat(string.IsNullOrEmpty(hd.DaiDienCCCD) ? Array.Empty<string>() : new[] { hd.DaiDienCCCD });

    void ThemNguoi()
    {
        if (HienTai() is not HopDongMau hd) return;
        if (hd.SoNguoiDangO >= hd.Phong.SoNguoiToiDa)
        { Ui.Canh($"Phòng chỉ cho tối đa {hd.Phong.SoNguoiToiDa} người (tính cả người đại diện)."); return; }

        using var f = new FrmNguoiO(null, CccdDaCo(hd, null));
        if (f.ShowDialog(this) != DialogResult.OK || f.Ket == null) return;
        f.Ket.Id = ++DuLieuMau.IdNguoiTiep;
        hd.NguoiO.Add(f.Ket);
        HienThi();
    }

    void SuaNguoi()
    {
        if (HienTai() is not HopDongMau hd) return;
        if (ChonNguoi() is not NguoiOMau n) { Ui.Canh("Hãy chọn một người ở chung trong danh sách."); return; }
        if (n.Id == 0) { Ui.Canh("Thông tin người đại diện được sửa ở mục Khách thuê, không sửa tại đây."); return; }
        using var f = new FrmNguoiO(n, CccdDaCo(hd, n));
        if (f.ShowDialog(this) == DialogResult.OK) HienThi();
    }

    void XoaNguoi()
    {
        if (HienTai() is not HopDongMau hd) return;
        if (ChonNguoi() is not NguoiOMau n) { Ui.Canh("Hãy chọn một người ở chung trong danh sách."); return; }
        if (n.Id == 0) { Ui.Canh("Không thể xóa người đại diện. Muốn đổi người đại diện hãy thanh lý và ký hợp đồng mới."); return; }
        if (!Ui.Hoi($"Xóa {n.HoTen} khỏi danh sách người ở chung?")) return;
        hd.NguoiO.Remove(n);
        HienThi();
    }
}
