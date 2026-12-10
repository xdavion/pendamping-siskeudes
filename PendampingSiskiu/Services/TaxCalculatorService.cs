using PendampingSiskiu.Models;

namespace PendampingSiskiu.Services;

public sealed record TaxCalculationInput(
    decimal Bruto,
    bool KenaPpn,
    decimal TarifPpn,
    bool PpnTermasukDalamHarga,
    JenisPph JenisPph,
    decimal TarifPph,
    bool PunyaNpwp,
    decimal? OverridePph21Nominal = null
);

public sealed record TaxCalculationResult(
    decimal Bruto,
    decimal Dpp,
    decimal NominalPpn,
    decimal NominalPph,
    decimal TotalPajak,
    decimal TotalNetto,
    string KodeAkunPajakPpn,
    string KodeJenisSetoranPpn,
    string KodeAkunPajakPph,
    string KodeJenisSetoranPph,
    string RingkasanAturan
);

public sealed record TaxPreset(
    string Kode,
    string Nama,
    string Keterangan,
    bool KenaPpn,
    decimal TarifPpn,
    bool PpnTermasukDalamHarga,
    JenisPph JenisPph,
    decimal TarifPphBerNpwp,
    decimal TarifPphNonNpwp
);

public static class TaxCalculatorService
{
    public const decimal BatasPungutBendahara = 2_000_000m;
    public const decimal BatasMeterai = 5_000_000m;

    public static IReadOnlyList<TaxPreset> GetPresets() =>
    [
        new TaxPreset(
            "BARANG_GT2JT",
            "Belanja Barang / ATK / Material (> Rp 2 Juta)",
            "PMK 58/59/2022: PPN 11% + PPh Pasal 22 (1,5% ber-NPWP / 3% non-NPWP) dari DPP.",
            true, 11m, true, JenisPph.PPh22, 1.5m, 3.0m),
        new TaxPreset(
            "BARANG_LE2JT",
            "Belanja Barang / ATK (≤ Rp 2 Juta)",
            "Di bawah ambang pungut bendahara Rp 2.000.000 (bukan pemecahan transaksi): Bebas PPN & PPh 22.",
            false, 0m, true, JenisPph.None, 0m, 0m),
        new TaxPreset(
            "JASA_CATERING",
            "Belanja Jasa / Catering / Sewa Alat / Percetakan",
            "PPh Pasal 23 (2% ber-NPWP / 4% non-NPWP) tanpa batas minimal. Catering/makanan tidak dikenakan PPN (pajak daerah).",
            false, 0m, true, JenisPph.PPh23, 2.0m, 4.0m),
        new TaxPreset(
            "JASA_PPN_PPH23",
            "Belanja Jasa Kena PPN (> Rp 2 Juta) + PPh 23",
            "Jasa umum/pemeliharaan/sewa dari PKP > Rp 2 Juta: PPN 11% + PPh Pasal 23 (2% / 4%).",
            true, 11m, true, JenisPph.PPh23, 2.0m, 4.0m),
        new TaxPreset(
            "HONOR_NARSUM",
            "Honorarium Narasumber / Panitia (PPh 21)",
            "PPh Pasal 21 sesuai golongan/status penerima (PNS Gol III 5%, Gol IV 15%, Non-PNS 5% / 6%).",
            false, 0m, true, JenisPph.PPh21, 5.0m, 6.0m),
        new TaxPreset(
            "HOK_PADATKARYA",
            "Upah HOK Padat Karya Tunai Desa (Di bawah PTKP)",
            "Upah harian ≤ Rp 450.000 & kumulatif bulanan ≤ Rp 4.500.000: PPh 21 = 0%.",
            false, 0m, true, JenisPph.PPh21, 0m, 0m),
        new TaxPreset(
            "KONSTRUKSI_FINAL",
            "Jasa Konstruksi / Fisik (PPh Final Ps. 4(2) + PPN)",
            "PPN 11% + PPh Final Pasal 4(2) jasa konstruksi kualifikasi kecil (1,75% ber-SBU / 4% non-SBU).",
            true, 11m, true, JenisPph.PPhFinal4Ayat2, 1.75m, 4.0m)
    ];

    public static decimal GetDefaultPph21Rate(string golonganStatus, bool punyaNpwp = true) => golonganStatus switch
    {
        "PNS Gol I/II" => 0m,
        "PNS Gol III" => 5m,
        "PNS Gol IV" => 15m,
        "Non-PNS (Narasumber)" => punyaNpwp ? 2.5m : 3.0m,
        "Non-PNS (Umum)" => punyaNpwp ? 5.0m : 6.0m,
        "Pekerja HOK (≤ PTKP)" => 0m,
        _ => 0m
    };

