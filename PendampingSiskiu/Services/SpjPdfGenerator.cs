using PendampingSiskiu.Helpers;
using PendampingSiskiu.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PendampingSiskiu.Services;

public static class SpjPdfGenerator
{
    static SpjPdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private static PageSize ResolvePageSize(JenisKertas kertas) => kertas switch
    {
        JenisKertas.F4 => new PageSize(215, 330, Unit.Millimetre),
        _ => PageSizes.A4
    };

    public static void GenerateBundlePdf(
        string outputPath,
        ProfilDesa profil,
        KegiatanSpj k,
        IReadOnlyList<JenisDokumenSpj> dokumenList,
        JenisKertas kertas = JenisKertas.F4)
    {
        var pageSize = ResolvePageSize(kertas);
        var docs = dokumenList.Count > 0 ? dokumenList : [JenisDokumenSpj.Kwitansi];

        Document.Create(container =>
        {
            foreach (var docType in docs)
            {
                container.Page(page =>
                {
                    page.Size(pageSize);
                    page.MarginHorizontal(18, Unit.Millimetre);
                    page.MarginVertical(15, Unit.Millimetre);
                    page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(10).FontColor(Colors.Black));

                    page.Content().Column(col =>
                    {
                        switch (docType)
                        {
                            case JenisDokumenSpj.Kwitansi:
                                BuildKwitansi(col, profil, k);
                                break;
                            case JenisDokumenSpj.NotaBelanja:
                                BuildNotaBelanja(col, profil, k);
                                break;
                            case JenisDokumenSpj.DaftarHadir:
                                BuildDaftarHadir(col, profil, k);
                                break;
                            case JenisDokumenSpj.DaftarHonorHok:
                                BuildDaftarHonor(col, profil, k);
                                break;
                            case JenisDokumenSpj.BeritaAcara:
                                BuildBeritaAcara(col, profil, k);
                                break;
                            case JenisDokumenSpj.SuratUndangan:
                                BuildSuratUndangan(col, profil, k);
                                break;
                            case JenisDokumenSpj.FakturPajak:
                                BuildFakturPajak(col, profil, k);
                                break;
                        }
                    });

                    page.Footer().AlignRight().Text(txt =>
                    {
                        txt.Span($"Pendamping Siskeudes • {profil.NamaDesa} TA {profil.TahunAnggaran} • Hal. ").FontSize(8).FontColor(Colors.Grey.Darken1);
                        txt.CurrentPageNumber().FontSize(8).FontColor(Colors.Grey.Darken1);
                        txt.Span(" / ").FontSize(8).FontColor(Colors.Grey.Darken1);
                        txt.TotalPages().FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
                });
            }
        }).GeneratePdf(outputPath);
    }

    public static void GenerateBkuPdf(
        string outputPath,
        ProfilDesa profil,
        IReadOnlyList<TransaksiKas> transaksi,
        string judulFilter,
        JenisKertas kertas = JenisKertas.F4)
    {
        var pageSize = ResolvePageSize(kertas).Landscape();

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(pageSize);
                page.MarginHorizontal(15, Unit.Millimetre);
                page.MarginVertical(14, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(9).FontColor(Colors.Black));

                page.Content().Column(col =>
                {
                    BuildKopDesa(col, profil);
                    col.Item().PaddingTop(8).AlignCenter().Text("BUKU KAS UMUM (BKU) PEMERINTAH DESA").Bold().FontSize(12);
                    col.Item().AlignCenter().Text($"TAHUN ANGGARAN {profil.TahunAnggaran} • {judulFilter}").FontSize(9.5f);
                    col.Item().PaddingTop(8).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(28);
                            c.ConstantColumn(65);
                            c.ConstantColumn(80);
                            c.RelativeColumn(3);
                            c.ConstantColumn(62);
                            c.ConstantColumn(45);
                            c.ConstantColumn(88);
                            c.ConstantColumn(88);
                            c.ConstantColumn(95);
                        });

                        table.Header(h =>
                        {
                            foreach (var hdr in new[] { "No", "Tanggal", "No. Bukti", "Uraian Transaksi", "Kode Rek.", "Sumber", "Penerimaan (Rp)", "Pengeluaran (Rp)", "Saldo (Rp)" })
                            {
                                h.Cell().Background(Colors.Grey.Lighten3).Border(0.7f).Padding(4).AlignCenter().Text(hdr).Bold().FontSize(8.5f);
                            }
                        });

                        int no = 1;
                        foreach (var t in transaksi)
                        {
                            table.Cell().Border(0.5f).Padding(3).AlignCenter().Text(no++.ToString());
                            table.Cell().Border(0.5f).Padding(3).AlignCenter().Text(t.Tanggal.ToString("dd/MM/yyyy"));
                            table.Cell().Border(0.5f).Padding(3).Text(t.NomorBukti);
                            table.Cell().Border(0.5f).Padding(3).Text(t.Uraian);
                            table.Cell().Border(0.5f).Padding(3).AlignCenter().Text(t.KodeRekening);
                            table.Cell().Border(0.5f).Padding(3).AlignCenter().Text($"{t.SumberDana}/{t.JenisKas[0]}");
                            table.Cell().Border(0.5f).Padding(3).AlignRight().Text(t.Penerimaan > 0 ? FormatHelper.Angka(t.Penerimaan) : "-");
                            table.Cell().Border(0.5f).Padding(3).AlignRight().Text(t.Pengeluaran > 0 ? FormatHelper.Angka(t.Pengeluaran) : "-");
                            table.Cell().Border(0.5f).Padding(3).AlignRight().Text(FormatHelper.Angka(t.SaldoBerjalan));
                        }

                        var totalIn = transaksi.Sum(t => t.Penerimaan);
                        var totalOut = transaksi.Sum(t => t.Pengeluaran);
                        var saldoAkhir = transaksi.LastOrDefault()?.SaldoBerjalan ?? 0m;

                        table.Cell().ColumnSpan(6).Background(Colors.Grey.Lighten4).Border(0.7f).Padding(4).AlignRight().Text("JUMLAH TOTAL").Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Border(0.7f).Padding(4).AlignRight().Text(FormatHelper.Angka(totalIn)).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Border(0.7f).Padding(4).AlignRight().Text(FormatHelper.Angka(totalOut)).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Border(0.7f).Padding(4).AlignRight().Text(FormatHelper.Angka(saldoAkhir)).Bold();
                    });

