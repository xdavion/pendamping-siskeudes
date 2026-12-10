using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using PendampingSiskiu.Helpers;
using PendampingSiskiu.Models;

namespace PendampingSiskiu.Services;

public static class SpjPrintPreviewBuilder
{
    public static FlowDocument BuildFlowDocument(ProfilDesa p, KegiatanSpj k, JenisDokumenSpj docType, JenisKertas kertas)
    {
        // 96 DPI: F4 (215x330mm -> 812x1247 DIP), A4 (210x297mm -> 794x1123 DIP)
        double width = kertas == JenisKertas.F4 ? 812 : 794;
        double height = kertas == JenisKertas.F4 ? 1247 : 1123;

        var doc = new FlowDocument
        {
            PageWidth = width,
            PageHeight = height,
            PagePadding = new Thickness(56, 48, 56, 48),
            ColumnWidth = width - 112,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12,
            Foreground = Brushes.Black,
            Background = Brushes.White
        };

        switch (docType)
        {
            case JenisDokumenSpj.Kwitansi:
                BuildKwitansi(doc, p, k);
                break;
            case JenisDokumenSpj.NotaBelanja:
                BuildNota(doc, p, k);
                break;
            case JenisDokumenSpj.DaftarHadir:
                BuildDaftarHadir(doc, p, k);
                break;
            case JenisDokumenSpj.DaftarHonorHok:
                BuildDaftarHonor(doc, p, k);
                break;
            case JenisDokumenSpj.BeritaAcara:
                BuildBeritaAcara(doc, p, k);
                break;
            case JenisDokumenSpj.SuratUndangan:
                BuildSuratUndangan(doc, p, k);
                break;
            case JenisDokumenSpj.FakturPajak:
                BuildFakturPajak(doc, p, k);
                break;
        }

        return doc;
    }

    private static void AddKopDesa(FlowDocument doc, ProfilDesa p)
    {
        doc.Blocks.Add(Para($"PEMERINTAH {p.NamaKabupaten.ToUpperInvariant()}", 14, true, TextAlignment.Center, 0));
        doc.Blocks.Add(Para(p.NamaKecamatan.ToUpperInvariant(), 14, true, TextAlignment.Center, 0));
        doc.Blocks.Add(Para($"PEMERINTAH {p.NamaDesa.ToUpperInvariant()}", 17, true, TextAlignment.Center, 0));
        var addr = Para($"{p.AlamatDesa}  Kode Pos {p.KodePos}  |  {p.EmailDesa}", 10, false, TextAlignment.Center, 6);
        addr.BorderBrush = Brushes.Black;
        addr.BorderThickness = new Thickness(0, 0, 0, 2.5);
        addr.Padding = new Thickness(0, 0, 0, 6);
        doc.Blocks.Add(addr);
    }

