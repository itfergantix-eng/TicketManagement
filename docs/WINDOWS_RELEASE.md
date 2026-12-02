# IT Workboard di Windows

## Instal dan jalankan

1. Gunakan Windows 11 x64. Paket membawa .NET Desktop Runtime dan SQLite lokal.
2. Cocokkan SHA-256 ZIP dengan berkas `.sha256`. Di PowerShell, jalankan `Get-FileHash -Algorithm SHA256 -LiteralPath 'ITWorkboard-<versi>-win-x64.zip'`.
3. Ekstrak seluruh ZIP ke folder yang kamu miliki. Buka folder hasil ekstraksi lalu jalankan `ITWorkboard.App.exe`.
4. Periksa `VERSI.txt` untuk versi dan status Authenticode. Pada paket tanpa tanda tangan, Windows dapat meminta verifikasi tambahan. Cocokkan checksum melalui sumber distribusi sebelum melanjutkan.

## Data dan pembaruan

- Database berada di `%LOCALAPPDATA%\ITWorkboard\data\workboard.db` dan backup berada di `%LOCALAPPDATA%\ITWorkboard\backups`. Folder paket dapat dipindah tanpa memindahkan data. Pengaturan menampilkan lokasi workspace yang sedang dibuka.
- Sebelum memperbarui, buat backup manual dari **Pengaturan → Buat backup**, lalu tutup aplikasi. Ekstrak versi baru ke folder baru dan jalankan aplikasi versi baru. Migrasi schema menyimpan salinan pramigrasi bila skema berubah.
- Untuk menguji paket tanpa menyentuh workspace utama, gunakan `ITWorkboard.App.exe --data-root "C:\path\workspace-uji"` dari terminal. Buat backup terpisah bila workspace uji berisi data penting.
- Untuk kembali ke versi sebelum perubahan skema, tutup versi baru dan pertahankan folder data serta backup saat ini. Buat root lokal terpisah dengan subfolder `data`, salin backup yang kompatibel dari sebelum upgrade ke `data\workboard.db`, lalu jalankan executable lama dengan `--data-root` yang menunjuk ke root rollback. Salinan itu berisi data sampai waktu backup dibuat.

## Restore dan recovery

- Jika workspace masih sehat, pilih **Pulihkan backup** atau **Pulihkan dari JSON**. Periksa jumlah tiket dan catatan sebelum mengonfirmasi. Aplikasi membuat backup pra-restore ketika akan mengganti data aktif.
- Jika startup menawarkan pemulihan, pilih **Pilih backup untuk pemulihan**, periksa ringkasan dan konfirmasi. Data lama dan sidecar berada di `quarantine-…` di bawah root workspace. Bila terhenti, klik **Coba lagi** atau jalankan lagi aplikasi. Pertahankan karantina dan marker `recovery.pending` selama pemulihan.
