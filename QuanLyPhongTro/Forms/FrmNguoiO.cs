using System.ComponentModel;
using QuanLyPhongTro.Models;
using QuanLyPhongTro.Services;

namespace QuanLyPhongTro.Forms;

/// <summary>Thêm / sửa người ở chung. Truyền null để thêm, truyền NguoiO để sửa (sửa trực tiếp khi bấm Lưu).</summary>
public class FrmNguoiO : Form
{
    readonly TextBox txtTen = new(), txtCccd = new(), txtSdt = new();
    readonly ComboBox cboQuanHe = new() { DropDownStyle = ComboBoxStyle.DropDown };
    readonly DateTimePicker dtpVao = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" };
    readonly NguoiO? goc;
    readonly List<string> cccdKhac;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public NguoiO? Ket { get; private set; }

    public FrmNguoiO(NguoiO? n, IEnumerable<string> cccdKhac)
    {
        goc = n;
        this.cccdKhac = cccdKhac.ToList();
        Text = n == null ? "Thêm người ở chung" : "Sửa người ở chung";
        Font = Theme.Co;
        BackColor = Theme.Nen;
        ClientSize = new Size(660, 480);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;

        cboQuanHe.Items.AddRange(new object[] { "Vợ", "Chồng", "Con", "Bố", "Mẹ", "Anh/Chị/Em", "Bạn bè", "Khác" });
        if (n != null)
        {
            txtTen.Text = n.HoTen; cboQuanHe.Text = n.QuanHe; txtCccd.Text = n.SoCCCD ?? ""; txtSdt.Text = n.SDT ?? "";
            dtpVao.Value = n.NgayVaoO;
        }

        var title = new Label
        {
            Text = Text,
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Theme.Chinh
        };

        // Thẻ nhập liệu (Dock=Top nên add từ dưới lên)
        var card = Cards.The(Padding.Empty);
        card.Dock = DockStyle.Top; card.Height = 332;
        card.Controls.Add(new Label
        {
            Text = "CCCD và số điện thoại có thể để trống (ví dụ trẻ em chưa có CCCD).",
            Dock = DockStyle.Top,
            Height = 44,
            ForeColor = Theme.ChuPhu,
            Padding = new Padding(0, 6, 0, 0)
        });
        card.Controls.Add(Cards.Luoi(2, Cards.Truong("CCCD", txtCccd), Cards.Truong("Số điện thoại", txtSdt)));
        card.Controls.Add(Cards.Luoi(2, Cards.Truong("Quan hệ với người đại diện", cboQuanHe), Cards.Truong("Ngày vào ở", dtpVao)));
        card.Controls.Add(Cards.Truong("Họ và tên", txtTen));
        card.Controls.Add(Cards.TieuDe("Thông tin người ở chung"));

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 0) };
        body.Controls.Add(card);

        var btnLuu = new Button { Text = "Lưu", Size = new Size(90, 40) };
        var btnHuy = new Button { Text = "Hủy", Size = new Size(90, 40), DialogResult = DialogResult.Cancel };
        Theme.NutChinh(btnLuu); Theme.NutPhu(btnHuy);
        var btns = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 70, Padding = new Padding(30, 14, 0, 0) };
        btns.Controls.AddRange(new Control[] { btnLuu, btnHuy });

        Controls.Add(body); Controls.Add(btns); Controls.Add(title);
        AcceptButton = btnLuu; CancelButton = btnHuy;
        btnLuu.Click += (_, _) => Luu();
    }

    void Luu()
    {
        string ten = txtTen.Text.Trim(), qh = cboQuanHe.Text.Trim(), cccd = txtCccd.Text.Trim(), sdt = txtSdt.Text.Trim();
        if (ten.Length == 0) { Ui.Canh("Vui lòng nhập họ tên."); return; }
        if (qh.Length == 0) { Ui.Canh("Vui lòng nhập quan hệ với người đại diện."); return; }
        if (cccd.Length > 0 && !Validator.Cccd(cccd)) { Ui.Canh("CCCD phải gồm đúng 12 chữ số (hoặc để trống)."); return; }
        if (cccd.Length > 0 && cccdKhac.Contains(cccd)) { Ui.Canh("CCCD này đã có trong hợp đồng."); return; }
        if (sdt.Length > 0 && !Validator.Sdt(sdt)) { Ui.Canh("Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0 (hoặc để trống)."); return; }

        var n = goc ?? new NguoiO();
        n.HoTen = ten; n.QuanHe = qh;
        n.SoCCCD = cccd.Length == 0 ? null : cccd;
        n.SDT = sdt.Length == 0 ? null : sdt;
        n.NgayVaoO = dtpVao.Value.Date;
        Ket = n;
        DialogResult = DialogResult.OK;
    }
}