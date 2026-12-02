# Audit desain IT Workboard

Cakupan audit meliputi tangkapan aplikasi WPF dengan Board Gelap dan Terang, jendela 800 × 540 DIP, Board kosong, Pengaturan, Laporan, dan AI Handoff. Data uji terpisah dari workspace utama. Nomor temuan mengikuti [AI Slop Detector v3](https://github.com/DefiTanjiro/ai-slop-detector/blob/main/references/patterns.md).

**Hasil audit ulang: None dalam cakupan yang diuji.** Audit awal menemukan tiga pola ringan. Setelah perbaikan, peninjauan ulang pada Board Gelap dan Terang, ukuran minimum, hasil filter, workspace kosong, serta detail tiket tidak menemukan pola tersisa yang perlu diperbaiki.

| Pola | Bukti awal | Hasil perbaikan |
| --- | --- | --- |
| #155 · Data demo terlalu pas | Judul VPN 114 karakter mendorong metadata dan badge di bawah area yang terlihat pada 800 × 540 DIP. | Judul kartu dibatasi dua baris dengan elipsis. Tooltip dan field Judul di detail menyediakan judul lengkap. Ikon kalender membantu menjaga tanggal dan prioritas terlihat. |
| #139 · Keadaan kosong parsial | Lajur kosong hanya menampilkan angka 0. | Lajur menampilkan “Belum ada tiket” atau “Tidak ada hasil filter” sesuai kondisi. Workspace yang benar-benar kosong memakai satu pesan global. |
| #110 · Monospace sebagai gaya label | Toolbar menulis “12 dari 12 tiket” dengan Consolas. | Kalimat ringkasan memakai Segoe UI Variable 12 DIP. ID dan angka lajur tetap memakai Consolas. |

Lajur memisahkan tujuan drag, sehingga kartu di dalam lajur punya fungsi. Badge menunjukkan prioritas nyata. Transparansi rail dan toolbar serta pengangkatan hover 2 DIP mengikuti spesifikasi desain. Kartu sehari-hari memakai permukaan opak.

Iterasi pertama menempatkan prioritas di area terlihat dan menemukan bahwa judul panjang juga mengurangi ruang editor. Iterasi kedua membatasi header editor menjadi dua baris, merapatkan toolbar, dan memeriksa apakah judul, prioritas, serta tanggal jatuh tempo muat di kartu pertama. Uji ulang memverifikasi pencarian, penghapusan filter, dan akses ke judul lengkap. [Tampilan uji pada 800 × 540 DIP](screenshots/board-narrow-filtered.png)

## Kelengkapan Board

| Item | Status | Catatan |
| --- | --- | --- |
| Welcome state | Tidak diperlukan | Aplikasi lokal langsung membuka pekerjaan melalui Board. |
| Key metrics | Ada | Aktif, Terlambat, DEFER, dan hitungan per kolom. |
| Recent activity | Ada | Urutan bawaan Terbaru diperbarui menampilkan tiket yang paling baru berubah pada tiap lajur. |
| Needs attention | Ada | Terlambat dan prioritas memberi jalur untuk melihat pekerjaan yang perlu ditangani. |
| Quick actions | Ada | Buat tiket, Buka tiket, filter, dan palet perintah. |
| Empty state | Ada | Pesan global atau pesan per lajur mengikuti keadaan workspace dan filter. |
| Layout control (if applicable) | Tidak diperlukan | Empat status adalah bagian dari alur kerja. Rail bisa dilipat. |

## Kelengkapan pencarian

| Item | Status | Catatan |
| --- | --- | --- |
| Search input | Ada | Pencarian tetap di toolbar dan bisa difokuskan dengan Ctrl+F. |
| Result count | Ada | Jumlah hasil tampil ketika workspace berisi tiket, termasuk nol saat filter tidak cocok. |
| Result items | Sebagian | Judul dan metadata bisa dikenali. Kecocokan yang berasal dari catatan belum disorot pada kartu. |
| Result type indicators | Tidak diperlukan | Semua hasil adalah tiket. Lajur sudah menunjukkan status. |
| Filters | Ada | Status, kategori, departemen, prioritas, dan keterlambatan. |
| No results state | Ada | Board memberi pesan dan tombol Hapus filter. |
| Recent searches | Tidak diperlukan | Pencarian langsung di workspace lokal tanpa riwayat kueri. |

## Kelengkapan Pengaturan

| Item | Status | Catatan |
| --- | --- | --- |
| Structure | Ada | Tampilan, Backup dan pemulihan, Migrasi catatan, dan Sampah. |
| Account details | Tidak diperlukan | Workspace lokal tanpa akun di dalam aplikasi. |
| Security details | Tidak diperlukan | Aplikasi tidak mengelola kredensial operator. |
| Notification preferences | Tidak diperlukan | Ruang lingkup saat ini memakai umpan balik di dalam aplikasi. |
| Billing | Tidak diperlukan | Tidak ada alur penagihan. |
| Additional preferences (if applicable) | Ada | Tema Gelap, Terang, dan Sistem tersedia. |
| Danger zone | Ada | Pemulihan punya area sendiri dan konfirmasi. Smoke test sebelumnya menguji konfirmasi dan backup sebelum penggantian. |

## Uji data

| Kasus | Hasil |
| --- | --- |
| Judul panjang, nama multibahasa, kategori panjang | Keempat lajur terlihat pada 800 × 540 DIP. Kartu pertama tetap menampilkan prioritas serta tanggal. Header detail menyisakan ruang untuk tab dan field judul lengkap. |
| Tiket tanpa kategori, peminta, dan jatuh tempo | Field kosong tidak meninggalkan label atau pemisah menggantung. |
| Judul dengan aksara Han | “Uji akses folder inventaris — 李明” tampil pada kartu. |
| Nol tiket dan jumlah campuran | Workspace kosong menampilkan satu pesan. Lajur kosong dan lajur tersaring memiliki pesan berbeda. Menghapus filter mengembalikan kartu. |
| Banyak tiket | Uji UI Automation terdahulu memakai 5.000 tiket dan 25.000 catatan. |

Scanner skill mendukung markup web dan Markdown. Pemeriksaan visual XAML menggunakan hasil render dan peninjauan sumber WPF. Screenshot stress lokal ada di `artifacts/ui-slop-audit`. [Board gelap](screenshots/board-dark.png) · [Board terang](screenshots/board-light.png) · [Laporan](screenshots/report-light.png)
