using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using PendampingSiskiu.Helpers;
using PendampingSiskiu.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace PendampingSiskiu.Services;

public sealed class SiltapPdfImportResult
{
    public string? NamaDesaTerdeteksi { get; set; }
    public int? TahunAnggaranTerdeteksi { get; set; }
    public SiltapRabHeader Header { get; set; } = new();
    public List<SiltapRabRinci> Items { get; set; } = new();
    public bool IsPerubahanRab { get; set; }
}

public static class SiltapRabService
{
    static SiltapRabService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static IReadOnlyList<RekeningSiltapOption> GetStandardRekeningOptions() =>
    [
        new RekeningSiltapOption("5.1.2.01.", "Penghasilan Tetap Perangkat Desa"),
        new RekeningSiltapOption("5.1.2.02.", "Tunjangan Perangkat Desa"),
        new RekeningSiltapOption("5.1.1.01.", "Penghasilan Tetap Kepala Desa"),
        new RekeningSiltapOption("5.1.1.02.", "Tunjangan Kepala Desa"),
        new RekeningSiltapOption("5.1.3.01.", "Jaminan Sosial Kepala Desa dan Perangkat Desa"),
        new RekeningSiltapOption("5.1.4.01.", "Tunjangan BPD"),
        new RekeningSiltapOption("5.1.2.90.", "Penghasilan Tetap dan Tunjangan Perangkat Lainnya")
    ];

    public static string GetParentGroupCode(string kodeRekening)
    {
        var parts = kodeRekening.Trim().TrimEnd('.').Split('.');
        if (parts.Length >= 3)
            return $"{parts[0]}.{parts[1]}.{parts[2]}.";
        return "5.1.2.";
    }

    public static string GetParentGroupName(string parentCode) => parentCode.TrimEnd('.') switch
    {
        "5.1.1" => "Penghasilan Tetap dan Tunjangan Kepala Desa",
        "5.1.2" => "Penghasilan Tetap dan Tunjangan Perangkat Desa",
        "5.1.3" => "Jaminan Sosial Kepala Desa dan Perangkat Desa",
        "5.1.4" => "Tunjangan BPD",
        _ => "Belanja Pegawai Desa"
    };

    // ==================== PARSE PDF RAB SISKEUDES ====================

