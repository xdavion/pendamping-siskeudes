using System.IO;
using System.Text;
using PendampingSiskiu.Helpers;
using PendampingSiskiu.Models;
using PendampingSiskiu.Services;
using Xunit;

namespace PendampingSiskiu.Tests;

public class CoreEngineTests
{
    [Theory]
    [InlineData(0, "Nol Rupiah")]
    [InlineData(150000, "Seratus Lima Puluh Ribu Rupiah")]
    [InlineData(3500000, "Tiga Juta Lima Ratus Ribu Rupiah")]
    [InlineData(12750500, "Dua Belas Juta Tujuh Ratus Lima Puluh Ribu Lima Ratus Rupiah")]
    public void TerbilangHelper_ConvertsIndonesianRupiahCorrectly(decimal amount, string expected)
    {
        Assert.Equal(expected, TerbilangHelper.ToRupiahWords(amount));
    }

    [Fact]
    public void TaxCalculator_BarangGt2Jt_IncludesPpn11AndPph22()
    {
        var res = TaxCalculatorService.Calculate(new TaxCalculationInput(
            Bruto: 5_550_000m,
            KenaPpn: true,
            TarifPpn: 11m,
            PpnTermasukDalamHarga: true,
            JenisPph: JenisPph.PPh22,
            TarifPph: 1.5m,
            PunyaNpwp: true));

        Assert.Equal(5_000_000m, res.Dpp);
        Assert.Equal(550_000m, res.NominalPpn);
        Assert.Equal(75_000m, res.NominalPph);
        Assert.Equal(625_000m, res.TotalPajak);
        Assert.Equal(4_925_000m, res.TotalNetto);
        Assert.Equal("411211", res.KodeAkunPajakPpn);
        Assert.Equal("411122", res.KodeAkunPajakPph);
    }

    [Fact]
    public void TaxCalculator_JasaCatering_Pph23NoPpn()
    {
        var res = TaxCalculatorService.Calculate(new TaxCalculationInput(
            Bruto: 2_000_000m,
            KenaPpn: false,
            TarifPpn: 0m,
            PpnTermasukDalamHarga: true,
            JenisPph: JenisPph.PPh23,
            TarifPph: 2m,
            PunyaNpwp: true));

        Assert.Equal(2_000_000m, res.Dpp);
        Assert.Equal(0m, res.NominalPpn);
        Assert.Equal(40_000m, res.NominalPph);
        Assert.Equal(1_960_000m, res.TotalNetto);
        Assert.Equal("411124", res.KodeAkunPajakPph);
    }

    [Fact]
    public void EndToEnd_Database_Pdf_Word_Excel_And_Import_WorkCleanly()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "PendampingSiskiu_Test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var dbPath = Path.Combine(tempDir, "test.db");
            var db = new DatabaseService(dbPath);
            var profil = db.GetProfilDesa();
            var kegiatanList = db.GetAllKegiatan();
            Assert.True(kegiatanList.Count >= 2);

            var sample = kegiatanList[0];
            var allDocs = Enum.GetValues<JenisDokumenSpj>().ToList();

            // 1. PDF Bundle (all 7 SPJ documents)
            var pdfPath = Path.Combine(tempDir, "bundle.pdf");
            SpjPdfGenerator.GenerateBundlePdf(pdfPath, profil, sample, allDocs, JenisKertas.F4);
            var pdfBytes = File.ReadAllBytes(pdfPath);
            Assert.True(pdfBytes.Length > 5000);
            Assert.Equal("%PDF", Encoding.ASCII.GetString(pdfBytes, 0, 4));

            // 2. BKU PDF
            var bkuPdfPath = Path.Combine(tempDir, "bku.pdf");
            var bkuList = db.GetAllTransaksiKas();
            Assert.NotEmpty(bkuList);
            SpjPdfGenerator.GenerateBkuPdf(bkuPdfPath, profil, bkuList, "Semua", JenisKertas.F4);
            Assert.True(new FileInfo(bkuPdfPath).Length > 3000);

            // 3. Word (.docx) Bundle (all 7 SPJ documents)
            var docxPath = Path.Combine(tempDir, "bundle.docx");
            SpjWordGenerator.GenerateBundleDocx(docxPath, profil, sample, allDocs, JenisKertas.F4);
            var docxBytes = File.ReadAllBytes(docxPath);
            Assert.True(docxBytes.Length > 3000);
            Assert.Equal("PK", Encoding.ASCII.GetString(docxBytes, 0, 2));

            // 4. Excel Template + Round-trip Import Parser
            var tplPath = Path.Combine(tempDir, "template.xlsx");
            SpjExcelService.GenerateImportTemplate(tplPath);
            var parsedRows = SpjExcelService.ParseExcelForImport(tplPath);
            Assert.Equal(2, parsedRows.Count);
            Assert.Equal(2_850_000m, parsedRows[0].NilaiBruto);
            Assert.Equal("ADD", parsedRows[0].SumberDana);

            // 5. Excel Rekap SPJ & BKU Export
            var rekapPath = Path.Combine(tempDir, "rekap.xlsx");
            SpjExcelService.ExportRekapSpjExcel(rekapPath, profil, kegiatanList);
            Assert.True(new FileInfo(rekapPath).Length > 3000);

            var bkuXlsxPath = Path.Combine(tempDir, "bku.xlsx");
            SpjExcelService.ExportBkuExcel(bkuXlsxPath, profil, bkuList, "Semua");
            Assert.True(new FileInfo(bkuXlsxPath).Length > 3000);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }

    [Theory]
    [InlineData("1.0.1", "1.0.0", true)]
    [InlineData("1.1.0", "1.0.9", true)]
    [InlineData("2.0.0", "1.9.9", true)]
    [InlineData("1.0.0", "1.0.0", false)]
    [InlineData("0.9.9", "1.0.0", false)]
    public void AppUpdaterService_SemVerComparison(string remote, string current, bool expectedNewer)
    {
        Assert.Equal(expectedNewer, AppUpdaterService.IsNewerVersion(remote, current));
    }
}
