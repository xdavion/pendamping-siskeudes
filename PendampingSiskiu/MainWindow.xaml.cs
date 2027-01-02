using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Win32;
using PendampingSiskiu.Helpers;
using PendampingSiskiu.Models;
using PendampingSiskiu.Services;
using PendampingSiskiu.Windows;

namespace PendampingSiskiu;

public partial class MainWindow : Window
{
    private readonly DatabaseService _db;
    private readonly AppUpdaterService _updater;

    private ProfilDesa _profil = new();
    private List<KegiatanSpj> _allKegiatan = new();
    private List<Penyedia> _allPenyedia = new();
    private List<TransaksiKas> _allBku = new();

    // Editor state
    private KegiatanSpj _editingKegiatan = new();
    private ObservableCollection<ItemBelanja> _editorItems = new();
    private ObservableCollection<PenerimaHonor> _editorHonors = new();
    private bool _isLoadingEditor;

    // Import preview state
    private ObservableCollection<ImportPreviewRow> _importRows = new();

    // Siltap RAB Rinci state
    private SiltapRabHeader _siltapHeader = new();
    private List<SiltapRabRinci> _allSiltapItems = new();
    private List<RekeningSiltapOption> _siltapRekeningOptions = new();
    private int _siltapEditingId;
    private bool _isSiltapEditing;
    private bool _isLoadingSiltap;

    // Tax calc presets
    private readonly IReadOnlyList<TaxPreset> _taxPresets = TaxCalculatorService.GetPresets();
    private bool _isUpdatingCalc;
    private bool _isInitialized;

    public MainWindow()
    {
        InitializeComponent();
        _db = new DatabaseService();
        _updater = new AppUpdaterService(AppUpdaterService.DefaultOwner, AppUpdaterService.DefaultRepo);

        var ver = AppUpdaterService.GetCurrentVersion();
        TxtSidebarVersion.Text = $"Versi {ver} • SQLite Offline";
        TxtFooterLicenseVersion.Text = $"MIT License • v{ver}";

        _isInitialized = true;
        InitTaxCalculatorPresets();
        ReloadAllData();
        SwitchPage("Dashboard");
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // Silent startup update check (never show error popup if offline)
        try
        {
            var update = await _updater.CheckForUpdateAsync();
            if (update is not null)
            {
                var win = new UpdateWindow(_updater, update) { Owner = this };
                win.ShowDialog();
            }
        }
        catch
        {
            // Ignore silent check errors when offline
        }
    }

    private void ReloadAllData()
    {
        _profil = _db.GetProfilDesa();
        _allPenyedia = _db.GetAllPenyedia();
        _allKegiatan = _db.GetAllKegiatan();
        _allBku = _db.GetAllTransaksiKas();
        _siltapHeader = _db.GetSiltapRabHeader();
        _allSiltapItems = _db.GetAllSiltapRabRinci();

        TxtSidebarDesa.Text = _profil.NamaDesa.ToUpperInvariant();
        TxtHeaderDesa.Text = $"{_profil.NamaDesa.ToUpperInvariant()} • TA {_profil.TahunAnggaran}";

        RefreshDashboard();
        ApplyKegiatanFilter();
        RefreshGeneratorDropdown();
        RefreshBkuGrid();
        RefreshMasterViews();
        RefreshSiltapView();
    }

