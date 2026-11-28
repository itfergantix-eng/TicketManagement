# Sprint 1 — Setup, shell dan fondasi SQLite

## Objective

Membuktikan fondasi Windows offline yang dapat dibangun, diuji dan dikembangkan.

## Scope dan modul

Setup solution, global.json, package lock, .gitignore, `src/ITWorkboard.{App,Core,Storage}`, `tests/ITWorkboard.{Core,Storage}.Tests`. Buat shell WPF, baseline resources, path data, lock instance, skema dan runner migrasi. Feature CRUD dimulai pada Sprint 2. Acuan [arsitektur](../docs/TECHNICAL_ARCHITECTURE.md), [skema](../docs/DATABASE_SCHEMA.md), [design system](../docs/DESIGN_SYSTEM.md), [strategi tes](../docs/TEST_STRATEGY.md).

## Langkah

1. Periksa SDK .NET 10, arsitektur, akses restore NuGet dan Git. Jika SDK perlu dipasang dengan izin, minta untuk penyiapan yang diperlukan. Catat versi yang benar-benar berjalan. Jika Git belum diinisialisasi, lanjutkan audit file dan catat kondisinya.
2. Scaffold tiga modul dan dua proyek tes. Pin toolchain dan paket dari sumber resmi.
3. Buat shell dan view kosong Board, Laporan, AI Handoff, Pengaturan. Tambahkan token, tema, keyboard routing dasar dan keadaan startup.
4. Implementasikan akses data, lock instance, migrasi awal, penolakan skema terlalu baru, cek startup, dan baseline backup pramigrasi sebelum mengubah DB yang sudah terisi.
5. Build Release, jalankan tes dan smoke app dengan root terisolasi.

## Acceptance criteria

- Restore locked, build Release dan tes berhasil dengan SDK yang tercatat di Windows x64.
- Shell dapat dibuka dari build dan dibuka ulang tanpa jaringan. Navigasi, tiga opsi tema dan penyimpanan pilihan tema berfungsi.
- Startup pertama membuat file DB dan skema. Startup kedua idempoten. Instance kedua tidak dapat menulis pada root yang sama.
- Skema lama bermigrasi setelah penjagaan terverifikasi. Kesalahan migrasi atau skema baru yang asing gagal secara jelas tanpa merusak data. Root tes berbeda dari data produksi.

## Tes dan regresi

Uji migrasi 0 → 1, migrasi dari fixture versi lama, idempotensi, kegagalan yang diinjeksikan dan rollback, per-connection FK dan integrity check, dua instance, tema persisted, serta navigasi keyboard. Audit ulang tautan dokumen Sprint 0 dan data path aktual.

## Dokumentasi

Tambahkan perintah restore/build/test, SDK dan data root aktual di [README](../README.md). Update skema, arsitektur jika implementasi berbeda, changelog, roadmap dan gate.

## Bukti

28 November 2026 — **COMPLETE**, Windows 11 25H2 x64.

- SDK .NET 10.0.404 dipasang portabel di `.tools/dotnet` setelah checksum SHA-512 dicocokkan dengan metadata rilis Microsoft. Restore mengambil paket dari NuGet.org dan menghasilkan lima package lock. `dotnet restore --locked-mode`, `dotnet build -c Release --no-restore`, dan `dotnet test -c Release --no-build` berhasil. Build solution 0 warning dan 0 error. Seluruh 20 tes lulus, terdiri dari 7 Core dan 13 Storage.
- Tes SQLite memakai direktori temporer. Mencakup inisialisasi 0 → 1 yang idempoten, semua opsi tema, FK dan WAL, upgrade dari fixture versi 1 dengan transaksi yang masih berada di WAL, backup pra-migrasi, rollback dua migrasi, kegagalan lokasi backup, skema asing/tidak lengkap, database rusak, dan pelepasan lock.
- Apphost Release membuka Board dan membuat database di root uji. Proses kedua pada root yang sama menampilkan “Workspace sudah terbuka”. Harness WPF pada build Release memeriksa empat halaman, ketiga layout navigasi, shortcut melalui binding aktual, lokasi data, tiga opsi tema, dan persistensi Gelap setelah restart. Alat Computer Use gagal menginisialisasi sesi Windows. Validasi menggunakan harness dan render visual WPF. Shortcut diuji melalui binding, tanpa simulasi tombol fisik.
- Dua proses pengujian WPF berhasil membuka dan membuka ulang shell dari build Release di AppContainer sementara tanpa kapabilitas jaringan. Probe TCP ke listener loopback gagal pada kedua proses, dengan kontrol di luar kontainer berhasil sebelum dan sesudah pengujian. Nilai tema dan folder data bertahan. Pengujian memakai data sementara.
- Regresi tautan dokumen Sprint 0 dan audit Git tanpa perubahan tak terkait lulus. Petunjuk pengulangan build dan smoke tersedia di [README](../README.md). Execution gate menunjuk [Sprint 2](sprint-02.md).
