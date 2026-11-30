using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;
using QuanLyPhongTro.Services;

namespace QuanLyPhongTro.Forms;

/// <summary>Chủ trọ quản lý khách thuê: thêm / sửa / xóa / tìm kiếm / duyệt tài khoản người thuê tự đăng ký.</summary>
public class FrmKhachThue : Form
{
    const string MatKhauMacDinh = "123456";

    readonly DataGridView grid = Ui.NewGrid();
    readonly TextBox txtTim = new() { Width = 260, Font = new Font("Segoe UI", 11), Margin = new Padding(0, 6, 8, 0) };
    readonly TextBox txtHoTen = new(), txtSdt = new(), txtCccd = new(), txtQue = new(), txtUser = new(), txtPass = new();
    readonly DateTimePicker dtpNgay = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy",
        ShowCheckBox = true,
        MaxDate = DateTime.Today
    };
    readonly ComboBox cboPhong = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    public FrmKhachThue()
    {
        Text = "Khách thuê";
        Font = Theme.Co;
        BackColor = Theme.Nen;

        var title = new Label
        {
            Text = "Khách thuê",
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Theme.Chinh
        };

        // Bảng
        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 46;
        Ui.Col(grid, "HoTen", "Họ tên", 20);
        Ui.Col(grid, "SoCCCD", "CCCD", 14);
        Ui.Col(grid, "SDT", "Số điện thoại", 12);
        Ui.Col(grid, "NgaySinh", "Ngày sinh", 10, "dd/MM/yyyy");
        Ui.Col(grid, "QueQuan", "Quê quán", 14);
        Ui.Col(grid, "MaPhongDangKy", "Phòng", 8);
        Ui.Col(grid, "TenDangNhap", "Tài khoản", 12);
        Ui.Col(grid, "TrangThaiText", "Trạng thái", 12);

        // Thẻ nhập liệu: nhãn nằm trên ô nhập, 4 cột x 2 hàng (Dock=Top nên add từ dưới lên)
        var card = Cards.The(Padding.Empty);
        card.Dock = DockStyle.Top; card.Height = 224;
        card.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            Height = 44,
            ForeColor = Theme.ChuPhu,
            Padding = new Padding(0, 6, 0, 0),
            Text = "Tên đăng nhập / mật khẩu chỉ dùng khi bấm Thêm (để trống = SĐT / 123456). Bấm Làm mới để nhập khách mới.\n" +
                   "Khách tự đăng ký sẽ ở trạng thái \"Chờ xác nhận\" - chọn dòng đó và bấm Duyệt để kích hoạt."
        });
        card.Controls.Add(Cards.Luoi(4,
            Cards.Truong("Quê quán", txtQue), Cards.Truong("Phòng", cboPhong),
            Cards.Truong("Tên đăng nhập", txtUser), Cards.Truong("Mật khẩu", txtPass)));
        card.Controls.Add(Cards.Luoi(4,
            Cards.Truong("Họ và tên", txtHoTen), Cards.Truong("Ngày sinh", dtpNgay),
            Cards.Truong("Số điện thoại", txtSdt), Cards.Truong("CCCD", txtCccd)));

        // Thanh công cụ: nút bên trái, tìm kiếm bên phải
        var btnThem = Cards.NutCongCu("Thêm"); var btnSua = Cards.NutCongCu("Sửa"); var btnXoa = Cards.NutCongCu("Xóa");
        var btnDuyet = Cards.NutCongCu("Duyệt"); var btnMoi = Cards.NutCongCu("Làm mới", 100);
        var lblTim = new Label { Text = "Tìm (tên / CCCD / SĐT / phòng):", AutoSize = true, Margin = new Padding(0, 10, 8, 0) };
        var btnTim = Cards.NutCongCu("Tìm", 70); btnTim.Margin = Padding.Empty;
        var toolbar = Cards.ThanhCongCu(
            new Control[] { btnThem, btnSua, btnXoa, btnDuyet, btnMoi },
            new Control[] { lblTim, txtTim, btnTim });
        toolbar.Padding = new Padding(0, 8, 0, 4);
        toolbar.Height = 60;

        // Thân trang có lề 30px: bảng (Fill) add trước, rồi thanh công cụ, khoảng cách, thẻ nhập liệu
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 20) };
        body.Controls.Add(grid);
        body.Controls.Add(toolbar);
        body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        body.Controls.Add(card);

        Controls.Add(body); Controls.Add(title);

        Load += (_, _) => { LoadPhong(); LoadData(); };
        grid.SelectionChanged += (_, _) => ShowSelected();
        btnTim.Click += (_, _) => LoadData();
        txtTim.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { LoadData(); e.SuppressKeyPress = true; } };
        btnMoi.Click += (_, _) => { txtTim.Clear(); LoadPhong(); LoadData(); ClearInputs(); };
        btnThem.Click += (_, _) => Them();
        btnSua.Click += (_, _) => Sua();
        btnXoa.Click += (_, _) => Xoa();
        btnDuyet.Click += (_, _) => Duyet();
    }

    KhachThue? Current() => grid.CurrentRow?.DataBoundItem as KhachThue;

    void LoadPhong()
    {
        try { cboPhong.DataSource = PhongDAL.GetForChon(Session.ChuTroId); }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void SelectPhong(string? ma)
    {
        foreach (Phong p in cboPhong.Items)
            if (p.Id != 0 && p.MaPhong == ma) { cboPhong.SelectedItem = p; return; }
        if (cboPhong.Items.Count > 0) cboPhong.SelectedIndex = 0;
    }

    void LoadData()
    {
        try { grid.DataSource = KhachDAL.GetAll(Session.ChuTroId, txtTim.Text); grid.CurrentCell = null; }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void ShowSelected()
    {
        if (Current() is not KhachThue k) { ClearInputs(); return; }
        txtHoTen.Text = k.HoTen; txtCccd.Text = k.SoCCCD; txtSdt.Text = k.SDT; txtQue.Text = k.QueQuan ?? "";
        if (k.NgaySinh.HasValue) { dtpNgay.Value = k.NgaySinh.Value; dtpNgay.Checked = true; } else dtpNgay.Checked = false;
        SelectPhong(k.MaPhongDangKy);
    }

    void ClearInputs()
    {
        txtHoTen.Clear(); txtCccd.Clear(); txtSdt.Clear(); txtQue.Clear(); txtUser.Clear(); txtPass.Clear();
        dtpNgay.Checked = false;
        if (cboPhong.Items.Count > 0) cboPhong.SelectedIndex = 0;
    }

    bool TryRead(out KhachThue k, int id = 0)
    {
        k = new KhachThue { Id = id };
        string ten = txtHoTen.Text.Trim(), cccd = txtCccd.Text.Trim(), sdt = txtSdt.Text.Trim();
        if (ten.Length == 0) { Ui.Canh("Họ tên không được để trống."); return false; }
        if (!Validator.Cccd(cccd)) { Ui.Canh("CCCD phải gồm đúng 12 chữ số."); return false; }
        if (!Validator.Sdt(sdt)) { Ui.Canh("Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0."); return false; }
        k.HoTen = ten; k.SoCCCD = cccd; k.SDT = sdt;
        k.QueQuan = string.IsNullOrWhiteSpace(txtQue.Text) ? null : txtQue.Text.Trim();
        k.NgaySinh = dtpNgay.Checked ? dtpNgay.Value.Date : null;
        k.MaPhongDangKy = cboPhong.SelectedItem is Phong p && p.Id != 0 ? p.MaPhong : null;
        return true;
    }

    void Them()
    {
        if (!TryRead(out var k)) return;
        string user = txtUser.Text.Trim(); if (user.Length == 0) user = k.SDT;
        string pass = txtPass.Text; if (pass.Length == 0) pass = MatKhauMacDinh;
        if (!Validator.Username(user)) { Ui.Canh("Tên đăng nhập 4-50 ký tự, chỉ gồm chữ, số, dấu _ hoặc dấu chấm."); return; }
        if (pass.Length < 6) { Ui.Canh("Mật khẩu phải có ít nhất 6 ký tự."); return; }
        k.ChuTroId = Session.ChuTroId; k.TrangThai = "HoatDong";
        try
        {
            string salt = PasswordHasher.NewSalt();
            KhachDAL.Insert(k, user, PasswordHasher.Hash(pass, salt), salt);
            Ui.Thong($"Đã thêm khách thuê.\nTài khoản: {user}\nMật khẩu: {pass}");
            LoadData(); ClearInputs();
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Sua()
    {
        if (Current() is not KhachThue cur) { Ui.Canh("Hãy chọn một khách thuê trong danh sách."); return; }
        if (!TryRead(out var k, cur.Id)) return;
        try { KhachDAL.Update(k, Session.ChuTroId); LoadData(); }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Xoa()
    {
        if (Current() is not KhachThue cur) { Ui.Canh("Hãy chọn một khách thuê trong danh sách."); return; }
        if (!Ui.Hoi($"Xóa khách thuê {cur.HoTen}? Tài khoản đăng nhập của khách cũng bị xóa.")) return;
        try { KhachDAL.Delete(cur.Id, Session.ChuTroId); LoadData(); ClearInputs(); }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Duyet()
    {
        if (Current() is not KhachThue cur) { Ui.Canh("Hãy chọn một khách thuê trong danh sách."); return; }
        if (cur.TrangThai != "ChoDuyet") { Ui.Thong("Tài khoản này đã được kích hoạt."); return; }
        try { KhachDAL.Duyet(cur.Id, Session.ChuTroId); LoadData(); }
        catch (Exception ex) { Ui.Loi(ex); return; }
        SauKhiDuyet(cur);
    }

    /// <summary>
    /// Duyệt xong tài khoản thì phòng chưa biết gì (phòng chỉ có người thuê khi có hợp đồng).
    /// Nên hỏi luôn: lập hợp đồng cho phòng khách đã đăng ký, mở sẵn màn Hợp đồng thuê với phòng và người đại diện đã chọn.
    /// </summary>
    void SauKhiDuyet(KhachThue k)
    {
        if (string.IsNullOrEmpty(k.MaPhongDangKy))
        {
            Ui.Thong($"Đã kích hoạt tài khoản của {k.HoTen}.\nKhách chưa có phòng đăng ký, hãy chọn phòng cho khách rồi lập hợp đồng ở mục Hợp đồng thuê.");
            return;
        }
        if (!Ui.Hoi($"Đã kích hoạt tài khoản của {k.HoTen}.\n\nLập hợp đồng thuê phòng {k.MaPhongDangKy} cho khách này ngay bây giờ?\n" +
                    "(Chọn Không thì phòng vẫn hiện khách này ở cột \"Yêu cầu thuê\" cho đến khi có hợp đồng.)")) return;

        // Chuyển sang mục Hợp đồng thuê sẽ đóng form này, nên để form chính làm sau khi hàm này kết thúc
        var main = FrmMain.Hien;
        if (main == null) return;
        string ma = k.MaPhongDangKy; int id = k.Id;
        main.BeginInvoke(new Action(() => main.MoHopDong(ma, id)));
    }
}