                    col.Item().PaddingTop(18).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignCenter().Text("Mengetahui,");
                            c.Item().AlignCenter().Text("Kepala Desa " + profil.NamaDesa.Replace("DESA ", "", StringComparison.OrdinalIgnoreCase)).Bold();
                            c.Item().PaddingTop(42).AlignCenter().Text(profil.NamaKepalaDesa).Bold().Underline();
                        });
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignCenter().Text($"{profil.KotaPenandatanganan}, {FormatHelper.TanggalIndo(DateTime.Today)}");
                            c.Item().AlignCenter().Text("Kaur Keuangan / Bendahara Desa").Bold();
                            c.Item().PaddingTop(42).AlignCenter().Text(profil.NamaKaurKeuangan).Bold().Underline();
                        });
                    });
                });
            });
        }).GeneratePdf(outputPath);
    }

    private static void BuildKopDesa(ColumnDescriptor col, ProfilDesa p)
    {
        col.Item().AlignCenter().Text($"PEMERINTAH {p.NamaKabupaten.ToUpperInvariant()}").Bold().FontSize(12);
        col.Item().AlignCenter().Text(p.NamaKecamatan.ToUpperInvariant()).Bold().FontSize(12);
        col.Item().AlignCenter().Text($"PEMERINTAH {p.NamaDesa.ToUpperInvariant()}").Bold().FontSize(14);
        col.Item().AlignCenter().Text($"{p.AlamatDesa}  Kode Pos {p.KodePos}").FontSize(8.5f);
        if (!string.IsNullOrWhiteSpace(p.EmailDesa))
            col.Item().AlignCenter().Text($"Email: {p.EmailDesa}").FontSize(8.5f).Italic();
        col.Item().PaddingTop(4).LineHorizontal(2f).LineColor(Colors.Black);
        col.Item().PaddingTop(1.5f).LineHorizontal(0.6f).LineColor(Colors.Black);
    }

    private static void BuildKwitansi(ColumnDescriptor col, ProfilDesa p, KegiatanSpj k)
    {
        BuildKopDesa(col, p);
        col.Item().PaddingTop(10).AlignCenter().Text("KWITANSI PEMBAYARAN").Bold().FontSize(14).Underline();
        col.Item().AlignCenter().Text($"Nomor Bukti : {k.NomorBukti}").FontSize(10);

        col.Item().PaddingTop(10).Border(0.8f).Padding(10).Column(box =>
        {
            box.Item().Row(r =>
            {
                r.RelativeItem().Text($"Tahun Anggaran : {p.TahunAnggaran}").FontSize(9.5f);
                r.RelativeItem().AlignRight().Text($"Kode Rekening : {k.KodeRekening} ({k.SumberDana})").FontSize(9.5f);
            });
            box.Item().Row(r =>
            {
                r.RelativeItem().Text($"Kode Kegiatan  : {k.KodeKegiatan}").FontSize(9.5f);
                r.RelativeItem().AlignRight().Text($"No. SPP : {k.NomorSpp}").FontSize(9.5f);
            });
            box.Item().PaddingVertical(6).LineHorizontal(0.6f).LineColor(Colors.Grey.Darken1);

            KeyValueRow(box, "Sudah Terima Dari", $"Kaur Keuangan / Bendahara {p.NamaDesa}");
            KeyValueRow(box, "Uang Sejumlah", $"# {TerbilangHelper.ToRupiahWords(k.TotalBruto)} #", boldValue: true, italicValue: true);
            KeyValueRow(box, "Untuk Pembayaran", k.UraianPembayaran);
            KeyValueRow(box, "Kegiatan", $"{k.KodeKegiatan} - {k.NamaKegiatan}");
            KeyValueRow(box, "Bidang", k.NamaBidang);

            box.Item().PaddingTop(10).Row(r =>
            {
                r.RelativeItem(1.2f).Background(Colors.Grey.Lighten4).Border(1f).Padding(8).Column(amt =>
                {
                    amt.Item().Text("JUMLAH BRUTO").FontSize(8.5f).Bold();
                    amt.Item().Text(FormatHelper.Rupiah(k.TotalBruto)).FontSize(14).Bold();
                });

                r.ConstantItem(12);

                r.RelativeItem(1.4f).Border(0.6f).Padding(6).Column(tax =>
                {
                    tax.Item().Text("Rincian Pemotongan Pajak:").Bold().FontSize(8.5f);
                    tax.Item().Text($"• DPP             : {FormatHelper.Rupiah(k.Dpp)}").FontSize(8.5f);
                    tax.Item().Text($"• PPN ({k.TarifPpn:0.##}%)     : {FormatHelper.Rupiah(k.NominalPpn)}").FontSize(8.5f);
                    tax.Item().Text($"• {k.JenisPphLabel} ({k.TarifPph:0.##}%) : {FormatHelper.Rupiah(k.NominalPph)}").FontSize(8.5f);
                    tax.Item().LineHorizontal(0.5f);
                    tax.Item().Text($"• Diterima Bersih : {FormatHelper.Rupiah(k.TotalNetto)}").Bold().FontSize(9);
                });
            });
        });

        // Area Tanda Tangan
        col.Item().PaddingTop(18).Row(r =>
        {
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text("Mengetahui / Setuju Dibayar,");
                c.Item().AlignCenter().Text("Kepala Desa").Bold();
                c.Item().PaddingTop(48).AlignCenter().Text(p.NamaKepalaDesa).Bold().Underline();
            });

            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text("Lunas Dibayar,");
                c.Item().AlignCenter().Text("Kaur Keuangan / Bendahara").Bold();
                c.Item().PaddingTop(48).AlignCenter().Text(p.NamaKaurKeuangan).Bold().Underline();
            });

            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text($"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}");
                c.Item().AlignCenter().Text("Yang Menerima,").Bold();
                if (k.TotalBruto > TaxCalculatorService.BatasMeterai)
                {
                    c.Item().PaddingTop(8).AlignCenter().Border(0.6f).PaddingHorizontal(10).PaddingVertical(6)
                        .Text("Meterai\nRp 10.000").FontSize(7.5f).FontColor(Colors.Grey.Darken1).AlignCenter();
                    c.Item().PaddingTop(12).AlignCenter().Text(k.NamaPenerima).Bold().Underline();
                }
                else
                {
                    c.Item().PaddingTop(48).AlignCenter().Text(k.NamaPenerima).Bold().Underline();
                }
                if (!string.IsNullOrWhiteSpace(k.JabatanPenerima))
                    c.Item().AlignCenter().Text(k.JabatanPenerima).FontSize(8.5f);
            });
        });

        col.Item().PaddingTop(16).AlignCenter().Column(c =>
        {
            c.Item().AlignCenter().Text("Telah Diperiksa & Diverifikasi oleh Pelaksana Kegiatan Anggaran (PKA),").FontSize(9);
            c.Item().AlignCenter().Text(k.JabatanPka).Bold().FontSize(9.5f);
            c.Item().PaddingTop(36).AlignCenter().Text(k.PelaksanaKegiatan).Bold().Underline();
        });
    }

    private static void BuildNotaBelanja(ColumnDescriptor col, ProfilDesa p, KegiatanSpj k)
    {
        // Header Toko / Penyedia
        col.Item().Row(r =>
        {
            r.RelativeItem(1.5f).Column(left =>
            {
                left.Item().Text(string.IsNullOrWhiteSpace(k.NamaPenerima) ? "PENYEDIA BARANG / TOKO" : k.NamaPenerima.ToUpperInvariant()).Bold().FontSize(13);
                if (!string.IsNullOrWhiteSpace(k.AlamatPenerima))
                    left.Item().Text(k.AlamatPenerima).FontSize(9);
                if (!string.IsNullOrWhiteSpace(k.NpwpPenerima))
                    left.Item().Text($"NPWP: {k.NpwpPenerima}").FontSize(9);
            });

            r.RelativeItem(1f).AlignRight().Column(right =>
            {
                right.Item().AlignRight().Text("NOTA / FAKTUR PEMBELIAN").Bold().FontSize(12);
                right.Item().AlignRight().Text($"Tanggal : {FormatHelper.TanggalIndo(k.TanggalTransaksi)}").FontSize(9);
                right.Item().AlignRight().Text($"No. Bukti : {k.NomorBukti}").FontSize(9);
                right.Item().AlignRight().Text($"Kepada Yth. : Pelaksana Kegiatan {p.NamaDesa}").FontSize(9);
            });
        });

        col.Item().PaddingVertical(6).LineHorizontal(1.2f);
        col.Item().PaddingBottom(6).Text($"Kegiatan: {k.KodeKegiatan} - {k.NamaKegiatan}").FontSize(9.5f).Bold();

        var items = k.Items.Count > 0
            ? k.Items
            : [new ItemBelanja { NoUrut = 1, NamaBarang = k.UraianPembayaran, Volume = 1, Satuan = "Paket", HargaSatuan = k.TotalBruto }];

        col.Item().Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(28);
                c.RelativeColumn(3);
                c.RelativeColumn(1.5f);
                c.ConstantColumn(45);
                c.ConstantColumn(45);
                c.ConstantColumn(85);
                c.ConstantColumn(95);
            });

            table.Header(h =>
            {
                foreach (var hdr in new[] { "No", "Nama Barang / Jasa", "Spesifikasi", "Vol", "Satuan", "Harga Satuan", "Jumlah (Rp)" })
                    h.Cell().Background(Colors.Grey.Lighten3).Border(0.7f).Padding(4).AlignCenter().Text(hdr).Bold().FontSize(9);
            });

            int no = 1;
            foreach (var it in items)
            {
                table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(no++.ToString());
                table.Cell().Border(0.5f).Padding(4).Text(it.NamaBarang);
                table.Cell().Border(0.5f).Padding(4).Text(it.Spesifikasi);
                table.Cell().Border(0.5f).Padding(4).AlignRight().Text(it.Volume.ToString("0.##"));
                table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(it.Satuan);
                table.Cell().Border(0.5f).Padding(4).AlignRight().Text(FormatHelper.Angka(it.HargaSatuan));
                table.Cell().Border(0.5f).Padding(4).AlignRight().Text(FormatHelper.Angka(it.Jumlah));
            }

            table.Cell().ColumnSpan(6).Border(0.7f).Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text("TOTAL PEMBAYARAN").Bold();
            table.Cell().Border(0.7f).Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(FormatHelper.Rupiah(k.TotalBruto)).Bold();
        });

        col.Item().PaddingTop(8).Text($"Terbilang: {TerbilangHelper.ToRupiahWords(k.TotalBruto)}").Italic().Bold().FontSize(9.5f);
        if (k.TotalPajak > 0)
        {
            col.Item().PaddingTop(4).Text($"Catatan Pajak: DPP {FormatHelper.Rupiah(k.Dpp)} | PPN {FormatHelper.Rupiah(k.NominalPpn)} | {k.JenisPphLabel} {FormatHelper.Rupiah(k.NominalPph)} | Netto Diterima Penyedia {FormatHelper.Rupiah(k.TotalNetto)}")
                .FontSize(8.5f).FontColor(Colors.Grey.Darken2);
        }

        col.Item().PaddingTop(24).Row(r =>
        {
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text("Telah Diterima dengan Baik,");
                c.Item().AlignCenter().Text($"Pelaksana Kegiatan ({k.JabatanPka})").Bold();
                c.Item().PaddingTop(48).AlignCenter().Text(k.PelaksanaKegiatan).Bold().Underline();
            });
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text($"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}");
                c.Item().AlignCenter().Text("Hormat Kami / Penyedia,").Bold();
                c.Item().PaddingTop(48).AlignCenter().Text(k.NamaPenerima).Bold().Underline();
            });
        });
    }

    private static void BuildDaftarHadir(ColumnDescriptor col, ProfilDesa p, KegiatanSpj k)
    {
        BuildKopDesa(col, p);
        col.Item().PaddingTop(10).AlignCenter().Text("DAFTAR HADIR KEGIATAN").Bold().FontSize(13).Underline();

        col.Item().PaddingTop(8).Column(meta =>
        {
            KeyValueRow(meta, "Nama Kegiatan", k.NamaKegiatan);
            KeyValueRow(meta, "Hari / Tanggal", FormatHelper.HariTanggalIndo(k.TanggalAcara));
            KeyValueRow(meta, "Waktu", k.WaktuAcara);
            KeyValueRow(meta, "Tempat", k.TempatAcara);
        });

        var peserta = k.PenerimaHonors.Count > 0
            ? k.PenerimaHonors
            : Enumerable.Range(1, 10).Select(i => new PenerimaHonor { NoUrut = i, Nama = "", JabatanUnsur = "", AlamatNik = "" }).ToList();

        col.Item().PaddingTop(10).Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(28);
                c.RelativeColumn(2.2f);
                c.RelativeColumn(1.8f);
                c.RelativeColumn(1.5f);
                c.ConstantColumn(75);
                c.ConstantColumn(75);
            });

            table.Header(h =>
            {
                h.Cell().Background(Colors.Grey.Lighten3).Border(0.7f).Padding(5).AlignCenter().Text("No").Bold();
                h.Cell().Background(Colors.Grey.Lighten3).Border(0.7f).Padding(5).AlignCenter().Text("Nama Lengkap").Bold();
                h.Cell().Background(Colors.Grey.Lighten3).Border(0.7f).Padding(5).AlignCenter().Text("Jabatan / Unsur").Bold();
                h.Cell().Background(Colors.Grey.Lighten3).Border(0.7f).Padding(5).AlignCenter().Text("Alamat").Bold();
                h.Cell().ColumnSpan(2).Background(Colors.Grey.Lighten3).Border(0.7f).Padding(5).AlignCenter().Text("Tanda Tangan").Bold();
            });

            int no = 1;
            foreach (var ps in peserta)
            {
                table.Cell().Border(0.5f).Padding(6).AlignCenter().Text(no.ToString());
                table.Cell().Border(0.5f).Padding(6).Text(ps.Nama);
                table.Cell().Border(0.5f).Padding(6).Text(ps.JabatanUnsur);
                table.Cell().Border(0.5f).Padding(6).Text(ps.AlamatNik);
                if (no % 2 == 1)
                {
                    table.Cell().Border(0.5f).Padding(6).Text($"{no}.");
                    table.Cell().Border(0.5f).Padding(6).Text("");
                }
                else
                {
                    table.Cell().Border(0.5f).Padding(6).Text("");
                    table.Cell().Border(0.5f).Padding(6).Text($"{no}.");
                }
                no++;
            }
        });

        col.Item().PaddingTop(24).Row(r =>
        {
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text("Mengetahui,");
                c.Item().AlignCenter().Text("Kepala Desa").Bold();
                c.Item().PaddingTop(45).AlignCenter().Text(p.NamaKepalaDesa).Bold().Underline();
            });
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text($"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalAcara)}");
                c.Item().AlignCenter().Text($"Pelaksana Kegiatan ({k.JabatanPka})").Bold();
                c.Item().PaddingTop(45).AlignCenter().Text(k.PelaksanaKegiatan).Bold().Underline();
            });
        });
    }

    private static void BuildDaftarHonor(ColumnDescriptor col, ProfilDesa p, KegiatanSpj k)
    {
        BuildKopDesa(col, p);
        col.Item().PaddingTop(10).AlignCenter().Text("DAFTAR PENERIMAAN HONORARIUM / UPAH HOK").Bold().FontSize(12.5f).Underline();
        col.Item().AlignCenter().Text($"TAHUN ANGGARAN {p.TahunAnggaran}").FontSize(9.5f);

        col.Item().PaddingTop(8).Column(meta =>
        {
            KeyValueRow(meta, "Bidang", k.NamaBidang);
            KeyValueRow(meta, "Kegiatan", $"{k.KodeKegiatan} - {k.NamaKegiatan}");
            KeyValueRow(meta, "Kode Rekening", $"{k.KodeRekening} (Sumber Dana: {k.SumberDana})");
            KeyValueRow(meta, "Uraian", k.UraianPembayaran);
        });

        var daftar = k.PenerimaHonors.Count > 0
            ? k.PenerimaHonors
            : [new PenerimaHonor { NoUrut = 1, Nama = k.NamaPenerima, JabatanUnsur = k.JabatanPenerima, JumlahHariJam = 1, SatuanHariJam = "OK", TarifSatuan = k.TotalBruto, TarifPph21Persen = k.JenisPph == JenisPph.PPh21 ? k.TarifPph : 0m }];

        col.Item().PaddingTop(8).Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(22);
                c.RelativeColumn(2f);
                c.RelativeColumn(1.5f);
                c.ConstantColumn(42);
                c.ConstantColumn(65);
                c.ConstantColumn(70);
                c.ConstantColumn(60);
                c.ConstantColumn(72);
                c.ConstantColumn(58);
            });

            table.Header(h =>
            {
                foreach (var hdr in new[] { "No", "Nama Penerima", "Jabatan / Gol.", "Vol", "Tarif (Rp)", "Bruto (Rp)", "PPh 21", "Diterima (Rp)", "TTD" })
                    h.Cell().Background(Colors.Grey.Lighten3).Border(0.7f).Padding(3.5f).AlignCenter().Text(hdr).Bold().FontSize(8.2f);
            });

            int no = 1;
            foreach (var h in daftar)
            {
                table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(no.ToString()).FontSize(8.5f);
                table.Cell().Border(0.5f).Padding(4).Text(h.Nama).FontSize(8.5f);
                table.Cell().Border(0.5f).Padding(4).Text(h.JabatanUnsur).FontSize(8f);
                table.Cell().Border(0.5f).Padding(4).AlignCenter().Text($"{h.JumlahHariJam:0.##} {h.SatuanHariJam}").FontSize(8f);
                table.Cell().Border(0.5f).Padding(4).AlignRight().Text(FormatHelper.Angka(h.TarifSatuan)).FontSize(8.5f);
                table.Cell().Border(0.5f).Padding(4).AlignRight().Text(FormatHelper.Angka(h.JumlahBruto)).FontSize(8.5f);
                table.Cell().Border(0.5f).Padding(4).AlignRight().Text(h.PotonganPph21 > 0 ? FormatHelper.Angka(h.PotonganPph21) : "-").FontSize(8.5f);
                table.Cell().Border(0.5f).Padding(4).AlignRight().Text(FormatHelper.Angka(h.JumlahDiterima)).FontSize(8.5f);
                table.Cell().Border(0.5f).Padding(4).Text($"{no}.").FontSize(8f);
                no++;
            }

            var totBruto = daftar.Sum(x => x.JumlahBruto);
            var totPph = daftar.Sum(x => x.PotonganPph21);
            var totNetto = daftar.Sum(x => x.JumlahDiterima);

            table.Cell().ColumnSpan(5).Background(Colors.Grey.Lighten4).Border(0.7f).Padding(4).AlignRight().Text("JUMLAH TOTAL").Bold().FontSize(8.5f);
            table.Cell().Background(Colors.Grey.Lighten4).Border(0.7f).Padding(4).AlignRight().Text(FormatHelper.Angka(totBruto)).Bold().FontSize(8.5f);
            table.Cell().Background(Colors.Grey.Lighten4).Border(0.7f).Padding(4).AlignRight().Text(FormatHelper.Angka(totPph)).Bold().FontSize(8.5f);
            table.Cell().Background(Colors.Grey.Lighten4).Border(0.7f).Padding(4).AlignRight().Text(FormatHelper.Angka(totNetto)).Bold().FontSize(8.5f);
            table.Cell().Background(Colors.Grey.Lighten4).Border(0.7f).Padding(4).Text("");
        });

        col.Item().PaddingTop(8).Text($"Terbilang Bruto: {TerbilangHelper.ToRupiahWords(daftar.Sum(x => x.JumlahBruto))}").Italic().FontSize(9);

        col.Item().PaddingTop(20).Row(r =>
        {
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text("Mengetahui / Setuju Dibayar,");
                c.Item().AlignCenter().Text("Kepala Desa").Bold();
                c.Item().PaddingTop(42).AlignCenter().Text(p.NamaKepalaDesa).Bold().Underline();
            });
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text("Lunas Dibayar,");
                c.Item().AlignCenter().Text("Kaur Keuangan / Bendahara").Bold();
                c.Item().PaddingTop(42).AlignCenter().Text(p.NamaKaurKeuangan).Bold().Underline();
            });
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text($"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}");
                c.Item().AlignCenter().Text($"Pelaksana Kegiatan ({k.JabatanPka})").Bold();
                c.Item().PaddingTop(42).AlignCenter().Text(k.PelaksanaKegiatan).Bold().Underline();
            });
        });
    }

    private static void BuildBeritaAcara(ColumnDescriptor col, ProfilDesa p, KegiatanSpj k)
    {
        BuildKopDesa(col, p);
        col.Item().PaddingTop(12).AlignCenter().Text("BERITA ACARA SERAH TERIMA / PELAKSANAAN KEGIATAN").Bold().FontSize(12.5f).Underline();
        col.Item().AlignCenter().Text($"Nomor : {(string.IsNullOrWhiteSpace(k.NomorBeritaAcara) ? $".../BA/{p.KodeDesa}/{p.TahunAnggaran}" : k.NomorBeritaAcara)}").FontSize(10);

        col.Item().PaddingTop(14).Text(
            $"{FormatHelper.KalimatPembukaBeritaAcara(k.TanggalBeritaAcara)}, bertempat di {k.TempatAcara}, kami yang bertanda tangan di bawah ini:").Justify();

        col.Item().PaddingTop(8).PaddingLeft(12).Column(p1 =>
        {
            KeyValueRow(p1, "1. Nama", k.NamaPenerima);
            KeyValueRow(p1, "   Jabatan", k.JabatanPenerima);
            KeyValueRow(p1, "   Alamat", k.AlamatPenerima);
            p1.Item().PaddingTop(2).Text("   Selanjutnya disebut PIHAK PERTAMA.").Italic().FontSize(9.5f);
        });

        col.Item().PaddingTop(8).PaddingLeft(12).Column(p2 =>
        {
            KeyValueRow(p2, "2. Nama", k.PelaksanaKegiatan);
            KeyValueRow(p2, "   Jabatan", $"Pelaksana Kegiatan Anggaran ({k.JabatanPka}) {p.NamaDesa}");
            KeyValueRow(p2, "   Alamat", p.AlamatDesa);
            p2.Item().PaddingTop(2).Text("   Selanjutnya disebut PIHAK KEDUA.").Italic().FontSize(9.5f);
        });

        var isi = string.IsNullOrWhiteSpace(k.IsiBeritaAcara)
            ? $"PIHAK PERTAMA telah menyerahkan hasil pekerjaan / pengadaan untuk Kegiatan {k.NamaKegiatan} (Kode Rekening {k.KodeRekening}, Sumber Dana {k.SumberDana}) senilai {FormatHelper.Rupiah(k.TotalBruto)} ({TerbilangHelper.ToRupiahWords(k.TotalBruto)}) kepada PIHAK KEDUA dalam keadaan baik, lengkap, dan sesuai dengan RAB/APBDes Tahun Anggaran {p.TahunAnggaran}."
            : k.IsiBeritaAcara;

        col.Item().PaddingTop(12).Text(isi).Justify();

        if (k.Items.Count > 0)
        {
            col.Item().PaddingTop(10).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(26);
                    c.RelativeColumn(3);
                    c.ConstantColumn(50);
                    c.ConstantColumn(50);
                    c.ConstantColumn(90);
                    c.ConstantColumn(95);
                });
                table.Header(h =>
                {
                    foreach (var hdr in new[] { "No", "Uraian Barang / Pekerjaan", "Vol", "Satuan", "Harga Satuan", "Jumlah (Rp)" })
                        h.Cell().Background(Colors.Grey.Lighten3).Border(0.6f).Padding(3.5f).AlignCenter().Text(hdr).Bold().FontSize(8.5f);
                });
                int no = 1;
                foreach (var it in k.Items)
                {
                    table.Cell().Border(0.5f).Padding(3.5f).AlignCenter().Text(no++.ToString()).FontSize(8.5f);
                    table.Cell().Border(0.5f).Padding(3.5f).Text(it.NamaBarang).FontSize(8.5f);
                    table.Cell().Border(0.5f).Padding(3.5f).AlignRight().Text(it.Volume.ToString("0.##")).FontSize(8.5f);
                    table.Cell().Border(0.5f).Padding(3.5f).AlignCenter().Text(it.Satuan).FontSize(8.5f);
                    table.Cell().Border(0.5f).Padding(3.5f).AlignRight().Text(FormatHelper.Angka(it.HargaSatuan)).FontSize(8.5f);
                    table.Cell().Border(0.5f).Padding(3.5f).AlignRight().Text(FormatHelper.Angka(it.Jumlah)).FontSize(8.5f);
                }
            });
        }

        col.Item().PaddingTop(12).Text("Demikian Berita Acara ini dibuat dengan sebenarnya dalam rangkap secukupnya untuk dipergunakan sebagai kelengkapan Surat Pertanggungjawaban (SPJ) APBDes.").Justify();

        col.Item().PaddingTop(24).Row(r =>
        {
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text("PIHAK PERTAMA,");
                c.Item().AlignCenter().Text("Yang Menyerahkan").Bold();
                c.Item().PaddingTop(45).AlignCenter().Text(k.NamaPenerima).Bold().Underline();
            });
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text("PIHAK KEDUA,");
                c.Item().AlignCenter().Text("Yang Menerima (PKA)").Bold();
                c.Item().PaddingTop(45).AlignCenter().Text(k.PelaksanaKegiatan).Bold().Underline();
            });
        });

        col.Item().PaddingTop(20).AlignCenter().Column(c =>
        {
            c.Item().AlignCenter().Text("Mengetahui,");
            c.Item().AlignCenter().Text($"Kepala Desa {p.NamaDesa.Replace("DESA ", "", StringComparison.OrdinalIgnoreCase)}").Bold();
            c.Item().PaddingTop(45).AlignCenter().Text(p.NamaKepalaDesa).Bold().Underline();
        });
    }

    private static void BuildSuratUndangan(ColumnDescriptor col, ProfilDesa p, KegiatanSpj k)
    {
        BuildKopDesa(col, p);

        col.Item().PaddingTop(12).Row(r =>
        {
            r.RelativeItem(1.4f).Column(left =>
            {
                KeyValueRow(left, "Nomor", string.IsNullOrWhiteSpace(k.NomorSuratUndangan) ? $"005/.../{p.KodeDesa}/{p.TahunAnggaran}" : k.NomorSuratUndangan, 70);
                KeyValueRow(left, "Sifat", "Penting", 70);
                KeyValueRow(left, "Lampiran", "-", 70);
                KeyValueRow(left, "Perihal", string.IsNullOrWhiteSpace(k.PerihalAcara) ? $"Undangan {k.NamaKegiatan}" : k.PerihalAcara, 70, boldValue: true);
            });
            r.RelativeItem(1f).Column(right =>
            {
                right.Item().Text($"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalSuratUndangan)}");
                right.Item().PaddingTop(8).Text("Kepada Yth.");
                right.Item().Text("Bapak/Ibu/Sdr. Peserta Kegiatan").Bold();
                right.Item().Text($"di - {p.KotaPenandatanganan}");
            });
        });

        col.Item().PaddingTop(20).Text("Dengan hormat,");
        col.Item().PaddingTop(8).Text(
            $"Dalam rangka pelaksanaan program kerja Pemerintah {p.NamaDesa} Tahun Anggaran {p.TahunAnggaran} pada {k.NamaBidang}, bersama ini kami mengharap kehadiran Bapak/Ibu/Saudara pada kegiatan {k.NamaKegiatan} yang akan dilaksanakan pada:")
            .Justify();

        col.Item().PaddingTop(12).PaddingLeft(24).Column(detail =>
        {
            KeyValueRow(detail, "Hari / Tanggal", FormatHelper.HariTanggalIndo(k.TanggalAcara), 100);
            KeyValueRow(detail, "Waktu", k.WaktuAcara, 100);
            KeyValueRow(detail, "Tempat", k.TempatAcara, 100);
            KeyValueRow(detail, "Acara", string.IsNullOrWhiteSpace(k.PerihalAcara) ? k.NamaKegiatan : k.PerihalAcara, 100, boldValue: true);
        });

        col.Item().PaddingTop(14).Text("Mengingat pentingnya acara tersebut, dimohon kehadiran Bapak/Ibu/Saudara tepat pada waktunya. Demikian surat undangan ini kami sampaikan, atas perhatian dan kehadirannya kami ucapkan terima kasih.").Justify();

        col.Item().PaddingTop(32).Row(r =>
        {
            r.RelativeItem();
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text($"Kepala Desa {p.NamaDesa.Replace("DESA ", "", StringComparison.OrdinalIgnoreCase)}").Bold();
                c.Item().PaddingTop(52).AlignCenter().Text(p.NamaKepalaDesa).Bold().Underline();
            });
        });
    }

    private static void BuildFakturPajak(ColumnDescriptor col, ProfilDesa p, KegiatanSpj k)
    {
        BuildKopDesa(col, p);
        col.Item().PaddingTop(10).AlignCenter().Text("LEMBAR KENDALI & RINCIAN PEMOTONGAN / PEMUNGUTAN PAJAK").Bold().FontSize(12).Underline();
        col.Item().AlignCenter().Text("(Pendamping SSP / e-Billing & Faktur Pajak Bendahara Desa)").FontSize(9.5f).Italic();

        col.Item().PaddingTop(12).Border(0.8f).Padding(10).Column(box =>
        {
            box.Item().Text("A. IDENTITAS PEMOTONG / PEMUNGUT (INSTANSI PEMERINTAH DESA)").Bold().FontSize(9.5f);
            KeyValueRow(box, "Nama Instansi", $"PEMERINTAH {p.NamaDesa.ToUpperInvariant()}");
            KeyValueRow(box, "NPWP Desa", p.NpwpDesa);
            KeyValueRow(box, "Bendahara / Kaur Keu", p.NamaKaurKeuangan);

            box.Item().PaddingTop(8).Text("B. IDENTITAS REKANAN / PENERIMA PENGHASILAN").Bold().FontSize(9.5f);
            KeyValueRow(box, "Nama Rekanan/Penerima", k.NamaPenerima);
            KeyValueRow(box, "NPWP Rekanan", string.IsNullOrWhiteSpace(k.NpwpPenerima) ? "- (Non-NPWP)" : k.NpwpPenerima);
            KeyValueRow(box, "Nomor Bukti / SPP", $"{k.NomorBukti} / {k.NomorSpp}");
            KeyValueRow(box, "Uraian Belanja", k.UraianPembayaran);
            KeyValueRow(box, "Tanggal Transaksi", FormatHelper.TanggalIndo(k.TanggalTransaksi));
        });

        col.Item().PaddingTop(12).Text("C. RINCIAN PERHITUNGAN & KODE SETORAN PAJAK (KAP / KJS)").Bold().FontSize(9.5f);
        col.Item().PaddingTop(4).Table(table =>
        {
            table.ColumnsDefinition(c =>
            {
                c.ConstantColumn(28);
                c.RelativeColumn(2);
                c.ConstantColumn(65);
                c.ConstantColumn(55);
                c.ConstantColumn(95);
                c.ConstantColumn(50);
                c.ConstantColumn(95);
            });
            table.Header(h =>
            {
                foreach (var hdr in new[] { "No", "Jenis Pajak", "KAP", "KJS", "DPP (Rp)", "Tarif", "Nominal Pajak (Rp)" })
                    h.Cell().Background(Colors.Grey.Lighten3).Border(0.7f).Padding(4).AlignCenter().Text(hdr).Bold().FontSize(8.5f);
            });

            int no = 1;
            table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(no++.ToString());
            table.Cell().Border(0.5f).Padding(4).Text("PPN Dalam Negeri (Bendahara)");
            table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(string.IsNullOrWhiteSpace(k.KodeAkunPajakPpn) ? "-" : k.KodeAkunPajakPpn);
            table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(string.IsNullOrWhiteSpace(k.KodeJenisSetoranPpn) ? "-" : k.KodeJenisSetoranPpn);
            table.Cell().Border(0.5f).Padding(4).AlignRight().Text(FormatHelper.Angka(k.Dpp));
            table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(k.KenaPpn ? $"{k.TarifPpn:0.##}%" : "0%");
            table.Cell().Border(0.5f).Padding(4).AlignRight().Text(FormatHelper.Angka(k.NominalPpn));

            table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(no++.ToString());
            table.Cell().Border(0.5f).Padding(4).Text(k.JenisPphLabel);
            table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(string.IsNullOrWhiteSpace(k.KodeAkunPajakPph) ? "-" : k.KodeAkunPajakPph);
            table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(string.IsNullOrWhiteSpace(k.KodeJenisSetoranPph) ? "-" : k.KodeJenisSetoranPph);
            table.Cell().Border(0.5f).Padding(4).AlignRight().Text(FormatHelper.Angka(k.Dpp));
            table.Cell().Border(0.5f).Padding(4).AlignCenter().Text(k.JenisPph != JenisPph.None ? $"{k.TarifPph:0.##}%" : "0%");
            table.Cell().Border(0.5f).Padding(4).AlignRight().Text(FormatHelper.Angka(k.NominalPph));

            table.Cell().ColumnSpan(6).Background(Colors.Grey.Lighten4).Border(0.7f).Padding(5).AlignRight().Text("TOTAL PAJAK WAJIB DISETOR").Bold();
            table.Cell().Background(Colors.Grey.Lighten4).Border(0.7f).Padding(5).AlignRight().Text(FormatHelper.Rupiah(k.TotalPajak)).Bold();
        });

        col.Item().PaddingTop(8).Column(c =>
        {
            c.Item().Text($"Nilai Belanja Bruto : {FormatHelper.Rupiah(k.TotalBruto)}").FontSize(9.5f);
            c.Item().Text($"Total Pajak Dipungut/Dipotong : {FormatHelper.Rupiah(k.TotalPajak)} ({TerbilangHelper.ToRupiahWords(k.TotalPajak)})").Bold().FontSize(9.5f);
            c.Item().Text($"Nilai Bersih Dibayarkan ke Rekanan : {FormatHelper.Rupiah(k.TotalNetto)}").FontSize(9.5f);
            c.Item().PaddingTop(4).Text($"Status Penyetoran : {(string.IsNullOrWhiteSpace(k.NomorNtpn) ? "Belum diinput NTPN" : $"Sudah Disetor • NTPN: {k.NomorNtpn} ({(k.TanggalSetorPajak.HasValue ? FormatHelper.TanggalIndo(k.TanggalSetorPajak.Value) : "-")})")}").FontSize(9.5f);
        });

        col.Item().PaddingTop(28).Row(r =>
        {
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text("Mengetahui,");
                c.Item().AlignCenter().Text("Kepala Desa").Bold();
                c.Item().PaddingTop(45).AlignCenter().Text(p.NamaKepalaDesa).Bold().Underline();
            });
            r.RelativeItem().Column(c =>
            {
                c.Item().AlignCenter().Text($"{p.KotaPenandatanganan}, {FormatHelper.TanggalIndo(k.TanggalTransaksi)}");
                c.Item().AlignCenter().Text("Kaur Keuangan / Bendahara Desa").Bold();
                c.Item().PaddingTop(45).AlignCenter().Text(p.NamaKaurKeuangan).Bold().Underline();
            });
        });
    }

    private static void KeyValueRow(ColumnDescriptor col, string label, string value, float labelWidth = 125, bool boldValue = false, bool italicValue = false)
    {
        col.Item().PaddingVertical(1.5f).Row(r =>
        {
            r.ConstantItem(labelWidth).Text(label).FontSize(9.5f);
            r.ConstantItem(10).Text(":").FontSize(9.5f);
            var txt = r.RelativeItem().Text(value).FontSize(9.5f);
            if (boldValue) txt.Bold();
            if (italicValue) txt.Italic();
        });
    }
}