    public static (string Kap, string Kjs) GetKodePajakPph(JenisPph jenis) => jenis switch
    {
        JenisPph.PPh21 => ("411121", "100"),
        JenisPph.PPh22 => ("411122", "920"),
        JenisPph.PPh23 => ("411124", "104"),
        JenisPph.PPhFinal4Ayat2 => ("411128", "409"),
        _ => ("", "")
    };

    public static TaxCalculationResult Calculate(TaxCalculationInput input)
    {
        var bruto = Math.Max(0m, Math.Round(input.Bruto, 0, MidpointRounding.AwayFromZero));

        decimal dpp;
        decimal ppn;
        if (input.KenaPpn && input.TarifPpn > 0)
        {
            if (input.PpnTermasukDalamHarga)
            {
                dpp = Math.Round(bruto * 100m / (100m + input.TarifPpn), 0, MidpointRounding.AwayFromZero);
                ppn = bruto - dpp;
            }
            else
            {
                dpp = bruto;
                ppn = Math.Round(dpp * input.TarifPpn / 100m, 0, MidpointRounding.AwayFromZero);
            }
        }
        else
        {
            dpp = bruto;
            ppn = 0m;
        }

        decimal pph;
        if (input.JenisPph == JenisPph.PPh21 && input.OverridePph21Nominal.HasValue)
        {
            pph = Math.Round(Math.Max(0m, input.OverridePph21Nominal.Value), 0, MidpointRounding.AwayFromZero);
        }
        else if (input.JenisPph != JenisPph.None && input.TarifPph > 0)
        {
            pph = Math.Round(dpp * input.TarifPph / 100m, 0, MidpointRounding.AwayFromZero);
        }
        else
        {
            pph = 0m;
        }

        var totalPajak = ppn + pph;
        var totalTagihan = input.PpnTermasukDalamHarga ? bruto : bruto + ppn;
        var netto = Math.Max(0m, totalTagihan - totalPajak);

        var (kapPph, kjsPph) = GetKodePajakPph(input.JenisPph);
        var kapPpn = input.KenaPpn && ppn > 0 ? "411211" : "";
        var kjsPpn = input.KenaPpn && ppn > 0 ? "920" : "";

        var notes = new List<string>();
        if (ppn > 0)
            notes.Add($"PPN {input.TarifPpn:0.##}% ({(input.PpnTermasukDalamHarga ? "termasuk harga" : "di luar harga")}) = Rp {ppn:N0}");
        if (pph > 0)
            notes.Add($"{input.JenisPph} {input.TarifPph:0.##}% ({(input.PunyaNpwp ? "NPWP" : "Non-NPWP")}) = Rp {pph:N0}");
        if (notes.Count == 0)
            notes.Add("Transaksi tidak dikenakan pemotongan/pemungutan pajak pusat.");

        return new TaxCalculationResult(
            totalTagihan,
            dpp,
            ppn,
            pph,
            totalPajak,
            netto,
            kapPpn,
            kjsPpn,
            kapPph,
            kjsPph,
            string.Join(" | ", notes)
        );
    }

    public static void ApplyToKegiatan(KegiatanSpj k)
    {
        if (k.Items.Count > 0 && k.JenisBelanja != JenisBelanja.HonorHok)
        {
            k.TotalBruto = k.Items.Sum(i => i.Jumlah);
        }
        else if (k.PenerimaHonors.Count > 0 && k.JenisBelanja == JenisBelanja.HonorHok)
        {
            k.TotalBruto = k.PenerimaHonors.Sum(p => p.JumlahBruto);
        }

        decimal? overridePph21 = null;
        if (k.JenisPph == JenisPph.PPh21 && k.PenerimaHonors.Count > 0)
        {
            overridePph21 = k.PenerimaHonors.Sum(p => p.PotonganPph21);
        }

        var res = Calculate(new TaxCalculationInput(
            k.TotalBruto,
            k.KenaPpn,
            k.TarifPpn,
            k.PpnTermasukDalamHarga,
            k.JenisPph,
            k.TarifPph,
            k.PunyaNpwp,
            overridePph21));

        k.TotalBruto = res.Bruto;
        k.Dpp = res.Dpp;
        k.NominalPpn = res.NominalPpn;
        k.NominalPph = res.NominalPph;
        k.TotalPajak = res.TotalPajak;
        k.TotalNetto = res.TotalNetto;
        k.KodeAkunPajakPpn = res.KodeAkunPajakPpn;
        k.KodeJenisSetoranPpn = res.KodeJenisSetoranPpn;
        k.KodeAkunPajakPph = res.KodeAkunPajakPph;
        k.KodeJenisSetoranPph = res.KodeJenisSetoranPph;
    }
}
