# Design system

Arah visual berupa papan kerja Windows dengan permukaan datar, dua tingkat bidang, pemisah tipis, aksen biru pada tindakan utama, dan kepadatan yang memudahkan membaca beberapa tiket sekaligus. Gunakan WPF Fluent sebagai basis kontrol. Resource dictionary menyatukan token dan style. Aset raster dan ilustrasi tidak dibutuhkan untuk navigasi ini.

## Token

| Token semantik | Terang | Gelap |
| --- | --- | --- |
| Window | #F3F5F8 | #10151C |
| Surface | #FFFFFF | #171F29 |
| Text | #182230 | #EEF2F7 |
| TextMuted | #4F5D70 | #AAB8C9 |
| Separator | #D6DDE6 | #354254 |
| ControlOutline | #707D8F | #8493A8 |
| AccentFill | #2455A6 | #8CB4FF |
| AccentText | #FFFFFF | #111B2E |
| Focus | #2557AE | #A9C7FF |
| DangerText | #9D2635 | #FF9DAA |
| StatusTodo | #4F5D70 | #ABB9CB |
| StatusInProgress | #2455A6 | #8CB4FF |
| StatusDefer | #79500A | #F3C470 |
| StatusDone | #176142 | #85D8AA |

Warna status menjadi indikator kecil dan teks berlabel. Gunakan warna sistem ketika mode high contrast aktif. Verifikasi kontras aktual setelah kombinasi brush, termasuk focus ring, border kontrol dan state disabled. Target normal text ≥ 4,5:1, teks besar dan indikator UI esensial ≥ 3:1. [Windows accessibility testing](https://learn.microsoft.com/en-us/windows/apps/design/accessibility/accessibility-testing)

Tipografi Segoe UI Variable dengan Segoe UI fallback. Judul view 24 DIP semibold, judul bagian 16 DIP semibold, UI dan isi utama 14 DIP, metadata 12–13 DIP. Jarak 4/8/12/16/24/32 DIP. Tinggi target aksi biasa ≥ 32 DIP dan goresan fokus 2 DIP. Umumnya radius 4–6 DIP, dengan pemisah sebagai pengelompokan panel. Gunakan Segoe Fluent Icons untuk ikon yang tersedia dan pastikan arti tetap hadir melalui label atau nama otomatisasi.

## Komponen

| Komponen | State wajib |
| --- | --- |
| Button aksi dan icon button | Default, hover, focus, pressed, disabled, busy |
| Filter dan sort | Default, selected, expanded, focus, clear |
| TicketCard dan StatusLabel | Default, hover, focus, dragging, drop target, error bila commit gagal |
| FormField dan dialog | Focus, invalid dengan pesan, read-only, busy, modal dan pemulihan fokus |
| BulkSelectionBar dan ExportPreview | Kosong, terpilih sebagian, semua, preview stale, gagal, sukses |
| Feedback dan EmptyState | Info, error dengan tindakan, success, keyboard accessible |

Utamakan Button, ListBox, DataGrid, ComboBox, TextBox dan kontrol standar bila semantik sesuai. Buat kontrol khusus saat template belum dapat memenuhi kebutuhan dan pastikan UIA peer serta akses keyboard ada. State tema Sistem mengikuti preferensi Windows dan berubah ketika preferensi berubah. Tema Terang/Gelap mengikuti pilihan operator selama high contrast tidak aktif.

## Motion

Gunakan 100–160 ms untuk opacity hover, feedback singkat dan dialog. Drag segera mengikuti pointer dan highlight target tanpa menunggu timeline animasi. Sidebar dan pergantian view cukup dengan layout perubahan langsung serta opacity ringan bila membantu orientasi. Nonaktifkan motion nonesensial bila animasi sistem dimatikan. Fokus, layout dan operasi simpan dapat digunakan segera.
