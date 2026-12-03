using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;
using QuanLyPhongTro.Services;

namespace QuanLyPhongTro.Forms;

/// <summary>Thông tin nhà trọ của chủ trọ.</summary>
public class FrmNhaTro : Form
{
    readonly TextBox txtTen = new(), txtDiaChi = new(), txtSdt = new(), txtMoTa = new();
    readonly ComboBox cboTinh = new() { DropDownStyle = ComboBoxStyle.DropDown };
    readonly ComboBox cboHuyen = new() { DropDownStyle = ComboBoxStyle.DropDown };
    NhaTro? nhaTro;

    public FrmNhaTro()
    {
        Text = "Thông tin nhà trọ";
        Font = Theme.Co;
        BackColor = Theme.Nen;

        var title = new Label
        {
            Text = "Thông tin nhà trọ",
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Theme.Chinh
        };

        // Thẻ thông tin (Dock=Top: control add SAU nằm trên cùng, nên add từ dưới lên)
        var card = Cards.The(Padding.Empty);
        card.Dock = DockStyle.Top; card.Height = 430;
        card.Controls.Add(Cards.Truong("Mô tả ngắn", txtMoTa));
        card.Controls.Add(Cards.Truong("Số điện thoại liên hệ", txtSdt));
        card.Controls.Add(Cards.Truong("Địa chỉ (số nhà, đường)", txtDiaChi));
        card.Controls.Add(Cards.Luoi(2, Cards.Truong("Tỉnh / Thành phố", cboTinh), Cards.Truong("Quận / Huyện", cboHuyen)));
        card.Controls.Add(Cards.Truong("Tên nhà trọ", txtTen));
        card.Controls.Add(Cards.TieuDe("Thông tin nhà trọ"));

        var btnLuu = new Button { Text = "Lưu", Size = new Size(90, 40) };
        var btnHuy = new Button { Text = "Hủy", Size = new Size(90, 40) };
        Theme.NutChinh(btnLuu); Theme.NutPhu(btnHuy);
        var btns = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(0, 14, 0, 0) };
        btns.Controls.AddRange(new Control[] { btnLuu, btnHuy });

        // Khung rộng cố định bên trái để thẻ không bị kéo dãn trên màn hình lớn
        var khung = new Panel { Dock = DockStyle.Left, Width = 720 };
        khung.Controls.Add(btns);
        khung.Controls.Add(card);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 20), AutoScroll = true };
        body.Controls.Add(khung);

        Controls.Add(body); Controls.Add(title);
        Load += (_, _) => Nap();
        btnHuy.Click += (_, _) => Nap();
        btnLuu.Click += (_, _) => Luu();
    }

    // ---------- Logic ----------

    void Nap()
    {
        try
        {
            cboTinh.Items.Clear(); cboHuyen.Items.Clear();
            cboTinh.Items.AddRange(NhaTroDAL.GetTinh().ToArray());
            cboHuyen.Items.AddRange(NhaTroDAL.GetHuyen(null).ToArray());
            nhaTro = NhaTroDAL.GetCuaChu(Session.ChuTroId);
            if (nhaTro == null) { Ui.Canh("Chưa có thông tin nhà trọ."); return; }
            txtTen.Text = nhaTro.TenNhaTro ?? ""; txtSdt.Text = nhaTro.Sdt;
            cboTinh.Text = nhaTro.Tinh; cboHuyen.Text = nhaTro.Huyen;
            txtDiaChi.Text = nhaTro.DiaChiCuThe; txtMoTa.Text = nhaTro.MoTa ?? "";
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Luu()
    {
        if (nhaTro == null) { Ui.Canh("Chưa có thông tin nhà trọ để cập nhật."); return; }
        if (txtTen.Text.Trim().Length == 0 || cboTinh.Text.Trim().Length == 0 ||
            cboHuyen.Text.Trim().Length == 0 || txtDiaChi.Text.Trim().Length == 0)
        { Ui.Canh("Vui lòng nhập đủ tên nhà trọ, tỉnh, huyện và địa chỉ."); return; }
        if (!Validator.Sdt(txtSdt.Text.Trim())) { Ui.Canh("Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0."); return; }

        nhaTro.TenNhaTro = txtTen.Text.Trim(); nhaTro.Sdt = txtSdt.Text.Trim();
        nhaTro.Tinh = cboTinh.Text.Trim(); nhaTro.Huyen = cboHuyen.Text.Trim();
        nhaTro.DiaChiCuThe = txtDiaChi.Text.Trim();
        nhaTro.MoTa = string.IsNullOrWhiteSpace(txtMoTa.Text) ? null : txtMoTa.Text.Trim();
        try { NhaTroDAL.Update(nhaTro, Session.ChuTroId); Ui.Thong("Đã lưu thông tin nhà trọ."); }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}