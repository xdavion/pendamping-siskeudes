using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using PendampingSiskiu.Models;

namespace PendampingSiskiu.Services;

public sealed class DatabaseService
{
    public string DatabasePath { get; }
    private string ConnectionString => $"Data Source={DatabasePath}";

    public DatabaseService(string? customPath = null)
    {
        if (!string.IsNullOrWhiteSpace(customPath))
        {
            DatabasePath = customPath;
        }
        else
        {
            var appData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PendampingSiskeudes");
            Directory.CreateDirectory(appData);
            DatabasePath = Path.Combine(appData, "siskeudes_spj.db");
        }

        InitializeDatabase();
        SeedDemoDataIfEmpty();
    }

    private SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection(ConnectionString);
        conn.Open();
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return conn;
    }

    private void InitializeDatabase()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS ProfilDesa (
                Id INTEGER PRIMARY KEY CHECK (Id = 1),
                NamaKabupaten TEXT NOT NULL,
                NamaKecamatan TEXT NOT NULL,
                NamaDesa TEXT NOT NULL,
                KodeDesa TEXT NOT NULL,
                AlamatDesa TEXT NOT NULL,
                KodePos TEXT NOT NULL,
                EmailDesa TEXT NOT NULL,
                TahunAnggaran INTEGER NOT NULL,
                NpwpDesa TEXT NOT NULL,
                NamaBank TEXT NOT NULL,
                NoRekeningDesa TEXT NOT NULL,
                NamaKepalaDesa TEXT NOT NULL,
                NamaSekdes TEXT NOT NULL,
                NamaKaurKeuangan TEXT NOT NULL,
                NamaPkaDefault TEXT NOT NULL,
                JabatanPkaDefault TEXT NOT NULL,
                NamaKetuaBpd TEXT NOT NULL,
                KotaPenandatanganan TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Penyedia (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                NamaUsaha TEXT NOT NULL,
                NamaPemilik TEXT NOT NULL,
                Alamat TEXT NOT NULL,
                Npwp TEXT NOT NULL,
                PunyaNpwp INTEGER NOT NULL,
                JenisUsaha TEXT NOT NULL,
                NoHp TEXT NOT NULL,
                NamaBank TEXT NOT NULL,
                NoRekening TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS KegiatanSpj (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                KodeKegiatan TEXT NOT NULL,
                NamaBidang TEXT NOT NULL,
                NamaKegiatan TEXT NOT NULL,
                KodeRekening TEXT NOT NULL,
                SumberDana TEXT NOT NULL,
                NomorSpp TEXT NOT NULL,
                NomorBukti TEXT NOT NULL,
                TanggalTransaksi TEXT NOT NULL,
                JenisBelanja INTEGER NOT NULL,
                UraianPembayaran TEXT NOT NULL,
                PenyediaId INTEGER NULL,
                NamaPenerima TEXT NOT NULL,
                JabatanPenerima TEXT NOT NULL,
                AlamatPenerima TEXT NOT NULL,
                NpwpPenerima TEXT NOT NULL,
                PunyaNpwp INTEGER NOT NULL,
                PelaksanaKegiatan TEXT NOT NULL,
                JabatanPka TEXT NOT NULL,
                NomorSuratUndangan TEXT NOT NULL,
                TanggalSuratUndangan TEXT NOT NULL,
                TanggalAcara TEXT NOT NULL,
                WaktuAcara TEXT NOT NULL,
                TempatAcara TEXT NOT NULL,
                PerihalAcara TEXT NOT NULL,
                NomorBeritaAcara TEXT NOT NULL,
                TanggalBeritaAcara TEXT NOT NULL,
                IsiBeritaAcara TEXT NOT NULL,
                TotalBruto REAL NOT NULL,
                KenaPpn INTEGER NOT NULL,
                TarifPpn REAL NOT NULL,
                PpnTermasukDalamHarga INTEGER NOT NULL,
                JenisPph INTEGER NOT NULL,
                TarifPph REAL NOT NULL,
                Dpp REAL NOT NULL,
                NominalPpn REAL NOT NULL,
                NominalPph REAL NOT NULL,
                TotalPajak REAL NOT NULL,
                TotalNetto REAL NOT NULL,
                KodeAkunPajakPpn TEXT NOT NULL,
                KodeJenisSetoranPpn TEXT NOT NULL,
                KodeAkunPajakPph TEXT NOT NULL,
                KodeJenisSetoranPph TEXT NOT NULL,
                NomorNtpn TEXT NOT NULL,
                TanggalSetorPajak TEXT NULL,
                StatusSpj INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS ItemBelanja (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                KegiatanId INTEGER NOT NULL,
                NoUrut INTEGER NOT NULL,
                NamaBarang TEXT NOT NULL,
                Spesifikasi TEXT NOT NULL,
                Volume REAL NOT NULL,
                Satuan TEXT NOT NULL,
                HargaSatuan REAL NOT NULL,
                FOREIGN KEY (KegiatanId) REFERENCES KegiatanSpj(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS PenerimaHonor (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                KegiatanId INTEGER NOT NULL,
                NoUrut INTEGER NOT NULL,
                Nama TEXT NOT NULL,
                JabatanUnsur TEXT NOT NULL,
                AlamatNik TEXT NOT NULL,
                JumlahHariJam REAL NOT NULL,
                SatuanHariJam TEXT NOT NULL,
                TarifSatuan REAL NOT NULL,
                GolonganStatus TEXT NOT NULL,
                TarifPph21Persen REAL NOT NULL,
                FOREIGN KEY (KegiatanId) REFERENCES KegiatanSpj(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS TransaksiKas (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Tanggal TEXT NOT NULL,
                NomorBukti TEXT NOT NULL,
                Uraian TEXT NOT NULL,
                KodeRekening TEXT NOT NULL,
                SumberDana TEXT NOT NULL,
                JenisKas TEXT NOT NULL,
                Penerimaan REAL NOT NULL,
                Pengeluaran REAL NOT NULL,
                KegiatanId INTEGER NULL,
                FOREIGN KEY (KegiatanId) REFERENCES KegiatanSpj(Id) ON DELETE SET NULL
            );

            CREATE TABLE IF NOT EXISTS SiltapRabHeader (
                Id INTEGER PRIMARY KEY CHECK (Id = 1),
                Bidang TEXT NOT NULL,
                SubBidang TEXT NOT NULL,
                KodeKegiatan TEXT NOT NULL,
                NamaKegiatan TEXT NOT NULL,
                WaktuPelaksanaan TEXT NOT NULL,
                OutputKeluaran TEXT NOT NULL,
                JenisApbdes TEXT NOT NULL,
                NamaPka TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SiltapRabRinci (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                KodeRekening TEXT NOT NULL,
                NamaRekening TEXT NOT NULL,
                NoUrut TEXT NOT NULL,
                Uraian TEXT NOT NULL,
                NamaPerangkat TEXT NOT NULL,
                SumberDanaKode TEXT NOT NULL,
                JumlahSatuan REAL NOT NULL,
                Satuan TEXT NOT NULL,
                HargaSatuan REAL NOT NULL,
                JumlahSatuanPak REAL NOT NULL,
                HargaSatuanPak REAL NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    private void SeedDemoDataIfEmpty()
    {
        using var conn = OpenConnection();
        using var check = conn.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM ProfilDesa;";
        if (Convert.ToInt32(check.ExecuteScalar()) == 0)
        {
            SaveProfilDesa(new ProfilDesa());
        }

        check.CommandText = "SELECT COUNT(*) FROM Penyedia;";
        if (Convert.ToInt32(check.ExecuteScalar()) == 0)
        {
            SavePenyedia(new Penyedia
            {
                NamaUsaha = "CV. Sumber Makmur Sejahtera",
                NamaPemilik = "Hendra Wijaya",
                Alamat = "Jl. Ahmad Yani No. 45, Sumberpucung, Malang",
                Npwp = "41.234.567.8-654.000",
                PunyaNpwp = true,
                JenisUsaha = "Material/Bangunan",
                NoHp = "081234567890",
                NamaBank = "Bank Jatim",
                NoRekening = "0049876543"
            });
            SavePenyedia(new Penyedia
            {
                NamaUsaha = "Toko ATK & Percetakan Nusantara",
                NamaPemilik = "Rina Kartika",
                Alamat = "Jl. Diponegoro No. 12, Sumberpucung",
                Npwp = "72.889.123.4-654.000",
                PunyaNpwp = true,
                JenisUsaha = "Toko/ATK",
                NoHp = "085612349876",
                NamaBank = "BRI",
                NoRekening = "1234-01-005678-50-1"
            });
            SavePenyedia(new Penyedia
            {
                NamaUsaha = "Dapur Catering Bu Sari",
                NamaPemilik = "Sari Wulandari",
                Alamat = "Dusun Krajan RT 02 RW 01, Sumberpucung",
                Npwp = "",
                PunyaNpwp = false,
                JenisUsaha = "Konsumsi/Catering",
                NoHp = "082198765432",
                NamaBank = "BRI",
                NoRekening = "1234-01-009911-53-2"
            });
        }

        check.CommandText = "SELECT COUNT(*) FROM KegiatanSpj;";
        if (Convert.ToInt32(check.ExecuteScalar()) == 0)
        {
            var year = DateTime.Now.Year;
            // Demo 1: Belanja Material Fisik > 2 Juta (Kena PPN 11% + PPh 22 1.5%)
            var k1 = new KegiatanSpj
            {
                KodeKegiatan = "02.03.05",
                NamaBidang = "Bidang Pelaksanaan Pembangunan Desa",
                NamaKegiatan = "Pembangunan Drainase Lingkungan RT 03 RW 02",
                KodeRekening = "5.3.5.02",
                SumberDana = "DDS",
                NomorSpp = $"0001/SPP/35.07.12.2001/{year}",
                NomorBukti = $"0001/KWT/{year}",
                TanggalTransaksi = new DateTime(year, 3, 18),
                JenisBelanja = JenisBelanja.ModalFisik,
                UraianPembayaran = "Pembayaran Belanja Bahan Material Pembangunan Drainase RT 03 RW 02 (Semen, Pasir, Batu Kali)",
                NamaPenerima = "CV. Sumber Makmur Sejahtera",
                JabatanPenerima = "Direktur / Penyedia Material",
                AlamatPenerima = "Jl. Ahmad Yani No. 45, Sumberpucung, Malang",
                NpwpPenerima = "41.234.567.8-654.000",
                PunyaNpwp = true,
                PelaksanaKegiatan = "BUDI SANTOSO",
                JabatanPka = "Kasi Kesejahteraan",
                NomorSuratUndangan = $"005/12/35.07.12.2001/{year}",
                TanggalSuratUndangan = new DateTime(year, 3, 15),
                TanggalAcara = new DateTime(year, 3, 18),
                WaktuAcara = "09.00 WIB s.d. Selesai",
                TempatAcara = "Lokasi Drainase RT 03 RW 02",
                PerihalAcara = "Pemeriksaan dan Serah Terima Material Pembangunan Drainase",
                NomorBeritaAcara = $"01/BA-ST/35.07.12.2001/{year}",
                TanggalBeritaAcara = new DateTime(year, 3, 18),
                IsiBeritaAcara = "Telah dilaksanakan pemeriksaan dan serah terima bahan material bangunan untuk Kegiatan Pembangunan Drainase Lingkungan RT 03 RW 02 dalam keadaan baik, cukup, dan sesuai RAB.",
                KenaPpn = true,
                TarifPpn = 11m,
                PpnTermasukDalamHarga = true,
                JenisPph = JenisPph.PPh22,
                TarifPph = 1.5m,
                StatusSpj = StatusSpj.SiapCetak,
                Items =
                [
                    new ItemBelanja { NoUrut = 1, NamaBarang = "Semen Portland 40 Kg", Spesifikasi = "SNI Gresik", Volume = 40, Satuan = "Sak", HargaSatuan = 62_000m },
                    new ItemBelanja { NoUrut = 2, NamaBarang = "Pasir Pasang Lumajang", Spesifikasi = "Kualitas Baik", Volume = 8, Satuan = "M3", HargaSatuan = 280_000m },
                    new ItemBelanja { NoUrut = 3, NamaBarang = "Batu Kali Belah", Spesifikasi = "Ukuran Sedang", Volume = 10, Satuan = "M3", HargaSatuan = 240_000m }
                ],
                PenerimaHonors =
                [
                    new PenerimaHonor { NoUrut = 1, Nama = "H. SUPRIYANTO, S.Sos", JabatanUnsur = "Kepala Desa", AlamatNik = "Desa Sumberpucung" },
                    new PenerimaHonor { NoUrut = 2, Nama = "BUDI SANTOSO", JabatanUnsur = "PKA / Kasi Kesejahteraan", AlamatNik = "Desa Sumberpucung" },
                    new PenerimaHonor { NoUrut = 3, Nama = "HENDRA WIJAYA", JabatanUnsur = "CV. Sumber Makmur Sejahtera", AlamatNik = "Sumberpucung" },
                    new PenerimaHonor { NoUrut = 4, Nama = "SUKARDI", JabatanUnsur = "Ketua RT 03 RW 02", AlamatNik = "Dusun Krajan" }
                ]
            };
            TaxCalculatorService.ApplyToKegiatan(k1);
            var id1 = SaveKegiatan(k1);

            // Demo 2: Honorarium & Rapat Musrenbangdes (PPh 21)
            var k2 = new KegiatanSpj
            {
                KodeKegiatan = "01.04.01",
                NamaBidang = "Bidang Penyelenggaraan Pemerintahan Desa",
                NamaKegiatan = "Penyelenggaraan Musyawarah Perencanaan Desa (Musrenbangdes)",
                KodeRekening = "5.2.1.04",
                SumberDana = "ADD",
                NomorSpp = $"0002/SPP/35.07.12.2001/{year}",
                NomorBukti = $"0002/KWT/{year}",
                TanggalTransaksi = new DateTime(year, 3, 22),
                JenisBelanja = JenisBelanja.HonorHok,
                UraianPembayaran = "Pembayaran Honorarium Narasumber dan Tim Pelaksana Musrenbangdes Tahun Anggaran " + year,
                NamaPenerima = "AHMAD FAUZI, S.AP (dkk - 4 Orang)",
                JabatanPenerima = "Ketua Tim Pelaksana",
                AlamatPenerima = "Kantor Desa Sumberpucung",
                NpwpPenerima = "",
                PunyaNpwp = true,
                PelaksanaKegiatan = "AHMAD FAUZI, S.AP",
                JabatanPka = "Sekretaris Desa",
                NomorSuratUndangan = $"005/18/35.07.12.2001/{year}",
                TanggalSuratUndangan = new DateTime(year, 3, 19),
                TanggalAcara = new DateTime(year, 3, 22),
                WaktuAcara = "08.30 WIB s.d. 13.00 WIB",
                TempatAcara = "Pendopo Balai Desa Sumberpucung",
                PerihalAcara = "Undangan Musyawarah Perencanaan Pembangunan Desa (Musrenbangdes)",
                NomorBeritaAcara = $"02/BA-MUSREN/35.07.12.2001/{year}",
                TanggalBeritaAcara = new DateTime(year, 3, 22),
                IsiBeritaAcara = "Telah dilaksanakan Musyawarah Perencanaan Pembangunan Desa (Musrenbangdes) yang dihadiri unsur Pemerintah Desa, BPD, RT/RW, dan Tokoh Masyarakat guna menyepakati prioritas kegiatan desa.",
                KenaPpn = false,
                TarifPpn = 0m,
                PpnTermasukDalamHarga = true,
                JenisPph = JenisPph.PPh21,
                TarifPph = 5m,
                StatusSpj = StatusSpj.Lengkap,
                PenerimaHonors =
                [
                    new PenerimaHonor { NoUrut = 1, Nama = "Drs. AGUS WIDODO, M.Si", JabatanUnsur = "Narasumber Kecamatan (PNS Gol IV)", AlamatNik = "Kec. Sumberpucung", JumlahHariJam = 1, SatuanHariJam = "OK", TarifSatuan = 700_000m, GolonganStatus = "PNS Gol IV", TarifPph21Persen = 15m },
                    new PenerimaHonor { NoUrut = 2, Nama = "BAMBANG HERMANTO, S.Sos", JabatanUnsur = "Pendamping Desa (PNS Gol III)", AlamatNik = "Sumberpucung", JumlahHariJam = 1, SatuanHariJam = "OK", TarifSatuan = 500_000m, GolonganStatus = "PNS Gol III", TarifPph21Persen = 5m },
                    new PenerimaHonor { NoUrut = 3, Nama = "AHMAD FAUZI, S.AP", JabatanUnsur = "Moderator / Sekdes", AlamatNik = "Desa Sumberpucung", JumlahHariJam = 1, SatuanHariJam = "OK", TarifSatuan = 350_000m, GolonganStatus = "Non-PNS (Umum)", TarifPph21Persen = 5m },
                    new PenerimaHonor { NoUrut = 4, Nama = "DEWI LESTARI", JabatanUnsur = "Notulen / Operator", AlamatNik = "Desa Sumberpucung", JumlahHariJam = 1, SatuanHariJam = "OK", TarifSatuan = 250_000m, GolonganStatus = "Pekerja HOK (≤ PTKP)", TarifPph21Persen = 0m }
                ]
            };
            TaxCalculatorService.ApplyToKegiatan(k2);
            var id2 = SaveKegiatan(k2);

            // Seed Buku Kas Umum (Penerimaan pencairan + pengeluaran dari 2 SPJ)
            SaveTransaksiKas(new TransaksiKas
            {
                Tanggal = new DateTime(year, 3, 10),
                NomorBukti = $"0001/BKM/{year}",
                Uraian = "Penerimaan Transfer Dana Desa (DDS) Tahap I Tahun Anggaran " + year,
                KodeRekening = "4.2.1.01",
                SumberDana = "DDS",
                JenisKas = "Bank",
                Penerimaan = 125_000_000m,
                Pengeluaran = 0m
            });
            SaveTransaksiKas(new TransaksiKas
            {
                Tanggal = new DateTime(year, 3, 12),
                NomorBukti = $"0002/BKM/{year}",
                Uraian = "Pencairan Alokasi Dana Desa (ADD) Triwulan I ke Kas Tunai",
                KodeRekening = "4.2.3.01",
                SumberDana = "ADD",
                JenisKas = "Tunai",
                Penerimaan = 35_000_000m,
                Pengeluaran = 0m
            });

            SyncKegiatanToKas(GetKegiatanById(id1)!);
            SyncKegiatanToKas(GetKegiatanById(id2)!);
        }

        check.CommandText = "SELECT COUNT(*) FROM SiltapRabHeader;";
        if (Convert.ToInt32(check.ExecuteScalar()) == 0)
        {
            SaveSiltapRabHeader(new SiltapRabHeader());
        }

        check.CommandText = "SELECT COUNT(*) FROM SiltapRabRinci;";
        if (Convert.ToInt32(check.ExecuteScalar()) == 0)
        {
            var defaultSiltap = new[]
            {
                ("5.1.2.01.", "Penghasilan Tetap Perangkat Desa", "01", "Penghasilan Tetap Sekretaris Desa", 2_500_000m),
                ("5.1.2.01.", "Penghasilan Tetap Perangkat Desa", "02", "Penghasilan Tetap Kaur Tata Usaha dan Umum", 2_250_000m),
                ("5.1.2.01.", "Penghasilan Tetap Perangkat Desa", "03", "Penghasilan Tetap Kaur Keuangan", 2_250_000m),
                ("5.1.2.01.", "Penghasilan Tetap Perangkat Desa", "04", "Penghasilan Tetap Kaur Perencanaan", 2_250_000m),
                ("5.1.2.01.", "Penghasilan Tetap Perangkat Desa", "05", "Penghasilan Tetap Kasi Pemerintahan", 2_250_000m),
                ("5.1.2.01.", "Penghasilan Tetap Perangkat Desa", "06", "Penghasilan Tetap Kasi Kesejahteraan", 2_250_000m),
                ("5.1.2.01.", "Penghasilan Tetap Perangkat Desa", "07", "Penghasilan Tetap Kasi Pelayanan", 2_250_000m),
                ("5.1.2.02.", "Tunjangan Perangkat Desa", "01", "Sekretaris Desa", 384_000m),
                ("5.1.2.02.", "Tunjangan Perangkat Desa", "02", "Kaur Tata Usaha dan Umum", 288_000m),
                ("5.1.2.02.", "Tunjangan Perangkat Desa", "03", "Kaur Keuangan", 288_000m),
                ("5.1.2.02.", "Tunjangan Perangkat Desa", "04", "Kaur Perencanaan", 288_000m),
                ("5.1.2.02.", "Tunjangan Perangkat Desa", "05", "Kasi Pemerintahan", 288_000m),
                ("5.1.2.02.", "Tunjangan Perangkat Desa", "06", "Kasi Kesejahteraan", 288_000m),
                ("5.1.2.02.", "Tunjangan Perangkat Desa", "07", "Kasi Pelayanan", 288_000m)
            };
            foreach (var (rek, nrek, no, ur, hrg) in defaultSiltap)
            {
                SaveSiltapRabRinci(new SiltapRabRinci
                {
                    KodeRekening = rek,
                    NamaRekening = nrek,
                    NoUrut = no,
                    Uraian = ur,
                    SumberDanaKode = "ADD",
                    JumlahSatuan = 12,
                    Satuan = "Bulan",
                    HargaSatuan = hrg,
                    JumlahSatuanPak = 12,
                    HargaSatuanPak = hrg
                });
            }
        }
    }

    public ProfilDesa GetProfilDesa()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM ProfilDesa WHERE Id = 1;";
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return new ProfilDesa();
        return new ProfilDesa
        {
            Id = r.GetInt32(0),
            NamaKabupaten = r.GetString(1),
            NamaKecamatan = r.GetString(2),
            NamaDesa = r.GetString(3),
            KodeDesa = r.GetString(4),
            AlamatDesa = r.GetString(5),
            KodePos = r.GetString(6),
            EmailDesa = r.GetString(7),
            TahunAnggaran = r.GetInt32(8),
            NpwpDesa = r.GetString(9),
            NamaBank = r.GetString(10),
            NoRekeningDesa = r.GetString(11),
            NamaKepalaDesa = r.GetString(12),
            NamaSekdes = r.GetString(13),
            NamaKaurKeuangan = r.GetString(14),
            NamaPkaDefault = r.GetString(15),
            JabatanPkaDefault = r.GetString(16),
            NamaKetuaBpd = r.GetString(17),
            KotaPenandatanganan = r.GetString(18)
        };
    }

    public void SaveProfilDesa(ProfilDesa p)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO ProfilDesa (
                Id, NamaKabupaten, NamaKecamatan, NamaDesa, KodeDesa, AlamatDesa, KodePos, EmailDesa,
                TahunAnggaran, NpwpDesa, NamaBank, NoRekeningDesa, NamaKepalaDesa, NamaSekdes,
                NamaKaurKeuangan, NamaPkaDefault, JabatanPkaDefault, NamaKetuaBpd, KotaPenandatanganan
            ) VALUES (
                1, $kab, $kec, $desa, $kode, $alamat, $pos, $email,
                $tahun, $npwp, $bank, $rek, $kades, $sekdes,
                $kaur, $pka, $jpka, $bpd, $kota
            )
            ON CONFLICT(Id) DO UPDATE SET
                NamaKabupaten = excluded.NamaKabupaten,
                NamaKecamatan = excluded.NamaKecamatan,
                NamaDesa = excluded.NamaDesa,
                KodeDesa = excluded.KodeDesa,
                AlamatDesa = excluded.AlamatDesa,
                KodePos = excluded.KodePos,
                EmailDesa = excluded.EmailDesa,
                TahunAnggaran = excluded.TahunAnggaran,
                NpwpDesa = excluded.NpwpDesa,
                NamaBank = excluded.NamaBank,
                NoRekeningDesa = excluded.NoRekeningDesa,
                NamaKepalaDesa = excluded.NamaKepalaDesa,
                NamaSekdes = excluded.NamaSekdes,
                NamaKaurKeuangan = excluded.NamaKaurKeuangan,
                NamaPkaDefault = excluded.NamaPkaDefault,
                JabatanPkaDefault = excluded.JabatanPkaDefault,
                NamaKetuaBpd = excluded.NamaKetuaBpd,
                KotaPenandatanganan = excluded.KotaPenandatanganan;
            """;
        cmd.Parameters.AddWithValue("$kab", p.NamaKabupaten);
        cmd.Parameters.AddWithValue("$kec", p.NamaKecamatan);
        cmd.Parameters.AddWithValue("$desa", p.NamaDesa);
        cmd.Parameters.AddWithValue("$kode", p.KodeDesa);
        cmd.Parameters.AddWithValue("$alamat", p.AlamatDesa);
        cmd.Parameters.AddWithValue("$pos", p.KodePos);
        cmd.Parameters.AddWithValue("$email", p.EmailDesa);
        cmd.Parameters.AddWithValue("$tahun", p.TahunAnggaran);
        cmd.Parameters.AddWithValue("$npwp", p.NpwpDesa);
        cmd.Parameters.AddWithValue("$bank", p.NamaBank);
        cmd.Parameters.AddWithValue("$rek", p.NoRekeningDesa);
        cmd.Parameters.AddWithValue("$kades", p.NamaKepalaDesa);
        cmd.Parameters.AddWithValue("$sekdes", p.NamaSekdes);
        cmd.Parameters.AddWithValue("$kaur", p.NamaKaurKeuangan);
        cmd.Parameters.AddWithValue("$pka", p.NamaPkaDefault);
        cmd.Parameters.AddWithValue("$jpka", p.JabatanPkaDefault);
        cmd.Parameters.AddWithValue("$bpd", p.NamaKetuaBpd);
        cmd.Parameters.AddWithValue("$kota", p.KotaPenandatanganan);
        cmd.ExecuteNonQuery();
    }

    public List<Penyedia> GetAllPenyedia()
    {
        var list = new List<Penyedia>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Penyedia ORDER BY NamaUsaha;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Penyedia
            {
                Id = r.GetInt32(0),
                NamaUsaha = r.GetString(1),
                NamaPemilik = r.GetString(2),
                Alamat = r.GetString(3),
                Npwp = r.GetString(4),
                PunyaNpwp = r.GetInt32(5) == 1,
                JenisUsaha = r.GetString(6),
                NoHp = r.GetString(7),
                NamaBank = r.GetString(8),
                NoRekening = r.GetString(9)
            });
        }
        return list;
    }

    public int SavePenyedia(Penyedia p)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        if (p.Id == 0)
        {
            cmd.CommandText = """
                INSERT INTO Penyedia (NamaUsaha, NamaPemilik, Alamat, Npwp, PunyaNpwp, JenisUsaha, NoHp, NamaBank, NoRekening)
                VALUES ($u, $p, $a, $n, $pn, $j, $hp, $b, $r);
                SELECT last_insert_rowid();
                """;
        }
        else
        {
            cmd.CommandText = """
                UPDATE Penyedia SET
                    NamaUsaha = $u, NamaPemilik = $p, Alamat = $a, Npwp = $n, PunyaNpwp = $pn,
                    JenisUsaha = $j, NoHp = $hp, NamaBank = $b, NoRekening = $r
                WHERE Id = $id;
                SELECT $id;
                """;
            cmd.Parameters.AddWithValue("$id", p.Id);
        }
        cmd.Parameters.AddWithValue("$u", p.NamaUsaha);
        cmd.Parameters.AddWithValue("$p", p.NamaPemilik);
        cmd.Parameters.AddWithValue("$a", p.Alamat);
        cmd.Parameters.AddWithValue("$n", p.Npwp);
        cmd.Parameters.AddWithValue("$pn", p.PunyaNpwp ? 1 : 0);
        cmd.Parameters.AddWithValue("$j", p.JenisUsaha);
        cmd.Parameters.AddWithValue("$hp", p.NoHp);
        cmd.Parameters.AddWithValue("$b", p.NamaBank);
        cmd.Parameters.AddWithValue("$r", p.NoRekening);
        p.Id = Convert.ToInt32(cmd.ExecuteScalar());
        return p.Id;
    }

    public void DeletePenyedia(int id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Penyedia WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public List<KegiatanSpj> GetAllKegiatan()
    {
        var list = new List<KegiatanSpj>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM KegiatanSpj ORDER BY TanggalTransaksi DESC, Id DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(ReadKegiatan(r));
        }

        foreach (var k in list)
        {
            k.Items = GetItemsByKegiatan(conn, k.Id);
            k.PenerimaHonors = GetHonorsByKegiatan(conn, k.Id);
        }
        return list;
    }

    public KegiatanSpj? GetKegiatanById(int id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM KegiatanSpj WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        var k = ReadKegiatan(r);
        r.Close();
        k.Items = GetItemsByKegiatan(conn, k.Id);
        k.PenerimaHonors = GetHonorsByKegiatan(conn, k.Id);
        return k;
    }

    private static KegiatanSpj ReadKegiatan(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        KodeKegiatan = r.GetString(1),
        NamaBidang = r.GetString(2),
        NamaKegiatan = r.GetString(3),
        KodeRekening = r.GetString(4),
        SumberDana = r.GetString(5),
        NomorSpp = r.GetString(6),
        NomorBukti = r.GetString(7),
        TanggalTransaksi = ParseDate(r.GetString(8)),
        JenisBelanja = (JenisBelanja)r.GetInt32(9),
        UraianPembayaran = r.GetString(10),
        PenyediaId = r.IsDBNull(11) ? null : r.GetInt32(11),
        NamaPenerima = r.GetString(12),
        JabatanPenerima = r.GetString(13),
        AlamatPenerima = r.GetString(14),
        NpwpPenerima = r.GetString(15),
        PunyaNpwp = r.GetInt32(16) == 1,
        PelaksanaKegiatan = r.GetString(17),
        JabatanPka = r.GetString(18),
        NomorSuratUndangan = r.GetString(19),
        TanggalSuratUndangan = ParseDate(r.GetString(20)),
        TanggalAcara = ParseDate(r.GetString(21)),
        WaktuAcara = r.GetString(22),
        TempatAcara = r.GetString(23),
        PerihalAcara = r.GetString(24),
        NomorBeritaAcara = r.GetString(25),
        TanggalBeritaAcara = ParseDate(r.GetString(26)),
        IsiBeritaAcara = r.GetString(27),
        TotalBruto = Convert.ToDecimal(r.GetDouble(28)),
        KenaPpn = r.GetInt32(29) == 1,
        TarifPpn = Convert.ToDecimal(r.GetDouble(30)),
        PpnTermasukDalamHarga = r.GetInt32(31) == 1,
        JenisPph = (JenisPph)r.GetInt32(32),
        TarifPph = Convert.ToDecimal(r.GetDouble(33)),
        Dpp = Convert.ToDecimal(r.GetDouble(34)),
        NominalPpn = Convert.ToDecimal(r.GetDouble(35)),
        NominalPph = Convert.ToDecimal(r.GetDouble(36)),
        TotalPajak = Convert.ToDecimal(r.GetDouble(37)),
        TotalNetto = Convert.ToDecimal(r.GetDouble(38)),
        KodeAkunPajakPpn = r.GetString(39),
        KodeJenisSetoranPpn = r.GetString(40),
        KodeAkunPajakPph = r.GetString(41),
        KodeJenisSetoranPph = r.GetString(42),
        NomorNtpn = r.GetString(43),
        TanggalSetorPajak = r.IsDBNull(44) ? null : ParseDate(r.GetString(44)),
        StatusSpj = (StatusSpj)r.GetInt32(45),
        CreatedAt = ParseDateTime(r.GetString(46)),
        UpdatedAt = ParseDateTime(r.GetString(47))
    };

    private static List<ItemBelanja> GetItemsByKegiatan(SqliteConnection conn, int kegiatanId)
    {
        var items = new List<ItemBelanja>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM ItemBelanja WHERE KegiatanId = $kid ORDER BY NoUrut, Id;";
        cmd.Parameters.AddWithValue("$kid", kegiatanId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            items.Add(new ItemBelanja
            {
                Id = r.GetInt32(0),
                KegiatanId = r.GetInt32(1),
                NoUrut = r.GetInt32(2),
                NamaBarang = r.GetString(3),
                Spesifikasi = r.GetString(4),
                Volume = Convert.ToDecimal(r.GetDouble(5)),
                Satuan = r.GetString(6),
                HargaSatuan = Convert.ToDecimal(r.GetDouble(7))
            });
        }
        return items;
    }

    private static List<PenerimaHonor> GetHonorsByKegiatan(SqliteConnection conn, int kegiatanId)
    {
        var list = new List<PenerimaHonor>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM PenerimaHonor WHERE KegiatanId = $kid ORDER BY NoUrut, Id;";
        cmd.Parameters.AddWithValue("$kid", kegiatanId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new PenerimaHonor
            {
                Id = r.GetInt32(0),
                KegiatanId = r.GetInt32(1),
                NoUrut = r.GetInt32(2),
                Nama = r.GetString(3),
                JabatanUnsur = r.GetString(4),
                AlamatNik = r.GetString(5),
                JumlahHariJam = Convert.ToDecimal(r.GetDouble(6)),
                SatuanHariJam = r.GetString(7),
                TarifSatuan = Convert.ToDecimal(r.GetDouble(8)),
                GolonganStatus = r.GetString(9),
                TarifPph21Persen = Convert.ToDecimal(r.GetDouble(10))
            });
        }
        return list;
    }

    public int SaveKegiatan(KegiatanSpj k)
    {
        TaxCalculatorService.ApplyToKegiatan(k);
        k.UpdatedAt = DateTime.Now;
        if (k.Id == 0) k.CreatedAt = DateTime.Now;

        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;

        if (k.Id == 0)
        {
            cmd.CommandText = """
                INSERT INTO KegiatanSpj (
                    KodeKegiatan, NamaBidang, NamaKegiatan, KodeRekening, SumberDana, NomorSpp, NomorBukti,
                    TanggalTransaksi, JenisBelanja, UraianPembayaran, PenyediaId, NamaPenerima, JabatanPenerima,
                    AlamatPenerima, NpwpPenerima, PunyaNpwp, PelaksanaKegiatan, JabatanPka,
                    NomorSuratUndangan, TanggalSuratUndangan, TanggalAcara, WaktuAcara, TempatAcara, PerihalAcara,
                    NomorBeritaAcara, TanggalBeritaAcara, IsiBeritaAcara,
                    TotalBruto, KenaPpn, TarifPpn, PpnTermasukDalamHarga, JenisPph, TarifPph,
                    Dpp, NominalPpn, NominalPph, TotalPajak, TotalNetto,
                    KodeAkunPajakPpn, KodeJenisSetoranPpn, KodeAkunPajakPph, KodeJenisSetoranPph,
                    NomorNtpn, TanggalSetorPajak, StatusSpj, CreatedAt, UpdatedAt
                ) VALUES (
                    $kk, $nb, $nk, $kr, $sd, $spp, $nbk,
                    $tgl, $jb, $ur, $pid, $np, $jp,
                    $ap, $npwp, $pnpwp, $pka, $jpka,
                    $nsu, $tsu, $ta, $wa, $tpa, $pa,
                    $nba, $tba, $iba,
                    $bruto, $kppn, $tppn, $incppn, $jpph, $tpph,
                    $dpp, $nppn, $npph, $tpjk, $netto,
                    $kapppn, $kjsppn, $kappph, $kjspph,
                    $ntpn, $tsetor, $st, $cat, $uat
                );
                SELECT last_insert_rowid();
                """;
        }
        else
        {
            cmd.CommandText = """
                UPDATE KegiatanSpj SET
                    KodeKegiatan=$kk, NamaBidang=$nb, NamaKegiatan=$nk, KodeRekening=$kr, SumberDana=$sd,
                    NomorSpp=$spp, NomorBukti=$nbk, TanggalTransaksi=$tgl, JenisBelanja=$jb, UraianPembayaran=$ur,
                    PenyediaId=$pid, NamaPenerima=$np, JabatanPenerima=$jp, AlamatPenerima=$ap, NpwpPenerima=$npwp,
                    PunyaNpwp=$pnpwp, PelaksanaKegiatan=$pka, JabatanPka=$jpka,
                    NomorSuratUndangan=$nsu, TanggalSuratUndangan=$tsu, TanggalAcara=$ta, WaktuAcara=$wa,
                    TempatAcara=$tpa, PerihalAcara=$pa, NomorBeritaAcara=$nba, TanggalBeritaAcara=$tba, IsiBeritaAcara=$iba,
                    TotalBruto=$bruto, KenaPpn=$kppn, TarifPpn=$tppn, PpnTermasukDalamHarga=$incppn,
                    JenisPph=$jpph, TarifPph=$tpph, Dpp=$dpp, NominalPpn=$nppn, NominalPph=$npph,
                    TotalPajak=$tpjk, TotalNetto=$netto,
                    KodeAkunPajakPpn=$kapppn, KodeJenisSetoranPpn=$kjsppn, KodeAkunPajakPph=$kappph, KodeJenisSetoranPph=$kjspph,
                    NomorNtpn=$ntpn, TanggalSetorPajak=$tsetor, StatusSpj=$st, UpdatedAt=$uat
                WHERE Id=$id;
                SELECT $id;
                """;
            cmd.Parameters.AddWithValue("$id", k.Id);
        }

        cmd.Parameters.AddWithValue("$kk", k.KodeKegiatan);
        cmd.Parameters.AddWithValue("$nb", k.NamaBidang);
        cmd.Parameters.AddWithValue("$nk", k.NamaKegiatan);
        cmd.Parameters.AddWithValue("$kr", k.KodeRekening);
        cmd.Parameters.AddWithValue("$sd", k.SumberDana);
        cmd.Parameters.AddWithValue("$spp", k.NomorSpp);
        cmd.Parameters.AddWithValue("$nbk", k.NomorBukti);
        cmd.Parameters.AddWithValue("$tgl", k.TanggalTransaksi.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$jb", (int)k.JenisBelanja);
        cmd.Parameters.AddWithValue("$ur", k.UraianPembayaran);
        cmd.Parameters.AddWithValue("$pid", k.PenyediaId.HasValue ? k.PenyediaId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$np", k.NamaPenerima);
        cmd.Parameters.AddWithValue("$jp", k.JabatanPenerima);
        cmd.Parameters.AddWithValue("$ap", k.AlamatPenerima);
        cmd.Parameters.AddWithValue("$npwp", k.NpwpPenerima);
        cmd.Parameters.AddWithValue("$pnpwp", k.PunyaNpwp ? 1 : 0);
        cmd.Parameters.AddWithValue("$pka", k.PelaksanaKegiatan);
        cmd.Parameters.AddWithValue("$jpka", k.JabatanPka);
        cmd.Parameters.AddWithValue("$nsu", k.NomorSuratUndangan);
        cmd.Parameters.AddWithValue("$tsu", k.TanggalSuratUndangan.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$ta", k.TanggalAcara.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$wa", k.WaktuAcara);
        cmd.Parameters.AddWithValue("$tpa", k.TempatAcara);
        cmd.Parameters.AddWithValue("$pa", k.PerihalAcara);
        cmd.Parameters.AddWithValue("$nba", k.NomorBeritaAcara);
        cmd.Parameters.AddWithValue("$tba", k.TanggalBeritaAcara.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$iba", k.IsiBeritaAcara);
        cmd.Parameters.AddWithValue("$bruto", (double)k.TotalBruto);
        cmd.Parameters.AddWithValue("$kppn", k.KenaPpn ? 1 : 0);
        cmd.Parameters.AddWithValue("$tppn", (double)k.TarifPpn);
        cmd.Parameters.AddWithValue("$incppn", k.PpnTermasukDalamHarga ? 1 : 0);
        cmd.Parameters.AddWithValue("$jpph", (int)k.JenisPph);
        cmd.Parameters.AddWithValue("$tpph", (double)k.TarifPph);
        cmd.Parameters.AddWithValue("$dpp", (double)k.Dpp);
        cmd.Parameters.AddWithValue("$nppn", (double)k.NominalPpn);
        cmd.Parameters.AddWithValue("$npph", (double)k.NominalPph);
        cmd.Parameters.AddWithValue("$tpjk", (double)k.TotalPajak);
        cmd.Parameters.AddWithValue("$netto", (double)k.TotalNetto);
        cmd.Parameters.AddWithValue("$kapppn", k.KodeAkunPajakPpn);
        cmd.Parameters.AddWithValue("$kjsppn", k.KodeJenisSetoranPpn);
        cmd.Parameters.AddWithValue("$kappph", k.KodeAkunPajakPph);
        cmd.Parameters.AddWithValue("$kjspph", k.KodeJenisSetoranPph);
        cmd.Parameters.AddWithValue("$ntpn", k.NomorNtpn);
        cmd.Parameters.AddWithValue("$tsetor", k.TanggalSetorPajak.HasValue ? k.TanggalSetorPajak.Value.ToString("yyyy-MM-dd") : DBNull.Value);
        cmd.Parameters.AddWithValue("$st", (int)k.StatusSpj);
        cmd.Parameters.AddWithValue("$cat", k.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("$uat", k.UpdatedAt.ToString("O"));

        k.Id = Convert.ToInt32(cmd.ExecuteScalar());

        // Replace items
        using (var delItems = conn.CreateCommand())
        {
            delItems.Transaction = tx;
            delItems.CommandText = "DELETE FROM ItemBelanja WHERE KegiatanId = $kid;";
            delItems.Parameters.AddWithValue("$kid", k.Id);
            delItems.ExecuteNonQuery();
        }
        int itemNo = 1;
        foreach (var item in k.Items.Where(i => !string.IsNullOrWhiteSpace(i.NamaBarang)))
        {
            item.NoUrut = itemNo++;
            using var ins = conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO ItemBelanja (KegiatanId, NoUrut, NamaBarang, Spesifikasi, Volume, Satuan, HargaSatuan)
                VALUES ($kid, $no, $nb, $sp, $vol, $sat, $hrg);
                """;
            ins.Parameters.AddWithValue("$kid", k.Id);
            ins.Parameters.AddWithValue("$no", item.NoUrut);
            ins.Parameters.AddWithValue("$nb", item.NamaBarang);
            ins.Parameters.AddWithValue("$sp", item.Spesifikasi);
            ins.Parameters.AddWithValue("$vol", (double)item.Volume);
            ins.Parameters.AddWithValue("$sat", item.Satuan);
            ins.Parameters.AddWithValue("$hrg", (double)item.HargaSatuan);
            ins.ExecuteNonQuery();
        }

        // Replace honors / peserta
        using (var delHon = conn.CreateCommand())
        {
            delHon.Transaction = tx;
            delHon.CommandText = "DELETE FROM PenerimaHonor WHERE KegiatanId = $kid;";
            delHon.Parameters.AddWithValue("$kid", k.Id);
            delHon.ExecuteNonQuery();
        }
        int honNo = 1;
        foreach (var h in k.PenerimaHonors.Where(p => !string.IsNullOrWhiteSpace(p.Nama)))
        {
            h.NoUrut = honNo++;
            using var ins = conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO PenerimaHonor (KegiatanId, NoUrut, Nama, JabatanUnsur, AlamatNik, JumlahHariJam, SatuanHariJam, TarifSatuan, GolonganStatus, TarifPph21Persen)
                VALUES ($kid, $no, $nm, $jb, $al, $jh, $sh, $ts, $gs, $tp);
                """;
            ins.Parameters.AddWithValue("$kid", k.Id);
            ins.Parameters.AddWithValue("$no", h.NoUrut);
            ins.Parameters.AddWithValue("$nm", h.Nama);
            ins.Parameters.AddWithValue("$jb", h.JabatanUnsur);
            ins.Parameters.AddWithValue("$al", h.AlamatNik);
            ins.Parameters.AddWithValue("$jh", (double)h.JumlahHariJam);
            ins.Parameters.AddWithValue("$sh", h.SatuanHariJam);
            ins.Parameters.AddWithValue("$ts", (double)h.TarifSatuan);
            ins.Parameters.AddWithValue("$gs", h.GolonganStatus);
            ins.Parameters.AddWithValue("$tp", (double)h.TarifPph21Persen);
            ins.ExecuteNonQuery();
        }

        tx.Commit();
        return k.Id;
    }

    public void DeleteKegiatan(int id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM KegiatanSpj WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public List<TransaksiKas> GetAllTransaksiKas(string? filterJenisKas = null, string? filterSumberDana = null)
    {
        var list = new List<TransaksiKas>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM TransaksiKas ORDER BY Tanggal ASC, Id ASC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new TransaksiKas
            {
                Id = r.GetInt32(0),
                Tanggal = ParseDate(r.GetString(1)),
                NomorBukti = r.GetString(2),
                Uraian = r.GetString(3),
                KodeRekening = r.GetString(4),
                SumberDana = r.GetString(5),
                JenisKas = r.GetString(6),
                Penerimaan = Convert.ToDecimal(r.GetDouble(7)),
                Pengeluaran = Convert.ToDecimal(r.GetDouble(8)),
                KegiatanId = r.IsDBNull(9) ? null : r.GetInt32(9)
            });
        }

        IEnumerable<TransaksiKas> filtered = list;
        if (!string.IsNullOrWhiteSpace(filterJenisKas) && filterJenisKas != "Semua")
            filtered = filtered.Where(t => t.JenisKas.Equals(filterJenisKas, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(filterSumberDana) && filterSumberDana != "Semua")
            filtered = filtered.Where(t => t.SumberDana.Equals(filterSumberDana, StringComparison.OrdinalIgnoreCase));

        var result = filtered.ToList();
        decimal saldo = 0m;
        foreach (var t in result)
        {
            saldo += t.Penerimaan - t.Pengeluaran;
            t.SaldoBerjalan = saldo;
        }
        return result;
    }

    public int SaveTransaksiKas(TransaksiKas t)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        if (t.Id == 0)
        {
            cmd.CommandText = """
                INSERT INTO TransaksiKas (Tanggal, NomorBukti, Uraian, KodeRekening, SumberDana, JenisKas, Penerimaan, Pengeluaran, KegiatanId)
                VALUES ($tgl, $nb, $ur, $kr, $sd, $jk, $in, $out, $kid);
                SELECT last_insert_rowid();
                """;
        }
        else
        {
            cmd.CommandText = """
                UPDATE TransaksiKas SET
                    Tanggal=$tgl, NomorBukti=$nb, Uraian=$ur, KodeRekening=$kr, SumberDana=$sd,
                    JenisKas=$jk, Penerimaan=$in, Pengeluaran=$out, KegiatanId=$kid
                WHERE Id=$id;
                SELECT $id;
                """;
            cmd.Parameters.AddWithValue("$id", t.Id);
        }
        cmd.Parameters.AddWithValue("$tgl", t.Tanggal.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$nb", t.NomorBukti);
        cmd.Parameters.AddWithValue("$ur", t.Uraian);
        cmd.Parameters.AddWithValue("$kr", t.KodeRekening);
        cmd.Parameters.AddWithValue("$sd", t.SumberDana);
        cmd.Parameters.AddWithValue("$jk", t.JenisKas);
        cmd.Parameters.AddWithValue("$in", (double)t.Penerimaan);
        cmd.Parameters.AddWithValue("$out", (double)t.Pengeluaran);
        cmd.Parameters.AddWithValue("$kid", t.KegiatanId.HasValue ? t.KegiatanId.Value : DBNull.Value);
        t.Id = Convert.ToInt32(cmd.ExecuteScalar());
        return t.Id;
    }

    public void DeleteTransaksiKas(int id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM TransaksiKas WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void SyncKegiatanToKas(KegiatanSpj k, string jenisKas = "Tunai")
    {
        using var conn = OpenConnection();
        using var del = conn.CreateCommand();
        del.CommandText = "DELETE FROM TransaksiKas WHERE KegiatanId = $kid;";
        del.Parameters.AddWithValue("$kid", k.Id);
        del.ExecuteNonQuery();

        // 1. Pengeluaran belanja bruto
        SaveTransaksiKas(new TransaksiKas
        {
            Tanggal = k.TanggalTransaksi,
            NomorBukti = k.NomorBukti,
            Uraian = $"Belanja: {k.UraianPembayaran}",
            KodeRekening = k.KodeRekening,
            SumberDana = k.SumberDana,
            JenisKas = jenisKas,
            Penerimaan = 0m,
            Pengeluaran = k.TotalBruto,
            KegiatanId = k.Id
        });

        // 2. Pungut pajak (jika ada) -> masuk kas titipan pajak
        if (k.TotalPajak > 0)
        {
            SaveTransaksiKas(new TransaksiKas
            {
                Tanggal = k.TanggalTransaksi,
                NomorBukti = k.NomorBukti + "-PJK",
                Uraian = $"Pungutan Pajak ({(k.NominalPpn > 0 ? "PPN " : "")}{(k.NominalPph > 0 ? k.JenisPphLabel : "")}) - {k.NamaKegiatan}",
                KodeRekening = "7.1.1",
                SumberDana = k.SumberDana,
                JenisKas = jenisKas,
                Penerimaan = k.TotalPajak,
                Pengeluaran = 0m,
                KegiatanId = k.Id
            });

            if (!string.IsNullOrWhiteSpace(k.NomorNtpn) || k.TanggalSetorPajak.HasValue)
            {
                SaveTransaksiKas(new TransaksiKas
                {
                    Tanggal = k.TanggalSetorPajak ?? k.TanggalTransaksi,
                    NomorBukti = string.IsNullOrWhiteSpace(k.NomorNtpn) ? k.NomorBukti + "-SSP" : k.NomorNtpn,
                    Uraian = $"Penyetoran Pajak ke Kas Negara - {k.NamaKegiatan}",
                    KodeRekening = "7.1.2",
                    SumberDana = k.SumberDana,
                    JenisKas = jenisKas,
                    Penerimaan = 0m,
                    Pengeluaran = k.TotalPajak,
                    KegiatanId = k.Id
                });
            }
        }
    }

    public int SyncAllKegiatanToKas()
    {
        var all = GetAllKegiatan();
        foreach (var k in all)
        {
            SyncKegiatanToKas(k);
        }
        return all.Count;
    }

    public void BackupDatabase(string targetPath)
    {
        File.Copy(DatabasePath, targetPath, overwrite: true);
    }

    // ==================== SILTAP & TUNJANGAN (RAB RINCI) ====================

    public SiltapRabHeader GetSiltapRabHeader()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM SiltapRabHeader WHERE Id = 1;";
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return new SiltapRabHeader();
        return new SiltapRabHeader
        {
            Id = r.GetInt32(0),
            Bidang = r.GetString(1),
            SubBidang = r.GetString(2),
            KodeKegiatan = r.GetString(3),
            NamaKegiatan = r.GetString(4),
            WaktuPelaksanaan = r.GetString(5),
            OutputKeluaran = r.GetString(6),
            JenisApbdes = r.GetString(7),
            NamaPka = r.GetString(8)
        };
    }

    public void SaveSiltapRabHeader(SiltapRabHeader h)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO SiltapRabHeader (Id, Bidang, SubBidang, KodeKegiatan, NamaKegiatan, WaktuPelaksanaan, OutputKeluaran, JenisApbdes, NamaPka)
            VALUES (1, $bid, $sub, $kk, $nk, $wkt, $out, $jns, $pka)
            ON CONFLICT(Id) DO UPDATE SET
                Bidang = excluded.Bidang,
                SubBidang = excluded.SubBidang,
                KodeKegiatan = excluded.KodeKegiatan,
                NamaKegiatan = excluded.NamaKegiatan,
                WaktuPelaksanaan = excluded.WaktuPelaksanaan,
                OutputKeluaran = excluded.OutputKeluaran,
                JenisApbdes = excluded.JenisApbdes,
                NamaPka = excluded.NamaPka;
            """;
        cmd.Parameters.AddWithValue("$bid", h.Bidang);
        cmd.Parameters.AddWithValue("$sub", h.SubBidang);
        cmd.Parameters.AddWithValue("$kk", h.KodeKegiatan);
        cmd.Parameters.AddWithValue("$nk", h.NamaKegiatan);
        cmd.Parameters.AddWithValue("$wkt", h.WaktuPelaksanaan);
        cmd.Parameters.AddWithValue("$out", h.OutputKeluaran);
        cmd.Parameters.AddWithValue("$jns", h.JenisApbdes);
        cmd.Parameters.AddWithValue("$pka", h.NamaPka);
        cmd.ExecuteNonQuery();
    }

    public List<SiltapRabRinci> GetAllSiltapRabRinci(string? filterKodeRekening = null)
    {
        var list = new List<SiltapRabRinci>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        if (string.IsNullOrWhiteSpace(filterKodeRekening) || filterKodeRekening == "SEMUA")
        {
            cmd.CommandText = "SELECT * FROM SiltapRabRinci ORDER BY KodeRekening ASC, CAST(NoUrut AS INTEGER) ASC, NoUrut ASC, Id ASC;";
        }
        else
        {
            cmd.CommandText = "SELECT * FROM SiltapRabRinci WHERE KodeRekening = $rek ORDER BY CAST(NoUrut AS INTEGER) ASC, NoUrut ASC, Id ASC;";
            cmd.Parameters.AddWithValue("$rek", filterKodeRekening);
        }

        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new SiltapRabRinci
            {
                Id = r.GetInt32(0),
                KodeRekening = r.GetString(1),
                NamaRekening = r.GetString(2),
                NoUrut = r.GetString(3),
                Uraian = r.GetString(4),
                NamaPerangkat = r.GetString(5),
                SumberDanaKode = r.GetString(6),
                JumlahSatuan = Convert.ToDecimal(r.GetDouble(7)),
                Satuan = r.GetString(8),
                HargaSatuan = Convert.ToDecimal(r.GetDouble(9)),
                JumlahSatuanPak = Convert.ToDecimal(r.GetDouble(10)),
                HargaSatuanPak = Convert.ToDecimal(r.GetDouble(11))
            });
        }
        return list;
    }

    public int SaveSiltapRabRinci(SiltapRabRinci item)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        if (item.Id == 0)
        {
            cmd.CommandText = """
                INSERT INTO SiltapRabRinci (
                    KodeRekening, NamaRekening, NoUrut, Uraian, NamaPerangkat,
                    SumberDanaKode, JumlahSatuan, Satuan, HargaSatuan, JumlahSatuanPak, HargaSatuanPak
                ) VALUES ($kr, $nr, $no, $ur, $np, $sd, $js, $sat, $hs, $jsp, $hsp);
                SELECT last_insert_rowid();
                """;
        }
        else
        {
            cmd.CommandText = """
                UPDATE SiltapRabRinci SET
                    KodeRekening=$kr, NamaRekening=$nr, NoUrut=$no, Uraian=$ur, NamaPerangkat=$np,
                    SumberDanaKode=$sd, JumlahSatuan=$js, Satuan=$sat, HargaSatuan=$hs,
                    JumlahSatuanPak=$jsp, HargaSatuanPak=$hsp
                WHERE Id=$id;
                SELECT $id;
                """;
            cmd.Parameters.AddWithValue("$id", item.Id);
        }

        cmd.Parameters.AddWithValue("$kr", item.KodeRekening);
        cmd.Parameters.AddWithValue("$nr", item.NamaRekening);
        cmd.Parameters.AddWithValue("$no", item.NoUrut);
        cmd.Parameters.AddWithValue("$ur", item.Uraian);
        cmd.Parameters.AddWithValue("$np", item.NamaPerangkat);
        cmd.Parameters.AddWithValue("$sd", item.SumberDanaKode);
        cmd.Parameters.AddWithValue("$js", (double)item.JumlahSatuan);
        cmd.Parameters.AddWithValue("$sat", item.Satuan);
        cmd.Parameters.AddWithValue("$hs", (double)item.HargaSatuan);
        cmd.Parameters.AddWithValue("$jsp", (double)item.JumlahSatuanPak);
        cmd.Parameters.AddWithValue("$hsp", (double)item.HargaSatuanPak);
        item.Id = Convert.ToInt32(cmd.ExecuteScalar());
        return item.Id;
    }

    public void DeleteSiltapRabRinci(int id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM SiltapRabRinci WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void ReplaceAllSiltapRabRinci(IEnumerable<SiltapRabRinci> items)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        using (var del = conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM SiltapRabRinci;";
            del.ExecuteNonQuery();
        }
        foreach (var item in items)
        {
            using var ins = conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = """
                INSERT INTO SiltapRabRinci (
                    KodeRekening, NamaRekening, NoUrut, Uraian, NamaPerangkat,
                    SumberDanaKode, JumlahSatuan, Satuan, HargaSatuan, JumlahSatuanPak, HargaSatuanPak
                ) VALUES ($kr, $nr, $no, $ur, $np, $sd, $js, $sat, $hs, $jsp, $hsp);
                """;
            ins.Parameters.AddWithValue("$kr", item.KodeRekening);
            ins.Parameters.AddWithValue("$nr", item.NamaRekening);
            ins.Parameters.AddWithValue("$no", item.NoUrut);
            ins.Parameters.AddWithValue("$ur", item.Uraian);
            ins.Parameters.AddWithValue("$np", item.NamaPerangkat);
            ins.Parameters.AddWithValue("$sd", item.SumberDanaKode);
            ins.Parameters.AddWithValue("$js", (double)item.JumlahSatuan);
            ins.Parameters.AddWithValue("$sat", item.Satuan);
            ins.Parameters.AddWithValue("$hs", (double)item.HargaSatuan);
            ins.Parameters.AddWithValue("$jsp", (double)item.JumlahSatuanPak);
            ins.Parameters.AddWithValue("$hsp", (double)item.HargaSatuanPak);
            ins.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public string GetNextNoUrutSiltap(string kodeRekening)
    {
        var items = GetAllSiltapRabRinci(kodeRekening);
        int max = 0;
        foreach (var it in items)
        {
            if (int.TryParse(it.NoUrut.Trim().TrimEnd('.'), out var n) && n > max)
                max = n;
        }
        return (max + 1).ToString("00");
    }

    private static DateTime ParseDate(string s) =>
        DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
            ? dt
            : DateTime.TryParse(s, out dt) ? dt : DateTime.Today;

    private static DateTime ParseDateTime(string s) =>
        DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt)
            ? dt
            : DateTime.Now;
}
