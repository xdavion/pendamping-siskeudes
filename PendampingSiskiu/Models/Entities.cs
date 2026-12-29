namespace PendampingSiskiu.Models;

public enum JenisBelanja
{
    BarangJasa,
    HonorHok,
    PerjalananDinas,
    ModalFisik
}

public enum JenisPph
{
    None,
    PPh21,
    PPh22,
    PPh23,
    PPhFinal4Ayat2
}

public enum StatusSpj
{
    Draft,
    SiapCetak,
    Lengkap
}

public enum JenisKertas
{
    F4,
    A4
}

public enum JenisDokumenSpj
{
    Kwitansi,
    NotaBelanja,
    DaftarHadir,
    DaftarHonorHok,
    BeritaAcara,
    SuratUndangan,
    FakturPajak
}

public class ProfilDesa
{
    public int Id { get; set; } = 1;
    public string NamaKabupaten { get; set; } = "KABUPATEN MALANG";
    public string NamaKecamatan { get; set; } = "KECAMATAN SUMBERPUCUNG";
    public string NamaDesa { get; set; } = "DESA SUMBERPUCUNG";
    public string KodeDesa { get; set; } = "35.07.12.2001";
    public string AlamatDesa { get; set; } = "Jl. Raya Desa No. 01, Sumberpucung, Malang";
    public string KodePos { get; set; } = "65165";
    public string EmailDesa { get; set; } = "pemdes@desasumberpucung.desa.id";
    public int TahunAnggaran { get; set; } = DateTime.Now.Year;
    public string NpwpDesa { get; set; } = "00.123.456.7-654.000";
    public string NamaBank { get; set; } = "Bank Jatim";
    public string NoRekeningDesa { get; set; } = "0041234567";
    public string NamaKepalaDesa { get; set; } = "H. SUPRIYANTO, S.Sos";
    public string NamaSekdes { get; set; } = "AHMAD FAUZI, S.AP";
    public string NamaKaurKeuangan { get; set; } = "SITI AMINAH, S.E";
    public string NamaPkaDefault { get; set; } = "BUDI SANTOSO";
    public string JabatanPkaDefault { get; set; } = "Kasi Kesejahteraan";
    public string NamaKetuaBpd { get; set; } = "DRS. H. MASHUDI";
    public string KotaPenandatanganan { get; set; } = "Sumberpucung";
}

public class Penyedia
{
    public int Id { get; set; }
    public string NamaUsaha { get; set; } = "";
    public string NamaPemilik { get; set; } = "";
    public string Alamat { get; set; } = "";
    public string Npwp { get; set; } = "";
    public bool PunyaNpwp { get; set; }
    public string JenisUsaha { get; set; } = "Toko/ATK";
    public string NoHp { get; set; } = "";
    public string NamaBank { get; set; } = "";
    public string NoRekening { get; set; } = "";

    public string DisplayLabel => string.IsNullOrWhiteSpace(NamaPemilik)
        ? NamaUsaha
        : $"{NamaUsaha} ({NamaPemilik})";
}

public class KegiatanSpj
{
    public int Id { get; set; }
    public string KodeKegiatan { get; set; } = "01.01.01";
    public string NamaBidang { get; set; } = "Bidang Penyelenggaraan Pemerintahan Desa";
    public string NamaKegiatan { get; set; } = "";
    public string KodeRekening { get; set; } = "5.1.2.01";
    public string SumberDana { get; set; } = "DDS";
    public string NomorSpp { get; set; } = "";
    public string NomorBukti { get; set; } = "";
    public DateTime TanggalTransaksi { get; set; } = DateTime.Today;
    public JenisBelanja JenisBelanja { get; set; } = JenisBelanja.BarangJasa;
    public string UraianPembayaran { get; set; } = "";

    public int? PenyediaId { get; set; }
    public string NamaPenerima { get; set; } = "";
    public string JabatanPenerima { get; set; } = "Penyedia Barang/Jasa";
    public string AlamatPenerima { get; set; } = "";
    public string NpwpPenerima { get; set; } = "";
    public bool PunyaNpwp { get; set; }

    public string PelaksanaKegiatan { get; set; } = "";
    public string JabatanPka { get; set; } = "Kasi Pemerintahan";

