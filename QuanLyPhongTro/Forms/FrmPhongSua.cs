using System.Globalization;
using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;
using QuanLyPhongTro.Services;

namespace QuanLyPhongTro.Forms;

/// <summary>Thêm / sửa phòng (theo mockup). Truyền null để thêm mới, truyền Phong để sửa.</summary>
public class FrmPhongSua : Form
{
    static readonly CultureInfo VN = new("vi-VN");

    readonly TextBox txtMa = new(), txtTen = new(), txtGia = new(), txtDienTich = new(), txtTienNghi = new();
    readonly ComboBox cboTrangThai = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly NumericUpDown nudNguoi = new() { Minimum = 1, Maximum = 20, Value = 2 };
    readonly int id;

    public FrmPhongSua(Phong? p)
    {
        id = p?.Id ?? 0;
        Text = "Thêm / sửa phòng";
        Font = Theme.Co;
        BackColor = Theme.Nen;
        ClientSize = new Size(1100, 690);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;

        cboTrangThai.Items.AddRange(TrangThaiPhong.Texts);
        cboTrangThai.SelectedIndex = 0;
        if (p != null) NapPhong(p);

        var title = new Label
        {
            Text = "Thêm / sửa phòng", Dock = DockStyle.Top, Height = 64, Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Theme.Chinh
        };

        // Thẻ trái: Thông tin phòng (Dock=Top nên add từ dưới lên)
        var left = Cards.The(new Padding(0, 0, 10, 0));
        left.Controls.Add(Cards.Truong("Tiện nghi", txtTienNghi));
        left.Controls.Add(Cards.Luoi(2, Cards.Truong("Trạng thái", cboTrangThai), Cards.Truong("Số người tối đa", nudNguoi)));
        left.Controls.Add(Cards.Luoi(2, Cards.Truong("Giá thuê (VNĐ)", txtGia), Cards.Truong("Diện tích (m²)", txtDienTich)));
        left.Controls.Add(Cards.Luoi(2, Cards.Truong("Mã phòng", txtMa), Cards.Truong("Tên phòng", txtTen)));
        left.Controls.Add(Cards.TieuDe("Thông tin phòng"));

        // Thẻ phải: Ảnh phòng (giao diện sẵn, chức năng tải ảnh làm sau)
        var right = Cards.TheAnh("Ảnh phòng",
            "Định dạng JPG, PNG, tối đa 5 ảnh, mỗi ảnh dưới 2 MB. Mỗi phòng có bộ ảnh riêng. (Chức năng tải ảnh sẽ bổ sung sau.)",
            new Padding(10, 0, 0, 0));

        var btnLuu = new Button { Text = "Lưu", Size = new Size(90, 40) };
        var btnHuy = new Button { Text = "Hủy", Size = new Size(90, 40), DialogResult = DialogResult.Cancel };
        Theme.NutChinh(btnLuu); Theme.NutPhu(btnHuy);
        var btns = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 14, 0, 0) };
        btns.Controls.AddRange(new Control[] { btnLuu, btnHuy });

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(30, 0, 30, 20), AutoScroll = true
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 530));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.Controls.Add(left, 0, 0);
        root.Controls.Add(right, 1, 0);
        root.Controls.Add(btns, 0, 1);
        root.SetColumnSpan(btns, 2);

        Controls.Add(root); Controls.Add(title);
        AcceptButton = btnLuu; CancelButton = btnHuy;
        btnLuu.Click += (_, _) => Luu();
    }

    void NapPhong(Phong p)
    {
        txtMa.Text = p.MaPhong; txtTen.Text = p.TenPhong;
        txtGia.Text = p.GiaThue.ToString("N0", VN);
        txtDienTich.Text = p.DienTich?.ToString("0.##", CultureInfo.InvariantCulture) ?? "";
        cboTrangThai.SelectedItem = p.TrangThaiText;
        nudNguoi.Value = Math.Clamp(p.SoNguoiToiDa, 1, 20);
        txtTienNghi.Text = p.TienNghi ?? "";
    }

    bool TryRead(out Phong p)
    {
        p = new Phong { Id = id, NhaTroId = Session.NhaTroId, ChuTroId = Session.ChuTroId };
        string ma = txtMa.Text.Trim(), ten = txtTen.Text.Trim();
        if (Session.NhaTroId == 0) { Ui.Canh("Hãy nhập thông tin nhà trọ trước khi thêm phòng."); return false; }
        if (!Validator.MaPhong(ma)) { Ui.Canh("Mã phòng chỉ gồm chữ không dấu và số, tối đa 10 ký tự (ví dụ P101)."); return false; }
        if (ten.Length == 0 || ten.Length > 50) { Ui.Canh("Tên phòng không được để trống (tối đa 50 ký tự)."); return false; }

        string digits = new string(txtGia.Text.Where(char.IsDigit).ToArray());
        if (digits.Length == 0 || digits.Length > 12) { Ui.Canh("Giá thuê phải là số hợp lệ (không âm)."); return false; }

        decimal? dt = null;
        if (txtDienTich.Text.Trim().Length > 0)
        {
            if (!decimal.TryParse(txtDienTich.Text.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var d)
                || d < 0 || d > 9999)
            { Ui.Canh("Diện tích phải là số không âm."); return false; }
            dt = d;
        }
        p.MaPhong = ma; p.TenPhong = ten; p.DienTich = dt;
        p.GiaThue = decimal.Parse(digits, CultureInfo.InvariantCulture);
        p.TrangThai = TrangThaiPhong.FromText(cboTrangThai.Text);
        p.SoNguoiToiDa = (int)nudNguoi.Value;
        p.TienNghi = string.IsNullOrWhiteSpace(txtTienNghi.Text) ? null : txtTienNghi.Text.Trim();
        return true;
    }

    // Phòng đang có hợp đồng hiệu lực thì không được chuyển sang Trống / Bảo trì
    bool CheckTrangThai(int phongId, string tt)
    {
        if (tt != TrangThaiPhong.DangThue && PhongDAL.CountHopDongHieuLuc(phongId) > 0)
        {
            Ui.Canh("Phòng đang có hợp đồng hiệu lực, không thể chuyển sang Trống/Bảo trì. Hãy thanh lý hợp đồng trước.");
            return false;
        }
        return true;
    }

    void Luu()
    {
        if (!TryRead(out var p)) return;
        if (id != 0 && !CheckTrangThai(id, p.TrangThai)) return;
        try
        {
            if (id == 0) PhongDAL.Insert(p); else PhongDAL.Update(p);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}
