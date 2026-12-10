using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using PendampingSiskiu.Helpers;
using PendampingSiskiu.Models;

namespace PendampingSiskiu.Services;

public static class SpjWordGenerator
{
    public static void GenerateBundleDocx(
        string outputPath,
        ProfilDesa profil,
        KegiatanSpj k,
        IReadOnlyList<JenisDokumenSpj> dokumenList,
        JenisKertas kertas = JenisKertas.F4)
    {
        var docs = dokumenList.Count > 0 ? dokumenList : [JenisDokumenSpj.Kwitansi];

        using var wordDoc = WordprocessingDocument.Create(outputPath, WordprocessingDocumentType.Document);
        var mainPart = wordDoc.AddMainDocumentPart();
        mainPart.Document = new Document();
        var body = mainPart.Document.AppendChild(new Body());

        for (int idx = 0; idx < docs.Count; idx++)
        {
            if (idx > 0)
            {
                body.AppendChild(new Paragraph(new Run(new Break { Type = BreakValues.Page })));
            }

            switch (docs[idx])
            {
                case JenisDokumenSpj.Kwitansi:
                    AppendKwitansi(body, profil, k);
                    break;
                case JenisDokumenSpj.NotaBelanja:
                    AppendNotaBelanja(body, profil, k);
                    break;
                case JenisDokumenSpj.DaftarHadir:
                    AppendDaftarHadir(body, profil, k);
                    break;
                case JenisDokumenSpj.DaftarHonorHok:
                    AppendDaftarHonor(body, profil, k);
                    break;
                case JenisDokumenSpj.BeritaAcara:
                    AppendBeritaAcara(body, profil, k);
                    break;
                case JenisDokumenSpj.SuratUndangan:
                    AppendSuratUndangan(body, profil, k);
                    break;
                case JenisDokumenSpj.FakturPajak:
                    AppendFakturPajak(body, profil, k);
                    break;
            }
        }

        // Page setup F4 (215mm x 330mm = 12190 x 18709 twips) or A4 (11906 x 16838 twips)
        var secProps = new SectionProperties(
            new PageSize
            {
                Width = kertas == JenisKertas.F4 ? 12190U : 11906U,
                Height = kertas == JenisKertas.F4 ? 18709U : 16838U
            },
            new PageMargin
            {
                Top = 900,
                Bottom = 900,
                Left = 1050,
                Right = 1050
            });
        body.AppendChild(secProps);
        mainPart.Document.Save();
    }

    private static void AppendKopDesa(Body body, ProfilDesa p)
    {
        body.AppendChild(MakeParagraph($"PEMERINTAH {p.NamaKabupaten.ToUpperInvariant()}", 24, bold: true, align: JustificationValues.Center));
        body.AppendChild(MakeParagraph(p.NamaKecamatan.ToUpperInvariant(), 24, bold: true, align: JustificationValues.Center));
        body.AppendChild(MakeParagraph($"PEMERINTAH {p.NamaDesa.ToUpperInvariant()}", 28, bold: true, align: JustificationValues.Center));
        body.AppendChild(MakeParagraph($"{p.AlamatDesa}  Kode Pos {p.KodePos}  |  Email: {p.EmailDesa}", 18, italic: true, align: JustificationValues.Center, bottomBorder: true));
    }