    public static SiltapPdfImportResult ParseFromSiskeudesPdf(string pdfPath)
    {
        var result = new SiltapPdfImportResult();
        var lines = ExtractVisualLines(pdfPath);

        string currentRekKode = "5.1.2.01.";
        string currentRekNama = "Penghasilan Tetap Perangkat Desa";

        var rxDesa = new Regex(@"^PEMERINTAH\s+(DESA\s+.+)$", RegexOptions.IgnoreCase);
        var rxTahun = new Regex(@"TAHUN\s+ANGGARAN\s+(\d{4})", RegexOptions.IgnoreCase);
        var rxRekening = new Regex(@"^(\d+\.\d+\.\d+\.\d+\.?)\s+(.+?)(?:\s+[\d.,]+(?:\s+[\d.,]+)*)?$");
        var rxItemPak = new Regex(
            @"^(\d{2})\.\s+(.+?)\s+(ADD|DDS|PAD|PBH|PBP|PBK|DLL)\s+(\d+(?:[.,]\d+)?)\s+(\S+)\s+([\d.]+,\d{2})\s+([\d.]+,\d{2})\s+(\d+(?:[.,]\d+)?)\s+(\S+)\s+([\d.]+,\d{2})\s+([\d.]+,\d{2})",
            RegexOptions.IgnoreCase);
        var rxItemAwal = new Regex(
            @"^(\d{2})\.\s+(.+?)\s+(ADD|DDS|PAD|PBH|PBP|PBK|DLL)\s+(\d+(?:[.,]\d+)?)\s+(\S+)\s+([\d.]+,\d{2})\s+([\d.]+,\d{2})",
            RegexOptions.IgnoreCase);

        foreach (var rawLine in lines)
        {
            var line = Regex.Replace(rawLine.Trim(), @"\s+", " ");
            if (string.IsNullOrWhiteSpace(line)) continue;

            if (line.Contains("PERUBAHAN RENCANA ANGGARAN BIAYA", StringComparison.OrdinalIgnoreCase))
            {
                result.IsPerubahanRab = true;
                result.Header.JenisApbdes = "Perubahan RAB";
                continue;
            }

            var mDesa = rxDesa.Match(line);
            if (mDesa.Success && string.IsNullOrWhiteSpace(result.NamaDesaTerdeteksi))
            {
                result.NamaDesaTerdeteksi = mDesa.Groups[1].Value.Trim();
                continue;
            }

            var mTahun = rxTahun.Match(line);
            if (mTahun.Success && int.TryParse(mTahun.Groups[1].Value, out var th))
            {
                result.TahunAnggaranTerdeteksi = th;
                continue;
            }

            if (line.StartsWith("Bidang", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
            {
                var val = line[(line.IndexOf(':') + 1)..].Trim();
                if (!string.IsNullOrWhiteSpace(val)) result.Header.Bidang = val;
                continue;
            }
            if (line.StartsWith("Sub Bidang", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
            {
                var val = line[(line.IndexOf(':') + 1)..].Trim();
                if (!string.IsNullOrWhiteSpace(val)) result.Header.SubBidang = val;
                continue;
            }
            if (line.StartsWith("Kegiatan", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
            {
                var val = line[(line.IndexOf(':') + 1)..].Trim();
                var mKeg = Regex.Match(val, @"^([\d.]+\.?)\s+(.+)$");
                if (mKeg.Success)
                {
                    result.Header.KodeKegiatan = mKeg.Groups[1].Value.Trim();
                    result.Header.NamaKegiatan = mKeg.Groups[2].Value.Trim();
                }
                else if (!string.IsNullOrWhiteSpace(val))
                {
                    result.Header.NamaKegiatan = val;
                }
                continue;
            }
            if (line.StartsWith("Waktu Pelaksanaan", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
            {
                var val = line[(line.IndexOf(':') + 1)..].Trim();
                if (!string.IsNullOrWhiteSpace(val)) result.Header.WaktuPelaksanaan = val;
                continue;
            }
            if (line.StartsWith("Output/Keluaran", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
            {
                var val = line[(line.IndexOf(':') + 1)..].Trim();
                if (!string.IsNullOrWhiteSpace(val)) result.Header.OutputKeluaran = val;
                continue;
            }

            // Detect Rekening (e.g. 5.1.2.01. Penghasilan Tetap Perangkat Desa 273.000.000,00 ...)
            var mRek = rxRekening.Match(line);
            if (mRek.Success)
            {
                var kode = mRek.Groups[1].Value.Trim();
                if (!kode.EndsWith('.')) kode += ".";
                var nama = mRek.Groups[2].Value.Trim();
                // Strip trailing numbers if regex captured any
                nama = Regex.Replace(nama, @"(\s+[\d.,]+)+$", "").Trim();
                if (!string.IsNullOrWhiteSpace(nama))
                {
                    currentRekKode = kode;
                    currentRekNama = nama;
                }
                continue;
            }

            // Detect detail row (Perubahan RAB first, then RAB Awal)
            var mPak = rxItemPak.Match(line);
            if (mPak.Success)
            {
                var no = mPak.Groups[1].Value.Trim();
                var uraian = mPak.Groups[2].Value.Trim();
                var sumber = mPak.Groups[3].Value.Trim().ToUpperInvariant();
                var vol1 = ParseIndoNumber(mPak.Groups[4].Value);
                var sat1 = mPak.Groups[5].Value.Trim();
                var hrg1 = ParseIndoNumber(mPak.Groups[6].Value);
                var vol2 = ParseIndoNumber(mPak.Groups[8].Value);
                var hrg2 = ParseIndoNumber(mPak.Groups[10].Value);

                result.Items.Add(new SiltapRabRinci
                {
                    KodeRekening = currentRekKode,
                    NamaRekening = currentRekNama,
                    NoUrut = no,
                    Uraian = uraian.Length > 50 ? uraian[..50] : uraian,
                    SumberDanaKode = sumber,
                    JumlahSatuan = vol1,
                    Satuan = sat1,
                    HargaSatuan = hrg1,
                    JumlahSatuanPak = vol2,
                    HargaSatuanPak = hrg2
                });
                continue;
            }

            var mAwal = rxItemAwal.Match(line);
            if (mAwal.Success)
            {
                var no = mAwal.Groups[1].Value.Trim();
                var uraian = mAwal.Groups[2].Value.Trim();
                var sumber = mAwal.Groups[3].Value.Trim().ToUpperInvariant();
                var vol1 = ParseIndoNumber(mAwal.Groups[4].Value);
                var sat1 = mAwal.Groups[5].Value.Trim();
                var hrg1 = ParseIndoNumber(mAwal.Groups[6].Value);

                result.Items.Add(new SiltapRabRinci
                {
                    KodeRekening = currentRekKode,
                    NamaRekening = currentRekNama,
                    NoUrut = no,
                    Uraian = uraian.Length > 50 ? uraian[..50] : uraian,
                    SumberDanaKode = sumber,
                    JumlahSatuan = vol1,
                    Satuan = sat1,
                    HargaSatuan = hrg1,
                    JumlahSatuanPak = vol1,
                    HargaSatuanPak = hrg1
                });
            }
        }

        return result;
    }

    private static List<string> ExtractVisualLines(string pdfPath)
    {
        var allLines = new List<string>();
        using var pdf = PdfDocument.Open(pdfPath);
        foreach (var page in pdf.GetPages())
        {
            var words = page.GetWords().ToList();
            // Group words by approximate baseline Y (tolerance 3.5 pt), sorted top-to-bottom (descending Y)
            var groups = new List<(double AvgY, List<Word> Words)>();
            foreach (var w in words.OrderByDescending(w => w.BoundingBox.Bottom).ThenBy(w => w.BoundingBox.Left))
            {
                var y = w.BoundingBox.Bottom;
                var matchIdx = groups.FindIndex(g => Math.Abs(g.AvgY - y) <= 3.5);
                if (matchIdx >= 0)
                {
                    var grp = groups[matchIdx];
                    grp.Words.Add(w);
                    groups[matchIdx] = ((grp.AvgY * (grp.Words.Count - 1) + y) / grp.Words.Count, grp.Words);
                }
                else
                {
                    groups.Add((y, [w]));
                }
            }

            foreach (var grp in groups.OrderByDescending(g => g.AvgY))
            {
                var line = string.Join(" ", grp.Words.OrderBy(w => w.BoundingBox.Left).Select(w => w.Text));
                allLines.Add(line);
            }
        }
        return allLines;
    }

    private static decimal ParseIndoNumber(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0m;
        // Indonesian format: 2.500.000,00 -> remove thousand dots, convert decimal comma to dot
        var normalized = raw.Trim().Replace(".", "").Replace(",", ".");
        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var val) ? val : 0m;
    }

    // ==================== GENERATE PDF FORMAT SISKEUDES ====================

    public static void GenerateSiltapRabPdf(
        string outputPath,
        ProfilDesa profil,
        SiltapRabHeader header,
        IReadOnlyList<SiltapRabRinci> allItems,
        bool isPerubahanFormat = true,
        JenisKertas kertas = JenisKertas.F4)
    {
        var baseSize = kertas == JenisKertas.F4
            ? new QuestPDF.Helpers.PageSize(215, 330, Unit.Millimetre)
            : PageSizes.A4;
        var pageSize = baseSize.Landscape();

        var totalSemula = allItems.Sum(x => x.AnggaranSemula);
        var totalPak = allItems.Sum(x => x.AnggaranPak);
        var totalSelisih = totalPak - totalSemula;
        var pkaName = string.IsNullOrWhiteSpace(header.NamaPka) ? profil.NamaPkaDefault : header.NamaPka;

        var groupedByRekening = allItems
            .GroupBy(x => x.KodeRekening)
            .OrderBy(g => g.Key)
            .ToList();

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(pageSize);
                page.MarginHorizontal(14, Unit.Millimetre);
                page.MarginVertical(12, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(8.5f).FontColor(Colors.Black));

                page.Header().Column(hdr =>
                {
                    hdr.Item().Border(1f).Padding(6).Column(box =>
                    {
                        box.Item().AlignCenter().Text($"PEMERINTAH {profil.NamaDesa.ToUpperInvariant()}").Bold().FontSize(11);
                        box.Item().AlignCenter().Text(isPerubahanFormat ? "PERUBAHAN RENCANA ANGGARAN BIAYA" : "RENCANA ANGGARAN BIAYA").Bold().FontSize(10.5f);
                        box.Item().AlignCenter().Text($"TAHUN ANGGARAN {profil.TahunAnggaran}").Bold().FontSize(10);
                    });

                    hdr.Item().BorderLeft(1f).BorderRight(1f).BorderBottom(1f).Padding(6).Column(meta =>
                    {
                        MetaRow(meta, "Bidang", header.Bidang, bold: true);
                        MetaRow(meta, "Sub Bidang", header.SubBidang, bold: true);
                        MetaRow(meta, "Kegiatan", $"{header.KodeKegiatan} {header.NamaKegiatan}".Trim(), bold: true);
                        MetaRow(meta, "Waktu Pelaksanaan", header.WaktuPelaksanaan, bold: true);
                        MetaRow(meta, "Output/Keluaran", header.OutputKeluaran, bold: true);
                    });
                });

                page.Content().Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        if (isPerubahanFormat)
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(60);   // 1. Kode
                                c.RelativeColumn(3.2f); // 2. Uraian
                                c.ConstantColumn(38);   // Sumber
                                c.ConstantColumn(60);   // 3. Vol Semula
                                c.ConstantColumn(78);   // 4. Harga Semula
                                c.ConstantColumn(86);   // 5. Jumlah Semula
                                c.ConstantColumn(60);   // 6. Vol Menjadi
                                c.ConstantColumn(78);   // 7. Harga Menjadi
                                c.ConstantColumn(86);   // 8. Jumlah Menjadi
                                c.ConstantColumn(80);   // 9. Bertambah/(Berkurang)
                            });

                            table.Header(h =>
                            {
                                h.Cell().RowSpan(2).Border(0.8f).Background(Colors.Grey.Lighten4).Padding(4).AlignCenter().AlignMiddle().Text("KODE").Bold();
                                h.Cell().RowSpan(2).ColumnSpan(2).Border(0.8f).Background(Colors.Grey.Lighten4).Padding(4).AlignCenter().AlignMiddle().Text("U R A I A N").Bold();
                                h.Cell().ColumnSpan(3).Border(0.8f).Background(Colors.Grey.Lighten4).Padding(3).AlignCenter().Text("SEMULA").Bold();
                                h.Cell().ColumnSpan(3).Border(0.8f).Background(Colors.Grey.Lighten4).Padding(3).AlignCenter().Text("MENJADI").Bold();
                                h.Cell().RowSpan(2).Border(0.8f).Background(Colors.Grey.Lighten4).Padding(3).AlignCenter().AlignMiddle().Text("BERTAMBAH /\n(BERKURANG)").Bold().FontSize(7.8f);

                                h.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(3).AlignCenter().Text("VOLUME").Bold().FontSize(8);
                                h.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(3).AlignCenter().Text("HARGA SATUAN").Bold().FontSize(8);
                                h.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(3).AlignCenter().Text("JUMLAH (Rp)").Bold().FontSize(8);
                                h.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(3).AlignCenter().Text("VOLUME").Bold().FontSize(8);
                                h.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(3).AlignCenter().Text("HARGA SATUAN").Bold().FontSize(8);
                                h.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(3).AlignCenter().Text("JUMLAH (Rp)").Bold().FontSize(8);

                                // Numbering bar 1..9
                                h.Cell().Border(0.6f).Padding(2).AlignCenter().Text("1").Bold().FontSize(7.5f);
                                h.Cell().ColumnSpan(2).Border(0.6f).Padding(2).AlignCenter().Text("2").Bold().FontSize(7.5f);
                                for (int n = 3; n <= 9; n++)
                                    h.Cell().Border(0.6f).Padding(2).AlignCenter().Text(n.ToString()).Bold().FontSize(7.5f);
                            });

                            // Root row 5. BELANJA
                            AddSummaryRowPak(table, "5.", "BELANJA", totalSemula, totalPak, bold: true);

                            foreach (var grp in groupedByRekening)
                            {
                                var rekKode = grp.Key;
                                var rekItems = grp.OrderBy(i => int.TryParse(i.NoUrut, out var n) ? n : 999).ThenBy(i => i.NoUrut).ToList();
                                var rekNama = rekItems.First().NamaRekening;
                                var subSemula = rekItems.Sum(x => x.AnggaranSemula);
                                var subPak = rekItems.Sum(x => x.AnggaranPak);

                                var parentKode = GetParentGroupCode(rekKode);
                                AddSummaryRowPak(table, parentKode, GetParentGroupName(parentKode), subSemula, subPak, bold: true, italic: true);
                                AddSummaryRowPak(table, rekKode, rekNama, subSemula, subPak, bold: false, italic: false);

                                foreach (var it in rekItems)
                                {
                                    table.Cell().BorderLeft(0.6f).BorderRight(0.6f).Padding(3).Text("");
                                    table.Cell().Padding(3).PaddingLeft(14).Text($"{it.NoUrut}. {it.Uraian}");
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignCenter().Text(it.SumberDanaKode);
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(it.VolumeSemulaDisplay);
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(FmtSiskeudes(it.HargaSatuan));
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(FmtSiskeudes(it.AnggaranSemula));
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(it.VolumePakDisplay);
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(FmtSiskeudes(it.HargaSatuanPak));
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(FmtSiskeudes(it.AnggaranPak));
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(FmtSelisih(it.SelisihPak));
                                }
                            }

                            // Grand Total Row
                            table.Cell().ColumnSpan(3).Border(0.8f).Background(Colors.Grey.Lighten4).Padding(5).AlignCenter().Text("JUMLAH (Rp)").Bold();
                            table.Cell().ColumnSpan(2).Border(0.8f).Background(Colors.Grey.Lighten4).Padding(5).Text("");
                            table.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(FmtSiskeudes(totalSemula)).Bold();
                            table.Cell().ColumnSpan(2).Border(0.8f).Background(Colors.Grey.Lighten4).Padding(5).Text("");
                            table.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(FmtSiskeudes(totalPak)).Bold();
                            table.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(FmtSelisih(totalSelisih)).Bold();
                        }
                        else
                        {
                            // Format RAB Awal (5 kolom)
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(75);
                                c.RelativeColumn(3.5f);
                                c.ConstantColumn(45);
                                c.ConstantColumn(80);
                                c.ConstantColumn(110);
                                c.ConstantColumn(125);
                            });

                            table.Header(h =>
                            {
                                h.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(4).AlignCenter().Text("KODE").Bold();
                                h.Cell().ColumnSpan(2).Border(0.8f).Background(Colors.Grey.Lighten4).Padding(4).AlignCenter().Text("U R A I A N").Bold();
                                h.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(4).AlignCenter().Text("VOLUME").Bold();
                                h.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(4).AlignCenter().Text("HARGA SATUAN").Bold();
                                h.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(4).AlignCenter().Text("JUMLAH (Rp)").Bold();
                            });

                            AddSummaryRowAwal(table, "5.", "BELANJA", totalSemula, bold: true);
                            foreach (var grp in groupedByRekening)
                            {
                                var rekItems = grp.OrderBy(i => int.TryParse(i.NoUrut, out var n) ? n : 999).ThenBy(i => i.NoUrut).ToList();
                                var sub = rekItems.Sum(x => x.AnggaranSemula);
                                AddSummaryRowAwal(table, grp.Key, rekItems.First().NamaRekening, sub, bold: true);
                                foreach (var it in rekItems)
                                {
                                    table.Cell().BorderLeft(0.6f).BorderRight(0.6f).Padding(3).Text("");
                                    table.Cell().Padding(3).PaddingLeft(14).Text($"{it.NoUrut}. {it.Uraian}");
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignCenter().Text(it.SumberDanaKode);
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(it.VolumeSemulaDisplay);
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(FmtSiskeudes(it.HargaSatuan));
                                    table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(FmtSiskeudes(it.AnggaranSemula));
                                }
                            }

                            table.Cell().ColumnSpan(5).Border(0.8f).Background(Colors.Grey.Lighten4).Padding(5).AlignCenter().Text("JUMLAH (Rp)").Bold();
                            table.Cell().Border(0.8f).Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(FmtSiskeudes(totalSemula)).Bold();
                        }
                    });

                    // Signature Block (persis Siskeudes)
                    col.Item().Border(0.8f).PaddingVertical(12).PaddingHorizontal(14).Row(r =>
                    {
                        r.RelativeItem().Column(c =>
                        {
                            c.Item().AlignCenter().Text("Mengesahkan,").Bold();
                            c.Item().AlignCenter().Text("Kepala Desa").Bold();
                            c.Item().PaddingTop(42).AlignCenter().Text(profil.NamaKepalaDesa).Bold();
                        });
                        r.RelativeItem().Column(c =>
                        {
                            c.Item().AlignCenter().Text("Telah Diverifikasi").Bold();
                            c.Item().AlignCenter().Text("Sekretaris Desa").Bold();
                            c.Item().PaddingTop(42).AlignCenter().Text(profil.NamaSekdes).Bold();
                        });
                        r.RelativeItem().Column(c =>
                        {
                            c.Item().AlignCenter().Text($"{FormatHelper.TanggalIndo(DateTime.Today)}").Bold();
                            c.Item().AlignCenter().Text("Pelaksana Kegiatan Anggaran,").Bold();
                            c.Item().PaddingTop(42).AlignCenter().Text(pkaName).Bold();
                        });
                    });
                });

                page.Footer().PaddingTop(4).Row(r =>
                {
                    r.RelativeItem().Text($"Pendamping Siskeudes • Dicetak {DateTime.Now:dd/MM/yyyy HH:mm:ss}").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                    r.RelativeItem().AlignRight().Text(t =>
                    {
                        t.Span("Halaman ").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                        t.CurrentPageNumber().FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                        t.Span(" / ").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                        t.TotalPages().FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                    });
                });
            });
        }).GeneratePdf(outputPath);
    }

    private static void MetaRow(ColumnDescriptor col, string label, string value, bool bold = false)
    {
        col.Item().PaddingVertical(1).Row(r =>
        {
            r.ConstantItem(115).Text(label).Bold().FontSize(8.5f);
            r.ConstantItem(10).Text(":").FontSize(8.5f);
            var t = r.RelativeItem().Text(value).FontSize(8.5f);
            if (bold) t.Bold();
        });
    }

    private static void AddSummaryRowPak(TableDescriptor table, string kode, string uraian, decimal semula, decimal pak, bool bold, bool italic = false)
    {
        var selisih = pak - semula;
        TextSpanDescriptor Style(TextDescriptor t, string s)
        {
            var span = t.Span(s);
            if (bold) span.Bold();
            if (italic) span.Italic();
            return span;
        }

        table.Cell().BorderLeft(0.6f).BorderRight(0.6f).Padding(3).Text(t => Style(t, kode));
        table.Cell().ColumnSpan(2).BorderRight(0.6f).Padding(3).Text(t => Style(t, uraian));
        table.Cell().BorderRight(0.6f).Padding(3).Text("");
        table.Cell().BorderRight(0.6f).Padding(3).Text("");
        table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(t => Style(t, FmtSiskeudes(semula)));
        table.Cell().BorderRight(0.6f).Padding(3).Text("");
        table.Cell().BorderRight(0.6f).Padding(3).Text("");
        table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(t => Style(t, FmtSiskeudes(pak)));
        table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(t => Style(t, FmtSelisih(selisih)));
    }

    private static void AddSummaryRowAwal(TableDescriptor table, string kode, string uraian, decimal semula, bool bold)
    {
        table.Cell().BorderLeft(0.6f).BorderRight(0.6f).Padding(3).Text(t => { var s = t.Span(kode); if (bold) s.Bold(); });
        table.Cell().ColumnSpan(2).BorderRight(0.6f).Padding(3).Text(t => { var s = t.Span(uraian); if (bold) s.Bold(); });
        table.Cell().BorderRight(0.6f).Padding(3).Text("");
        table.Cell().BorderRight(0.6f).Padding(3).Text("");
        table.Cell().BorderRight(0.6f).Padding(3).AlignRight().Text(t => { var s = t.Span(FmtSiskeudes(semula)); if (bold) s.Bold(); });
    }

    private static string FmtSiskeudes(decimal value) =>
        value.ToString("#,##0.00", FormatHelper.IdCulture);

    private static string FmtSelisih(decimal value) =>
        value < 0 ? $"({Math.Abs(value).ToString("#,##0.00", FormatHelper.IdCulture)})" : FmtSiskeudes(value);

    // ==================== EXPORT EXCEL RAB SILTAP ====================

    public static void ExportSiltapRabExcel(
        string outputPath,
        ProfilDesa profil,
        SiltapRabHeader header,
        IReadOnlyList<SiltapRabRinci> allItems)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("RAB_Siltap_Tunjangan");

        ws.Cell(1, 1).Value = $"PEMERINTAH {profil.NamaDesa.ToUpperInvariant()}";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 13;
        ws.Cell(2, 1).Value = $"RENCANA ANGGARAN BIAYA SILTAP & TUNJANGAN — TAHUN ANGGARAN {profil.TahunAnggaran}";
        ws.Cell(2, 1).Style.Font.Bold = true;
        ws.Cell(3, 1).Value = $"Kegiatan: {header.KodeKegiatan} {header.NamaKegiatan} | Output: {header.OutputKeluaran}";

        var headers = new[]
        {
            "Kode Rekening", "Nama Rekening", "No Urut", "Uraian", "Nama Perangkat",
            "Sumber Dana", "Vol Semula", "Satuan", "Harga Satuan Semula", "Anggaran Semula (Rp)",
            "Vol PAK", "Harga Satuan PAK", "Anggaran PAK (Rp)", "Bertambah/(Berkurang)"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var c = ws.Cell(5, i + 1);
            c.Value = headers[i];
            c.Style.Font.Bold = true;
            c.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            c.Style.Font.FontColor = XLColor.White;
            c.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        int r = 6;
        foreach (var it in allItems.OrderBy(x => x.KodeRekening).ThenBy(x => int.TryParse(x.NoUrut, out var n) ? n : 999))
        {
            ws.Cell(r, 1).Value = it.KodeRekening;
            ws.Cell(r, 2).Value = it.NamaRekening;
            ws.Cell(r, 3).Value = it.NoUrut;
            ws.Cell(r, 4).Value = it.Uraian;
            ws.Cell(r, 5).Value = it.NamaPerangkat;
            ws.Cell(r, 6).Value = it.SumberDanaKode;
            ws.Cell(r, 7).Value = it.JumlahSatuan;
            ws.Cell(r, 8).Value = it.Satuan;
            ws.Cell(r, 9).Value = it.HargaSatuan;
            ws.Cell(r, 10).FormulaA1 = $"=G{r}*I{r}";
            ws.Cell(r, 11).Value = it.JumlahSatuanPak;
            ws.Cell(r, 12).Value = it.HargaSatuanPak;
            ws.Cell(r, 13).FormulaA1 = $"=K{r}*L{r}";
            ws.Cell(r, 14).FormulaA1 = $"=M{r}-J{r}";

            for (int c = 1; c <= headers.Length; c++)
                ws.Cell(r, c).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            r++;
        }

        ws.Cell(r, 9).Value = "TOTAL";
        ws.Cell(r, 9).Style.Font.Bold = true;
        foreach (var colIdx in new[] { 10, 13, 14 })
        {
            var col = XLHelper.GetColumnLetterFromNumber(colIdx);
            ws.Cell(r, colIdx).FormulaA1 = r > 6 ? $"=SUM({col}6:{col}{r - 1})" : "0";
            ws.Cell(r, colIdx).Style.Font.Bold = true;
            ws.Cell(r, colIdx).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
        }

        foreach (var colIdx in new[] { 9, 10, 12, 13, 14 })
            ws.Column(colIdx).Style.NumberFormat.Format = "#,##0.00";

        ws.Columns().AdjustToContents();
        wb.SaveAs(outputPath);
    }

    // ==================== KONVERSI 1-KLIK KE SPJ BULANAN ====================

    public static KegiatanSpj BuildMonthlySpjKegiatan(
        ProfilDesa profil,
        SiltapRabHeader header,
        IReadOnlyList<SiltapRabRinci> items,
        string periodeBulan,
        decimal jumlahBulan,
        DateTime tanggalPencairan,
        int urutanSpjSelanjutnya)
    {
        var first = items.FirstOrDefault();
        var distinctRek = items.Select(i => i.KodeRekening).Distinct().ToList();
        var kodeRek = distinctRek.Count == 1 ? distinctRek[0].TrimEnd('.') : "5.1.2";
        var namaRek = distinctRek.Count == 1 ? first!.NamaRekening : "Penghasilan Tetap dan Tunjangan Perangkat Desa";
        var sumber = first?.SumberDanaKode ?? "ADD";
        var pka = string.IsNullOrWhiteSpace(header.NamaPka) ? profil.NamaPkaDefault : header.NamaPka;

        var kegiatan = new KegiatanSpj
        {
            KodeKegiatan = header.KodeKegiatan.TrimEnd('.'),
            NamaBidang = header.Bidang,
            NamaKegiatan = $"{header.NamaKegiatan} ({periodeBulan})",
            KodeRekening = kodeRek,
            SumberDana = sumber,
            NomorSpp = $"{urutanSpjSelanjutnya:0000}/SPP/{profil.KodeDesa}/{profil.TahunAnggaran}",
            NomorBukti = $"{urutanSpjSelanjutnya:0000}/KWT-SILTAP/{profil.TahunAnggaran}",
            TanggalTransaksi = tanggalPencairan,
            JenisBelanja = JenisBelanja.HonorHok,
            UraianPembayaran = $"Pembayaran {namaRek} untuk {items.Count} rincian Periode {periodeBulan} ({jumlahBulan:0.##} Bulan)",
            NamaPenerima = $"{profil.NamaSekdes} (dkk - {items.Count} Perangkat Desa)",
            JabatanPenerima = "Perangkat Desa",
            AlamatPenerima = profil.AlamatDesa,
            PunyaNpwp = true,
            PelaksanaKegiatan = pka,
            JabatanPka = profil.JabatanPkaDefault,
            NomorSuratUndangan = $"005/{urutanSpjSelanjutnya:00}/{profil.KodeDesa}/{profil.TahunAnggaran}",
            TanggalSuratUndangan = tanggalPencairan.AddDays(-1),
            TanggalAcara = tanggalPencairan,
            WaktuAcara = "09.00 WIB s.d. Selesai",
            TempatAcara = $"Kantor {profil.NamaDesa}",
            PerihalAcara = $"Penyerahan {namaRek} Periode {periodeBulan}",
            NomorBeritaAcara = $"{urutanSpjSelanjutnya:00}/BA-SILTAP/{profil.KodeDesa}/{profil.TahunAnggaran}",
            TanggalBeritaAcara = tanggalPencairan,
            IsiBeritaAcara = $"Telah dilaksanakan pembayaran {namaRek} Periode {periodeBulan} kepada Perangkat {profil.NamaDesa} sesuai RAB Tahun Anggaran {profil.TahunAnggaran}.",
            KenaPpn = false,
            TarifPpn = 0m,
            JenisPph = JenisPph.PPh21,
            TarifPph = 0m,
            StatusSpj = StatusSpj.SiapCetak
        };

        int no = 1;
        foreach (var it in items)
        {
            var tarifBulanan = it.HargaSatuanPak > 0 ? it.HargaSatuanPak : it.HargaSatuan;
            kegiatan.PenerimaHonors.Add(new PenerimaHonor
            {
                NoUrut = no++,
                Nama = string.IsNullOrWhiteSpace(it.NamaPerangkat) ? it.Uraian : it.NamaPerangkat,
                JabatanUnsur = it.Uraian,
                AlamatNik = profil.NamaDesa,
                JumlahHariJam = jumlahBulan,
                SatuanHariJam = string.IsNullOrWhiteSpace(it.Satuan) ? "Bulan" : it.Satuan,
                TarifSatuan = tarifBulanan,
                GolonganStatus = "Perangkat Desa (≤ PTKP)",
                TarifPph21Persen = 0m
            });
        }

        TaxCalculatorService.ApplyToKegiatan(kegiatan);
        return kegiatan;
    }
}
