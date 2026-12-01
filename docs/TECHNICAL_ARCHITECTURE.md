# Arsitektur teknis

## Batas sistem dan modul

| Modul | Tanggung jawab | Dependensi |
| --- | --- | --- |
| src/ITWorkboard.App | WPF Views, ViewModels, Resources, clipboard STA, dialog file, theme, komposisi dan lock instance | Core, Storage |
| src/ITWorkboard.Core | Model tiket, aturan status, use case, validasi, clock, kontrak penyimpanan, query model, formatter report/handoff | BCL |
| src/ITWorkboard.Storage | Microsoft.Data.Sqlite, migrasi SQL tertanam, transaksi, query, backup dan restore, atomic write file export | Core |
| tests/ITWorkboard.Core.Tests | xUnit, waktu palsu, unit dan golden output | Core |
| tests/ITWorkboard.Storage.Tests | xUnit, DB temp nyata, restart/migrasi/rollback/backup dan import | Storage |
| tests/ITWorkboard.Ui.Tests | Smoke Windows interaktif melalui UIA3 | Biner app, FlaUI |
| tools | Build dan publish repeatable ketika diperlukan | PowerShell dan .NET SDK |

App menyediakan adapter UI untuk operasi OS. Core dan Storage tidak mengenal WPF. Panggilan ViewModel melewati use case dan menampilkan hasil setelah commit. Format report dan handoff merupakan fungsi deterministik dari snapshot data dan opsi preview. Hindari service locator, generic repository, dan event bus sampai ada kasus nyata.

```mermaid
flowchart LR
    UI["WPF views dan view models"] --> Core["Use cases dan aturan"]
    UI --> OS["Windows clipboard dan file dialog"]
    Core --> Port["Kontrak penyimpanan"]
    Storage["Adapter SQLite dan file"] --> Port
    Storage --> DB["SQLite lokal"]
```

## Runtime

Komposisikan path data dan clock pada startup. Satu instance per pengguna dan folder data melalui lock eksklusif yang dilepas OS saat proses berakhir. Instance kedua menyampaikan bahwa workspace sedang terbuka, dengan exit bersih. Serialkan mutasi dan pekerjaan maintenance pada worker. Jalankan query di luar thread UI, dengan koneksi singkat dan hasil query stale diabaikan. Jangan mengandalkan async provider untuk memindahkan I/O SQLite dari UI thread. Status, event, dan snapshot DONE disimpan dalam satu transaksi. Edit yang gagal mempertahankan draft dan memberi pesan serta retry. Buat backup pra-migrasi bila ada file versi lama, kemudian migrasi berurutan. Versi skema baru yang tidak dikenal menghentikan pembukaan secara jelas.

## Data lokal dan pemulihan

Path produksi `%LOCALAPPDATA%\ITWorkboard\data\workboard.db`, backup `%LOCALAPPDATA%\ITWorkboard\backups\`. Jalankan dengan `--data-root <path lokal absolut>` untuk menguji folder terisolasi. File `workboard.lock` berada di root yang dipilih dan handle eksklusifnya dilepas saat jendela menutup atau proses berakhir. Pengaturan tema berada di tabel Settings. Log diagnostik lokal direncanakan mencatat kode dan konteks kegagalan tanpa isi tiket.

- **Startup.** Selesaikan marker recovery yang ada. Periksa versi skema, jalankan quick_check dan foreign_key_check, lalu validasi tabel inti. Ulangi pemeriksaan sebelum commit migrasi. Jika data rusak, layar startup menawarkan pemilihan backup untuk pemulihan.
- **Backup.** Otomatis setelah mutasi sukses pertama tiap hari lokal dan pada startup bila data berubah sejak backup berhasil serta belum ada backup hari itu. Backup manual tersedia ke lokasi pilihan. Pakai SQLite Online Backup API, verifikasi integrity_check, foreign_key_check, skema dan invariant domain. Publikasikan file sementara dengan rename di direktori yang sama setelah validasi. Simpan tujuh backup harian terbaru, dengan rotasi sesudah salinan baru valid. Backup manual dan penjagaan pra-migrasi/pra-restore dikecualikan dari rotasi harian.
- **Restore sehat.** Pilih backup, validasi salinan terisolasi dan migrasi salinan lama jika diperlukan. Tampilkan waktu backup dan jumlah tiket/catatan, minta konfirmasi penggantian, buat backup pra-restore yang terverifikasi. Kunci penulisan, ganti isi tabel bisnis dan Settings dalam satu transaksi, periksa invariant sebelum commit, lalu muat ulang view. Gunakan jalur layanan yang sama untuk JSON. Kegagalan sebelum commit mempertahankan DB sehat sebelumnya.
- **Pemulihan korup.** Sediakan mode baca status dan pilih backup. Salin kandidat valid ke direktori staging di bawah root yang sama, tutup koneksi dan pool, pindahkan direktori data lama lengkap dengan sidecar ke karantina unik, baru pindah staging ke lokasi aktif. Gunakan marker fase atomik di root agar startup setelah crash dapat menyelesaikan pemasangan salinan valid atau mengembalikan karantina. Jangan menimpa karantina dan jangan membuat DB kosong otomatis bila ada recovery marker. Uji kegagalan pada setiap perpindahan. Dokumentasikan letak karantina.
- **JSON.** Ekspor seluruh data aplikasi berkaitan dengan tiket, catatan, histori, snapshot, Sampah dan Settings dengan `formatVersion` dan waktu ekspor. Impor adalah penggantian penuh setelah preview jumlah dan konfirmasi. Tolak versi asing, tipe atau nilai invalid, ID/relasi ganda, histori tidak konsisten, dan payload lebih dari 50 MiB sebelum perubahan. Pertahankan ID serta tanggal asli. File JSON eksternal tetap tersedia setelah impor.
- **Migrasi Notepad.** Parser UTF-8 mengusulkan blok dengan referensi baris. Operator meninjau tiap rentang, judul, status, dan tanggal. Impor menambahkan pilihan setelah backup pra-impor dalam satu transaksi. Hash isi blok mendeteksi teks yang sama walaupun berpindah baris. Simpan tanggal audit dan tanggal selesai historis pada field yang berbeda.
- **Ekspor file.** Buat file temp di folder tujuan, lalu rename/replace setelah penulisan berhasil. Dialog Windows meminta konfirmasi overwrite. Preview/copy tetap tersedia jika file write gagal. Tidak ada cleanup di luar file temporer yang dibuat aplikasi.

Backup dalam LocalAppData membantu pemulihan logis. Pengguna dapat memilih disk terpisah untuk backup manual agar dapat memulihkan data saat disk utama gagal.

## Packaging dan update

Baseline Windows 11 x64. Scaffold target `net10.0-windows` untuk WPF, pin SDK terverifikasi lewat global.json dan gunakan package lock. Publish release `win-x64` self-contained dalam folder, ZIP dengan hash SHA-256, catatan versi dan instruksi verifikasi. Tidak ada auto-updater. Upgrade melalui ekstraksi folder versi baru dan penutupan versi lama, dengan data di LocalAppData dan backup pramigrasi. Uji first launch offline pada profil/VM bersih tanpa SDK atau .NET desktop runtime global. Jika rilis tidak memiliki sertifikat, catat status unsigned dan observasi SmartScreen pada rilis. Uji rollback data dari salinan sebelum migrasi bila versi lama tidak memahami versi skema baru.
