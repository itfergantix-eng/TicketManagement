# Premium Spatial Workspace

## Desain dan arsitektur

Revisi final IT Workboard memakai WPF `net10.0-windows` untuk Windows x64, SDK 10.0.404, MVVM CommunityToolkit.Mvvm, dan SQLite. Proyek App, Core, Storage, dan pengujian tetap terpisah. Skema v2 dan kontrak operasi tiket tetap digunakan. Build memakai dependensi yang sudah ada.

| Sebelum | Revisi final |
| --- | --- |
| Sidebar 208 DIP dan tautan Pengaturan mengikuti navigasi utama. | Sidebar berlapis 248/72 DIP dengan indikator pilihan dan utilitas di bagian bawah. |
| Kontrol Board tersebar di atas register kerja. | Toolbar berlapis mengelompokkan pencarian, pengurutan, ringkasan, chip, filter, dan aksi Buat tiket. |
| Kartu menyatu dengan lajur dan prioritas berupa teks polos. | Empat lajur berjarak 16 DIP berisi kartu dengan radius 13 DIP, badge prioritas, dan elevasi saat hover. |
| Palet berpusat pada grafit dan hijau. | Tema gelap berlapis biru dan tema terang berlapis putih mengikuti spesifikasi token. Ambient, glass, outline, dan shadow punya peran sendiri. |

Dua penyesuaian setelah melihat WPF berjalan adalah menyatukan Filter dan ringkasan ke dalam satu baris, lalu memisahkan bayangan hover dari konten kartu agar teks tetap tajam. Jendela 800 × 540 tetap menampilkan keempat header dan scroll tiap lajur. Dialog berlapis memakai margin yang terlihat utuh, dengan chrome Windows standar.

## Peta perubahan

| Area | File |
| --- | --- |
| Token, brush, tipografi, kontrol | `Themes/Dark.xaml`, `Themes/Light.xaml`, `Themes/Controls.xaml`, `Themes/WorkspaceControls.xaml`, `App.xaml` |
| Shell, Board, filter, dan drop | `MainWindow.xaml`, `MainWindow.xaml.cs`, `BoardActions.cs`, `BoardSearchViewModel.cs`, `ShellViewModel.cs` |
| Motion dan startup tema | `WorkspaceMotion.cs`, `ThemeController.cs`, `App.xaml.cs`, `NativeCaption.cs`, `WorkboardDatabase.cs`, `app.manifest`, `ITWorkboard.App.csproj` |
| Palet perintah, dialog, dan editor | `ActionPaletteWindow.xaml`, `ActionPaletteWindow.xaml.cs`, `PaletteActions.cs`, `QuickAddWindow.xaml`, `CompletionDateWindow.xaml`, `NotepadImportWindow.xaml`, `TicketEditorView.xaml`, `TicketActions.cs` |
| Halaman kerja dan aset | `ReportsView.xaml`, `HandoffView.xaml`, `Assets/Workboard.ico` |
| Regresi dan dokumentasi | `WorkboardDatabaseTests.cs`, `tests/ITWorkboard.Ui.Tests/Program.cs`, `README.md`, `docs/DATABASE_SCHEMA.md`, `docs/DESIGN_SYSTEM.md` |

[Design system](DESIGN_SYSTEM.md) memuat palet dasar dan timing. Tema Gelap menjadi default. Terang dan Sistem tetap bisa dipilih. Pilihan tersimpan dibaca sebelum jendela tampil, lalu tema berubah dengan transisi WPF. Motion mencakup navigasi pointer, sidebar, indikator pilihan, press, hover, fokus pencarian, filter, dropdown, modal, target drop, toast, hitungan, dan skeleton loading. Preferensi animasi Windows dan high contrast mengendalikan motion. Kontras badge prioritas terhadap latarnya terhitung 6,00–7,27:1. Kontras label tombol utama terhitung 7,72:1 pada Gelap dan 4,89:1 pada Terang.

## Bukti visual

Semua tangkapan memakai data simulasi. Referensi awal ada di `artifacts/ui-audit/before` dan iterasi pertama ada di `artifacts/ui-audit/after`. Hasil spesifikasi final ada di `artifacts/spatial-qa/after`.

| Kondisi | Screenshot |
| --- | --- |
| Board dengan sidebar terbuka | `board-dark.png`, `board-light.png` |
| Sidebar terlipat dan jendela minimum | `board-collapsed-dark.png`, `board-dark-narrow.png` |
| Hover kartu, filter aktif, dan opsi dropdown | `board-hover-dark.png`, `filters-dark.png`, `dropdown-dark.png` |
| Dialog dan palet | `create-dark.png`, `palette-dark.png` |
| Keadaan kosong dan pemulihan startup | `board-empty-dark.png`, `startup-error.png` |
| Raster 144 DPI | `board-dark-144dpi-raster.png` |

## Verifikasi

Build Release selesai dengan 0 warning dan 0 error. Unit dan storage test meluluskan 111 tes. Smoke test Sprint 2–7 mencakup pintasan, persistensi tema, CRUD, drag-and-drop dengan pointer, pembatalan drag, pencarian, filter, ekspor, impor, backup dan pemulihan. Uji visual memeriksa dialog WPF dan popup yang sebenarnya, hover, ukuran sidebar, tema awal, frame animasi, dan palet perintah.

Executable self-contained diuji melalui UI Automation dengan 5.000 tiket dan 25.000 catatan. Startup diukur pada lima proses terpisah tanpa mengosongkan cache OS. Sampel proses pertama tercatat 4.975 ms. Angka tabel untuk durasi memakai median.

| Pengukuran | Hasil | Target |
| --- | ---: | ---: |
| Startup | 1.474 ms | ≤ 2.000 ms |
| Pencarian catatan | 266 ms | ≤ 300 ms |
| Filter Aktif | 127 ms | ≤ 300 ms |
| Commit Quick Add | 160 ms | ≤ 300 ms |
| Capture tiket | 475 ms | ≤ 10.000 ms |
| Working set setelah idle 30 detik | 158,5 MiB | ≤ 200 MiB |

Build lokal siap dibuka dari `artifacts/spatial-qa/windows-x64/ITWorkboard.App.exe`.

## Batas verifikasi

Kartu menggunakan data **Peminta**. Model data saat ini belum memiliki **Assignee**. Efek glass memakai komposisi alpha dan gradasi WPF. Backdrop blur OS belum diterapkan. Per-Monitor V2 terkonfirmasi pada HWND executable dan host memakai 96 DPI. Raster 144 DPI dibuat dari render WPF pada host tersebut. Pengujian dengan skala display Windows 150%, perpindahan antarmonitor, Narrator, serta perubahan high contrast dan reduced motion di sistem masih terbuka.
