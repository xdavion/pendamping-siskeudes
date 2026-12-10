using System.Globalization;
using ClosedXML.Excel;
using PendampingSiskiu.Helpers;
using PendampingSiskiu.Models;

namespace PendampingSiskiu.Services;

public static class SpjExcelService
{
    public static void GenerateImportTemplate(string outputPath)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Import_Siskeudes");

        var headers = new[]
        {
            "Kode Kegiatan", "Bidang", "Nama Kegiatan", "Kode Rekening", "Sumber Dana",
            "No SPP", "No Bukti", "Tanggal (YYYY-MM-DD)", "Jenis Belanja",
            "Uraian Pembayaran", "Penerima / Toko", "Nilai Bruto"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        // Contoh 2 baris pengisian
        ws.Cell(2, 1).Value = "01.01.02";
        ws.Cell(2, 2).Value = "Bidang Penyelenggaraan Pemerintahan Desa";
        ws.Cell(2, 3).Value = "Penyediaan Operasional Pemerintah Desa (ATK)";
        ws.Cell(2, 4).Value = "5.2.1.01";
        ws.Cell(2, 5).Value = "ADD";
        ws.Cell(2, 6).Value = $"0003/SPP/35.07.12.2001/{DateTime.Now.Year}";
        ws.Cell(2, 7).Value = $"0003/KWT/{DateTime.Now.Year}";
        ws.Cell(2, 8).Value = DateTime.Today.ToString("yyyy-MM-dd");
        ws.Cell(2, 9).Value = "Barang & Jasa";
        ws.Cell(2, 10).Value = "Pembelian Kertas HVS, Tinta Printer, dan Map Snelhecter Triwulan I";
        ws.Cell(2, 11).Value = "Toko ATK & Percetakan Nusantara";
        ws.Cell(2, 12).Value = 2850000;

        ws.Cell(3, 1).Value = "02.04.01";
        ws.Cell(3, 2).Value = "Bidang Pelaksanaan Pembangunan Desa";
        ws.Cell(3, 3).Value = "Penyelenggaraan Posyandu Balita & Lansia";
        ws.Cell(3, 4).Value = "5.2.1.06";
        ws.Cell(3, 5).Value = "DDS";
        ws.Cell(3, 6).Value = $"0004/SPP/35.07.12.2001/{DateTime.Now.Year}";
        ws.Cell(3, 7).Value = $"0004/KWT/{DateTime.Now.Year}";
        ws.Cell(3, 8).Value = DateTime.Today.ToString("yyyy-MM-dd");
        ws.Cell(3, 9).Value = "Barang & Jasa";
        ws.Cell(3, 10).Value = "Belanja Konsumsi PMT Posyandu 5 Pos Bulan Maret";
        ws.Cell(3, 11).Value = "Dapur Catering Bu Sari";
        ws.Cell(3, 12).Value = 1750000;

        ws.Column(12).Style.NumberFormat.Format = "#,##0";
        ws.Columns().AdjustToContents();
        wb.SaveAs(outputPath);
    }

