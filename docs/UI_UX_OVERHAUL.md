# Overhaul UI/UX IT Workboard

Dokumen ini mencatat iterasi pertama. Implementasi yang berlaku mengikuti [revisi final Premium Spatial Workspace](PREMIUM_SPATIAL_WORKSPACE.md).

## Penemuan teknis

- Aplikasi memakai WPF `net10.0-windows` dengan target x64 dan SDK .NET 10.0.404. Solution memisahkan App, Core, Storage, unit test, storage test dan smoke UIA3.
- Shell MVVM memakai CommunityToolkit.Mvvm, binding dan command WPF, template halaman, serta resource dictionary dinamis untuk tema. Storage tetap memakai Microsoft.Data.Sqlite dengan skema v2. FlaUI dan xUnit berada di proyek pengujian. Pemeriksaan repo tidak menemukan `AGENTS.md`.
- `frontend-design`, `ui-ux-pro-max`, dan `emil-design-eng` dipakai untuk audit, pemilihan visual, aksesibilitas WPF, dan batas motion. Implementasi tidak memerlukan paket tambahan.

## Audit sebelum implementasi

Audit memakai aplikasi WPF yang berjalan dengan workspace sintetis terpisah. Screenshot awal mencakup Board, editor tiket, Laporan, AI Handoff, Pengaturan, dan ukuran minimum. Navigasi memakai template WPF yang dipilih oleh shell. View model dan layanan .NET/SQLite menerbitkan state dan menangani operasi tiket dan data.

| Sebelum | Arah perubahan | Alasan |
| --- | --- | --- |
| Judul halaman, action utama, dan filter Board punya bobot visual hampir sama. | Gunakan judul lebih tegas, toolbar berkelompok, dan satu tombol utama. | Hierarki visual mengikuti urutan kerja operator. |
| Empat lajur berbentuk kotak besar dengan kartu berbingkai di dalamnya. Lebar minimum memotong lajur DONE. | Jadikan lajur sebagai register dengan header dan baris bersekat. Padatkan grid dan ringkas isi baris. | Komposisi empat status terlihat saat jendela sempit dan lebih mudah dipindai. |
| Prioritas, ID, kategori, dan peminta terlihat hampir setara. | Bedakan judul, metadata, dan identitas tiket. Pakai angka berlebar tetap untuk hitungan dan ID. | Pengguna dapat memindai pekerjaan melalui judul dan status terlebih dahulu. |
| Navigasi dan konten memakai permukaan hampir sama pada tema terang. Mode ikon hanya punya label visual saat rail lebar. | Gunakan rail grafit dan beri nama otomatisasi serta tooltip pada item. | Navigasi tetap bisa dikenali saat menyempit dan saat memakai keyboard atau teknologi asistif. |
| Kontrol lokal seperti sort, filter, dan tombol pulih tampil klasik terang saat tema gelap. Judul dalam Sampah kurang kontras. | Gunakan template bersama yang mengambil warna dari token tema, termasuk hover, focus, selection, dan disabled. | Kontrol terbaca dan konsisten pada seluruh halaman. |
| Area Laporan dan Handoff berawal sebagai kotak kosong. | Bedakan daftar pilihan dan lembar pratinjau, serta tunjukkan tindakan untuk mengisi lembar. | Keadaan kosong memberi arahan yang bisa langsung dipakai. |
| Aksi pengaturan data, migrasi, dan sampah berdekatan tanpa pengelompokan. | Kelompokkan tema, backup/pemulihan, migrasi, dan Sampah. | Aksi pemulihan lebih mudah dibedakan saat memindai halaman. |
| Detail tampil seketika bahkan ketika dibuka dengan pointer. Fokus dan perubahan status sudah memakai jalur WPF. | Beri transisi singkat pada detail yang dibuka dengan pointer. Pertahankan perpindahan keyboard dan fokus seketika. | Motion membantu orientasi saat diperlukan dan tidak menahan interaksi. |

## Premium Spatial Desktop

Buku kerja operasional dengan rail grafit, kanvas mineral netral, aksen teal yang menandai tindakan, dan ritme baris yang konsisten. Segoe UI Variable mempertahankan keterbacaan desktop. Consolas dipakai untuk ID, hitungan, dan cuplikan Markdown. Bentuk dan warna status mendampingi label teks. Kontras permukaan dan garis memisahkan ruang kerja. Elevasi dipakai melalui pelapisan panel dan dialog.

```text
Rail             Judul halaman
Board            Cari dan urutkan                 Buat tiket
Laporan          Pintasan status dan filter
AI Handoff       TODO   | IN PROGRESS | DEFER   | DONE
Pengaturan       baris  | baris       | baris   | baris
```

Alternatif awal dari pencarian `ui-ux-pro-max` memakai pola demo produk beranda. Saya mengganti struktur tersebut dengan register kerja, mempertahankan kepadatan dan pemeriksaan fokus dari rekomendasi WPF. Pendekatan `frontend-design` memberi hierarki pada elemen yang membantu pemindaian, dan `emil-design-eng` membatasi motion pada perubahan yang perlu memberi orientasi.

## Implementasi dan refinement