    // Data Undangan & Berita Acara
    public string NomorSuratUndangan { get; set; } = "";
    public DateTime TanggalSuratUndangan { get; set; } = DateTime.Today.AddDays(-2);
    public DateTime TanggalAcara { get; set; } = DateTime.Today;
    public string WaktuAcara { get; set; } = "09.00 WIB s.d. Selesai";
    public string TempatAcara { get; set; } = "Balai Desa";
    public string PerihalAcara { get; set; } = "";
    public string NomorBeritaAcara { get; set; } = "";
    public DateTime TanggalBeritaAcara { get; set; } = DateTime.Today;
    public string IsiBeritaAcara { get; set; } = "";

    // Keuangan & Pajak
    public decimal TotalBruto { get; set; }
    public bool KenaPpn { get; set; }
    public decimal TarifPpn { get; set; } = 11m;
    public bool PpnTermasukDalamHarga { get; set; } = true;
    public JenisPph JenisPph { get; set; } = JenisPph.None;
    public decimal TarifPph { get; set; }
    public decimal Dpp { get; set; }
    public decimal NominalPpn { get; set; }
    public decimal NominalPph { get; set; }
    public decimal TotalPajak { get; set; }
    public decimal TotalNetto { get; set; }

    public string KodeAkunPajakPpn { get; set; } = "411211";
    public string KodeJenisSetoranPpn { get; set; } = "920";
    public string KodeAkunPajakPph { get; set; } = "";
    public string KodeJenisSetoranPph { get; set; } = "";
    public string NomorNtpn { get; set; } = "";
    public DateTime? TanggalSetorPajak { get; set; }

    public StatusSpj StatusSpj { get; set; } = StatusSpj.SiapCetak;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public List<ItemBelanja> Items { get; set; } = new();
    public List<PenerimaHonor> PenerimaHonors { get; set; } = new();

    public string JenisBelanjaLabel => JenisBelanja switch
    {
        JenisBelanja.BarangJasa => "Barang & Jasa",
        JenisBelanja.HonorHok => "Honor / HOK",
        JenisBelanja.PerjalananDinas => "Perjalanan / Rapat",
        JenisBelanja.ModalFisik => "Belanja Modal / Fisik",
        _ => "Lainnya"
    };

    public string JenisPphLabel => JenisPph switch
    {
        JenisPph.PPh21 => "PPh Pasal 21",
        JenisPph.PPh22 => "PPh Pasal 22",
        JenisPph.PPh23 => "PPh Pasal 23",
        JenisPph.PPhFinal4Ayat2 => "PPh Final Ps. 4(2)",
        _ => "Bebas PPh"
    };

    public string StatusLabel => StatusSpj switch
    {
        StatusSpj.Draft => "Draft",
        StatusSpj.SiapCetak => "Siap Cetak",
        StatusSpj.Lengkap => "SPJ Lengkap",
        _ => "Draft"
    };

    public string RingkasanDisplay => $"{NomorBukti} - {NamaKegiatan}";
}

public class ItemBelanja
{
    public int Id { get; set; }
    public int KegiatanId { get; set; }
    public int NoUrut { get; set; }
    public string NamaBarang { get; set; } = "";
    public string Spesifikasi { get; set; } = "";
    public decimal Volume { get; set; } = 1;
    public string Satuan { get; set; } = "Unit";
    public decimal HargaSatuan { get; set; }
    public decimal Jumlah => Math.Round(Volume * HargaSatuan, 0, MidpointRounding.AwayFromZero);
}

public class PenerimaHonor
{
    public int Id { get; set; }
    public int KegiatanId { get; set; }
    public int NoUrut { get; set; }
    public string Nama { get; set; } = "";
    public string JabatanUnsur { get; set; } = "";
    public string AlamatNik { get; set; } = "";
    public decimal JumlahHariJam { get; set; } = 1;
    public string SatuanHariJam { get; set; } = "OH";
    public decimal TarifSatuan { get; set; }
    public string GolonganStatus { get; set; } = "Non-PNS";
    public decimal TarifPph21Persen { get; set; }
    public decimal JumlahBruto => Math.Round(JumlahHariJam * TarifSatuan, 0, MidpointRounding.AwayFromZero);
    public decimal PotonganPph21 => Math.Round(JumlahBruto * TarifPph21Persen / 100m, 0, MidpointRounding.AwayFromZero);
    public decimal JumlahDiterima => JumlahBruto - PotonganPph21;
}

public class TransaksiKas
{
    public int Id { get; set; }
    public DateTime Tanggal { get; set; } = DateTime.Today;
    public string NomorBukti { get; set; } = "";
    public string Uraian { get; set; } = "";
    public string KodeRekening { get; set; } = "";
    public string SumberDana { get; set; } = "DDS";
    public string JenisKas { get; set; } = "Tunai"; // Tunai | Bank
    public decimal Penerimaan { get; set; }
    public decimal Pengeluaran { get; set; }
    public int? KegiatanId { get; set; }