    public static List<ImportPreviewRow> ParseExcelForImport(string filePath)
    {
        var results = new List<ImportPreviewRow>();
        using var wb = new XLWorkbook(filePath);
        var ws = wb.Worksheets.First();
        var range = ws.RangeUsed();
        if (range is null) return results;

        // Cari baris header (baris pertama yang punya kata "kegiatan" atau "uraian" atau "nilai/jumlah")
        int headerRow = range.FirstRow().RowNumber();
        int maxScan = Math.Min(headerRow + 10, range.LastRow().RowNumber());
        for (int r = headerRow; r <= maxScan; r++)
        {
            var rowTexts = Enumerable.Range(1, range.ColumnCount())
                .Select(c => ws.Cell(r, c).GetString().Trim().ToLowerInvariant())
                .ToList();
            if (rowTexts.Any(t => t.Contains("kegiatan") || t.Contains("uraian") || t.Contains("rekening") || t.Contains("jumlah") || t.Contains("nilai")))
            {
                headerRow = r;
                break;
            }
        }

        int colCount = range.LastColumn().ColumnNumber();
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int c = 1; c <= colCount; c++)
        {
            var h = ws.Cell(headerRow, c).GetString().Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(h)) continue;
            if (!map.ContainsKey("kode_keg") && (h.Contains("kode keg") || h == "kd_keg" || h == "kode")) map["kode_keg"] = c;
            else if (!map.ContainsKey("bidang") && h.Contains("bidang")) map["bidang"] = c;
            else if (!map.ContainsKey("nama_keg") && (h.Contains("nama keg") || h == "kegiatan")) map["nama_keg"] = c;
            else if (!map.ContainsKey("kode_rek") && (h.Contains("rek") || h == "kd_rincian")) map["kode_rek"] = c;
            else if (!map.ContainsKey("sumber") && (h.Contains("sumber") || h == "sumberdana")) map["sumber"] = c;
            else if (!map.ContainsKey("spp") && h.Contains("spp")) map["spp"] = c;
            else if (!map.ContainsKey("bukti") && (h.Contains("bukti") || h.Contains("kwitansi") || h.Contains("no_"))) map["bukti"] = c;
            else if (!map.ContainsKey("tanggal") && (h.Contains("tgl") || h.Contains("tanggal"))) map["tanggal"] = c;
            else if (!map.ContainsKey("jenis") && h.Contains("jenis")) map["jenis"] = c;
            else if (!map.ContainsKey("uraian") && (h.Contains("uraian") || h.Contains("ket"))) map["uraian"] = c;
            else if (!map.ContainsKey("penerima") && (h.Contains("penerima") || h.Contains("toko") || h.Contains("rekanan") || h.Contains("penyedia"))) map["penerima"] = c;
            else if (!map.ContainsKey("nilai") && (h.Contains("nilai") || h.Contains("jumlah") || h.Contains("bruto") || h.Contains("anggaran") || h.Contains("realisasi") || h.Contains("nominal"))) map["nilai"] = c;
        }

        string GetStr(int r, string key, string fallback = "") =>
            map.TryGetValue(key, out var c) ? ws.Cell(r, c).GetString().Trim() : fallback;

        for (int r = headerRow + 1; r <= range.LastRow().RowNumber(); r++)
        {
            var namaKeg = GetStr(r, "nama_keg");
            var uraian = GetStr(r, "uraian");
            if (string.IsNullOrWhiteSpace(namaKeg) && string.IsNullOrWhiteSpace(uraian)) continue;

            decimal nilai = 0m;
            if (map.TryGetValue("nilai", out var cNilai))
            {
                var cell = ws.Cell(r, cNilai);
                if (cell.TryGetValue(out double dVal))
                    nilai = Convert.ToDecimal(dVal);
                else
                {
                    var cleaned = cell.GetString().Replace("Rp", "", StringComparison.OrdinalIgnoreCase)
                        .Replace(".", "").Replace(",", "").Trim();
                    decimal.TryParse(cleaned, out nilai);
                }
            }

            var tgl = DateTime.Today;
            if (map.TryGetValue("tanggal", out var cTgl))
            {
                var cell = ws.Cell(r, cTgl);
                if (cell.TryGetValue(out DateTime dt))
                    tgl = dt;
                else
                {
                    var ts = cell.GetString().Trim();
                    if (DateTime.TryParse(ts, FormatHelper.IdCulture, DateTimeStyles.None, out var parsed) ||
                        DateTime.TryParse(ts, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                    {
                        tgl = parsed;
                    }
                }
            }

            var sumber = GetStr(r, "sumber", "DDS");
            if (string.IsNullOrWhiteSpace(sumber)) sumber = "DDS";

            var row = new ImportPreviewRow
            {
                Dipilih = nilai > 0,
                BarisExcel = r,
                KodeKegiatan = GetStr(r, "kode_keg", "01.01.01"),
                NamaBidang = GetStr(r, "bidang", "Bidang Penyelenggaraan Pemerintahan Desa"),
                NamaKegiatan = string.IsNullOrWhiteSpace(namaKeg) ? uraian : namaKeg,
                KodeRekening = GetStr(r, "kode_rek", "5.2.1.01"),
                SumberDana = sumber.ToUpperInvariant(),
                NomorSpp = GetStr(r, "spp", $"IMP/{r:000}/SPP/{DateTime.Now.Year}"),
                NomorBukti = GetStr(r, "bukti", $"IMP/{r:000}/KWT/{DateTime.Now.Year}"),
                Tanggal = tgl,
                JenisBelanjaText = GetStr(r, "jenis", "Barang & Jasa"),
                Uraian = string.IsNullOrWhiteSpace(uraian) ? namaKeg : uraian,
                Penerima = GetStr(r, "penerima", "Penyedia / Penerima"),
                NilaiBruto = nilai,
                CatatanValidasi = nilai > 0 ? "Siap import" : "Nilai 0 (periksa kolom Nilai)"
            };
            results.Add(row);
        }

        return results;
    }

    public static void ExportRekapSpjExcel(string outputPath, ProfilDesa profil, IReadOnlyList<KegiatanSpj> kegiatanList)
    {
        using var wb = new XLWorkbook();

        // Sheet 1: Rekap SPJ & Pajak
        var ws = wb.Worksheets.Add("Rekap_SPJ_Pajak");
        ws.Cell(1, 1).Value = $"REKAPITULASI SPJ & PAJAK PEMERINTAH {profil.NamaDesa.ToUpperInvariant()}";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 13;
        ws.Cell(2, 1).Value = $"Tahun Anggaran {profil.TahunAnggaran} • {profil.NamaKecamatan} • {profil.NamaKabupaten}";

        var headers = new[]
        {
            "No", "Tanggal", "No. Bukti", "No. SPP", "Kode Keg.", "Nama Kegiatan",
            "Kode Rek.", "Sumber", "Penerima / Penyedia", "Bruto (Rp)", "DPP (Rp)",
            "PPN (Rp)", "Jenis PPh", "PPh (Rp)", "Total Pajak (Rp)", "Netto (Rp)", "Status"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var c = ws.Cell(4, i + 1);
            c.Value = headers[i];
            c.Style.Font.Bold = true;
            c.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            c.Style.Font.FontColor = XLColor.White;
            c.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        int row = 5;
        int no = 1;
        foreach (var k in kegiatanList)
        {
            ws.Cell(row, 1).Value = no++;
            ws.Cell(row, 2).Value = k.TanggalTransaksi.ToString("dd/MM/yyyy");
            ws.Cell(row, 3).Value = k.NomorBukti;
            ws.Cell(row, 4).Value = k.NomorSpp;
            ws.Cell(row, 5).Value = k.KodeKegiatan;
            ws.Cell(row, 6).Value = k.NamaKegiatan;
            ws.Cell(row, 7).Value = k.KodeRekening;
            ws.Cell(row, 8).Value = k.SumberDana;
            ws.Cell(row, 9).Value = k.NamaPenerima;
            ws.Cell(row, 10).Value = k.TotalBruto;
            ws.Cell(row, 11).Value = k.Dpp;
            ws.Cell(row, 12).Value = k.NominalPpn;
            ws.Cell(row, 13).Value = k.JenisPphLabel;
            ws.Cell(row, 14).Value = k.NominalPph;
            ws.Cell(row, 15).Value = k.TotalPajak;
            ws.Cell(row, 16).Value = k.TotalNetto;
            ws.Cell(row, 17).Value = k.StatusLabel;

            for (int c = 1; c <= headers.Length; c++)
                ws.Cell(row, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

            row++;
        }

        ws.Cell(row, 9).Value = "TOTAL";
        ws.Cell(row, 9).Style.Font.Bold = true;
        foreach (var colIdx in new[] { 10, 11, 12, 14, 15, 16 })
        {
            var colLetter = XLHelper.GetColumnLetterFromNumber(colIdx);
            ws.Cell(row, colIdx).FormulaA1 = row > 5 ? $"=SUM({colLetter}5:{colLetter}{row - 1})" : "0";
            ws.Cell(row, colIdx).Style.Font.Bold = true;
            ws.Cell(row, colIdx).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
        }

        foreach (var colIdx in new[] { 10, 11, 12, 14, 15, 16 })
            ws.Column(colIdx).Style.NumberFormat.Format = "#,##0";

        ws.Columns().AdjustToContents();
        wb.SaveAs(outputPath);
    }

    public static void ExportBkuExcel(string outputPath, ProfilDesa profil, IReadOnlyList<TransaksiKas> transaksi, string filterLabel)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Buku_Kas_Umum");

        ws.Cell(1, 1).Value = $"BUKU KAS UMUM (BKU) PEMERINTAH {profil.NamaDesa.ToUpperInvariant()}";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 13;
        ws.Cell(2, 1).Value = $"Tahun Anggaran {profil.TahunAnggaran} • Filter: {filterLabel}";

        var headers = new[] { "No", "Tanggal", "No. Bukti", "Uraian", "Kode Rekening", "Sumber Dana", "Kas", "Penerimaan (Rp)", "Pengeluaran (Rp)", "Saldo (Rp)" };
        for (int i = 0; i < headers.Length; i++)
        {
            var c = ws.Cell(4, i + 1);
            c.Value = headers[i];
            c.Style.Font.Bold = true;
            c.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            c.Style.Font.FontColor = XLColor.White;
            c.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        int r = 5;
        int no = 1;
        foreach (var t in transaksi)
        {
            ws.Cell(r, 1).Value = no++;
            ws.Cell(r, 2).Value = t.Tanggal.ToString("dd/MM/yyyy");
            ws.Cell(r, 3).Value = t.NomorBukti;
            ws.Cell(r, 4).Value = t.Uraian;
            ws.Cell(r, 5).Value = t.KodeRekening;
            ws.Cell(r, 6).Value = t.SumberDana;
            ws.Cell(r, 7).Value = t.JenisKas;
            ws.Cell(r, 8).Value = t.Penerimaan;
            ws.Cell(r, 9).Value = t.Pengeluaran;
            ws.Cell(r, 10).Value = t.SaldoBerjalan;
            for (int c = 1; c <= headers.Length; c++)
                ws.Cell(r, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            r++;
        }

        ws.Cell(r, 7).Value = "TOTAL";
        ws.Cell(r, 7).Style.Font.Bold = true;
        ws.Cell(r, 8).Value = transaksi.Sum(t => t.Penerimaan);
        ws.Cell(r, 9).Value = transaksi.Sum(t => t.Pengeluaran);
        ws.Cell(r, 10).Value = transaksi.LastOrDefault()?.SaldoBerjalan ?? 0m;
        for (int c = 8; c <= 10; c++)
        {
            ws.Cell(r, c).Style.Font.Bold = true;
            ws.Cell(r, c).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
            ws.Column(c).Style.NumberFormat.Format = "#,##0";
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(outputPath);
    }
}