    // ==================== NAVIGATION ====================

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string page)
            SwitchPage(page);
    }

    private void SwitchPage(string page)
    {
        PageDashboard.Visibility = Visibility.Collapsed;
        PageSiltap.Visibility = Visibility.Collapsed;
        PageKegiatan.Visibility = Visibility.Collapsed;
        PageEditor.Visibility = Visibility.Collapsed;
        PageGenerator.Visibility = Visibility.Collapsed;
        PagePajak.Visibility = Visibility.Collapsed;
        PageBku.Visibility = Visibility.Collapsed;
        PageImport.Visibility = Visibility.Collapsed;
        PageMaster.Visibility = Visibility.Collapsed;

        var navButtons = new[] { NavDashboard, NavSiltap, NavKegiatan, NavEditor, NavGenerator, NavPajak, NavBku, NavImport, NavMaster };
        foreach (var b in navButtons)
        {
            b.Background = Brushes.Transparent;
            b.Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225));
        }

        void Highlight(Button b, string title, string subtitle)
        {
            b.Background = new SolidColorBrush(Color.FromRgb(15, 118, 110));
            b.Foreground = Brushes.White;
            TxtPageTitle.Text = title;
            TxtPageSubtitle.Text = subtitle;
        }

        switch (page)
        {
            case "Dashboard":
                PageDashboard.Visibility = Visibility.Visible;
                Highlight(NavDashboard, "Dashboard Ringkasan", "Pantau realisasi SPJ, kewajiban pajak desa, dan saldo kas BKU secara cepat");
                RefreshDashboard();
                break;
            case "Siltap":
                PageSiltap.Visibility = Visibility.Visible;
                Highlight(NavSiltap, "Input Siltap & Tunjangan (RAB Rinci)", "Kelola RAB Rinci Siltap/Tunjangan ala Siskeudes, import PDF Siskeudes, cetak RAB, & buat SPJ bulanan");
                RefreshSiltapView();
                break;
            case "Kegiatan":
                PageKegiatan.Visibility = Visibility.Visible;
                Highlight(NavKegiatan, "Daftar Kegiatan & SPJ", "Kelola seluruh kegiatan belanja desa untuk dicetak menjadi 7 berkas SPJ");
                ApplyKegiatanFilter();
                break;
            case "Editor":
                PageEditor.Visibility = Visibility.Visible;
                Highlight(NavEditor, "Input / Editor Kegiatan SPJ", "Input data kegiatan sekali untuk otomatis mengisi 7 berkas SPJ & hitung pajak");
                if (_editingKegiatan.Id == 0 && string.IsNullOrWhiteSpace(EdNamaKegiatan.Text))
                    LoadKegiatanToEditor(CreateNewKegiatanDraft());
                break;
            case "Generator":
                PageGenerator.Visibility = Visibility.Visible;
                Highlight(NavGenerator, "Generator & Preview 7 Berkas SPJ", "Cetak langsung F4/A4, export PDF bundel, Word (.docx), dan Excel (.xlsx)");
                RefreshGeneratorDropdown();
                RefreshDocumentPreview();
                break;
            case "Pajak":
                PagePajak.Visibility = Visibility.Visible;
                Highlight(NavPajak, "Kalkulator Pajak Bendahara Desa", "Simulasi hitung otomatis PPN, PPh 21, PPh 22, PPh 23, dan PPh Final Pasal 4(2)");
                RecalcStandaloneTax();
                break;
            case "Bku":
                PageBku.Visibility = Visibility.Visible;
                Highlight(NavBku, "Rekap Kas & Buku Kas Umum (BKU)", "Pencatatan penerimaan, pengeluaran SPJ, dan saldo kas Tunai & Bank desa");
                RefreshBkuGrid();
                break;
            case "Import":
                PageImport.Visibility = Visibility.Visible;
                Highlight(NavImport, "Import Excel Siskeudes", "Tarik data kegiatan/SPP dari export Excel Siskeudes atau template bawaan");
                break;
            case "Master":
                PageMaster.Visibility = Visibility.Visible;
                Highlight(NavMaster, "Master Profil Desa & Penyedia", "Atur Kop Surat Desa, Pejabat Penandatangan, NPWP, dan daftar Rekanan/Toko");
                RefreshMasterViews();
                break;
        }
    }

    // ==================== DASHBOARD ====================

    private void RefreshDashboard()
    {
        var totalBruto = _allKegiatan.Sum(k => k.TotalBruto);
        var totalPpn = _allKegiatan.Sum(k => k.NominalPpn);
        var totalPph = _allKegiatan.Sum(k => k.NominalPph);
        var saldoKas = _allBku.LastOrDefault()?.SaldoBerjalan ?? 0m;

        KpiTotalBelanja.Text = FormatHelper.Rupiah(totalBruto);
        KpiJumlahKegiatan.Text = $"{_allKegiatan.Count} kegiatan tercatat";
        KpiTotalPajak.Text = FormatHelper.Rupiah(totalPpn + totalPph);
        KpiRincianPajak.Text = $"PPN: {FormatHelper.Rupiah(totalPpn)} | PPh: {FormatHelper.Rupiah(totalPph)}";
        KpiSaldoKas.Text = FormatHelper.Rupiah(saldoKas);
        KpiKasDetail.Text = $"{_allBku.Count} entri transaksi BKU";
        KpiJumlahPenyedia.Text = $"{_allPenyedia.Count} Toko/CV";

        GridDashboardKegiatan.ItemsSource = _allKegiatan.Take(10).ToList();
    }

    private void BtnQuickNewKegiatan_Click(object sender, RoutedEventArgs e)
    {
        LoadKegiatanToEditor(CreateNewKegiatanDraft());
        SwitchPage("Editor");
    }

    private void BtnGoImport_Click(object sender, RoutedEventArgs e) => SwitchPage("Import");
    private void BtnGoGenerator_Click(object sender, RoutedEventArgs e) => SwitchPage("Generator");
    private void BtnGoKegiatan_Click(object sender, RoutedEventArgs e) => SwitchPage("Kegiatan");

    private void GridDashboardKegiatan_DoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (GridDashboardKegiatan.SelectedItem is KegiatanSpj k)
        {
            var fresh = _db.GetKegiatanById(k.Id) ?? k;
            LoadKegiatanToEditor(fresh);
            SwitchPage("Editor");
        }
    }

    // ==================== DAFTAR KEGIATAN ====================

    private void ApplyKegiatanFilter()
    {
        if (GridKegiatan is null) return;
        var q = (TxtSearchKegiatan?.Text ?? "").Trim().ToLowerInvariant();
        var sumber = (CmbFilterSumber?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Semua Sumber";

        IEnumerable<KegiatanSpj> filtered = _allKegiatan;
        if (!string.IsNullOrWhiteSpace(q))
        {
            filtered = filtered.Where(k =>
                k.NamaKegiatan.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                k.NomorBukti.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                k.NamaPenerima.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                k.KodeKegiatan.Contains(q, StringComparison.OrdinalIgnoreCase));
        }
        if (sumber != "Semua Sumber")
        {
            filtered = filtered.Where(k => k.SumberDana.Equals(sumber, StringComparison.OrdinalIgnoreCase));
        }
        GridKegiatan.ItemsSource = filtered.ToList();
    }

    private void FilterKegiatan_Changed(object sender, EventArgs e)
    {
        if (!_isInitialized) return;
        ApplyKegiatanFilter();
    }

    private void BtnResetFilterKegiatan_Click(object sender, RoutedEventArgs e)
    {
        TxtSearchKegiatan.Text = "";
        CmbFilterSumber.SelectedIndex = 0;
        ApplyKegiatanFilter();
    }

    private void BtnEditSelectedKegiatan_Click(object sender, RoutedEventArgs e)
    {
        if (GridKegiatan.SelectedItem is not KegiatanSpj k)
        {
            MessageBox.Show("Pilih salah satu kegiatan terlebih dahulu.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        LoadKegiatanToEditor(_db.GetKegiatanById(k.Id) ?? k);
        SwitchPage("Editor");
    }

    private void BtnDuplicateKegiatan_Click(object sender, RoutedEventArgs e)
    {
        if (GridKegiatan.SelectedItem is not KegiatanSpj k)
        {
            MessageBox.Show("Pilih kegiatan yang ingin diduplikat.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var src = _db.GetKegiatanById(k.Id) ?? k;
        src.Id = 0;
        src.NomorBukti = $"{_allKegiatan.Count + 1:0000}/KWT/{_profil.TahunAnggaran}";
        src.NomorSpp = $"{_allKegiatan.Count + 1:0000}/SPP/{_profil.KodeDesa}/{_profil.TahunAnggaran}";
        src.TanggalTransaksi = DateTime.Today;
        src.NamaKegiatan += " (Salinan)";
        foreach (var it in src.Items) it.Id = 0;
        foreach (var h in src.PenerimaHonors) h.Id = 0;
        LoadKegiatanToEditor(src);
        SwitchPage("Editor");
    }

    private void BtnOpenGeneratorForSelected_Click(object sender, RoutedEventArgs e)
    {
        if (GridKegiatan.SelectedItem is KegiatanSpj k)
        {
            SwitchPage("Generator");
            var match = _allKegiatan.FirstOrDefault(x => x.Id == k.Id);
            if (match is not null) GenCmbKegiatan.SelectedItem = match;
        }
        else
        {
            SwitchPage("Generator");
        }
    }

    private void BtnDeleteKegiatan_Click(object sender, RoutedEventArgs e)
    {
        if (GridKegiatan.SelectedItem is not KegiatanSpj k) return;
        if (MessageBox.Show($"Hapus kegiatan \"{k.NamaKegiatan}\" beserta seluruh rincian item & honornya?",
            "Konfirmasi Hapus", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        _db.DeleteKegiatan(k.Id);
        ReloadAllData();
    }

    // ==================== EDITOR KEGIATAN ====================

    private KegiatanSpj CreateNewKegiatanDraft()
    {
        var nextNo = _allKegiatan.Count + 1;
        return new KegiatanSpj
        {
            KodeKegiatan = "01.01.01",
            NamaBidang = "Bidang Penyelenggaraan Pemerintahan Desa",
            KodeRekening = "5.2.1.01",
            SumberDana = "DDS",
            NomorSpp = $"{nextNo:0000}/SPP/{_profil.KodeDesa}/{_profil.TahunAnggaran}",
            NomorBukti = $"{nextNo:0000}/KWT/{_profil.TahunAnggaran}",
            TanggalTransaksi = DateTime.Today,
            PelaksanaKegiatan = _profil.NamaPkaDefault,
            JabatanPka = _profil.JabatanPkaDefault,
            NomorSuratUndangan = $"005/{nextNo:00}/{_profil.KodeDesa}/{_profil.TahunAnggaran}",
            TanggalSuratUndangan = DateTime.Today.AddDays(-2),
            TanggalAcara = DateTime.Today,
            WaktuAcara = "09.00 WIB s.d. Selesai",
            TempatAcara = $"Balai {_profil.NamaDesa}",
            NomorBeritaAcara = $"{nextNo:00}/BA/{_profil.KodeDesa}/{_profil.TahunAnggaran}",
            TanggalBeritaAcara = DateTime.Today,
            TarifPpn = 11m,
            PpnTermasukDalamHarga = true
        };
    }

    private void LoadKegiatanToEditor(KegiatanSpj k)
    {
        _isLoadingEditor = true;
        _editingKegiatan = k;

        TxtEditorModeLabel.Text = k.Id == 0 ? "Input Kegiatan SPJ Baru" : $"Edit Kegiatan SPJ #{k.Id} ({k.NomorBukti})";

        EdKodeKegiatan.Text = k.KodeKegiatan;
        EdBidang.Text = k.NamaBidang;
        EdKodeRekening.Text = k.KodeRekening;
        SelectComboByContent(EdSumberDana, k.SumberDana);
        EdNamaKegiatan.Text = k.NamaKegiatan;
        EdJenisBelanja.SelectedIndex = (int)k.JenisBelanja;
        EdStatusSpj.SelectedIndex = (int)k.StatusSpj;
        EdNoSpp.Text = k.NomorSpp;
        EdNoBukti.Text = k.NomorBukti;
        EdTanggalTransaksi.SelectedDate = k.TanggalTransaksi;
        EdUraian.Text = k.UraianPembayaran;

        EdCmbPenyedia.ItemsSource = _allPenyedia;
        EdCmbPenyedia.SelectedItem = k.PenyediaId.HasValue ? _allPenyedia.FirstOrDefault(p => p.Id == k.PenyediaId.Value) : null;
        EdNamaPenerima.Text = k.NamaPenerima;
        EdJabatanPenerima.Text = k.JabatanPenerima;
        EdNpwpPenerima.Text = k.NpwpPenerima;
        EdPunyaNpwp.IsChecked = k.PunyaNpwp;
        EdAlamatPenerima.Text = k.AlamatPenerima;
        EdPka.Text = string.IsNullOrWhiteSpace(k.PelaksanaKegiatan) ? _profil.NamaPkaDefault : k.PelaksanaKegiatan;
        EdJabatanPka.Text = string.IsNullOrWhiteSpace(k.JabatanPka) ? _profil.JabatanPkaDefault : k.JabatanPka;

        _editorItems = new ObservableCollection<ItemBelanja>(k.Items.Select(x => new ItemBelanja
        {
            Id = x.Id, KegiatanId = x.KegiatanId, NoUrut = x.NoUrut, NamaBarang = x.NamaBarang,
            Spesifikasi = x.Spesifikasi, Volume = x.Volume, Satuan = x.Satuan, HargaSatuan = x.HargaSatuan
        }));
        GridEditorItems.ItemsSource = _editorItems;

        _editorHonors = new ObservableCollection<PenerimaHonor>(k.PenerimaHonors.Select(x => new PenerimaHonor
        {
            Id = x.Id, KegiatanId = x.KegiatanId, NoUrut = x.NoUrut, Nama = x.Nama,
            JabatanUnsur = x.JabatanUnsur, AlamatNik = x.AlamatNik, JumlahHariJam = x.JumlahHariJam,
            SatuanHariJam = x.SatuanHariJam, TarifSatuan = x.TarifSatuan, GolonganStatus = x.GolonganStatus,
            TarifPph21Persen = x.TarifPph21Persen
        }));
        GridEditorHonors.ItemsSource = _editorHonors;

        EdTotalBruto.Text = k.TotalBruto.ToString("0");
        EdKenaPpn.IsChecked = k.KenaPpn;
        EdTarifPpn.Text = k.TarifPpn.ToString("0.##", CultureInfo.InvariantCulture);
        EdPpnTermasuk.IsChecked = k.PpnTermasukDalamHarga;
        EdJenisPph.SelectedIndex = (int)k.JenisPph;
        EdTarifPph.Text = k.TarifPph.ToString("0.##", CultureInfo.InvariantCulture);
        EdNomorNtpn.Text = k.NomorNtpn;
        EdTanggalSetor.SelectedDate = k.TanggalSetorPajak;

        EdNoUndangan.Text = k.NomorSuratUndangan;
        EdTglUndangan.SelectedDate = k.TanggalSuratUndangan;
        EdTglAcara.SelectedDate = k.TanggalAcara;
        EdWaktuAcara.Text = k.WaktuAcara;
        EdTempatAcara.Text = k.TempatAcara;
        EdPerihalAcara.Text = k.PerihalAcara;
        EdNoBa.Text = k.NomorBeritaAcara;
        EdTglBa.SelectedDate = k.TanggalBeritaAcara;
        EdIsiBa.Text = k.IsiBeritaAcara;

        _isLoadingEditor = false;
        RecalcEditorTaxSummary();
    }

    private void EdCmbPenyedia_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized || _isLoadingEditor) return;
        if (EdCmbPenyedia.SelectedItem is Penyedia p)
        {
            EdNamaPenerima.Text = p.NamaUsaha;
            EdJabatanPenerima.Text = string.IsNullOrWhiteSpace(p.NamaPemilik) ? "Penyedia Barang/Jasa" : $"Pemilik/Direktur ({p.NamaPemilik})";
            EdAlamatPenerima.Text = p.Alamat;
            EdNpwpPenerima.Text = p.Npwp;
            EdPunyaNpwp.IsChecked = p.PunyaNpwp;
            RecalcEditorTaxSummary();
        }
    }

    private void BtnAddItem_Click(object sender, RoutedEventArgs e)
    {
        _editorItems.Add(new ItemBelanja
        {
            NoUrut = _editorItems.Count + 1,
            NamaBarang = "Barang / Jasa Baru",
            Spesifikasi = "-",
            Volume = 1,
            Satuan = "Unit",
            HargaSatuan = 100_000m
        });
        SyncBrutoFromTables();
    }

    private void BtnRemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (GridEditorItems.SelectedItem is ItemBelanja item)
        {
            _editorItems.Remove(item);
            SyncBrutoFromTables();
        }
    }

    private void BtnAddHonor_Click(object sender, RoutedEventArgs e)
    {
        _editorHonors.Add(new PenerimaHonor
        {
            NoUrut = _editorHonors.Count + 1,
            Nama = "Nama Penerima / Peserta",
            JabatanUnsur = "Peserta / Anggota",
            AlamatNik = _profil.NamaDesa,
            JumlahHariJam = 1,
            SatuanHariJam = "OK",
            TarifSatuan = 150_000m,
            TarifPph21Persen = 0m
        });
        SyncBrutoFromTables();
    }

    private void BtnRemoveHonor_Click(object sender, RoutedEventArgs e)
    {
        if (GridEditorHonors.SelectedItem is PenerimaHonor h)
        {
            _editorHonors.Remove(h);
            SyncBrutoFromTables();
        }
    }

    private void GridEditorItems_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e) =>
        Dispatcher.BeginInvoke(SyncBrutoFromTables);

    private void GridEditorHonors_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e) =>
        Dispatcher.BeginInvoke(SyncBrutoFromTables);

    private void SyncBrutoFromTables()
    {
        if (_isLoadingEditor) return;
        var jenis = (JenisBelanja)Math.Max(0, EdJenisBelanja.SelectedIndex);
        if (jenis == JenisBelanja.HonorHok && _editorHonors.Count > 0)
        {
            EdTotalBruto.Text = _editorHonors.Sum(h => h.JumlahBruto).ToString("0");
        }
        else if (_editorItems.Count > 0)
        {
            EdTotalBruto.Text = _editorItems.Sum(i => i.Jumlah).ToString("0");
        }
        GridEditorItems.Items.Refresh();
        GridEditorHonors.Items.Refresh();
        RecalcEditorTaxSummary();
    }

    private void BtnApplyTaxPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string kode) return;
        var preset = _taxPresets.FirstOrDefault(p => p.Kode == kode);
        if (preset is null) return;

        _isLoadingEditor = true;
        EdKenaPpn.IsChecked = preset.KenaPpn;
        EdTarifPpn.Text = preset.TarifPpn.ToString("0.##", CultureInfo.InvariantCulture);
        EdPpnTermasuk.IsChecked = preset.PpnTermasukDalamHarga;
        EdJenisPph.SelectedIndex = (int)preset.JenisPph;
        var punyaNpwp = EdPunyaNpwp.IsChecked == true;
        EdTarifPph.Text = (punyaNpwp ? preset.TarifPphBerNpwp : preset.TarifPphNonNpwp).ToString("0.##", CultureInfo.InvariantCulture);
        _isLoadingEditor = false;
        RecalcEditorTaxSummary();
    }

    private void EdJenisPph_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized || _isLoadingEditor) return;
        var jenis = (JenisPph)Math.Max(0, EdJenisPph.SelectedIndex);
        var npwp = EdPunyaNpwp.IsChecked == true;
        var defaultRate = jenis switch
        {
            JenisPph.PPh21 => npwp ? 5m : 6m,
            JenisPph.PPh22 => npwp ? 1.5m : 3m,
            JenisPph.PPh23 => npwp ? 2m : 4m,
            JenisPph.PPhFinal4Ayat2 => 1.75m,
            _ => 0m
        };
        EdTarifPph.Text = defaultRate.ToString("0.##", CultureInfo.InvariantCulture);
        RecalcEditorTaxSummary();
    }

    private void EdTaxRecalc_Trigger(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized) return;
        RecalcEditorTaxSummary();
    }

    private void EdTaxRecalc_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitialized) return;
        RecalcEditorTaxSummary();
    }

    private void RecalcEditorTaxSummary()
    {
        if (!_isInitialized || _isLoadingEditor || EdSumBruto is null) return;

        var bruto = ParseDecimal(EdTotalBruto.Text);
        var kenaPpn = EdKenaPpn.IsChecked == true;
        var tarifPpn = ParseDecimal(EdTarifPpn.Text);
        var incPpn = EdPpnTermasuk.IsChecked == true;
        var jenisPph = (JenisPph)Math.Max(0, EdJenisPph.SelectedIndex);
        var tarifPph = ParseDecimal(EdTarifPph.Text);
        var punyaNpwp = EdPunyaNpwp.IsChecked == true;

        decimal? overridePph21 = (jenisPph == JenisPph.PPh21 && _editorHonors.Count > 0)
            ? _editorHonors.Sum(h => h.PotonganPph21)
            : null;

        var res = TaxCalculatorService.Calculate(new TaxCalculationInput(
            bruto, kenaPpn, tarifPpn, incPpn, jenisPph, tarifPph, punyaNpwp, overridePph21));

        EdSumBruto.Text = FormatHelper.Rupiah(res.Bruto);
        EdSumDpp.Text = FormatHelper.Rupiah(res.Dpp);
        EdSumPpn.Text = FormatHelper.Rupiah(res.NominalPpn);
        EdSumPph.Text = FormatHelper.Rupiah(res.NominalPph);
        EdSumTotalPajak.Text = FormatHelper.Rupiah(res.TotalPajak);
        EdSumNetto.Text = FormatHelper.Rupiah(res.TotalNetto);
        EdSumTerbilang.Text = $"Terbilang Bruto: {TerbilangHelper.ToRupiahWords(res.Bruto)}";
        EdSumKapKjs.Text = $"KAP/KJS PPN: {(string.IsNullOrEmpty(res.KodeAkunPajakPpn) ? "-" : $"{res.KodeAkunPajakPpn}/{res.KodeJenisSetoranPpn}")}  |  PPh: {(string.IsNullOrEmpty(res.KodeAkunPajakPph) ? "-" : $"{res.KodeAkunPajakPph}/{res.KodeJenisSetoranPph}")}";
    }

    private int? SaveCurrentEditorKegiatan()
    {
        if (string.IsNullOrWhiteSpace(EdNamaKegiatan.Text))
        {
            MessageBox.Show("Nama Kegiatan wajib diisi.", "Validasi", MessageBoxButton.OK, MessageBoxImage.Warning);
            return null;
        }

        _editingKegiatan.KodeKegiatan = EdKodeKegiatan.Text.Trim();
        _editingKegiatan.NamaBidang = EdBidang.Text.Trim();
        _editingKegiatan.KodeRekening = EdKodeRekening.Text.Trim();
        _editingKegiatan.SumberDana = (EdSumberDana.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "DDS";
        _editingKegiatan.NamaKegiatan = EdNamaKegiatan.Text.Trim();
        _editingKegiatan.JenisBelanja = (JenisBelanja)Math.Max(0, EdJenisBelanja.SelectedIndex);
        _editingKegiatan.StatusSpj = (StatusSpj)Math.Max(0, EdStatusSpj.SelectedIndex);
        _editingKegiatan.NomorSpp = EdNoSpp.Text.Trim();
        _editingKegiatan.NomorBukti = EdNoBukti.Text.Trim();
        _editingKegiatan.TanggalTransaksi = EdTanggalTransaksi.SelectedDate ?? DateTime.Today;
        _editingKegiatan.UraianPembayaran = string.IsNullOrWhiteSpace(EdUraian.Text)
            ? $"Pembayaran {EdNamaKegiatan.Text.Trim()}"
            : EdUraian.Text.Trim();

        _editingKegiatan.PenyediaId = (EdCmbPenyedia.SelectedItem as Penyedia)?.Id;
        _editingKegiatan.NamaPenerima = string.IsNullOrWhiteSpace(EdNamaPenerima.Text) ? "Penerima Pembayaran" : EdNamaPenerima.Text.Trim();
        _editingKegiatan.JabatanPenerima = EdJabatanPenerima.Text.Trim();
        _editingKegiatan.NpwpPenerima = EdNpwpPenerima.Text.Trim();
        _editingKegiatan.PunyaNpwp = EdPunyaNpwp.IsChecked == true;
        _editingKegiatan.AlamatPenerima = EdAlamatPenerima.Text.Trim();
        _editingKegiatan.PelaksanaKegiatan = EdPka.Text.Trim();
        _editingKegiatan.JabatanPka = EdJabatanPka.Text.Trim();

        _editingKegiatan.Items = _editorItems.ToList();
        _editingKegiatan.PenerimaHonors = _editorHonors.ToList();

        _editingKegiatan.TotalBruto = ParseDecimal(EdTotalBruto.Text);
        _editingKegiatan.KenaPpn = EdKenaPpn.IsChecked == true;
        _editingKegiatan.TarifPpn = ParseDecimal(EdTarifPpn.Text);
        _editingKegiatan.PpnTermasukDalamHarga = EdPpnTermasuk.IsChecked == true;
        _editingKegiatan.JenisPph = (JenisPph)Math.Max(0, EdJenisPph.SelectedIndex);
        _editingKegiatan.TarifPph = ParseDecimal(EdTarifPph.Text);
        _editingKegiatan.NomorNtpn = EdNomorNtpn.Text.Trim();
        _editingKegiatan.TanggalSetorPajak = EdTanggalSetor.SelectedDate;

        _editingKegiatan.NomorSuratUndangan = EdNoUndangan.Text.Trim();
        _editingKegiatan.TanggalSuratUndangan = EdTglUndangan.SelectedDate ?? DateTime.Today.AddDays(-2);
        _editingKegiatan.TanggalAcara = EdTglAcara.SelectedDate ?? _editingKegiatan.TanggalTransaksi;
        _editingKegiatan.WaktuAcara = EdWaktuAcara.Text.Trim();
        _editingKegiatan.TempatAcara = EdTempatAcara.Text.Trim();
        _editingKegiatan.PerihalAcara = EdPerihalAcara.Text.Trim();
        _editingKegiatan.NomorBeritaAcara = EdNoBa.Text.Trim();
        _editingKegiatan.TanggalBeritaAcara = EdTglBa.SelectedDate ?? _editingKegiatan.TanggalTransaksi;
        _editingKegiatan.IsiBeritaAcara = EdIsiBa.Text.Trim();

        var savedId = _db.SaveKegiatan(_editingKegiatan);
        if (ChkSyncBkuOnSave.IsChecked == true)
        {
            _db.SyncKegiatanToKas(_db.GetKegiatanById(savedId)!);
        }

        ReloadAllData();
        return savedId;
    }

    private void BtnSaveKegiatan_Click(object sender, RoutedEventArgs e)
    {
        if (SaveCurrentEditorKegiatan() is not null)
        {
            MessageBox.Show("Data kegiatan SPJ berhasil disimpan & pajak otomatis dihitung!", "Berhasil", MessageBoxButton.OK, MessageBoxImage.Information);
            SwitchPage("Kegiatan");
        }
    }

    private void BtnSaveAndGenerate_Click(object sender, RoutedEventArgs e)
    {
        var savedId = SaveCurrentEditorKegiatan();
        if (savedId is null) return;

        SwitchPage("Generator");
        var match = _allKegiatan.FirstOrDefault(x => x.Id == savedId.Value);
        if (match is not null) GenCmbKegiatan.SelectedItem = match;
    }

    private void BtnCancelEditor_Click(object sender, RoutedEventArgs e) => SwitchPage("Kegiatan");

    // ==================== GENERATOR 7 BERKAS SPJ ====================

    private void RefreshGeneratorDropdown()
    {
        if (GenCmbKegiatan is null) return;
        var prevId = (GenCmbKegiatan.SelectedItem as KegiatanSpj)?.Id;
        GenCmbKegiatan.ItemsSource = _allKegiatan;
        if (prevId.HasValue)
            GenCmbKegiatan.SelectedItem = _allKegiatan.FirstOrDefault(k => k.Id == prevId.Value) ?? _allKegiatan.FirstOrDefault();
        else if (GenCmbKegiatan.SelectedItem is null && _allKegiatan.Count > 0)
            GenCmbKegiatan.SelectedIndex = 0;
    }

    private JenisKertas GetSelectedKertas() =>
        ((GenCmbKertas?.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "A4") ? JenisKertas.A4 : JenisKertas.F4;

    private List<JenisDokumenSpj> GetCheckedDocuments()
    {
        var list = new List<JenisDokumenSpj>();
        if (ChkDocKwitansi.IsChecked == true) list.Add(JenisDokumenSpj.Kwitansi);
        if (ChkDocNota.IsChecked == true) list.Add(JenisDokumenSpj.NotaBelanja);
        if (ChkDocHadir.IsChecked == true) list.Add(JenisDokumenSpj.DaftarHadir);
        if (ChkDocHonor.IsChecked == true) list.Add(JenisDokumenSpj.DaftarHonorHok);
        if (ChkDocBa.IsChecked == true) list.Add(JenisDokumenSpj.BeritaAcara);
        if (ChkDocUndangan.IsChecked == true) list.Add(JenisDokumenSpj.SuratUndangan);
        if (ChkDocPajak.IsChecked == true) list.Add(JenisDokumenSpj.FakturPajak);
        return list;
    }

    private void GenCmbKegiatan_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized) return;
        RefreshDocumentPreview();
    }

    private void GenPreviewRefresh_Event(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized) return;
        RefreshDocumentPreview();
    }

    private void RefreshDocumentPreview()
    {
        if (!_isInitialized || PreviewDocViewer is null || GenCmbKegiatan?.SelectedItem is not KegiatanSpj k) return;
        var fullK = _db.GetKegiatanById(k.Id) ?? k;
        var docIdx = Math.Max(0, GenCmbPreviewDoc.SelectedIndex);
        PreviewDocViewer.Document = SpjPrintPreviewBuilder.BuildFlowDocument(_profil, fullK, (JenisDokumenSpj)docIdx, GetSelectedKertas());
    }

    private void BtnPrintCurrentDoc_Click(object sender, RoutedEventArgs e)
    {
        if (PreviewDocViewer.Document is null) return;
        var dlg = new PrintDialog();
        if (dlg.ShowDialog() == true)
        {
            var clone = SpjPrintPreviewBuilder.BuildFlowDocument(
                _profil,
                _db.GetKegiatanById(((KegiatanSpj)GenCmbKegiatan.SelectedItem).Id)!,
                (JenisDokumenSpj)Math.Max(0, GenCmbPreviewDoc.SelectedIndex),
                GetSelectedKertas());
            clone.PageHeight = dlg.PrintableAreaHeight;
            clone.PageWidth = dlg.PrintableAreaWidth;
            IDocumentPaginatorSource idp = clone;
            dlg.PrintDocument(idp.DocumentPaginator, "Cetak Berkas SPJ Desa");
        }
    }

    private void BtnExportPdfBundle_Click(object sender, RoutedEventArgs e)
    {
        if (GenCmbKegiatan.SelectedItem is not KegiatanSpj k)
        {
            MessageBox.Show("Pilih kegiatan terlebih dahulu.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var docs = GetCheckedDocuments();
        if (docs.Count == 0)
        {
            MessageBox.Show("Centang minimal satu berkas SPJ yang akan dicetak.", "Info", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dlg = new SaveFileDialog
        {
            Title = "Simpan Bundel SPJ PDF",
            Filter = "PDF Document (*.pdf)|*.pdf",
            FileName = $"SPJ_{FormatHelper.SanitizeFileName(k.NomorBukti)}_{FormatHelper.SanitizeFileName(k.NamaKegiatan)}.pdf"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var fullK = _db.GetKegiatanById(k.Id) ?? k;
            SpjPdfGenerator.GenerateBundlePdf(dlg.FileName, _profil, fullK, docs, GetSelectedKertas());
            if (MessageBox.Show($"Bundel PDF ({docs.Count} berkas SPJ) berhasil dibuat!\n\nBuka file PDF sekarang?",
                "Export PDF Berhasil", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            {
                Process.Start(new ProcessStartInfo { FileName = dlg.FileName, UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal membuat PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnExportWordBundle_Click(object sender, RoutedEventArgs e)
    {
        if (GenCmbKegiatan.SelectedItem is not KegiatanSpj k) return;
        var docs = GetCheckedDocuments();
        if (docs.Count == 0)
        {
            MessageBox.Show("Centang minimal satu berkas SPJ.", "Info", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dlg = new SaveFileDialog
        {
            Title = "Simpan Bundel SPJ Microsoft Word",
            Filter = "Word Document (*.docx)|*.docx",
            FileName = $"SPJ_{FormatHelper.SanitizeFileName(k.NomorBukti)}_{FormatHelper.SanitizeFileName(k.NamaKegiatan)}.docx"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var fullK = _db.GetKegiatanById(k.Id) ?? k;
            SpjWordGenerator.GenerateBundleDocx(dlg.FileName, _profil, fullK, docs, GetSelectedKertas());
            if (MessageBox.Show($"File Word (.docx) berisi {docs.Count} berkas SPJ berhasil dibuat!\n\nBuka file Word sekarang?",
                "Export Word Berhasil", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            {
                Process.Start(new ProcessStartInfo { FileName = dlg.FileName, UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal membuat Word: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnExportRekapExcel_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Title = "Export Rekap SPJ & Pajak ke Excel",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = $"Rekap_SPJ_Pajak_{FormatHelper.SanitizeFileName(_profil.NamaDesa)}_TA{_profil.TahunAnggaran}.xlsx"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            SpjExcelService.ExportRekapSpjExcel(dlg.FileName, _profil, _allKegiatan);
            if (MessageBox.Show("Rekap SPJ & Pajak Excel berhasil disimpan!\n\nBuka file sekarang?",
                "Export Excel Berhasil", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            {
                Process.Start(new ProcessStartInfo { FileName = dlg.FileName, UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal export Excel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ==================== KALKULATOR PAJAK STANDALONE ====================

    private void InitTaxCalculatorPresets()
    {
        CalcCmbPreset.ItemsSource = _taxPresets;
        CalcCmbPreset.DisplayMemberPath = "Nama";
        CalcCmbPreset.SelectedIndex = 0;
    }

    private void CalcCmbPreset_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized || CalcCmbPreset.SelectedItem is not TaxPreset preset) return;
        _isUpdatingCalc = true;
        CalcChkPpn.IsChecked = preset.KenaPpn;
        CalcTxtTarifPpn.Text = preset.TarifPpn.ToString("0.##", CultureInfo.InvariantCulture);
        CalcChkIncPpn.IsChecked = preset.PpnTermasukDalamHarga;
        CalcCmbPph.SelectedIndex = (int)preset.JenisPph;
        var npwp = CalcChkNpwp.IsChecked == true;
        CalcTxtTarifPph.Text = (npwp ? preset.TarifPphBerNpwp : preset.TarifPphNonNpwp).ToString("0.##", CultureInfo.InvariantCulture);
        _isUpdatingCalc = false;
        RecalcStandaloneTax();
    }

    private void CalcInput_Changed(object sender, TextChangedEventArgs e)
    {
        if (!_isInitialized) return;
        RecalcStandaloneTax();
    }

    private void CalcCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized || _isUpdatingCalc) return;
        if (sender == CalcChkNpwp && CalcCmbPreset.SelectedItem is TaxPreset preset)
        {
            _isUpdatingCalc = true;
            CalcTxtTarifPph.Text = (CalcChkNpwp.IsChecked == true ? preset.TarifPphBerNpwp : preset.TarifPphNonNpwp)
                .ToString("0.##", CultureInfo.InvariantCulture);
            _isUpdatingCalc = false;
        }
        RecalcStandaloneTax();
    }

    private void RecalcStandaloneTax()
    {
        if (!_isInitialized || _isUpdatingCalc || CalcOutDpp is null) return;
        var res = TaxCalculatorService.Calculate(new TaxCalculationInput(
            ParseDecimal(CalcTxtBruto.Text),
            CalcChkPpn.IsChecked == true,
            ParseDecimal(CalcTxtTarifPpn.Text),
            CalcChkIncPpn.IsChecked == true,
            (JenisPph)Math.Max(0, CalcCmbPph.SelectedIndex),
            ParseDecimal(CalcTxtTarifPph.Text),
            CalcChkNpwp.IsChecked == true));

        CalcOutDpp.Text = FormatHelper.Rupiah(res.Dpp);
        CalcOutPpn.Text = FormatHelper.Rupiah(res.NominalPpn);
        CalcOutPph.Text = FormatHelper.Rupiah(res.NominalPph);
        CalcOutTotalPajak.Text = FormatHelper.Rupiah(res.TotalPajak);
        CalcOutNetto.Text = FormatHelper.Rupiah(res.TotalNetto);
        CalcOutInfo.Text = $"{res.RingkasanAturan}\nKAP/KJS PPN: {(string.IsNullOrEmpty(res.KodeAkunPajakPpn) ? "-" : $"{res.KodeAkunPajakPpn}/{res.KodeJenisSetoranPpn}")} • KAP/KJS PPh: {(string.IsNullOrEmpty(res.KodeAkunPajakPph) ? "-" : $"{res.KodeAkunPajakPph}/{res.KodeJenisSetoranPph}")}";
    }

    // ==================== REKAP KAS & BKU ====================

    private void RefreshBkuGrid()
    {
        if (!_isInitialized || GridBku is null) return;
        var jenis = (BkuFilterJenis?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Semua";
        var sumber = (BkuFilterSumber?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Semua";

        var rows = _db.GetAllTransaksiKas(jenis, sumber);
        GridBku.ItemsSource = rows;

        BkuTotalMasuk.Text = FormatHelper.Rupiah(rows.Sum(r => r.Penerimaan));
        BkuTotalKeluar.Text = FormatHelper.Rupiah(rows.Sum(r => r.Pengeluaran));
        BkuSaldoAkhir.Text = FormatHelper.Rupiah(rows.LastOrDefault()?.SaldoBerjalan ?? 0m);
    }

    private void BkuFilter_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized) return;
        RefreshBkuGrid();
    }

    private void BtnAddKas_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new TransaksiKasDialog { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            _db.SaveTransaksiKas(dlg.Result);
            ReloadAllData();
        }
    }

    private void BtnSyncAllSpjKas_Click(object sender, RoutedEventArgs e)
    {
        var count = _db.SyncAllKegiatanToKas();
        ReloadAllData();
        MessageBox.Show($"Berhasil menyinkronkan {count} kegiatan SPJ (beserta pungutan pajaknya) ke Buku Kas Umum.", "Sinkronisasi BKU", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnDeleteKas_Click(object sender, RoutedEventArgs e)
    {
        if (GridBku.SelectedItem is not TransaksiKas t) return;
        if (MessageBox.Show($"Hapus transaksi kas \"{t.Uraian}\"?", "Konfirmasi", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
        {
            _db.DeleteTransaksiKas(t.Id);
            ReloadAllData();
        }
    }

    private void BtnExportBkuExcel_Click(object sender, RoutedEventArgs e)
    {
        var jenis = (BkuFilterJenis.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Semua";
        var sumber = (BkuFilterSumber.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Semua";
        var rows = _db.GetAllTransaksiKas(jenis, sumber);

        var dlg = new SaveFileDialog
        {
            Title = "Export Buku Kas Umum (Excel)",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = $"BKU_{FormatHelper.SanitizeFileName(_profil.NamaDesa)}_TA{_profil.TahunAnggaran}.xlsx"
        };
        if (dlg.ShowDialog() != true) return;
        SpjExcelService.ExportBkuExcel(dlg.FileName, _profil, rows, $"Kas: {jenis}, Sumber: {sumber}");
        if (MessageBox.Show("BKU Excel berhasil disimpan! Buka file sekarang?", "Berhasil", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            Process.Start(new ProcessStartInfo { FileName = dlg.FileName, UseShellExecute = true });
    }

    private void BtnExportBkuPdf_Click(object sender, RoutedEventArgs e)
    {
        var jenis = (BkuFilterJenis.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Semua";
        var sumber = (BkuFilterSumber.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Semua";
        var rows = _db.GetAllTransaksiKas(jenis, sumber);

        var dlg = new SaveFileDialog
        {
            Title = "Export Buku Kas Umum (PDF)",
            Filter = "PDF Document (*.pdf)|*.pdf",
            FileName = $"BKU_{FormatHelper.SanitizeFileName(_profil.NamaDesa)}_TA{_profil.TahunAnggaran}.pdf"
        };
        if (dlg.ShowDialog() != true) return;
        SpjPdfGenerator.GenerateBkuPdf(dlg.FileName, _profil, rows, $"Kas: {jenis}, Sumber: {sumber}", JenisKertas.F4);
        if (MessageBox.Show("BKU PDF siap cetak berhasil disimpan! Buka file sekarang?", "Berhasil", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            Process.Start(new ProcessStartInfo { FileName = dlg.FileName, UseShellExecute = true });
    }

    // ==================== IMPORT EXCEL SISKEUDES ====================

    private void BtnDownloadTemplate_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Title = "Simpan Template Excel Import Siskeudes",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = "Template_Import_Siskeudes_SPJ.xlsx"
        };
        if (dlg.ShowDialog() != true) return;
        SpjExcelService.GenerateImportTemplate(dlg.FileName);
        if (MessageBox.Show("Template Excel berhasil dibuat!\nBuka file template sekarang?", "Template Siap", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            Process.Start(new ProcessStartInfo { FileName = dlg.FileName, UseShellExecute = true });
    }

    private void BtnPickImportExcel_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Pilih File Excel Export Siskeudes (.xlsx)",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var rows = SpjExcelService.ParseExcelForImport(dlg.FileName);
            _importRows = new ObservableCollection<ImportPreviewRow>(rows);
            GridImportPreview.ItemsSource = _importRows;
            TxtImportFileInfo.Text = $"{Path.GetFileName(dlg.FileName)} • {rows.Count} baris ditemukan";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal membaca file Excel: {ex.Message}", "Error Import", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnExecuteImport_Click(object sender, RoutedEventArgs e)
    {
        var selected = _importRows.Where(r => r.Dipilih).ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show("Tidak ada baris yang dicentang untuk diimport.", "Info", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        bool autoTax = ChkImportAutoTax.IsChecked == true;
        int imported = 0;
        foreach (var row in selected)
        {
            var isHonor = row.JenisBelanjaText.Contains("honor", StringComparison.OrdinalIgnoreCase) ||
                          row.JenisBelanjaText.Contains("hok", StringComparison.OrdinalIgnoreCase);

            var k = new KegiatanSpj
            {
                KodeKegiatan = row.KodeKegiatan,
                NamaBidang = row.NamaBidang,
                NamaKegiatan = row.NamaKegiatan,
                KodeRekening = row.KodeRekening,
                SumberDana = row.SumberDana,
                NomorSpp = row.NomorSpp,
                NomorBukti = row.NomorBukti,
                TanggalTransaksi = row.Tanggal,
                JenisBelanja = isHonor ? JenisBelanja.HonorHok : JenisBelanja.BarangJasa,
                UraianPembayaran = row.Uraian,
                NamaPenerima = row.Penerima,
                JabatanPenerima = isHonor ? "Penerima Honor/HOK" : "Penyedia Barang/Jasa",
                PelaksanaKegiatan = _profil.NamaPkaDefault,
                JabatanPka = _profil.JabatanPkaDefault,
                TanggalAcara = row.Tanggal,
                TanggalSuratUndangan = row.Tanggal.AddDays(-2),
                TanggalBeritaAcara = row.Tanggal,
                TempatAcara = $"Balai {_profil.NamaDesa}",
                PerihalAcara = row.NamaKegiatan,
                TotalBruto = row.NilaiBruto,
                PunyaNpwp = true,
                PpnTermasukDalamHarga = true,
                StatusSpj = StatusSpj.SiapCetak
            };

            if (autoTax && !isHonor && row.NilaiBruto > TaxCalculatorService.BatasPungutBendahara)
            {
                k.KenaPpn = true;
                k.TarifPpn = 11m;
                k.JenisPph = JenisPph.PPh22;
                k.TarifPph = 1.5m;
            }

            var id = _db.SaveKegiatan(k);
            _db.SyncKegiatanToKas(_db.GetKegiatanById(id)!);
            imported++;
        }

        _importRows.Clear();
        ReloadAllData();
        MessageBox.Show($"Berhasil mengimport {imported} kegiatan dari Excel ke database & Buku Kas Umum!", "Import Selesai", MessageBoxButton.OK, MessageBoxImage.Information);
        SwitchPage("Kegiatan");
    }

    // ==================== MASTER PROFIL & PENYEDIA ====================

    private void RefreshMasterViews()
    {
        if (MsKabupaten is null) return;
        MsKabupaten.Text = _profil.NamaKabupaten;
        MsKecamatan.Text = _profil.NamaKecamatan;
        MsDesa.Text = _profil.NamaDesa;
        MsKodeDesa.Text = _profil.KodeDesa;
        MsAlamat.Text = _profil.AlamatDesa;
        MsKodePos.Text = _profil.KodePos;
        MsEmail.Text = _profil.EmailDesa;
        MsTahun.Text = _profil.TahunAnggaran.ToString();
        MsNpwpDesa.Text = _profil.NpwpDesa;
        MsKotaTtd.Text = _profil.KotaPenandatanganan;
        MsBankDesa.Text = _profil.NamaBank;
        MsNoRekDesa.Text = _profil.NoRekeningDesa;
        MsKades.Text = _profil.NamaKepalaDesa;
        MsSekdes.Text = _profil.NamaSekdes;
        MsKaurKeu.Text = _profil.NamaKaurKeuangan;
        MsPka.Text = _profil.NamaPkaDefault;
        MsJabatanPka.Text = _profil.JabatanPkaDefault;
        MsBpd.Text = _profil.NamaKetuaBpd;

        GridPenyedia.ItemsSource = _allPenyedia;
    }

    private void BtnSaveProfil_Click(object sender, RoutedEventArgs e)
    {
        _profil.NamaKabupaten = MsKabupaten.Text.Trim();
        _profil.NamaKecamatan = MsKecamatan.Text.Trim();
        _profil.NamaDesa = MsDesa.Text.Trim();
        _profil.KodeDesa = MsKodeDesa.Text.Trim();
        _profil.AlamatDesa = MsAlamat.Text.Trim();
        _profil.KodePos = MsKodePos.Text.Trim();
        _profil.EmailDesa = MsEmail.Text.Trim();
        if (int.TryParse(MsTahun.Text.Trim(), out var th) && th >= 2020 && th <= 2100)
            _profil.TahunAnggaran = th;
        _profil.NpwpDesa = MsNpwpDesa.Text.Trim();
        _profil.KotaPenandatanganan = MsKotaTtd.Text.Trim();
        _profil.NamaBank = MsBankDesa.Text.Trim();
        _profil.NoRekeningDesa = MsNoRekDesa.Text.Trim();
        _profil.NamaKepalaDesa = MsKades.Text.Trim();
        _profil.NamaSekdes = MsSekdes.Text.Trim();
        _profil.NamaKaurKeuangan = MsKaurKeu.Text.Trim();
        _profil.NamaPkaDefault = MsPka.Text.Trim();
        _profil.JabatanPkaDefault = MsJabatanPka.Text.Trim();
        _profil.NamaKetuaBpd = MsBpd.Text.Trim();

        _db.SaveProfilDesa(_profil);
        ReloadAllData();
        MessageBox.Show("Profil Desa & Pejabat Penandatangan berhasil disimpan!", "Berhasil", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnBackupDb_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Title = "Backup Database SQLite Pendamping Siskeudes",
            Filter = "SQLite Database (*.db)|*.db",
            FileName = $"Backup_Siskeudes_SPJ_{DateTime.Now:yyyyMMdd_HHmm}.db"
        };
        if (dlg.ShowDialog() != true) return;
        _db.BackupDatabase(dlg.FileName);
        MessageBox.Show($"Database berhasil dibackup ke:\n{dlg.FileName}", "Backup Berhasil", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnAddPenyedia_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new PenyediaDialog { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            _db.SavePenyedia(dlg.Result);
            ReloadAllData();
        }
    }

    private void BtnEditPenyedia_Click(object sender, RoutedEventArgs e)
    {
        if (GridPenyedia.SelectedItem is not Penyedia p) return;
        var dlg = new PenyediaDialog(p) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            _db.SavePenyedia(dlg.Result);
            ReloadAllData();
        }
    }

    private void BtnDeletePenyedia_Click(object sender, RoutedEventArgs e)
    {
        if (GridPenyedia.SelectedItem is not Penyedia p) return;
        if (MessageBox.Show($"Hapus penyedia \"{p.NamaUsaha}\"?", "Konfirmasi", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
        {
            _db.DeletePenyedia(p.Id);
            ReloadAllData();
        }
    }

    // ==================== INPUT SILTAP & TUNJANGAN (RAB RINCI) ====================

    private void RefreshSiltapView()
    {
        if (!_isInitialized || GridSiltap is null) return;
        _isLoadingSiltap = true;

        _siltapHeader = _db.GetSiltapRabHeader();
        _allSiltapItems = _db.GetAllSiltapRabRinci();

        SiltapTxtKodeKeg.Text = _siltapHeader.KodeKegiatan;
        SiltapTxtNamaKeg.Text = _siltapHeader.NamaKegiatan;
        SiltapTxtBidang.Text = _siltapHeader.Bidang;
        SiltapTxtSubBidang.Text = _siltapHeader.SubBidang;
        SiltapTxtWaktu.Text = _siltapHeader.WaktuPelaksanaan;
        SiltapTxtOutput.Text = _siltapHeader.OutputKeluaran;
        SiltapTxtPka.Text = string.IsNullOrWhiteSpace(_siltapHeader.NamaPka) ? _profil.NamaPkaDefault : _siltapHeader.NamaPka;

        var prevRekKode = (SiltapCmbRekening.SelectedItem as RekeningSiltapOption)?.Kode;
        var opts = SiltapRabService.GetStandardRekeningOptions().ToList();
        foreach (var g in _allSiltapItems.GroupBy(x => x.KodeRekening))
        {
            if (!opts.Any(o => o.Kode.Equals(g.Key, StringComparison.OrdinalIgnoreCase)))
                opts.Add(new RekeningSiltapOption(g.Key, g.First().NamaRekening));
        }
        opts.Add(new RekeningSiltapOption("SEMUA", "Semua Rekening Siltap & Tunjangan (Gabungan)"));
        _siltapRekeningOptions = opts;

        SiltapCmbRekening.ItemsSource = _siltapRekeningOptions;
        SiltapCmbRekening.SelectedItem = prevRekKode is not null
            ? _siltapRekeningOptions.FirstOrDefault(o => o.Kode == prevRekKode) ?? _siltapRekeningOptions[0]
            : _siltapRekeningOptions[0];

        _isLoadingSiltap = false;
        ApplySiltapRekeningFilter();
    }

    private RekeningSiltapOption GetSelectedSiltapRekening() =>
        SiltapCmbRekening?.SelectedItem as RekeningSiltapOption
        ?? new RekeningSiltapOption("5.1.2.01.", "Penghasilan Tetap Perangkat Desa");

    private void ApplySiltapRekeningFilter()
    {
        if (!_isInitialized || GridSiltap is null) return;
        var selRek = GetSelectedSiltapRekening();

        var filtered = selRek.Kode == "SEMUA"
            ? _allSiltapItems
            : _allSiltapItems.Where(x => x.KodeRekening.Equals(selRek.Kode, StringComparison.OrdinalIgnoreCase)).ToList();

        GridSiltap.ItemsSource = filtered;

        var subSemula = filtered.Sum(x => x.AnggaranSemula);
        var grandSemula = _allSiltapItems.Sum(x => x.AnggaranSemula);
        TxtSiltapSubtotalRek.Text = $"Subtotal Rekening: Rp {subSemula.ToString("#,##0.00", FormatHelper.IdCulture)}";
        TxtSiltapGrandTotal.Text = $"Total Semua Rekening: Rp {grandSemula.ToString("#,##0.00", FormatHelper.IdCulture)}";

        SetSiltapFormMode(editing: false);
        if (filtered.Count > 0)
        {
            GridSiltap.SelectedIndex = 0;
            PopulateSiltapForm(filtered[0]);
        }
        else
        {
            ClearSiltapForm(selRek.Kode == "SEMUA" ? "5.1.2.01." : selRek.Kode);
        }
    }

    private void SiltapCmbRekening_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized || _isLoadingSiltap) return;
        ApplySiltapRekeningFilter();
    }

    private void GridSiltap_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized || _isLoadingSiltap || _isSiltapEditing) return;
        if (GridSiltap.SelectedItem is SiltapRabRinci item)
            PopulateSiltapForm(item);
    }

    private void PopulateSiltapForm(SiltapRabRinci item)
    {
        _isLoadingSiltap = true;
        _siltapEditingId = item.Id;
        TxtSiltapNoUrut.Text = item.NoUrut;
        TxtSiltapUraian.Text = item.Uraian;
        TxtSiltapCharCount.Text = $"{item.Uraian.Length}/50 Chr";
        TxtSiltapNamaPerangkat.Text = item.NamaPerangkat;
        TxtSiltapVol.Text = item.JumlahSatuan.ToString("0.##", CultureInfo.InvariantCulture);
        TxtSiltapSatuan.Text = item.Satuan;
        TxtSiltapHarga.Text = item.HargaSatuan.ToString("#,##0", FormatHelper.IdCulture);

        bool bedaPak = item.JumlahSatuanPak != item.JumlahSatuan || item.HargaSatuanPak != item.HargaSatuan;
        ChkSiltapModePak.IsChecked = bedaPak;
        PanelSiltapPakInputs.Visibility = bedaPak ? Visibility.Visible : Visibility.Collapsed;
        TxtSiltapVolPak.Text = item.JumlahSatuanPak.ToString("0.##", CultureInfo.InvariantCulture);
        TxtSiltapHargaPak.Text = item.HargaSatuanPak.ToString("#,##0", FormatHelper.IdCulture);

        foreach (ComboBoxItem ci in CmbSiltapSumber.Items)
        {
            if (string.Equals(ci.Tag?.ToString(), item.SumberDanaKode, StringComparison.OrdinalIgnoreCase))
            {
                CmbSiltapSumber.SelectedItem = ci;
                break;
            }
        }
        _isLoadingSiltap = false;
        RecalcSiltapFormSummary();
    }

    private void ClearSiltapForm(string kodeRekening)
    {
        _isLoadingSiltap = true;
        _siltapEditingId = 0;
        TxtSiltapNoUrut.Text = _db.GetNextNoUrutSiltap(kodeRekening);
        TxtSiltapUraian.Text = "";
        TxtSiltapCharCount.Text = "0/50 Chr";
        TxtSiltapNamaPerangkat.Text = "";
        TxtSiltapVol.Text = "12";
        TxtSiltapSatuan.Text = "Bulan";
        TxtSiltapHarga.Text = kodeRekening.StartsWith("5.1.2.02") ? "288.000" : "2.250.000";
        ChkSiltapModePak.IsChecked = false;
        PanelSiltapPakInputs.Visibility = Visibility.Collapsed;
        TxtSiltapVolPak.Text = "12";
        TxtSiltapHargaPak.Text = TxtSiltapHarga.Text;
        CmbSiltapSumber.SelectedIndex = 0;
        _isLoadingSiltap = false;
        RecalcSiltapFormSummary();
    }

    private void SetSiltapFormMode(bool editing, string statusText = "Mode: Lihat")
    {
        _isSiltapEditing = editing;
        TxtSiltapNoUrut.IsEnabled = editing;
        TxtSiltapUraian.IsEnabled = editing;
        TxtSiltapNamaPerangkat.IsEnabled = editing;
        TxtSiltapVol.IsEnabled = editing;
        TxtSiltapSatuan.IsEnabled = editing;
        TxtSiltapHarga.IsEnabled = editing;
        TxtSiltapVolPak.IsEnabled = editing;
        TxtSiltapHargaPak.IsEnabled = editing;
        ChkSiltapModePak.IsEnabled = editing;
        CmbSiltapSumber.IsEnabled = editing;

        BtnSiltapTambah.IsEnabled = !editing;
        BtnSiltapUbah.IsEnabled = !editing;
        BtnSiltapHapus.IsEnabled = !editing;
        BtnSiltapBatal.IsEnabled = editing;
        BtnSiltapSimpan.IsEnabled = editing;
        TxtSiltapFormStatus.Text = statusText;
    }

    private void TxtSiltapUraian_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitialized || TxtSiltapCharCount is null) return;
        TxtSiltapCharCount.Text = $"{TxtSiltapUraian.Text.Length}/50 Chr";
    }

    private void ChkSiltapModePak_Changed(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized || PanelSiltapPakInputs is null) return;
        var isPak = ChkSiltapModePak.IsChecked == true;
        PanelSiltapPakInputs.Visibility = isPak ? Visibility.Visible : Visibility.Collapsed;
        if (isPak && !_isLoadingSiltap)
        {
            TxtSiltapVolPak.Text = TxtSiltapVol.Text;
            TxtSiltapHargaPak.Text = TxtSiltapHarga.Text;
        }
        RecalcSiltapFormSummary();
    }

    private void SiltapCalcInput_Changed(object sender, TextChangedEventArgs e)
    {
        if (!_isInitialized || _isLoadingSiltap) return;
        RecalcSiltapFormSummary();
    }

    private void RecalcSiltapFormSummary()
    {
        if (!_isInitialized || TxtSiltapSumAnggaran is null) return;
        var vol = ParseDecimal(TxtSiltapVol.Text);
        var hrg = ParseRupiahInput(TxtSiltapHarga.Text);
        var anggaran = Math.Round(vol * hrg, 0, MidpointRounding.AwayFromZero);

        decimal pak;
        if (ChkSiltapModePak.IsChecked == true)
        {
            var volPak = ParseDecimal(TxtSiltapVolPak.Text);
            var hrgPak = ParseRupiahInput(TxtSiltapHargaPak.Text);
            pak = Math.Round(volPak * hrgPak, 0, MidpointRounding.AwayFromZero);
        }
        else
        {
            pak = anggaran;
        }

        var selisih = pak - anggaran;
        TxtSiltapSumAnggaran.Text = anggaran.ToString("#,##0.00", FormatHelper.IdCulture);
        TxtSiltapSumPak.Text = pak.ToString("#,##0.00", FormatHelper.IdCulture);
        TxtSiltapSumSelisih.Text = selisih.ToString("#,##0.00", FormatHelper.IdCulture);
    }

    private void BtnToggleSiltapMeta_Click(object sender, RoutedEventArgs e)
    {
        var show = PanelSiltapMeta.Visibility != Visibility.Visible;
        PanelSiltapMeta.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        BtnToggleSiltapMeta.Content = show ? "Detail RAB ▴" : "Detail RAB ▾";
    }

    private void BtnSaveSiltapHeader_Click(object sender, RoutedEventArgs e)
    {
        SaveCurrentSiltapHeader();
        MessageBox.Show("Informasi Header RAB Siltap berhasil disimpan.", "Berhasil", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void SaveCurrentSiltapHeader()
    {
        _siltapHeader.KodeKegiatan = SiltapTxtKodeKeg.Text.Trim();
        _siltapHeader.NamaKegiatan = SiltapTxtNamaKeg.Text.Trim();
        _siltapHeader.Bidang = SiltapTxtBidang.Text.Trim();
        _siltapHeader.SubBidang = SiltapTxtSubBidang.Text.Trim();
        _siltapHeader.WaktuPelaksanaan = SiltapTxtWaktu.Text.Trim();
        _siltapHeader.OutputKeluaran = SiltapTxtOutput.Text.Trim();
        _siltapHeader.NamaPka = SiltapTxtPka.Text.Trim();
        _db.SaveSiltapRabHeader(_siltapHeader);
    }

    private void BtnSiltapTambah_Click(object sender, RoutedEventArgs e)
    {
        var rek = GetSelectedSiltapRekening();
        if (rek.Kode == "SEMUA")
        {
            MessageBox.Show("Pilih salah satu rekening spesifik terlebih dahulu (misal 5.1.2.01. atau 5.1.2.02.) sebelum menambah rincian.",
                "Pilih Rekening", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        ClearSiltapForm(rek.Kode);
        SetSiltapFormMode(editing: true, statusText: $"Mode: Tambah Baru ({rek.Kode})");
        TxtSiltapUraian.Focus();
    }

    private void BtnSiltapUbah_Click(object sender, RoutedEventArgs e)
    {
        if (GridSiltap.SelectedItem is not SiltapRabRinci item)
        {
            MessageBox.Show("Pilih salah satu baris rincian Siltap terlebih dahulu.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        PopulateSiltapForm(item);
        SetSiltapFormMode(editing: true, statusText: $"Mode: Ubah No. {item.NoUrut}");
        TxtSiltapUraian.Focus();
    }

    private void BtnSiltapBatal_Click(object sender, RoutedEventArgs e)
    {
        SetSiltapFormMode(editing: false);
        if (GridSiltap.SelectedItem is SiltapRabRinci item)
            PopulateSiltapForm(item);
    }

    private void BtnSiltapSimpan_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtSiltapUraian.Text))
        {
            MessageBox.Show("Uraian rincian Siltap wajib diisi.", "Validasi", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SaveCurrentSiltapHeader();

        var existing = _siltapEditingId > 0 ? _allSiltapItems.FirstOrDefault(x => x.Id == _siltapEditingId) : null;
        var selRek = GetSelectedSiltapRekening();
        var kodeRek = existing is not null ? existing.KodeRekening : (selRek.Kode == "SEMUA" ? "5.1.2.01." : selRek.Kode);
        var namaRek = existing is not null ? existing.NamaRekening : (selRek.Kode == "SEMUA" ? "Penghasilan Tetap Perangkat Desa" : selRek.Nama);

        var vol = ParseDecimal(TxtSiltapVol.Text);
        var hrg = ParseRupiahInput(TxtSiltapHarga.Text);
        var isPak = ChkSiltapModePak.IsChecked == true;
        var volPak = isPak ? ParseDecimal(TxtSiltapVolPak.Text) : vol;
        var hrgPak = isPak ? ParseRupiahInput(TxtSiltapHargaPak.Text) : hrg;
        var sumberKode = (CmbSiltapSumber.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "ADD";

        var noUrut = TxtSiltapNoUrut.Text.Trim();
        if (int.TryParse(noUrut, out var noInt)) noUrut = noInt.ToString("00");
        if (string.IsNullOrWhiteSpace(noUrut)) noUrut = _db.GetNextNoUrutSiltap(kodeRek);

        var entity = new SiltapRabRinci
        {
            Id = _siltapEditingId,
            KodeRekening = kodeRek,
            NamaRekening = namaRek,
            NoUrut = noUrut,
            Uraian = TxtSiltapUraian.Text.Trim(),
            NamaPerangkat = TxtSiltapNamaPerangkat.Text.Trim(),
            SumberDanaKode = sumberKode,
            JumlahSatuan = vol,
            Satuan = string.IsNullOrWhiteSpace(TxtSiltapSatuan.Text) ? "Bulan" : TxtSiltapSatuan.Text.Trim(),
            HargaSatuan = hrg,
            JumlahSatuanPak = volPak,
            HargaSatuanPak = hrgPak
        };

        _db.SaveSiltapRabRinci(entity);
        SetSiltapFormMode(editing: false);
        RefreshSiltapView();
    }

    private void BtnSiltapHapus_Click(object sender, RoutedEventArgs e)
    {
        if (GridSiltap.SelectedItem is not SiltapRabRinci item)
        {
            MessageBox.Show("Pilih baris rincian Siltap yang ingin dihapus.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show($"Hapus rincian No. {item.NoUrut} \"{item.Uraian}\"?", "Konfirmasi Hapus",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        _db.DeleteSiltapRabRinci(item.Id);
        RefreshSiltapView();
    }

    private void BtnImportSiltapPdf_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Pilih File PDF RAB / Perubahan RAB Siltap dari Siskeudes",
            Filter = "PDF Siskeudes (*.pdf)|*.pdf"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var parsed = SiltapRabService.ParseFromSiskeudesPdf(dlg.FileName);
            if (parsed.Items.Count == 0)
            {
                MessageBox.Show("Tidak ditemukan baris rincian RAB Siltap pada file PDF tersebut. Pastikan PDF adalah hasil cetak RAB / Perubahan RAB dari Siskeudes.",
                    "Import PDF Siskeudes", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var rekCount = parsed.Items.Select(i => i.KodeRekening).Distinct().Count();
            var total = parsed.Items.Sum(i => i.AnggaranSemula);
            var infoDesa = string.IsNullOrWhiteSpace(parsed.NamaDesaTerdeteksi) ? "" : $"\nDesa terdeteksi: {parsed.NamaDesaTerdeteksi}";
            var confirm = MessageBox.Show(
                $"Berhasil membaca PDF Siskeudes!{infoDesa}\n" +
                $"• Kegiatan: {parsed.Header.KodeKegiatan} {parsed.Header.NamaKegiatan}\n" +
                $"• Jumlah Rekening: {rekCount} rekening\n" +
                $"• Jumlah Rincian: {parsed.Items.Count} baris\n" +
                $"• Total Anggaran: {FormatHelper.Rupiah(total)}\n\n" +
                $"Ganti seluruh data RAB Siltap saat ini dengan hasil import PDF ini?\n" +
                $"(Pilih 'No' untuk menambahkan tanpa menghapus data lama, atau 'Cancel' untuk batal.)",
                "Konfirmasi Import PDF Siskeudes",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (confirm == MessageBoxResult.Cancel) return;

            _db.SaveSiltapRabHeader(parsed.Header);
            if (confirm == MessageBoxResult.Yes)
            {
                _db.ReplaceAllSiltapRabRinci(parsed.Items);
            }
            else
            {
                foreach (var it in parsed.Items)
                    _db.SaveSiltapRabRinci(it);
            }

            // Opsional sinkron nama desa & tahun jika terdeteksi dan berbeda
            if (!string.IsNullOrWhiteSpace(parsed.NamaDesaTerdeteksi) &&
                !parsed.NamaDesaTerdeteksi.Equals(_profil.NamaDesa, StringComparison.OrdinalIgnoreCase))
            {
                if (MessageBox.Show($"Nama desa di PDF adalah \"{parsed.NamaDesaTerdeteksi}\". Perbarui Profil Desa di aplikasi agar sesuai dengan PDF ini?",
                    "Sinkron Nama Desa", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    _profil.NamaDesa = parsed.NamaDesaTerdeteksi;
                    if (parsed.TahunAnggaranTerdeteksi.HasValue)
                        _profil.TahunAnggaran = parsed.TahunAnggaranTerdeteksi.Value;
                    _db.SaveProfilDesa(_profil);
                }
            }

            ReloadAllData();
            MessageBox.Show($"Berhasil mengimport {parsed.Items.Count} baris rincian Siltap/Tunjangan dari PDF Siskeudes!",
                "Import Berhasil", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal membaca PDF Siskeudes: {ex.Message}", "Error Import PDF", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnSiltapCetakPdf_Click(object sender, RoutedEventArgs e)
    {
        if (_allSiltapItems.Count == 0)
        {
            MessageBox.Show("Belum ada data rincian Siltap untuk dicetak.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        SaveCurrentSiltapHeader();

        var isPak = ChkSiltapCetakPak.IsChecked == true;
        var dlg = new SaveFileDialog
        {
            Title = "Simpan RAB Siltap & Tunjangan PDF (Format Siskeudes)",
            Filter = "PDF Document (*.pdf)|*.pdf",
            FileName = $"RAB_Siltap_{FormatHelper.SanitizeFileName(_profil.NamaDesa)}_TA{_profil.TahunAnggaran}.pdf"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            SiltapRabService.GenerateSiltapRabPdf(dlg.FileName, _profil, _siltapHeader, _allSiltapItems, isPak, JenisKertas.F4);
            if (MessageBox.Show("File PDF RAB Siltap (format Siskeudes) berhasil dibuat!\nBuka file PDF sekarang?",
                "Cetak RAB Berhasil", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            {
                Process.Start(new ProcessStartInfo { FileName = dlg.FileName, UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal mencetak RAB PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnExportSiltapExcel_Click(object sender, RoutedEventArgs e)
    {
        if (_allSiltapItems.Count == 0)
        {
            MessageBox.Show("Belum ada data rincian Siltap untuk diexport.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        SaveCurrentSiltapHeader();

        var dlg = new SaveFileDialog
        {
            Title = "Export RAB Siltap & Tunjangan ke Excel",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = $"RAB_Siltap_{FormatHelper.SanitizeFileName(_profil.NamaDesa)}_TA{_profil.TahunAnggaran}.xlsx"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            SiltapRabService.ExportSiltapRabExcel(dlg.FileName, _profil, _siltapHeader, _allSiltapItems);
            if (MessageBox.Show("Export Excel RAB Siltap berhasil!\nBuka file sekarang?",
                "Export Berhasil", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
            {
                Process.Start(new ProcessStartInfo { FileName = dlg.FileName, UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal export Excel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnBuatSpjSiltap_Click(object sender, RoutedEventArgs e)
    {
        if (_allSiltapItems.Count == 0)
        {
            MessageBox.Show("Belum ada data rincian Siltap untuk dijadikan SPJ.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        SaveCurrentSiltapHeader();

        var selRek = GetSelectedSiltapRekening();
        var aktifItems = selRek.Kode == "SEMUA"
            ? _allSiltapItems
            : _allSiltapItems.Where(x => x.KodeRekening.Equals(selRek.Kode, StringComparison.OrdinalIgnoreCase)).ToList();

        var dlg = new BuatSpjSiltapDialog(selRek.Display, aktifItems, _allSiltapItems, _profil.TahunAnggaran) { Owner = this };
        if (dlg.ShowDialog() != true) return;

        var chosenItems = dlg.GunakanSemuaRekening ? _allSiltapItems : aktifItems;
        var spj = SiltapRabService.BuildMonthlySpjKegiatan(
            _profil,
            _siltapHeader,
            chosenItems,
            dlg.PeriodeBulan,
            dlg.JumlahBulan,
            dlg.TanggalPencairan,
            _allKegiatan.Count + 1);

        var savedId = _db.SaveKegiatan(spj);
        _db.SyncKegiatanToKas(_db.GetKegiatanById(savedId)!);
        ReloadAllData();

        SwitchPage("Generator");
        var match = _allKegiatan.FirstOrDefault(x => x.Id == savedId);
        if (match is not null) GenCmbKegiatan.SelectedItem = match;
        GenCmbPreviewDoc.SelectedIndex = (int)JenisDokumenSpj.DaftarHonorHok;

        MessageBox.Show($"SPJ Pencairan Siltap ({dlg.PeriodeBulan}) berhasil dibuat & dicatat ke BKU!\nSilakan cetak/export Kwitansi & Daftar Penerimaan Siltap di layar Generator.",
            "SPJ Siltap Siap Cetak", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ==================== AUTO-UPDATE CHECK ====================

    private async void BtnCheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        BtnCheckUpdateSidebar.IsEnabled = false;
        BtnCheckUpdateSidebar.Content = "Memeriksa...";
        try
        {
            var update = await _updater.CheckForUpdateAsync();
            if (update is not null)
            {
                var win = new UpdateWindow(_updater, update) { Owner = this };
                win.ShowDialog();
            }
            else
            {
                MessageBox.Show($"Aplikasi Anda sudah menggunakan versi terbaru (v{AppUpdaterService.GetCurrentVersion()}).",
                    "Sudah Versi Terbaru", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Tidak dapat memeriksa pembaruan saat ini: {ex.Message}", "Cek Pembaruan", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            BtnCheckUpdateSidebar.Content = "Cek Pembaruan";
            BtnCheckUpdateSidebar.IsEnabled = true;
        }
    }

    // ==================== HELPERS ====================

    private static void SelectComboByContent(ComboBox cb, string value)
    {
        foreach (ComboBoxItem item in cb.Items)
        {
            if (string.Equals(item.Content?.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                cb.SelectedItem = item;
                return;
            }
        }
    }

    private static decimal ParseDecimal(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0m;
        var s = raw.Trim().Replace("Rp", "", StringComparison.OrdinalIgnoreCase).Replace(" ", "");
        if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
            return val;
        if (decimal.TryParse(s, NumberStyles.Any, FormatHelper.IdCulture, out val))
            return val;
        return 0m;
    }

    private static decimal ParseRupiahInput(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0m;
        var s = raw.Trim().Replace("Rp", "", StringComparison.OrdinalIgnoreCase).Replace(" ", "");
        // Format Indonesia: titik pemisah ribuan (2.250.000 atau 2.250.000,00), koma desimal
        var normalized = s.Replace(".", "").Replace(",", ".");
        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var val) ? val : 0m;
    }

    private void OpenDeveloperGitHub_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/xdavion")
            {
                UseShellExecute = true
            });
        }
        catch { }
    }
}
