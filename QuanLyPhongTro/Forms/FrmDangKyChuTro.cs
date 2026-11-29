using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Services;

namespace QuanLyPhongTro.Forms;

public class FrmDangKyChuTro : Form
{
    readonly TextBox txtHoTen = new(), txtSdt = new(), txtTenNha = new(), txtDiaChi = new();
    readonly TextBox txtNganHang = new() { PlaceholderText = "Ngân hàng" };
    readonly TextBox txtSoTK = new() { PlaceholderText = "Số tài khoản" };
    readonly TextBox txtChuTK = new() { PlaceholderText = "Tên chủ tài khoản" };
    readonly TextBox txtUser = new();
    readonly TextBox txtPass = new() { UseSystemPasswordChar = true };
    readonly TextBox txtPass2 = new() { UseSystemPasswordChar = true };
    readonly ComboBox cboTinh = new() { DropDownStyle = ComboBoxStyle.DropDown };
    readonly ComboBox cboHuyen = new() { DropDownStyle = ComboBoxStyle.DropDown };

    static readonly Font FontNhap = new("Segoe UI", 11);

    public FrmDangKyChuTro()
    {
        Text = "Đăng ký tài khoản chủ trọ";
        Font = Theme.Co;
        BackColor = Theme.Nen;
        ClientSize = new Size(680, 690);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;

        const int L = 40;        // lề trái
        const int W = 600;       // bề rộng ô full
        const int N = 290;       // bề rộng ô nửa
        const int R = 350;       // x của cột phải
        const int Pitch = 64;    // khoảng cách giữa các hàng
        int y = 76;

        var title = new Label
        {
            Text = "ĐĂNG KÝ CHỦ TRỌ",
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, 14),
            Size = new Size(ClientSize.Width, 50),
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            ForeColor = Theme.Chinh
        };
        Controls.Add(title);

        // Hàng 1: Họ tên (full)
        Dat("Họ và tên chủ trọ", txtHoTen, L, y, W); y += Pitch;
        // Hàng 2: SĐT | (CCCD: DB chưa có cột này nên để trống, xem ghi chú khi gửi)
        Dat("Số điện thoại", txtSdt, L, y, N); y += Pitch;
        // Hàng 3: Tên nhà trọ (full)
        Dat("Tên nhà trọ", txtTenNha, L, y, W); y += Pitch;
        // Hàng 4: Tỉnh | Huyện
        Dat("Tỉnh / Thành phố", cboTinh, L, y, N);
        Dat("Quận / Huyện", cboHuyen, R, y, N); y += Pitch;
        // Hàng 5: Địa chỉ (full)
        Dat("Địa chỉ (số nhà, đường)", txtDiaChi, L, y, W); y += Pitch;
        // Hàng 6: Tài khoản ngân hàng, 3 ô trên 1 hàng (vẫn lưu đủ ngân hàng / số TK / chủ TK để tạo QR)
        Controls.Add(new Label { Text = "Tài khoản ngân hàng (để tạo QR thu tiền)", AutoSize = true, Location = new Point(L, y) });
        foreach (var (tb, x) in new[] { (txtNganHang, L), (txtSoTK, L + 203), (txtChuTK, L + 406) })
        {
            tb.Font = FontNhap; tb.Width = 194; tb.Location = new Point(x, y + 22);
            Controls.Add(tb);
        }
        y += Pitch;
        // Hàng 7: Tên đăng nhập (full)
        Dat("Tên đăng nhập", txtUser, L, y, W); y += Pitch;
        // Hàng 8: Mật khẩu | Nhập lại mật khẩu
        Dat("Mật khẩu", txtPass, L, y, N);
        Dat("Nhập lại mật khẩu", txtPass2, R, y, N); y += Pitch;

        var note = new Label
        {
            Text = "Thông tin tỉnh, huyện sẽ dùng để hiển thị nhà trọ trong màn hình tìm phòng.",
            AutoSize = false,
            Location = new Point(L, y - 4),
            Size = new Size(W, 24),
            ForeColor = Theme.ChuPhu
        };
        var btnDK = new Button { Text = "Đăng ký", Size = new Size(180, 46), Location = new Point(152, y + 28) };
        var btnQL = new Button { Text = "Quay lại", Size = new Size(180, 46), Location = new Point(347, y + 28), DialogResult = DialogResult.Cancel };
        Theme.NutChinh(btnDK); Theme.NutPhu(btnQL);
        btnDK.Click += (_, _) => DangKy();

        Controls.Add(note); Controls.Add(btnDK); Controls.Add(btnQL);
        CancelButton = btnQL;

        Load += (_, _) =>
        {
            try
            {
                cboTinh.Items.AddRange(NhaTroDAL.GetTinh().ToArray());
                cboHuyen.Items.AddRange(NhaTroDAL.GetHuyen(null).ToArray());
            }
            catch { /* bỏ qua: vẫn nhập tay được */ }
        };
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
        string ten = txtHoTen.Text.Trim(), sdt = txtSdt.Text.Trim(), nha = txtTenNha.Text.Trim();
        string tinh = cboTinh.Text.Trim(), huyen = cboHuyen.Text.Trim(), dc = txtDiaChi.Text.Trim();
        string user = txtUser.Text.Trim(), pass = txtPass.Text;

        if (ten.Length == 0 || nha.Length == 0 || tinh.Length == 0 || huyen.Length == 0 || dc.Length == 0)
        { Ui.Canh("Vui lòng nhập đủ họ tên, tên nhà trọ, tỉnh, huyện và địa chỉ."); return; }
        if (!Validator.Sdt(sdt)) { Ui.Canh("Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0."); return; }
        if (!Validator.Username(user)) { Ui.Canh("Tên đăng nhập 4-50 ký tự, chỉ gồm chữ, số, dấu _ hoặc dấu chấm."); return; }
        if (pass.Length < 6) { Ui.Canh("Mật khẩu phải có ít nhất 6 ký tự."); return; }
        if (pass != txtPass2.Text) { Ui.Canh("Mật khẩu nhập lại không khớp."); return; }

        try
        {
            string salt = PasswordHasher.NewSalt();
            AuthDAL.DangKyChuTro(ten, sdt, nha, tinh, huyen, dc,
                Nz(txtNganHang.Text), Nz(txtSoTK.Text), Nz(txtChuTK.Text), user, PasswordHasher.Hash(pass, salt), salt);
            Ui.Thong("Đăng ký thành công! Bạn có thể đăng nhập bằng vai trò Chủ trọ.");
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    static string? Nz(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}