1. Prioritas awal adalah menormalkan label dan kontrol yang gagal mengikuti tema, lalu membuat empat lajur terlihat pada ukuran minimum. Shell, register Board, dan pasangan panel pratinjau memakai token bersama.
2. Prioritas berikutnya adalah mengelompokkan pengaturan, memberi petunjuk pada pratinjau kosong, dan memperjelas aksi aktif. Komponen utama ada di `App.xaml`, `Themes/WorkspaceControls.xaml`, `Themes/Controls.xaml`, pasangan tema, `MainWindow.xaml`, `ReportsView.xaml`, `HandoffView.xaml`, `TicketEditorView.xaml`, dan `QuickAddWindow.xaml`.
3. Palet perintah `Ctrl+K` menampung navigasi dan aksi yang sudah ada. `PaletteActions.cs` dan `ActionPaletteWindow` menangani fokus dan pilihan. `WorkspaceMotion.cs` menangani transisi native WPF yang dipicu pointer, dengan perubahan opacity dan pergeseran panel detail. Tombol title bar tetap native. `NativeCaption.cs` menyelaraskan caption dengan rail dan memulihkan warna sistem saat high contrast. Manifest mengatur Per-Monitor V2. [Atribut caption DWM](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute) · [DPI awareness Windows](https://learn.microsoft.com/en-gb/windows/win32/hidpi/setting-the-default-dpi-awareness-for-a-process)
4. Screenshot pass pertama mengungkap dropdown yang menampilkan nama record C#, padding input yang berlipat, dan aksi Handoff yang terpotong di jendela sempit. Pass berikutnya memperbaiki pemilihan template label, menyederhanakan padding, dan mengurangi ruang kosong. Fokus UIA pada filter Aktif diverifikasi sebelum uji Space. Jeda pencarian disesuaikan setelah pengukuran awal melewati anggaran 300 ms.
5. `Assets/Workboard.ico` memberi identitas lajur Board pada title bar, rail, dan executable. Asset multi-resolusi itu dibuat dari geometri sederhana. Build dan runtime tetap memakai dependency yang sudah ada.

## Verifikasi visual

- Jalankan WPF dengan root data uji. Ambil screenshot Board, editor tiket, Laporan (kosong dan berisi), AI Handoff dan Pengaturan. Hasil sebelum dan sesudah berada di `artifacts/ui-audit/before` dan `artifacts/ui-audit/after`. Gunakan `board-light.png` untuk perbandingan langsung dan `board-dark-narrow.png` untuk empat lajur pada jendela 800 × 540 DIP. Screenshot lebar memakai 1500 × 900 DIP.
- Uji visual final mencakup tema terang/gelap, disabled, selected, focus, resize, dropdown, palet perintah, dan pesan recovery dari database fixture rusak. Capture `native-caption-light.png` dan `native-caption-dark.png` mencakup frame Windows. Verifikasi motion mengamati frame di antara awal dan akhir, lalu memastikan opacity dan posisi kembali ke nilai dasar.
- Smoke palet memeriksa Ctrl+K, fokus bidang pencarian, filter perintah dan Enter untuk membuka Laporan. Uji regresi mencakup drag dan menu status, CRUD, clipboard, ekspor, pratinjau, impor, backup dan restore pada fixture terisolasi.
- Build final juga membuka workspace kosong dan membuat backup harian di Windows AppContainer tanpa kemampuan jaringan. Trace host menunjukkan runtime dimuat dari folder build.

Build Release berhasil dengan nol warning dan nol error. Suite otomatis meluluskan 111 tes. Benchmark UIA3 memakai executable self-contained dan fixture 5.000 tiket serta 25.000 catatan. Startup diukur lima kali dengan proses terpisah. Pencarian, filter dan capture diukur masing-masing lima kali pada proses terakhir. Cache sistem operasi tidak dikosongkan.

| Pengukuran | Hasil final | Target |
| --- | ---: | ---: |
| Startup, median | 1.850 ms | ≤ 2.000 ms |
| Pencarian catatan, median | 263 ms | ≤ 300 ms |
| Filter Aktif, median | 140 ms | ≤ 300 ms |
| Commit Quick Add, median | 150 ms | ≤ 300 ms |
| Capture tiket, median | 470 ms | ≤ 10.000 ms |
| Working set setelah idle 30 detik | 162,3 MiB | ≤ 200 MiB |

Pratinjau tiga tiket membutuhkan 466 ms untuk Laporan dan 543 ms untuk AI Handoff dalam alur otomatis. Dibandingkan pengukuran RC3, median startup yang terukur naik dari 1.603 ms ke 1.850 ms dan tetap dalam anggaran. Per-Monitor V2 terkonfirmasi pada HWND executable hasil publish.

## Batas verifikasi

Host uji memperlihatkan satu monitor pada 96 DPI. Build mengaktifkan Per-Monitor V2, tetapi perpindahan antarmonitor, tampilan pada 150% DPI, high contrast sistem, dan Narrator masih memerlukan pemeriksaan langsung. Screenshot perbandingan memakai fixture terisolasi. Build pratinjau Windows x64 berada di `artifacts/ui-audit/windows-x64`.
