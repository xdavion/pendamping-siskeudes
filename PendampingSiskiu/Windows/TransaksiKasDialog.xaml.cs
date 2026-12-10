using System.Windows;
using System.Windows.Controls;
using PendampingSiskiu.Models;

namespace PendampingSiskiu.Windows;

public partial class TransaksiKasDialog : Window
{
    public TransaksiKas Result { get; private set; }

    public TransaksiKasDialog(TransaksiKas? existing = null)
    {
        InitializeComponent();
        Result = existing ?? new TransaksiKas
        {
            Tanggal = DateTime.Today,
            NomorBukti = $"0001/BKM/{DateTime.Now.Year}",
            JenisKas = "Tunai",
            SumberDana = "DDS",
            KodeRekening = "4.2.1.01"
        };

        DpTanggal.SelectedDate = Result.Tanggal;
        TxtNoBukti.Text = Result.NomorBukti;
        TxtKodeRek.Text = Result.KodeRekening;
        TxtUraian.Text = Result.Uraian;
        TxtPenerimaan.Text = Result.Penerimaan.ToString("0");
        TxtPengeluaran.Text = Result.Pengeluaran.ToString("0");
        SelectCombo(CmbJenisKas, Result.JenisKas);
        SelectCombo(CmbSumberDana, Result.SumberDana);
    }

    private static void SelectCombo(ComboBox cb, string val)
    {
        foreach (ComboBoxItem item in cb.Items)
        {
            if (string.Equals(item.Content?.ToString(), val, StringComparison.OrdinalIgnoreCase))
            {
                cb.SelectedItem = item;
                return;
            }
        }
    }

    private void BtnSimpan_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtUraian.Text))
        {
            MessageBox.Show("Uraian transaksi wajib diisi.", "Validasi", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        decimal.TryParse(TxtPenerimaan.Text.Replace(".", "").Replace(",", ""), out var masuk);
        decimal.TryParse(TxtPengeluaran.Text.Replace(".", "").Replace(",", ""), out var keluar);

        Result.Tanggal = DpTanggal.SelectedDate ?? DateTime.Today;
        Result.NomorBukti = TxtNoBukti.Text.Trim();
        Result.KodeRekening = TxtKodeRek.Text.Trim();
        Result.Uraian = TxtUraian.Text.Trim();
        Result.JenisKas = (CmbJenisKas.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tunai";
        Result.SumberDana = (CmbSumberDana.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "DDS";
        Result.Penerimaan = masuk;
        Result.Pengeluaran = keluar;

        DialogResult = true;
        Close();
    }

    private void BtnBatal_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