    private static void AppendKwitansi(Body body, ProfilDesa p, KegiatanSpj k)
    {
        AppendKopDesa(body, p);
        body.AppendChild(MakeParagraph("KWITANSI PEMBAYARAN", 26, bold: true, underline: true, align: JustificationValues.Center, spaceBefore: 160));
        body.AppendChild(MakeParagraph($"Nomor Bukti : {k.NomorBukti}  |  No. SPP : {k.NomorSpp}  |  TA {p.TahunAnggaran}", 20, align: JustificationValues.Center, spaceAfter: 160));

        var infoTable = MakeTable(
        [
            ["Kode Kegiatan / Rekening", $"{k.KodeKegiatan} / {k.KodeRekening} ({k.SumberDana})"],
            ["Sudah Terima Dari", $"Kaur Keuangan / Bendahara {p.NamaDesa}"],
            ["Uang Sejumlah", $"# {TerbilangHelper.ToRupiahWords(k.TotalBruto)} #"],
            ["Untuk Pembayaran", k.UraianPembayaran],
            ["Kegiatan", k.NamaKegiatan],
            ["Nilai Bruto", FormatHelper.Rupiah(k.TotalBruto)],
            ["Potongan Pajak", $"PPN ({k.TarifPpn:0.##}%): {FormatHelper.Rupiah(k.NominalPpn)} | {k.JenisPphLabel} ({k.TarifPph:0.##}%): {FormatHelper.Rupiah(k.NominalPph)} | Total Pajak: {FormatHelper.Rupiah(k.TotalPajak)}"],
            ["Jumlah Diterima Bersih", FormatHelper.Rupiah(k.TotalNetto)]
        ], hasHeader: false, borderless: false);
        body.AppendChild(infoTable);

        body.AppendChild(MakeParagraph("", 18, spaceBefore: 240));
        var meteraiText = k.TotalBruto > TaxCalculatorService.BatasMeterai ? "\n[Meterai Rp 10.000]\n" : "\n\n\n";
        var sigTable = MakeTable(
        [
            [
                $"Mengetahui / Setuju Dibayar,\nKepala Desa\n\n\n\n{p.NamaKepalaDesa}",
                $"Lunas Dibayar,\nKaur Keuangan / Bendahara\n\n\n\n{p.NamaKaurKeuangan}",
                $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}\nYang Menerima,{meteraiText}\n{k.NamaPenerima}"
            ]
        ], hasHeader: false, borderless: true, centerAll: true);
        body.AppendChild(sigTable);
    }

    private static void AppendNotaBelanja(Body body, ProfilDesa p, KegiatanSpj k)
    {
        body.AppendChild(MakeParagraph(k.NamaPenerima.ToUpperInvariant(), 26, bold: true));
        body.AppendChild(MakeParagraph($"{k.AlamatPenerima}  {(string.IsNullOrWhiteSpace(k.NpwpPenerima) ? "" : "| NPWP: " + k.NpwpPenerima)}", 18, bottomBorder: true));
        body.AppendChild(MakeParagraph("NOTA / FAKTUR PEMBELIAN", 24, bold: true, align: JustificationValues.Center, spaceBefore: 140));
        body.AppendChild(MakeParagraph($"Tanggal: {FormatHelper.TanggalIndo(k.TanggalTransaksi)} | Kepada: Pelaksana Kegiatan {p.NamaDesa} | Kegiatan: {k.NamaKegiatan}", 19, spaceAfter: 120));

        var items = k.Items.Count > 0
            ? k.Items
            : [new ItemBelanja { NoUrut = 1, NamaBarang = k.UraianPembayaran, Volume = 1, Satuan = "Paket", HargaSatuan = k.TotalBruto }];

        var rows = new List<string[]> { new[] { "No", "Nama Barang / Jasa", "Spesifikasi", "Vol", "Satuan", "Harga Satuan", "Jumlah (Rp)" } };
        int no = 1;
        foreach (var it in items)
        {
            rows.Add([no++.ToString(), it.NamaBarang, it.Spesifikasi, it.Volume.ToString("0.##"), it.Satuan, FormatHelper.Angka(it.HargaSatuan), FormatHelper.Angka(it.Jumlah)]);
        }
        rows.Add(["", "TOTAL PEMBAYARAN", "", "", "", "", FormatHelper.Rupiah(k.TotalBruto)]);

        body.AppendChild(MakeTable(rows, hasHeader: true));
        body.AppendChild(MakeParagraph($"Terbilang: {TerbilangHelper.ToRupiahWords(k.TotalBruto)}", 20, bold: true, italic: true, spaceBefore: 120, spaceAfter: 240));

        body.AppendChild(MakeTable(
        [
            [
                $"Diterima dengan baik,\nPelaksana Kegiatan ({k.JabatanPka})\n\n\n\n{k.PelaksanaKegiatan}",
                $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}\nHormat Kami / Penyedia,\n\n\n\n{k.NamaPenerima}"
            ]
        ], hasHeader: false, borderless: true, centerAll: true));
    }

    private static void AppendDaftarHadir(Body body, ProfilDesa p, KegiatanSpj k)
    {
        AppendKopDesa(body, p);
        body.AppendChild(MakeParagraph("DAFTAR HADIR KEGIATAN", 24, bold: true, underline: true, align: JustificationValues.Center, spaceBefore: 160, spaceAfter: 120));
        body.AppendChild(MakeParagraph($"Kegiatan : {k.NamaKegiatan}", 20));
        body.AppendChild(MakeParagraph($"Hari / Tanggal : {FormatHelper.HariTanggalIndo(k.TanggalAcara)}  |  Waktu : {k.WaktuAcara}", 20));
        body.AppendChild(MakeParagraph($"Tempat : {k.TempatAcara}", 20, spaceAfter: 120));

        var peserta = k.PenerimaHonors.Count > 0
            ? k.PenerimaHonors
            : Enumerable.Range(1, 10).Select(i => new PenerimaHonor { NoUrut = i }).ToList();

        var rows = new List<string[]> { new[] { "No", "Nama Lengkap", "Jabatan / Unsur", "Alamat", "Tanda Tangan" } };
        int no = 1;
        foreach (var ps in peserta)
        {
            rows.Add([no.ToString(), ps.Nama, ps.JabatanUnsur, ps.AlamatNik, no % 2 == 1 ? $"{no}." : $"          {no}."]);
            no++;
        }
        body.AppendChild(MakeTable(rows, hasHeader: true));
        body.AppendChild(MakeParagraph("", 18, spaceBefore: 220));
        body.AppendChild(MakeTable(
        [
            [
                $"Mengetahui,\nKepala Desa\n\n\n\n{p.NamaKepalaDesa}",
                $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalAcara)}\nPelaksana Kegiatan ({k.JabatanPka})\n\n\n\n{k.PelaksanaKegiatan}"
            ]
        ], hasHeader: false, borderless: true, centerAll: true));
    }

    private static void AppendDaftarHonor(Body body, ProfilDesa p, KegiatanSpj k)
    {
        AppendKopDesa(body, p);
        body.AppendChild(MakeParagraph("DAFTAR PENERIMAAN HONORARIUM / UPAH HOK", 24, bold: true, underline: true, align: JustificationValues.Center, spaceBefore: 140));
        body.AppendChild(MakeParagraph($"Kegiatan: {k.KodeKegiatan} - {k.NamaKegiatan} | Kode Rek: {k.KodeRekening} ({k.SumberDana})", 19, align: JustificationValues.Center, spaceAfter: 120));

        var daftar = k.PenerimaHonors.Count > 0
            ? k.PenerimaHonors
            : [new PenerimaHonor { NoUrut = 1, Nama = k.NamaPenerima, JabatanUnsur = k.JabatanPenerima, JumlahHariJam = 1, SatuanHariJam = "OK", TarifSatuan = k.TotalBruto, TarifPph21Persen = k.JenisPph == JenisPph.PPh21 ? k.TarifPph : 0m }];

        var rows = new List<string[]> { new[] { "No", "Nama Penerima", "Jabatan / Gol", "Vol", "Tarif", "Bruto (Rp)", "PPh 21", "Diterima (Rp)", "TTD" } };
        int no = 1;
        foreach (var h in daftar)
        {
            rows.Add([no.ToString(), h.Nama, h.JabatanUnsur, $"{h.JumlahHariJam:0.##} {h.SatuanHariJam}", FormatHelper.Angka(h.TarifSatuan), FormatHelper.Angka(h.JumlahBruto), FormatHelper.Angka(h.PotonganPph21), FormatHelper.Angka(h.JumlahDiterima), $"{no}."]);
            no++;
        }
        rows.Add(["", "JUMLAH TOTAL", "", "", "", FormatHelper.Angka(daftar.Sum(x => x.JumlahBruto)), FormatHelper.Angka(daftar.Sum(x => x.PotonganPph21)), FormatHelper.Angka(daftar.Sum(x => x.JumlahDiterima)), ""]);
        body.AppendChild(MakeTable(rows, hasHeader: true));
        body.AppendChild(MakeParagraph($"Terbilang: {TerbilangHelper.ToRupiahWords(daftar.Sum(x => x.JumlahBruto))}", 19, italic: true, spaceBefore: 100, spaceAfter: 200));

        body.AppendChild(MakeTable(
        [
            [
                $"Mengetahui / Setuju Dibayar,\nKepala Desa\n\n\n\n{p.NamaKepalaDesa}",
                $"Lunas Dibayar,\nKaur Keuangan / Bendahara\n\n\n\n{p.NamaKaurKeuangan}",
                $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}\nPelaksana Kegiatan\n\n\n\n{k.PelaksanaKegiatan}"
            ]
        ], hasHeader: false, borderless: true, centerAll: true));
    }

    private static void AppendBeritaAcara(Body body, ProfilDesa p, KegiatanSpj k)
    {
        AppendKopDesa(body, p);
        body.AppendChild(MakeParagraph("BERITA ACARA SERAH TERIMA / PELAKSANAAN KEGIATAN", 24, bold: true, underline: true, align: JustificationValues.Center, spaceBefore: 160));
        body.AppendChild(MakeParagraph($"Nomor : {(string.IsNullOrWhiteSpace(k.NomorBeritaAcara) ? $".../BA/{p.KodeDesa}/{p.TahunAnggaran}" : k.NomorBeritaAcara)}", 20, align: JustificationValues.Center, spaceAfter: 160));

        body.AppendChild(MakeParagraph($"{FormatHelper.KalimatPembukaBeritaAcara(k.TanggalBeritaAcara)}, bertempat di {k.TempatAcara}, kami yang bertanda tangan di bawah ini:", 20, align: JustificationValues.Both, spaceAfter: 100));
        body.AppendChild(MakeParagraph($"1. {k.NamaPenerima} ({k.JabatanPenerima}), beralamat di {k.AlamatPenerima}, selanjutnya disebut PIHAK PERTAMA.", 20, spaceAfter: 60));
        body.AppendChild(MakeParagraph($"2. {k.PelaksanaKegiatan} ({k.JabatanPka} {p.NamaDesa}), beralamat di {p.AlamatDesa}, selanjutnya disebut PIHAK KEDUA.", 20, spaceAfter: 120));

        var isi = string.IsNullOrWhiteSpace(k.IsiBeritaAcara)
            ? $"PIHAK PERTAMA telah menyerahkan hasil pekerjaan / barang untuk Kegiatan {k.NamaKegiatan} senilai {FormatHelper.Rupiah(k.TotalBruto)} ({TerbilangHelper.ToRupiahWords(k.TotalBruto)}) kepada PIHAK KEDUA dalam keadaan baik, cukup, dan sesuai RAB Tahun Anggaran {p.TahunAnggaran}."
            : k.IsiBeritaAcara;
        body.AppendChild(MakeParagraph(isi, 20, align: JustificationValues.Both, spaceAfter: 120));
        body.AppendChild(MakeParagraph("Demikian Berita Acara ini dibuat dengan sebenarnya untuk dipergunakan sebagai kelengkapan SPJ APBDes.", 20, align: JustificationValues.Both, spaceAfter: 220));

        body.AppendChild(MakeTable(
        [
            [
                $"PIHAK PERTAMA,\nYang Menyerahkan\n\n\n\n{k.NamaPenerima}",
                $"PIHAK KEDUA,\nYang Menerima (PKA)\n\n\n\n{k.PelaksanaKegiatan}"
            ]
        ], hasHeader: false, borderless: true, centerAll: true));
        body.AppendChild(MakeParagraph($"Mengetahui,\nKepala Desa\n\n\n\n{p.NamaKepalaDesa}", 20, bold: true, align: JustificationValues.Center, spaceBefore: 220));
    }

    private static void AppendSuratUndangan(Body body, ProfilDesa p, KegiatanSpj k)
    {
        AppendKopDesa(body, p);
        body.AppendChild(MakeParagraph("", 16, spaceBefore: 100));
        body.AppendChild(MakeTable(
        [
            [
                $"Nomor    : {k.NomorSuratUndangan}\nSifat    : Penting\nLampiran : -\nPerihal  : {(string.IsNullOrWhiteSpace(k.PerihalAcara) ? k.NamaKegiatan : k.PerihalAcara)}",
                $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalSuratUndangan)}\n\nKepada Yth.\nBapak/Ibu/Sdr. Peserta Kegiatan\ndi - {p.KotaPenandatanganan}"
            ]
        ], hasHeader: false, borderless: true));

        body.AppendChild(MakeParagraph("Dengan hormat,", 20, spaceBefore: 160, spaceAfter: 100));
        body.AppendChild(MakeParagraph(
            $"Sehubungan dengan pelaksanaan kegiatan {k.NamaKegiatan} Pemerintah {p.NamaDesa} Tahun Anggaran {p.TahunAnggaran}, bersama ini kami mengharap kehadiran Bapak/Ibu/Saudara pada:",
            20, align: JustificationValues.Both, spaceAfter: 100));
        body.AppendChild(MakeParagraph($"Hari / Tanggal : {FormatHelper.HariTanggalIndo(k.TanggalAcara)}", 20));
        body.AppendChild(MakeParagraph($"Waktu          : {k.WaktuAcara}", 20));
        body.AppendChild(MakeParagraph($"Tempat         : {k.TempatAcara}", 20));
        body.AppendChild(MakeParagraph($"Acara          : {(string.IsNullOrWhiteSpace(k.PerihalAcara) ? k.NamaKegiatan : k.PerihalAcara)}", 20, bold: true, spaceAfter: 140));
        body.AppendChild(MakeParagraph("Demikian surat undangan ini kami sampaikan, atas perhatian dan kehadirannya kami ucapkan terima kasih.", 20, align: JustificationValues.Both, spaceAfter: 260));

        body.AppendChild(MakeTable(
        [
            ["", $"Kepala Desa {p.NamaDesa.Replace("DESA ", "", StringComparison.OrdinalIgnoreCase)}\n\n\n\n{p.NamaKepalaDesa}"]
        ], hasHeader: false, borderless: true, centerAll: true));
    }

    private static void AppendFakturPajak(Body body, ProfilDesa p, KegiatanSpj k)
    {
        AppendKopDesa(body, p);
        body.AppendChild(MakeParagraph("LEMBAR KENDALI & RINCIAN PAJAK (PPN / PPh 21, 22, 23)", 24, bold: true, underline: true, align: JustificationValues.Center, spaceBefore: 140, spaceAfter: 120));

        body.AppendChild(MakeTable(
        [
            ["Instansi Pemotong / NPWP Desa", $"PEMERINTAH {p.NamaDesa} / {p.NpwpDesa}"],
            ["Nama Rekanan / NPWP", $"{k.NamaPenerima} / {(string.IsNullOrWhiteSpace(k.NpwpPenerima) ? "Non-NPWP" : k.NpwpPenerima)}"],
            ["Kegiatan & No. Bukti", $"{k.NamaKegiatan} ({k.NomorBukti})"],
            ["Tanggal Transaksi", FormatHelper.TanggalIndo(k.TanggalTransaksi)],
            ["Status Setor / NTPN", string.IsNullOrWhiteSpace(k.NomorNtpn) ? "Belum diinput NTPN" : k.NomorNtpn]
        ], hasHeader: false));

        body.AppendChild(MakeParagraph("Rincian Perhitungan Pajak:", 20, bold: true, spaceBefore: 140, spaceAfter: 80));
        body.AppendChild(MakeTable(
        [
            ["Jenis Pajak", "KAP", "KJS", "DPP (Rp)", "Tarif", "Nominal (Rp)"],
            ["PPN Dalam Negeri", k.KodeAkunPajakPpn, k.KodeJenisSetoranPpn, FormatHelper.Angka(k.Dpp), k.KenaPpn ? $"{k.TarifPpn:0.##}%" : "0%", FormatHelper.Angka(k.NominalPpn)],
            [k.JenisPphLabel, k.KodeAkunPajakPph, k.KodeJenisSetoranPph, FormatHelper.Angka(k.Dpp), k.JenisPph != JenisPph.None ? $"{k.TarifPph:0.##}%" : "0%", FormatHelper.Angka(k.NominalPph)],
            ["TOTAL PAJAK WAJIB SETOR", "", "", "", "", FormatHelper.Rupiah(k.TotalPajak)]
        ], hasHeader: true));

        body.AppendChild(MakeParagraph($"Bruto: {FormatHelper.Rupiah(k.TotalBruto)}  |  Total Pajak: {FormatHelper.Rupiah(k.TotalPajak)}  |  Netto Diterima Rekanan: {FormatHelper.Rupiah(k.TotalNetto)}", 20, bold: true, spaceBefore: 120, spaceAfter: 240));
        body.AppendChild(MakeTable(
        [
            [
                $"Mengetahui,\nKepala Desa\n\n\n\n{p.NamaKepalaDesa}",
                $"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}\nKaur Keuangan / Bendahara\n\n\n\n{p.NamaKaurKeuangan}"
            ]
        ], hasHeader: false, borderless: true, centerAll: true));
    }

    private static Paragraph MakeParagraph(
        string text,
        int fontSizeHalfPt = 20,
        bool bold = false,
        bool italic = false,
        bool underline = false,
        JustificationValues? align = null,
        int spaceBefore = 0,
        int spaceAfter = 40,
        bool bottomBorder = false)
    {
        var pProps = new ParagraphProperties(
            new SpacingBetweenLines { Before = spaceBefore.ToString(), After = spaceAfter.ToString(), Line = "260", LineRule = LineSpacingRuleValues.Auto });
        if (align.HasValue) pProps.AppendChild(new Justification { Val = align.Value });
        if (bottomBorder)
        {
            pProps.AppendChild(new ParagraphBorders(
                new BottomBorder { Val = BorderValues.Double, Color = "000000", Size = 12, Space = 4 }));
        }

        var rProps = new RunProperties(
            new RunFonts { Ascii = "Arial", HighAnsi = "Arial" },
            new FontSize { Val = fontSizeHalfPt.ToString() });
        if (bold) rProps.AppendChild(new Bold());
        if (italic) rProps.AppendChild(new Italic());
        if (underline) rProps.AppendChild(new Underline { Val = UnderlineValues.Single });

        var run = new Run(rProps);
        var lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) run.AppendChild(new Break());
            run.AppendChild(new Text(lines[i]) { Space = SpaceProcessingModeValues.Preserve });
        }

        return new Paragraph(pProps, run);
    }

    private static Table MakeTable(IReadOnlyList<string[]> rows, bool hasHeader, bool borderless = false, bool centerAll = false)
    {
        var tbl = new Table();
        var borderVal = borderless ? BorderValues.None : BorderValues.Single;
        var tblProps = new TableProperties(
            new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
            new TableBorders(
                new TopBorder { Val = borderVal, Size = 6, Color = "444444" },
                new BottomBorder { Val = borderVal, Size = 6, Color = "444444" },
                new LeftBorder { Val = borderVal, Size = 6, Color = "444444" },
                new RightBorder { Val = borderVal, Size = 6, Color = "444444" },
                new InsideHorizontalBorder { Val = borderVal, Size = 4, Color = "666666" },
                new InsideVerticalBorder { Val = borderVal, Size = 4, Color = "666666" }),
            new TableCellMarginDefault(
                new TopMargin { Width = "60", Type = TableWidthUnitValues.Dxa },
                new BottomMargin { Width = "60", Type = TableWidthUnitValues.Dxa },
                new LeftMargin { Width = "90", Type = TableWidthUnitValues.Dxa },
                new RightMargin { Width = "90", Type = TableWidthUnitValues.Dxa }));
        tbl.AppendChild(tblProps);

        for (int r = 0; r < rows.Count; r++)
        {
            var tr = new TableRow();
            bool isHdr = hasHeader && r == 0;
            for (int c = 0; c < rows[r].Length; c++)
            {
                var tc = new TableCell();
                if (isHdr)
                {
                    tc.AppendChild(new TableCellProperties(
                        new Shading { Val = ShadingPatternValues.Clear, Fill = "E2E8F0" }));
                }

                var align = centerAll || isHdr ? JustificationValues.Center : JustificationValues.Left;
                tc.AppendChild(MakeParagraph(rows[r][c], isHdr ? 18 : 19, bold: isHdr, align: align, spaceAfter: 20));
                tr.AppendChild(tc);
            }
            tbl.AppendChild(tr);
        }

        return tbl;
    }
}
