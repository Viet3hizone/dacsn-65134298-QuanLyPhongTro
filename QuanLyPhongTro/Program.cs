using QuanLyPhongTro.Forms;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        while (true)
        {
            Session.Clear();
            using (var login = new FrmLogin())
            {
                // Đóng cửa sổ Đăng nhập = thoát; đăng nhập thành công = vào khung chính
                if (login.ShowDialog() != DialogResult.OK || Session.TaiKhoan == null) break;
            }
            using var main = new FrmMain();
            main.ShowDialog();
            if (!main.DangXuat) break;   // Đăng xuất -> quay lại màn hình Đăng nhập
        }
    }
}