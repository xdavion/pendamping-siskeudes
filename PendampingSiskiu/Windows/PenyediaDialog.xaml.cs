using System.Windows;
using System.Windows.Controls;
using PendampingSiskiu.Models;

namespace PendampingSiskiu.Windows;

public partial class PenyediaDialog : Window
{
    public Penyedia Result { get; private set; }

    public PenyediaDialog(Penyedia? existing = null)
    {
        InitializeComponent();
        Result = existing ?? new Penyedia();

        TxtNamaUsaha.Text = Result.NamaUsaha;
        TxtPemilik.Text = Result.NamaPemilik;
        TxtAlamat.Text = Result.Alamat;
        TxtNpwp.Text = Result.Npwp;
        ChkPunyaNpwp.IsChecked = Result.PunyaNpwp;
        TxtNoHp.Text = Result.NoHp;
        TxtBank.Text = Result.NamaBank;
        TxtNoRek.Text = Result.NoRekening;

        foreach (ComboBoxItem item in CmbJenis.Items)
        {
            if (string.Equals(item.Content?.ToString(), Result.JenisUsaha, StringComparison.OrdinalIgnoreCase))
            {
                CmbJenis.SelectedItem = item;
                break;
            }
        }
    }

    private void BtnSimpan_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtNamaUsaha.Text))
        {
            MessageBox.Show("Nama Usaha / Toko wajib diisi.", "Validasi", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Result.NamaUsaha = TxtNamaUsaha.Text.Trim();
        Result.NamaPemilik = TxtPemilik.Text.Trim();
        Result.Alamat = TxtAlamat.Text.Trim();
        Result.Npwp = TxtNpwp.Text.Trim();
        Result.PunyaNpwp = ChkPunyaNpwp.IsChecked == true || !string.IsNullOrWhiteSpace(Result.Npwp);
        Result.JenisUsaha = (CmbJenis.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Toko/ATK";
        Result.NoHp = TxtNoHp.Text.Trim();
        Result.NamaBank = TxtBank.Text.Trim();
        Result.NoRekening = TxtNoRek.Text.Trim();

        DialogResult = true;
        Close();
    }

    private void BtnBatal_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
