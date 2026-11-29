using QuanLyPhongTro.Models;
using QuanLyPhongTro.Services;

namespace QuanLyPhongTro.Forms;

public class FrmLogin : Form
{
    readonly TextBox txtUser = new() { Width = 360, Font = new Font("Segoe UI", 12) };
    readonly TextBox txtPass = new() { Width = 360, Font = new Font("Segoe UI", 12), UseSystemPasswordChar = true };
    readonly RadioButton rdoChu = new() { Text = "Chủ trọ", Checked = true, AutoSize = true };
    readonly RadioButton rdoKhach = new() { Text = "Người thuê", AutoSize = true };

    public FrmLogin()
    {
        Text = "Đăng nhập hệ thống - Quản Lý Phòng Trọ";
        Font = Theme.Co;
        BackColor = Theme.Nen;
        ClientSize = new Size(520, 400);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;

        const int X = 80;   // lề trái của các ô nhập (520 - 360) / 2

        // Tiêu đề xanh, căn giữa
        var title = new Label
        {
            Text = "QUẢN LÝ PHÒNG TRỌ",
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(0, 30),
            Size = new Size(ClientSize.Width, 56),
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            ForeColor = Theme.Chinh
        };

        // Nhãn nằm TRÊN ô nhập (không bị cắt chữ như bản cũ)
        var lblUser = new Label { Text = "Tên đăng nhập", AutoSize = true, Location = new Point(X, 104) };
        txtUser.Location = new Point(X, 130);
        var lblPass = new Label { Text = "Mật khẩu", AutoSize = true, Location = new Point(X, 180) };
        txtPass.Location = new Point(X, 206);

        // Vai trò nằm cùng một hàng
        var lblRole = new Label { Text = "Vai trò:", AutoSize = true, Location = new Point(X, 262) };
        rdoChu.Location = new Point(X + 70, 260);
        rdoKhach.Location = new Point(X + 175, 260);

        // Hai nút cùng cỡ, căn giữa
        var btnLogin = new Button { Text = "Đăng nhập", Size = new Size(150, 46), Location = new Point(102, 318) };
        var btnDangKy = new Button { Text = "Đăng ký", Size = new Size(150, 46), Location = new Point(267, 318) };
        Theme.NutChinh(btnLogin); Theme.NutPhu(btnDangKy);

        btnLogin.Click += (_, _) => DoLogin();
        btnDangKy.Click += (_, _) =>
        {
            using Form f = rdoChu.Checked ? new FrmDangKyChuTro() : (Form)new FrmDangKyKhach();
            f.ShowDialog(this);
        };

        Controls.AddRange(new Control[] {
            title, lblUser, txtUser, lblPass, txtPass, lblRole, rdoChu, rdoKhach, btnLogin, btnDangKy });
        AcceptButton = btnLogin;
    }

    void DoLogin()
    {
        string u = txtUser.Text.Trim(), p = txtPass.Text;
        if (u.Length == 0 || p.Length == 0) { Ui.Canh("Vui lòng nhập tên đăng nhập và mật khẩu."); return; }
        try
        {
            string role = rdoChu.Checked ? VaiTro.ChuTro : VaiTro.Khach;
            if (AuthService.DangNhap(u, p, role, out string loi)) DialogResult = DialogResult.OK;
            else { Ui.Canh(loi); txtPass.Clear(); txtPass.Focus(); }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Không kết nối được cơ sở dữ liệu.\nKiểm tra chuỗi kết nối trong DAL/Db.cs và đã chạy các file SQL chưa.\n\n" + ex.Message,
                "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}