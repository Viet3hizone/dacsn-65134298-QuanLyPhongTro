using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;
using QuanLyPhongTro.Services;

namespace QuanLyPhongTro.Forms;

public class FrmDangKyKhach : Form
{
    readonly TextBox txtHoTen = new(), txtSdt = new(), txtCccd = new(), txtQue = new(), txtMaPhong = new(), txtUser = new();
    readonly TextBox txtPass = new() { UseSystemPasswordChar = true };
    readonly TextBox txtPass2 = new() { UseSystemPasswordChar = true };
    // Custom dd/MM/yyyy để luôn hiện đúng kiểu Việt Nam, không phụ thuộc cài đặt vùng của Windows
    readonly DateTimePicker dtpNgaySinh = new()
    {
        Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", MaxDate = DateTime.Today
    };

    static readonly Font FontNhap = new("Segoe UI", 11);

    public FrmDangKyKhach()
    {
        Text = "Đăng ký tài khoản người thuê";
        Font = Theme.Co;
        BackColor = Theme.Nen;
        ClientSize = new Size(680, 650);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        dtpNgaySinh.Value = DateTime.Today.AddYears(-20);
        txtMaPhong.PlaceholderText = "Ví dụ: CT0001+P101";   // mã chủ trọ + mã phòng

        const int L = 40;        // lề trái
        const int W = 600;       // bề rộng ô full
        const int N = 290;       // bề rộng ô nửa
        const int R = 350;       // x của cột phải
        const int Pitch = 64;    // khoảng cách giữa các hàng
        int y = 76;

        var title = new Label
        {
            Text = "ĐĂNG KÝ NGƯỜI THUÊ", AutoSize = false, TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, 14), Size = new Size(ClientSize.Width, 50),
            Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = Theme.Chinh
        };
        Controls.Add(title);

        Dat("Họ và tên", txtHoTen, L, y, W); y += Pitch;
        Dat("Ngày sinh", dtpNgaySinh, L, y, N);
        Dat("Số điện thoại", txtSdt, R, y, N); y += Pitch;
        Dat("CCCD", txtCccd, L, y, W); y += Pitch;
        Dat("Quê quán", txtQue, L, y, W); y += Pitch;
        Dat("Mã đăng ký (do chủ trọ cung cấp)", txtMaPhong, L, y, W); y += Pitch;
        Dat("Tên đăng nhập", txtUser, L, y, W); y += Pitch;
        Dat("Mật khẩu", txtPass, L, y, N);
        Dat("Nhập lại mật khẩu", txtPass2, R, y, N); y += Pitch;

        var note = new Label
        {
            Text = "Mã đăng ký gồm mã chủ trọ + mã phòng, ví dụ CT0001+P101 (chủ trọ cung cấp cho bạn).\n" +
                   "Tài khoản được kích hoạt sau khi chủ trọ xác nhận và gắn vào hợp đồng thuê phòng.",
            AutoSize = false, Location = new Point(L, y - 4), Size = new Size(W, 44), ForeColor = Theme.ChuPhu
        };
        var btnDK = new Button { Text = "Đăng ký", Size = new Size(180, 46), Location = new Point(152, y + 48) };
        var btnQL = new Button { Text = "Quay lại", Size = new Size(180, 46), Location = new Point(347, y + 48), DialogResult = DialogResult.Cancel };
        Theme.NutChinh(btnDK); Theme.NutPhu(btnQL);
        btnDK.Click += (_, _) => DangKy();

        Controls.Add(note); Controls.Add(btnDK); Controls.Add(btnQL);
        CancelButton = btnQL;
    }

    /// <summary>Đặt nhãn phía trên, ô nhập ngay dưới nhãn.</summary>
    void Dat(string nhan, Control c, int x, int y, int w)
    {
        Controls.Add(new Label { Text = nhan, AutoSize = true, Location = new Point(x, y) });
        c.Font = FontNhap; c.Width = w; c.Location = new Point(x, y + 22);
        Controls.Add(c);
    }

    void DangKy()
    {
        string ten = txtHoTen.Text.Trim(), sdt = txtSdt.Text.Trim(), cccd = txtCccd.Text.Trim();
        string ma = txtMaPhong.Text.Trim(), user = txtUser.Text.Trim(), pass = txtPass.Text;

        if (ten.Length == 0) { Ui.Canh("Vui lòng nhập họ tên."); return; }
        if (!Validator.Sdt(sdt)) { Ui.Canh("Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0."); return; }
        if (!Validator.Cccd(cccd)) { Ui.Canh("CCCD phải gồm đúng 12 chữ số."); return; }
        if (ma.Length == 0) { Ui.Canh("Vui lòng nhập mã đăng ký do chủ trọ cung cấp."); return; }
        if (!ma.Contains('+')) { Ui.Canh("Mã đăng ký gồm mã chủ trọ và mã phòng, nối bằng dấu +, ví dụ CT0001+P101."); return; }
        if (!Validator.Username(user)) { Ui.Canh("Tên đăng nhập 4-50 ký tự, chỉ gồm chữ, số, dấu _ hoặc dấu chấm."); return; }
        if (pass.Length < 6) { Ui.Canh("Mật khẩu phải có ít nhất 6 ký tự."); return; }
        if (pass != txtPass2.Text) { Ui.Canh("Mật khẩu nhập lại không khớp."); return; }

        try
        {
            var k = new KhachThue
            {
                HoTen = ten,
                SDT = sdt,
                SoCCCD = cccd,
                NgaySinh = dtpNgaySinh.Value.Date,
                QueQuan = string.IsNullOrWhiteSpace(txtQue.Text) ? null : txtQue.Text.Trim()
            };
            string salt = PasswordHasher.NewSalt();
            string? loi = AuthDAL.DangKyKhach(k, ma, user, PasswordHasher.Hash(pass, salt), salt);
            if (loi != null) { Ui.Canh(loi); return; }
            Ui.Thong("Đăng ký thành công! Tài khoản sẽ được kích hoạt sau khi chủ trọ xác nhận.");
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}