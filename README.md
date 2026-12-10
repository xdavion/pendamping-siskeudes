# Pendamping Siskeudes — Generator SPJ Otomatis Desa

Aplikasi desktop native Windows (C# / .NET 8 WPF + SQLite 100% Offline) untuk membantu **Operator Desa, Kaur Keuangan / Bendahara Desa, dan Pelaksana Kegiatan Anggaran (PKA)** menghasilkan seluruh berkas fisik SPJ dari **1 kali input kegiatan** atau **import Excel Siskeudes**.

## Fitur Utama

1. **1x Input Kegiatan → 7 Berkas SPJ Otomatis Siap Cetak (F4 & A4)**
   - **Kwitansi Pembayaran** (lengkap dengan Terbilang otomatis, rincian pajak, dan kotak Meterai Rp 10.000 otomatis jika nilai > Rp 5.000.000)
   - **Nota Belanja / Faktur Pembelian**
   - **Daftar Hadir Kegiatan / Rapat** (format kolom tanda tangan zig-zag resmi pemerintahan)
   - **Daftar Penerimaan Honorarium / Upah HOK** (otomatis potong PPh 21 per baris penerima)
   - **Berita Acara Serah Terima / Pelaksanaan Kegiatan** (pembukaan hari/tanggal terbilang baku)
   - **Surat Undangan Resmi** (berkop Pemerintah Desa garis ganda)
   - **Lembar Kendali & Faktur Pajak (Pendamping SSP / e-Billing)** dengan kode KAP/KJS otomatis
2. **3 Format Output Fleksibel**
   - **Live Print Preview & Cetak Langsung ke Printer** (F4 `215×330mm` & A4 `210×297mm`)
   - **Export PDF Bundel Lengkap** (1 file PDF rapi berisi seluruh berkas yang dicentang)
   - **Export Microsoft Word (`.docx`)** siap edit tanpa harus install Office
   - **Export Excel (`.xlsx`)** untuk Rekap SPJ & Pajak serta Buku Kas Umum (BKU)
3. **Kalkulator Pajak Otomatis Bendahara Desa**
   - Preset 1-klik: PPN 11% (termasuk/di luar harga), PPh Pasal 21, PPh Pasal 22 (1,5% NPWP / 3% Non-NPWP), PPh Pasal 23 (2% NPWP / 4% Non-NPWP), PPh Final Pasal 4(2) Konstruksi, serta HOK Padat Karya bebas pajak di bawah PTKP.
4. **Rekap Kas & Buku Kas Umum (BKU)**
   - Sinkronisasi otomatis transaksi SPJ & pungutan pajak ke BKU Tunai/Bank lengkap dengan saldo berjalan + export BKU Excel & PDF.
5. **Import Excel Siskeudes**
   - Download template `.xlsx` bawaan atau import langsung file export SPP/RAB Siskeudes dengan deteksi kolom fleksibel & preview sebelum simpan.
6. **Master Profil Desa, Penyedia & Backup Database**
   - Database lokal SQLite tersimpan aman di `%LocalAppData%\PendampingSiskeudes\siskeudes_spj.db` dengan fitur backup 1-klik.
7. **Auto-Update GitHub Releases**
   - Pengecekan otomatis senyap saat aplikasi dibuka + tombol **"Cek Pembaruan"** manual dengan fallback `update.json`.

## Menjalankan & Build Lokal

```powershell
# Jalankan dalam mode debug
dotnet run --project PendampingSiskiu/PendampingSiskiu.csproj

# Publish portable single-file .exe (Windows x64)
dotnet publish PendampingSiskiu/PendampingSiskiu.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish-out
```

## Rilis Versi Baru (Auto-Update)

1. Perbarui `<Version>` di `PendampingSiskiu/PendampingSiskiu.csproj`.
2. Perbarui `versionName`, `windowsUrl`, dan `changelog` di `update.json`.
3. Commit & push ke branch `main`, lalu buat dan push tag `vX.Y.Z`:
   ```powershell
   git tag v1.0.0
   git push origin v1.0.0
   ```
   GitHub Actions otomatis membangun file `.exe` portable x64 dan mempublikasikan GitHub Release.