    private static void BuildKwitansi(FlowDocument doc, ProfilDesa p, KegiatanSpj k)
    {
        AddKopDesa(doc, p);
        doc.Blocks.Add(Para("KWITANSI PEMBAYARAN", 16, true, TextAlignment.Center, 4, underline: true));
        doc.Blocks.Add(Para($"Nomor Bukti: {k.NomorBukti}   |   No. SPP: {k.NomorSpp}   |   TA {p.TahunAnggaran}", 11, false, TextAlignment.Center, 12));

        doc.Blocks.Add(BuildTable(
        [
            ["Kode Kegiatan / Rekening", $"{k.KodeKegiatan} / {k.KodeRekening} (Sumber Dana: {k.SumberDana})"],
            ["Sudah Terima Dari", $"Kaur Keuangan / Bendahara {p.NamaDesa}"],
            ["Uang Sejumlah", $"# {TerbilangHelper.ToRupiahWords(k.TotalBruto)} #"],
            ["Untuk Pembayaran", k.UraianPembayaran],
            ["Kegiatan", k.NamaKegiatan],
            ["Nilai Bruto", FormatHelper.Rupiah(k.TotalBruto)],
            ["Pemotongan Pajak", $"DPP: {FormatHelper.Rupiah(k.Dpp)} | PPN ({k.TarifPpn:0.##}%): {FormatHelper.Rupiah(k.NominalPpn)} | {k.JenisPphLabel} ({k.TarifPph:0.##}%): {FormatHelper.Rupiah(k.NominalPph)}"],
            ["Diterima Bersih (Netto)", FormatHelper.Rupiah(k.TotalNetto)]
        ], hasHeader: false, colWidths: [190, 480]));

        var meterai = k.TotalBruto > TaxCalculatorService.BatasMeterai ? "\n[ Meterai Rp 10.000 ]\n" : "\n\n\n";
        doc.Blocks.Add(BuildSignatureRow(
            $"Mengetahui / Setuju Dibayar,\nKepala Desa\n\n\n\n{p.NamaKepalaDesa}",
            $"Lunas Dibayar,\nKaur Keuangan / Bendahara\n\n\n\n{p.NamaKaurKeuangan}",
            $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}\nYang Menerima,{meterai}\n{k.NamaPenerima}"));
    }

    private static void BuildNota(FlowDocument doc, ProfilDesa p, KegiatanSpj k)
    {
        doc.Blocks.Add(Para(k.NamaPenerima.ToUpperInvariant(), 16, true, TextAlignment.Left, 2));
        doc.Blocks.Add(Para($"{k.AlamatPenerima}  {(string.IsNullOrWhiteSpace(k.NpwpPenerima) ? "" : "| NPWP: " + k.NpwpPenerima)}", 10.5, false, TextAlignment.Left, 10));
        doc.Blocks.Add(Para("NOTA / FAKTUR PEMBELIAN", 14, true, TextAlignment.Center, 4, underline: true));
        doc.Blocks.Add(Para($"Tanggal: {FormatHelper.TanggalIndo(k.TanggalTransaksi)}  |  Kepada: Pelaksana Kegiatan {p.NamaDesa}", 11, false, TextAlignment.Center, 10));

        var items = k.Items.Count > 0
            ? k.Items
            : [new ItemBelanja { NoUrut = 1, NamaBarang = k.UraianPembayaran, Volume = 1, Satuan = "Paket", HargaSatuan = k.TotalBruto }];

        var rows = new List<string[]> { new[] { "No", "Nama Barang / Jasa", "Vol", "Satuan", "Harga Satuan", "Jumlah (Rp)" } };
        int no = 1;
        foreach (var it in items)
            rows.Add([no++.ToString(), it.NamaBarang, it.Volume.ToString("0.##"), it.Satuan, FormatHelper.Angka(it.HargaSatuan), FormatHelper.Angka(it.Jumlah)]);
        rows.Add(["", "TOTAL PEMBAYARAN", "", "", "", FormatHelper.Rupiah(k.TotalBruto)]);

        doc.Blocks.Add(BuildTable(rows, hasHeader: true, colWidths: [36, 260, 50, 60, 120, 130]));
        doc.Blocks.Add(Para($"Terbilang: {TerbilangHelper.ToRupiahWords(k.TotalBruto)}", 11.5, true, TextAlignment.Left, 16, italic: true));
        doc.Blocks.Add(BuildSignatureRow(
            $"Diterima dengan baik,\nPelaksana Kegiatan ({k.JabatanPka})\n\n\n\n{k.PelaksanaKegiatan}",
            "",
            $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}\nHormat Kami / Penyedia,\n\n\n\n{k.NamaPenerima}"));
    }

    private static void BuildDaftarHadir(FlowDocument doc, ProfilDesa p, KegiatanSpj k)
    {
        AddKopDesa(doc, p);
        doc.Blocks.Add(Para("DAFTAR HADIR KEGIATAN", 15, true, TextAlignment.Center, 10, underline: true));
        doc.Blocks.Add(Para($"Kegiatan: {k.NamaKegiatan}\nHari/Tanggal: {FormatHelper.HariTanggalIndo(k.TanggalAcara)}   |   Waktu: {k.WaktuAcara}\nTempat: {k.TempatAcara}", 11.5, false, TextAlignment.Left, 10));

        var peserta = k.PenerimaHonors.Count > 0
            ? k.PenerimaHonors
            : Enumerable.Range(1, 8).Select(i => new PenerimaHonor { NoUrut = i }).ToList();

        var rows = new List<string[]> { new[] { "No", "Nama Lengkap", "Jabatan / Unsur", "Alamat", "Tanda Tangan" } };
        int no = 1;
        foreach (var ps in peserta)
        {
            rows.Add([no.ToString(), ps.Nama, ps.JabatanUnsur, ps.AlamatNik, no % 2 == 1 ? $"{no}." : $"          {no}."]);
            no++;
        }
        doc.Blocks.Add(BuildTable(rows, hasHeader: true, colWidths: [36, 180, 160, 140, 140]));
        doc.Blocks.Add(BuildSignatureRow(
            $"Mengetahui,\nKepala Desa\n\n\n\n{p.NamaKepalaDesa}",
            "",
            $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalAcara)}\nPelaksana Kegiatan ({k.JabatanPka})\n\n\n\n{k.PelaksanaKegiatan}"));
    }

    private static void BuildDaftarHonor(FlowDocument doc, ProfilDesa p, KegiatanSpj k)
    {
        AddKopDesa(doc, p);
        doc.Blocks.Add(Para("DAFTAR PENERIMAAN HONORARIUM / UPAH HOK", 14.5, true, TextAlignment.Center, 4, underline: true));
        doc.Blocks.Add(Para($"Kegiatan: {k.KodeKegiatan} - {k.NamaKegiatan} | Kode Rek: {k.KodeRekening} ({k.SumberDana})", 10.5, false, TextAlignment.Center, 10));

        var daftar = k.PenerimaHonors.Count > 0
            ? k.PenerimaHonors
            : [new PenerimaHonor { NoUrut = 1, Nama = k.NamaPenerima, JabatanUnsur = k.JabatanPenerima, JumlahHariJam = 1, SatuanHariJam = "OK", TarifSatuan = k.TotalBruto, TarifPph21Persen = k.JenisPph == JenisPph.PPh21 ? k.TarifPph : 0m }];

        var rows = new List<string[]> { new[] { "No", "Nama Penerima", "Jabatan", "Vol", "Bruto", "PPh 21", "Diterima", "TTD" } };
        int no = 1;
        foreach (var h in daftar)
            rows.Add([no.ToString(), h.Nama, h.JabatanUnsur, $"{h.JumlahHariJam:0.##} {h.SatuanHariJam}", FormatHelper.Angka(h.JumlahBruto), FormatHelper.Angka(h.PotonganPph21), FormatHelper.Angka(h.JumlahDiterima), $"{no++}."]);
        rows.Add(["", "JUMLAH TOTAL", "", "", FormatHelper.Angka(daftar.Sum(x => x.JumlahBruto)), FormatHelper.Angka(daftar.Sum(x => x.PotonganPph21)), FormatHelper.Angka(daftar.Sum(x => x.JumlahDiterima)), ""]);

        doc.Blocks.Add(BuildTable(rows, hasHeader: true, colWidths: [30, 140, 120, 55, 85, 70, 90, 60]));
        doc.Blocks.Add(BuildSignatureRow(
            $"Mengetahui / Setuju Dibayar,\nKepala Desa\n\n\n\n{p.NamaKepalaDesa}",
            $"Lunas Dibayar,\nKaur Keuangan / Bendahara\n\n\n\n{p.NamaKaurKeuangan}",
            $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}\nPelaksana Kegiatan\n\n\n\n{k.PelaksanaKegiatan}"));
    }

    private static void BuildBeritaAcara(FlowDocument doc, ProfilDesa p, KegiatanSpj k)
    {
        AddKopDesa(doc, p);
        doc.Blocks.Add(Para("BERITA ACARA SERAH TERIMA / PELAKSANAAN KEGIATAN", 14.5, true, TextAlignment.Center, 2, underline: true));
        doc.Blocks.Add(Para($"Nomor: {(string.IsNullOrWhiteSpace(k.NomorBeritaAcara) ? $".../BA/{p.KodeDesa}/{p.TahunAnggaran}" : k.NomorBeritaAcara)}", 11, false, TextAlignment.Center, 14));

        doc.Blocks.Add(Para($"{FormatHelper.KalimatPembukaBeritaAcara(k.TanggalBeritaAcara)}, bertempat di {k.TempatAcara}, kami yang bertanda tangan di bawah ini:", 12, false, TextAlignment.Justify, 8));
        doc.Blocks.Add(Para($"1. {k.NamaPenerima} ({k.JabatanPenerima}), alamat {k.AlamatPenerima}, selanjutnya disebut PIHAK PERTAMA.", 12, false, TextAlignment.Left, 6));
        doc.Blocks.Add(Para($"2. {k.PelaksanaKegiatan} ({k.JabatanPka} {p.NamaDesa}), alamat {p.AlamatDesa}, selanjutnya disebut PIHAK KEDUA.", 12, false, TextAlignment.Left, 10));
        var isi = string.IsNullOrWhiteSpace(k.IsiBeritaAcara)
            ? $"PIHAK PERTAMA telah menyerahkan hasil pekerjaan / pengadaan untuk Kegiatan {k.NamaKegiatan} senilai {FormatHelper.Rupiah(k.TotalBruto)} ({TerbilangHelper.ToRupiahWords(k.TotalBruto)}) kepada PIHAK KEDUA dalam keadaan baik, cukup, dan sesuai RAB Tahun Anggaran {p.TahunAnggaran}."
            : k.IsiBeritaAcara;
        doc.Blocks.Add(Para(isi, 12, false, TextAlignment.Justify, 10));
        doc.Blocks.Add(Para("Demikian Berita Acara ini dibuat dengan sebenarnya untuk dipergunakan sebagai kelengkapan SPJ APBDes.", 12, false, TextAlignment.Justify, 18));

        doc.Blocks.Add(BuildSignatureRow(
            $"PIHAK PERTAMA,\nYang Menyerahkan\n\n\n\n{k.NamaPenerima}",
            $"Mengetahui,\nKepala Desa\n\n\n\n{p.NamaKepalaDesa}",
            $"PIHAK KEDUA,\nYang Menerima (PKA)\n\n\n\n{k.PelaksanaKegiatan}"));
    }

    private static void BuildSuratUndangan(FlowDocument doc, ProfilDesa p, KegiatanSpj k)
    {
        AddKopDesa(doc, p);
        doc.Blocks.Add(Para($"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalSuratUndangan)}", 11.5, false, TextAlignment.Right, 8));
        doc.Blocks.Add(Para($"Nomor    : {k.NomorSuratUndangan}\nSifat    : Penting\nLampiran : -\nPerihal  : {(string.IsNullOrWhiteSpace(k.PerihalAcara) ? k.NamaKegiatan : k.PerihalAcara)}", 11.5, false, TextAlignment.Left, 12));
        doc.Blocks.Add(Para($"Kepada Yth.\nBapak/Ibu/Sdr. Peserta Kegiatan\ndi - {p.KotaPenandatanganan}", 11.5, true, TextAlignment.Left, 14));
        doc.Blocks.Add(Para("Dengan hormat,", 12, false, TextAlignment.Left, 8));
        doc.Blocks.Add(Para($"Dalam rangka pelaksanaan kegiatan {k.NamaKegiatan} Pemerintah {p.NamaDesa} Tahun Anggaran {p.TahunAnggaran}, bersama ini kami mengharap kehadiran Bapak/Ibu/Saudara pada:", 12, false, TextAlignment.Justify, 10));
        doc.Blocks.Add(Para($"   Hari / Tanggal : {FormatHelper.HariTanggalIndo(k.TanggalAcara)}\n   Waktu          : {k.WaktuAcara}\n   Tempat         : {k.TempatAcara}\n   Acara          : {(string.IsNullOrWhiteSpace(k.PerihalAcara) ? k.NamaKegiatan : k.PerihalAcara)}", 12, true, TextAlignment.Left, 12));
        doc.Blocks.Add(Para("Demikian surat undangan ini kami sampaikan, atas perhatian dan kehadirannya kami ucapkan terima kasih.", 12, false, TextAlignment.Justify, 24));
        doc.Blocks.Add(BuildSignatureRow("", "", $"Kepala Desa {p.NamaDesa.Replace("DESA ", "", StringComparison.OrdinalIgnoreCase)}\n\n\n\n{p.NamaKepalaDesa}"));
    }

    private static void BuildFakturPajak(FlowDocument doc, ProfilDesa p, KegiatanSpj k)
    {
        AddKopDesa(doc, p);
        doc.Blocks.Add(Para("LEMBAR KENDALI & FAKTUR PAJAK BENDAHARA DESA", 14.5, true, TextAlignment.Center, 10, underline: true));
        doc.Blocks.Add(BuildTable(
        [
            ["Instansi Pemotong / NPWP", $"PEMERINTAH {p.NamaDesa} / {p.NpwpDesa}"],
            ["Rekanan / NPWP", $"{k.NamaPenerima} / {(string.IsNullOrWhiteSpace(k.NpwpPenerima) ? "Non-NPWP" : k.NpwpPenerima)}"],
            ["Kegiatan & No. Bukti", $"{k.NamaKegiatan} ({k.NomorBukti})"],
            ["Nilai Bruto / DPP", $"{FormatHelper.Rupiah(k.TotalBruto)}  /  DPP: {FormatHelper.Rupiah(k.Dpp)}"],
            ["PPN (KAP " + (k.KodeAkunPajakPpn == "" ? "-" : k.KodeAkunPajakPpn) + "/" + (k.KodeJenisSetoranPpn == "" ? "-" : k.KodeJenisSetoranPpn) + ")", $"{k.TarifPpn:0.##}% = {FormatHelper.Rupiah(k.NominalPpn)}"],
            [$"{k.JenisPphLabel} (KAP {(k.KodeAkunPajakPph == "" ? "-" : k.KodeAkunPajakPph)}/{(k.KodeJenisSetoranPph == "" ? "-" : k.KodeJenisSetoranPph)})", $"{k.TarifPph:0.##}% = {FormatHelper.Rupiah(k.NominalPph)}"],
            ["TOTAL PAJAK WAJIB SETOR", $"{FormatHelper.Rupiah(k.TotalPajak)} ({TerbilangHelper.ToRupiahWords(k.TotalPajak)})"],
            ["Nilai Netto ke Rekanan", FormatHelper.Rupiah(k.TotalNetto)],
            ["Status NTPN", string.IsNullOrWhiteSpace(k.NomorNtpn) ? "Belum diinput NTPN" : k.NomorNtpn]
        ], hasHeader: false, colWidths: [230, 430]));

        doc.Blocks.Add(BuildSignatureRow(
            $"Mengetahui,\nKepala Desa\n\n\n\n{p.NamaKepalaDesa}",
            "",
            $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}\nKaur Keuangan / Bendahara\n\n\n\n{p.NamaKaurKeuangan}"));
    }

    private static Paragraph Para(string text, double size, bool bold, TextAlignment align, double marginBottom, bool underline = false, bool italic = false)
    {
        var run = new Run(text)
        {
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            FontStyle = italic ? FontStyles.Italic : FontStyles.Normal
        };
        if (underline) run.TextDecorations = TextDecorations.Underline;
        return new Paragraph(run)
        {
            FontSize = size,
            TextAlignment = align,
            Margin = new Thickness(0, 0, 0, marginBottom)
        };
    }

    private static Table BuildTable(IReadOnlyList<string[]> rows, bool hasHeader, double[] colWidths)
    {
        var table = new Table { CellSpacing = 0, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(0.5), Margin = new Thickness(0, 4, 0, 12) };
        foreach (var w in colWidths)
            table.Columns.Add(new TableColumn { Width = new GridLength(w) });

        var grp = new TableRowGroup();
        for (int r = 0; r < rows.Count; r++)
        {
            var tr = new TableRow();
            bool isHdr = hasHeader && r == 0;
            if (isHdr) tr.Background = new SolidColorBrush(Color.FromRgb(226, 232, 240));
            for (int c = 0; c < rows[r].Length; c++)
            {
                var p = new Paragraph(new Run(rows[r][c]))
                {
                    Margin = new Thickness(0),
                    FontSize = isHdr ? 11 : 11.5,
                    FontWeight = isHdr ? FontWeights.Bold : FontWeights.Normal,
                    TextAlignment = isHdr ? TextAlignment.Center : TextAlignment.Left
                };
                tr.Cells.Add(new TableCell(p)
                {
                    BorderBrush = Brushes.Gray,
                    BorderThickness = new Thickness(0.5),
                    Padding = new Thickness(6, 4, 6, 4)
                });
            }
            grp.Rows.Add(tr);
        }
        table.RowGroups.Add(grp);
        return table;
    }

    private static Table BuildSignatureRow(string left, string mid, string right)
    {
        var t = new Table { CellSpacing = 0, Margin = new Thickness(0, 22, 0, 0) };
        t.Columns.Add(new TableColumn { Width = new GridLength(220) });
        t.Columns.Add(new TableColumn { Width = new GridLength(220) });
        t.Columns.Add(new TableColumn { Width = new GridLength(220) });
        var grp = new TableRowGroup();
        var tr = new TableRow();
        foreach (var txt in new[] { left, mid, right })
        {
            tr.Cells.Add(new TableCell(new Paragraph(new Run(txt))
            {
                TextAlignment = TextAlignment.Center,
                FontSize = 11,
                Margin = new Thickness(0)
            }));
        }
        grp.Rows.Add(tr);
        t.RowGroups.Add(grp);
        return t;
    }
}