    // Computed in view
    public decimal SaldoBerjalan { get; set; }
}

public class ImportPreviewRow
{
    public bool Dipilih { get; set; } = true;
    public int BarisExcel { get; set; }
    public string KodeKegiatan { get; set; } = "";
    public string NamaBidang { get; set; } = "";
    public string NamaKegiatan { get; set; } = "";
    public string KodeRekening { get; set; } = "";
    public string SumberDana { get; set; } = "DDS";
    public string NomorSpp { get; set; } = "";
    public string NomorBukti { get; set; } = "";
    public DateTime Tanggal { get; set; } = DateTime.Today;
    public string Uraian { get; set; } = "";
    public string Penerima { get; set; } = "";
    public decimal NilaiBruto { get; set; }
    public string JenisBelanjaText { get; set; } = "Barang & Jasa";
    public string CatatanValidasi { get; set; } = "Siap import";
}

public class SiltapRabHeader
{
    public int Id { get; set; } = 1;
    public string Bidang { get; set; } = "1. BIDANG PENYELENGGARAN PEMERINTAHAN DESA";
    public string SubBidang { get; set; } = "1.1.";
    public string KodeKegiatan { get; set; } = "1.1.02.";
    public string NamaKegiatan { get; set; } = "Penyediaan Penghasilan Tetap dan Tunjangan Perangkat Desa";
    public string WaktuPelaksanaan { get; set; } = "12 Bulan";
    public string OutputKeluaran { get; set; } = "Gaji Perangkat Desa";
    public string JenisApbdes { get; set; } = "APBDes";
    public string NamaPka { get; set; } = "";
}

public class SiltapRabRinci
{
    public int Id { get; set; }
    public string KodeRekening { get; set; } = "5.1.2.01.";
    public string NamaRekening { get; set; } = "Penghasilan Tetap Perangkat Desa";
    public string NoUrut { get; set; } = "01";
    public string Uraian { get; set; } = "";
    public string NamaPerangkat { get; set; } = "";
    public string SumberDanaKode { get; set; } = "ADD";
    public decimal JumlahSatuan { get; set; } = 12;
    public string Satuan { get; set; } = "Bulan";
    public decimal HargaSatuan { get; set; }
    public decimal JumlahSatuanPak { get; set; } = 12;
    public decimal HargaSatuanPak { get; set; }

    public decimal AnggaranSemula => Math.Round(JumlahSatuan * HargaSatuan, 0, MidpointRounding.AwayFromZero);
    public decimal AnggaranPak => Math.Round(JumlahSatuanPak * HargaSatuanPak, 0, MidpointRounding.AwayFromZero);
    public decimal SelisihPak => AnggaranPak - AnggaranSemula;
    public string VolumeSemulaDisplay => $"{JumlahSatuan:0.##} {Satuan}";
    public string VolumePakDisplay => $"{JumlahSatuanPak:0.##} {Satuan}";

    public string SumberDanaNama => SumberDanaKode.ToUpperInvariant() switch
    {
        "ADD" => "Alokasi Dana Desa",
        "DDS" => "Dana Desa",
        "PAD" => "Pendapatan Asli Desa",
        "PBH" => "Bagi Hasil Pajak dan Retribusi",
        "PBP" => "Bantuan Keuangan Provinsi",
        "PBK" => "Bantuan Keuangan Kabupaten",
        _ => "Lain-Lain"
    };

    public static string KodeFromSumberNama(string text)
    {
        var t = (text ?? "").Trim().ToUpperInvariant();
        if (t.StartsWith("ADD") || t.Contains("ALOKASI DANA DESA")) return "ADD";
        if (t.StartsWith("DDS") || t.Contains("DANA DESA")) return "DDS";
        if (t.StartsWith("PAD") || t.Contains("PENDAPATAN ASLI")) return "PAD";
        if (t.StartsWith("PBH") || t.Contains("BAGI HASIL")) return "PBH";
        if (t.StartsWith("PBP") || t.Contains("PROVINSI")) return "PBP";
        if (t.StartsWith("PBK") || t.Contains("KABUPATEN")) return "PBK";
        return string.IsNullOrWhiteSpace(t) ? "ADD" : t.Length <= 4 ? t : "DLL";
    }
}

public sealed record RekeningSiltapOption(string Kode, string Nama)
{
    public string Display => $"{Kode} {Nama}";
}
