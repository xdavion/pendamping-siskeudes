using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using PendampingSiskiu.Helpers;
using PendampingSiskiu.Models;

namespace PendampingSiskiu.Windows;

public partial class BuatSpjSiltapDialog : Window
{
    private readonly IReadOnlyList<SiltapRabRinci> _rekeningAktifItems;
    private readonly IReadOnlyList<SiltapRabRinci> _semuaItems;
    private readonly bool _ready;

    public bool GunakanSemuaRekening => CmbCakupan.SelectedIndex == 1;
    public string PeriodeBulan => string.IsNullOrWhiteSpace(CmbBulan.Text) ? $"Bulan {DateTime.Today:MMMM yyyy}" : CmbBulan.Text.Trim();
    public decimal JumlahBulan => ParseBulan();
    public DateTime TanggalPencairan => DpTanggal.SelectedDate ?? DateTime.Today;

    public BuatSpjSiltapDialog(
        string namaRekeningAktif,
        IReadOnlyList<SiltapRabRinci> rekeningAktifItems,
        IReadOnlyList<SiltapRabRinci> semuaItems,
        int tahunAnggaran)
    {
        InitializeComponent();
        _rekeningAktifItems = rekeningAktifItems;
        _semuaItems = semuaItems;

        OptRekeningAktif.Content = $"Rekening Aktif ({namaRekeningAktif} — {rekeningAktifItems.Count} baris)";
        OptSemuaRekening.Content = $"Semua Rekening Siltap & Tunjangan ({semuaItems.Count} baris)";

        var bulanNames = new[]
        {
            "Januari", "Februari", "Maret", "April", "Mei", "Juni",
            "Juli", "Agustus", "September", "Oktober", "November", "Desember"
        };
        foreach (var b in bulanNames)
            CmbBulan.Items.Add($"{b} {tahunAnggaran}");
        CmbBulan.SelectedIndex = Math.Clamp(DateTime.Today.Month - 1, 0, 11);
        DpTanggal.SelectedDate = DateTime.Today;

        _ready = true;
        UpdatePreview();
    }

    private decimal ParseBulan()
    {
        var raw = (TxtJumlahBulan?.Text ?? "1").Replace(",", ".").Trim();
        return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var val) && val > 0 ? val : 1m;
    }

    private void RecalcPreview_Event(object sender, SelectionChangedEventArgs e) => UpdatePreview();
    private void RecalcPreview_Text(object sender, TextChangedEventArgs e) => UpdatePreview();

    private void UpdatePreview()
    {
        if (!_ready) return;
        var src = GunakanSemuaRekening ? _semuaItems : _rekeningAktifItems;
        var bln = ParseBulan();
        var total = src.Sum(x => Math.Round((x.HargaSatuanPak > 0 ? x.HargaSatuanPak : x.HargaSatuan) * bln, 0, MidpointRounding.AwayFromZero));
        TxtRingkasanItem.Text = $"{src.Count} rincian perangkat × {bln:0.##} Bulan";
        TxtRingkasanTotal.Text = $"Total Pencairan: {FormatHelper.Rupiah(total)}";
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        var src = GunakanSemuaRekening ? _semuaItems : _rekeningAktifItems;
        if (src.Count == 0)
        {
            MessageBox.Show("Tidak ada baris rincian Siltap yang dapat dijadikan SPJ.", "Validasi", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
        Close();
    }

    private void BtnBatal_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
