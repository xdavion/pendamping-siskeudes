using System.Globalization;

namespace PendampingSiskiu.Helpers;

public static class TerbilangHelper
{
    private static readonly string[] Satuan =
    [
        "", "Satu", "Dua", "Tiga", "Empat", "Lima", "Enam", "Tujuh", "Delapan", "Sembilan", "Sepuluh", "Sebelas"
    ];

    public static string ToRupiahWords(decimal amount)
    {
        var rounded = (long)Math.Round(Math.Abs(amount), 0, MidpointRounding.AwayFromZero);
        if (rounded == 0) return "Nol Rupiah";
        var prefix = amount < 0 ? "Minus " : "";
        return $"{prefix}{ConvertNumber(rounded).Trim()} Rupiah";
    }

    public static string ToPlainWords(long number)
    {
        if (number == 0) return "Nol";
        if (number < 0) return "Minus " + ConvertNumber(Math.Abs(number)).Trim();
        return ConvertNumber(number).Trim();
    }

    private static string ConvertNumber(long n)
    {
        if (n < 12) return Satuan[n];
        if (n < 20) return $"{ConvertNumber(n - 10)} Belas";
        if (n < 100) return $"{ConvertNumber(n / 10)} Puluh {ConvertNumber(n % 10)}".Trim();
        if (n < 200) return $"Seratus {ConvertNumber(n - 100)}".Trim();
        if (n < 1000) return $"{ConvertNumber(n / 100)} Ratus {ConvertNumber(n % 100)}".Trim();
        if (n < 2000) return $"Seribu {ConvertNumber(n - 1000)}".Trim();
        if (n < 1_000_000) return $"{ConvertNumber(n / 1000)} Ribu {ConvertNumber(n % 1000)}".Trim();
        if (n < 1_000_000_000) return $"{ConvertNumber(n / 1_000_000)} Juta {ConvertNumber(n % 1_000_000)}".Trim();
        if (n < 1_000_000_000_000) return $"{ConvertNumber(n / 1_000_000_000)} Miliar {ConvertNumber(n % 1_000_000_000)}".Trim();
        return $"{ConvertNumber(n / 1_000_000_000_000)} Triliun {ConvertNumber(n % 1_000_000_000_000)}".Trim();
    }
}

public static class FormatHelper
{
    public static readonly CultureInfo IdCulture = new("id-ID");

    private static readonly string[] NamaHari =
        ["Minggu", "Senin", "Selasa", "Rabu", "Kamis", "Jumat", "Sabtu"];

    private static readonly string[] NamaBulan =
    [
        "", "Januari", "Februari", "Maret", "April", "Mei", "Juni",
        "Juli", "Agustus", "September", "Oktober", "November", "Desember"
    ];

    public static string Rupiah(decimal amount) =>
        $"Rp {amount.ToString("#,##0", IdCulture)}";

    public static string Angka(decimal amount) =>
        amount.ToString("#,##0", IdCulture);

    public static string TanggalIndo(DateTime dt) =>
        $"{dt.Day:00} {NamaBulan[dt.Month]} {dt.Year}";

    public static string HariTanggalIndo(DateTime dt) =>
        $"{NamaHari[(int)dt.DayOfWeek]}, {TanggalIndo(dt)}";

    public static string KalimatPembukaBeritaAcara(DateTime dt)
    {
        var hari = NamaHari[(int)dt.DayOfWeek];
        var tglKata = TerbilangHelper.ToPlainWords(dt.Day);
        var bulan = NamaBulan[dt.Month];
        var tahunKata = TerbilangHelper.ToPlainWords(dt.Year);
        return $"Pada hari ini {hari} tanggal {tglKata} bulan {bulan} tahun {tahunKata} ({dt:dd-MM-yyyy})";
    }

    public static string SanitizeFileName(string input)
    {
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var cleaned = new string(input.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "SPJ_Desa" : cleaned.Trim();
    }
}
