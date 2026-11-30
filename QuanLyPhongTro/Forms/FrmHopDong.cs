using System.Globalization;
using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Forms;

/// <summary>Hợp đồng thuê (theo mockup), đọc / ghi SQL Server qua HopDongDAL.</summary>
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
        FormattingEnabled = true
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
    readonly ComboBox cboDaiDien = new() { DropDownStyle = ComboBoxStyle.DropDownList, FormattingEnabled = true };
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
    HopDong? hdCur;                       // hợp đồng hiệu lực của phòng đang chọn (nạp lại từ CSDL mỗi lần HienThi)
    List<KhachThue> khachChon = new();    // khách đang hoạt động, dùng khi tạo hợp đồng

    readonly string? maPhongChon;         // mở từ màn Khách thuê sau khi duyệt: chọn sẵn phòng ...
    readonly int khachChonId;             // ... và người đại diện

    public FrmHopDong(string? maPhong = null, int khachId = 0)
    {
        maPhongChon = maPhong; khachChonId = khachId;
        Text = "Hợp đồng thuê";
        Font = Theme.Co;
        BackColor = Theme.Nen;

        cboPhong.Format += (_, e) =>
        {
            if (e.ListItem is Phong p) e.Value = $"{p.MaPhong} - {p.TenPhong}  ({p.TrangThaiText})";
        };
        cboDaiDien.Format += (_, e) =>
        {
            if (e.ListItem is KhachThue k) e.Value = $"{k.HoTen} - {k.SoCCCD}";
        };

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
            if (e.RowIndex >= 0 && grid.Rows[e.RowIndex].DataBoundItem is NguoiO { Id: 0 })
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

        // ===== Nút dưới cùng: Lưu hợp đồng | Chi tiết | Gia hạn | Thanh lý hợp đồng =====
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
        Load += (_, _) => { NapPhong(null); if (!ChonSan()) HienThi(); };
        cboPhong.SelectedIndexChanged += (_, _) => { if (!dangNap) { dangTao = false; HienThi(); } };
        btnTaoMoi.Click += (_, _) => BatDauTao();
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

    /// <summary>Nạp lại danh sách phòng của chủ trọ từ CSDL; giữ nguyên phòng đang chọn (hoặc chọn theo chonId).</summary>
    void NapPhong(int? chonId)
    {
        dangNap = true;
        try
        {
            int? cur = chonId ?? (cboPhong.SelectedItem as Phong)?.Id;
            cboPhong.DataSource = null;
            cboPhong.DataSource = PhongDAL.GetAll(Session.ChuTroId, null, null);
            if (cur != null)
                foreach (Phong p in cboPhong.Items)
                    if (p.Id == cur) { cboPhong.SelectedItem = p; break; }
            if (cboPhong.SelectedIndex < 0 && cboPhong.Items.Count > 0) cboPhong.SelectedIndex = 0;
        }
        catch (Exception ex) { Ui.Loi(ex); }
        finally { dangNap = false; }
    }

    /// <summary>
    /// Mở từ màn Khách thuê sau khi duyệt: chọn sẵn phòng khách đã đăng ký và vào luôn chế độ tạo hợp đồng
    /// với người đại diện đã chọn. Trả về true nếu đã tự gọi HienThi().
    /// </summary>
    bool ChonSan()
    {
        if (maPhongChon == null) return false;
        var p = cboPhong.Items.Cast<Phong>().FirstOrDefault(x => x.MaPhong == maPhongChon);
        if (p == null) return false;

        dangNap = true; cboPhong.SelectedItem = p; dangNap = false;
        if (p.TrangThai != TrangThaiPhong.Trong)
        {
            HienThi();
            Ui.Canh($"Phòng {p.MaPhong} hiện không ở trạng thái Trống nên chưa thể lập hợp đồng mới cho khách này.");
            return true;
        }

        BatDauTao();                                   // nạp danh sách khách, dangTao = true, HienThi()
        if (!dangTao) { HienThi(); return true; }      // BatDauTao đã báo lỗi
        foreach (KhachThue k in cboDaiDien.Items)
            if (k.Id == khachChonId) { cboDaiDien.SelectedItem = k; break; }
        return true;
    }

    void NapDaiDien(IEnumerable<KhachThue> ds)
    {
        cboDaiDien.Items.Clear();
        foreach (var k in ds) cboDaiDien.Items.Add(k);
        cboDaiDien.SelectedIndex = -1;
    }

    /// <summary>Đổ dữ liệu của phòng đang chọn lên form và bật / tắt các nút cho phù hợp.</summary>
    void HienThi()
    {
        if (cboPhong.SelectedItem is not Phong p) { hdCur = null; return; }
        try { hdCur = dangTao ? null : HopDongDAL.GetHieuLuc(p); }
        catch (Exception ex) { Ui.Loi(ex); return; }
        var hd = hdCur;
        bool coHD = hd != null;

        lblTitle.Text = $"Hợp đồng thuê - {p.TenPhong}";

        if (coHD)
        {
            txtMa.Text = hd!.MaHD;
            txtDaiDien.Text = hd.NguoiDaiDien;
            NapDaiDien(Array.Empty<KhachThue>());
            dtpBd.Value = hd.NgayBatDau; dtpKt.Value = hd.NgayKetThuc;
            txtCoc.Text = hd.TienCoc.ToString("N0", VN);
            txtGia.Text = hd.GiaThue.ToString("N0", VN);
            txtToiDa.Text = p.SoNguoiToiDa.ToString();
            txtTrangThai.Text = hd.HetHan ? "Hết hạn" : "Hiệu lực";
        }
        else if (dangTao)
        {
            txtMa.Text = "(tự sinh khi lưu)";
            txtDaiDien.Clear();
            NapDaiDien(khachChon);
            dtpBd.Value = DateTime.Today; dtpKt.Value = DateTime.Today.AddMonths(12);
            txtCoc.Text = p.GiaThue.ToString("N0", VN);          // gợi ý: cọc = 1 tháng tiền phòng
            txtGia.Text = p.GiaThue.ToString("N0", VN);
            txtToiDa.Text = p.SoNguoiToiDa.ToString();
            txtTrangThai.Text = "Đang soạn";
        }
        else
        {
            txtMa.Clear(); txtDaiDien.Clear(); NapDaiDien(Array.Empty<KhachThue>());
            dtpBd.Value = DateTime.Today; dtpKt.Value = DateTime.Today;
            txtCoc.Clear(); txtGia.Clear(); txtToiDa.Text = p.SoNguoiToiDa.ToString();
            txtTrangThai.Text = p.TrangThai == TrangThaiPhong.Trong ? "Chưa có hợp đồng" : p.TrangThaiText;
        }

        // Ô nào sửa được: đang tạo mới thì sửa được người đại diện + ngày; hợp đồng hiệu lực chỉ sửa tiền cọc (ngày kết thúc dùng Gia hạn)
        cboDaiDien.Visible = dangTao; txtDaiDien.Visible = !dangTao;
        dtpBd.Enabled = dangTao; dtpKt.Enabled = dangTao;
        txtCoc.Enabled = coHD || dangTao;

        btnLuu.Visible = coHD || dangTao;
        btnChiTiet.Enabled = coHD; btnGiaHan.Enabled = coHD; btnThanhLy.Enabled = coHD;
        btnThem.Enabled = coHD; btnSua.Enabled = coHD; btnXoa.Enabled = coHD;
        btnTaoMoi.Enabled = !coHD && !dangTao && p.TrangThai == TrangThaiPhong.Trong;
        btnHuyTao.Visible = dangTao;

        grid.DataSource = hd == null ? new List<NguoiO>() : DongHienThi(hd);
        lblNguoiO.Text = coHD
            ? $"Người ở chung ({hd!.SoNguoiDangO}/{p.SoNguoiToiDa} người, gồm cả người đại diện)"
            : dangTao ? "Người ở chung (lưu hợp đồng trước, sau đó mới thêm người ở chung)" : "Người ở chung";
    }

    // ---------- Hợp đồng ----------

    void BatDauTao()
    {
        try
        {
            string? maP = (cboPhong.SelectedItem as Phong)?.MaPhong;
            khachChon = KhachDAL.GetAll(Session.ChuTroId, null).Where(k => k.TrangThai == "HoatDong")
                .OrderBy(k => k.MaPhongDangKy == maP ? 0 : 1).ThenBy(k => k.HoTen).ToList();   // khách đã đăng ký đúng phòng này lên đầu
        }
        catch (Exception ex) { Ui.Loi(ex); return; }
        if (khachChon.Count == 0)
        {
            Ui.Canh("Chưa có khách thuê đang hoạt động. Hãy thêm hoặc duyệt khách ở mục Khách thuê trước.");
            return;
        }
        dangTao = true;
        HienThi();
    }

    void Luu()
    {
        if (cboPhong.SelectedItem is not Phong p) return;
        string coc = new string(txtCoc.Text.Where(char.IsDigit).ToArray());
        if (coc.Length == 0 || coc.Length > 12) { Ui.Canh("Tiền cọc phải là số hợp lệ (không âm)."); return; }
        decimal tienCoc = decimal.Parse(coc, CultureInfo.InvariantCulture);

        if (dangTao)
        {
            if (cboDaiDien.SelectedItem is not KhachThue kh) { Ui.Canh("Hãy chọn người đại diện."); return; }
            var bd = dtpBd.Value.Date; var kt = dtpKt.Value.Date;
            if (HopDong.TinhSoThang(bd, kt) < 6) { Ui.Canh("Thời hạn hợp đồng tối thiểu 6 tháng."); return; }
            if (p.TrangThai != TrangThaiPhong.Trong) { Ui.Canh("Phòng không ở trạng thái Trống."); return; }

            var hd = new HopDong
            {
                PhongId = p.Id,
                Phong = p,
                KhachId = kh.Id,
                NguoiDaiDien = kh.HoTen,
                DaiDienCCCD = kh.SoCCCD,
                DaiDienSDT = kh.SDT,
                NgayBatDau = bd,
                NgayKetThuc = kt,
                TienCoc = tienCoc,
                GiaThue = p.GiaThue
            };
            try { hd.KhoanThu.AddRange(HopDongDAL.BieuGiaMacDinh(Session.ChuTroId)); }
            catch (Exception ex) { Ui.Loi(ex); return; }

            // Chủ trọ nhập chỉ số đầu và xác nhận đơn giá; chưa xác nhận thì chưa tạo hợp đồng
            using (var ct = new FrmChiTietHopDong(hd, ChiTietChe.Tao))
                if (ct.ShowDialog(this) != DialogResult.OK) return;

            try { hd.Id = HopDongDAL.Insert(hd, Session.ChuTroId); }
            catch (Exception ex) { Ui.Loi(ex); return; }

            dangTao = false;
            NapPhong(p.Id); HienThi();
            Ui.Thong($"Đã tạo hợp đồng {hd.MaHD}. Phòng {p.MaPhong} chuyển sang Đang thuê.");
        }
        else if (hdCur != null)
        {
            try { HopDongDAL.UpdateTienCoc(hdCur.Id, tienCoc, Session.ChuTroId); }
            catch (Exception ex) { Ui.Loi(ex); return; }
            HienThi();
            Ui.Thong("Đã lưu hợp đồng.");
        }
    }

    void XemChiTiet()
    {
        if (hdCur is not HopDong hd) return;
        using var f = new FrmChiTietHopDong(hd, ChiTietChe.Xem);
        f.ShowDialog(this);
    }

    /// <summary>Gia hạn: chỉ số điện nước và đơn giá chỉ sửa được khi hợp đồng đã hết hạn (xem FrmChiTietHopDong).</summary>
    void GiaHan()
    {
        if (hdCur is not HopDong hd) return;
        using var f = new FrmChiTietHopDong(hd, ChiTietChe.GiaHan);
        if (f.ShowDialog(this) != DialogResult.OK) return;
        try { HopDongDAL.GiaHan(hd, Session.ChuTroId); }
        catch (Exception ex) { Ui.Loi(ex); HienThi(); return; }
        HienThi();
        Ui.Thong($"Đã gia hạn. Ngày kết thúc mới: {hd.NgayKetThuc:dd/MM/yyyy}.");
    }

    void ThanhLy()
    {
        if (hdCur is not HopDong hd) return;
        if (!Ui.Hoi($"Thanh lý hợp đồng {hd.MaHD}?\nPhòng {hd.Phong.MaPhong} sẽ chuyển sang Trống.")) return;
        try { HopDongDAL.ThanhLy(hd.Id, Session.ChuTroId); }
        catch (Exception ex) { Ui.Loi(ex); return; }
        NapPhong(hd.PhongId); HienThi();
        Ui.Thong($"Đã thanh lý hợp đồng {hd.MaHD}.");
    }

    // ---------- Người ở chung ----------

    /// <summary>Dòng đầu là người đại diện (Id = 0, không sửa/xóa ở đây), tiếp theo là các người ở chung.</summary>
    static List<NguoiO> DongHienThi(HopDong hd)
    {
        var ds = new List<NguoiO>
        {
            new() { Id = 0, HoTen = hd.NguoiDaiDien, QuanHe = "Người đại diện",
                    SoCCCD = hd.DaiDienCCCD, SDT = hd.DaiDienSDT, NgayVaoO = hd.NgayBatDau }
        };
        ds.AddRange(hd.NguoiO);
        return ds;
    }

    NguoiO? ChonNguoi() => grid.CurrentRow?.DataBoundItem as NguoiO;

    static IEnumerable<string> CccdDaCo(HopDong hd, NguoiO? boQua) =>
        hd.NguoiO.Where(n => n != boQua && !string.IsNullOrEmpty(n.SoCCCD)).Select(n => n.SoCCCD!)
            .Concat(string.IsNullOrEmpty(hd.DaiDienCCCD) ? Array.Empty<string>() : new[] { hd.DaiDienCCCD });

    void ThemNguoi()
    {
        if (hdCur is not HopDong hd) return;
        if (hd.SoNguoiDangO >= hd.Phong.SoNguoiToiDa)
        { Ui.Canh($"Phòng chỉ cho tối đa {hd.Phong.SoNguoiToiDa} người (tính cả người đại diện)."); return; }

        using var f = new FrmNguoiO(null, CccdDaCo(hd, null));
        if (f.ShowDialog(this) != DialogResult.OK || f.Ket == null) return;
        f.Ket.HopDongId = hd.Id;
        try { HopDongDAL.ThemNguoi(f.Ket, Session.ChuTroId); }
        catch (Exception ex) { Ui.Loi(ex); }
        HienThi();
    }

    void SuaNguoi()
    {
        if (hdCur is not HopDong hd) return;
        if (ChonNguoi() is not NguoiO n) { Ui.Canh("Hãy chọn một người ở chung trong danh sách."); return; }
        if (n.Id == 0) { Ui.Canh("Thông tin người đại diện được sửa ở mục Khách thuê, không sửa tại đây."); return; }
        using var f = new FrmNguoiO(n, CccdDaCo(hd, n));
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            try { HopDongDAL.SuaNguoi(n, Session.ChuTroId); }
            catch (Exception ex) { Ui.Loi(ex); }
        }
        HienThi();
    }

    void XoaNguoi()
    {
        if (hdCur is not HopDong) return;
        if (ChonNguoi() is not NguoiO n) { Ui.Canh("Hãy chọn một người ở chung trong danh sách."); return; }
        if (n.Id == 0) { Ui.Canh("Không thể xóa người đại diện. Muốn đổi người đại diện hãy thanh lý và ký hợp đồng mới."); return; }
        if (!Ui.Hoi($"Xóa {n.HoTen} khỏi danh sách người ở chung?")) return;
        try { HopDongDAL.XoaNguoi(n, Session.ChuTroId); }
        catch (Exception ex) { Ui.Loi(ex); }
        HienThi();
    }
}