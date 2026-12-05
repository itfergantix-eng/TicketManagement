# IT Workboard

Aplikasi Windows untuk mencatat pekerjaan IT, melacak tiket di Workboard Studio, dan menyusun laporan dari pekerjaan yang sudah selesai. Workspace tersimpan lokal di SQLite. Kamu memilih tiket dan informasi yang akan disalin atau diekspor.

[Unduhan Windows x64](https://github.com/itfergantix-eng/TicketManagement/releases) · [Panduan penggunaan](docs/USER_GUIDE.md)

![Tampilan IT Workboard dalam tema gelap dengan empat kolom Kanban dan kartu berprioritas](docs/screenshots/board-dark.png)

*Tangkapan aplikasi Windows dengan data simulasi.* [Lihat tema terang](docs/screenshots/board-light.png) · [Lihat pratinjau laporan](docs/screenshots/report-light.png)

## Yang bisa dikerjakan

- **Kelola tiket di Studio.** Beralih antara Board Kanban, Table, dan Timeline dengan pencarian, filter, tiket terpilih, dan panel detail yang sama. Buat tiket dengan Ctrl+N, seret kartu antarstatus di Board, dan simpan catatan progres serta riwayat status. Tekan Ctrl+F untuk mencari atau Ctrl+K untuk membuka palet perintah.
- **Atur jatuh tempo di Timeline.** Lihat jadwal per minggu dan tiket yang belum memiliki tanggal atau berada di luar minggu yang dipilih. Pilih tiket, klik hari pada kalender atau isi tanggal, lalu simpan. Kamu juga bisa menghapus tanggal dari Timeline.
- **Tinjau jadwal di Canvas.** Buka Studio → Canvas untuk melihat Table dan Timeline berdampingan. Filter dan pilihan tiket berlaku di kedua panel. Saat jatuh tempo disimpan di Timeline, tanggal pada baris tiket di Table ikut diperbarui.
- **Tinjau pekerjaan di Insights.** Lihat tiket yang dibuat dan selesai per minggu, usia backlog, dan tiket terlambat. Pilih batang atau angka untuk langsung membuka kelompok tiket yang sama di Table dan Timeline dalam Canvas.
- **Susun laporan IT.** Pilih penyelesaian dari minggu, bulan, atau rentang tanggal tertentu. Tinjau hasil sebelum menyalin teks atau mengekspor Markdown dan CSV.
- **Siapkan konteks untuk AI.** Pilih tiket aktif dan buat dokumen Markdown secara offline. Peminta dan departemen disembunyikan secara default. Kamu menentukan sendiri ke mana hasilnya dibagikan.
- **Kelola data lokal.** Impor daftar Notepad dengan pratinjau, buat backup SQLite, atau pulihkan workspace melalui Pengaturan.

## Jalankan di Windows 11 x64

1. Buka [Releases](https://github.com/itfergantix-eng/TicketManagement/releases) dan unduh ZIP `ITWorkboard-<versi>-win-x64.zip` dari prerelease.
2. Ekstrak seluruh ZIP dan jalankan `ITWorkboard.App.exe` dari folder hasil ekstraksi. Paket sudah menyertakan .NET Desktop Runtime.
3. Buat tiket pertama dengan **Ctrl+N** atau ubah tema di **Pengaturan → Tampilan**.

Data workspace standar berada di `%LOCALAPPDATA%\ITWorkboard`. Lihat [panduan Windows](docs/WINDOWS_RELEASE.md) untuk checksum, lokasi backup, pembaruan, dan pemulihan.

Untuk memeriksa dan memasang preview terbaru saat membuka aplikasi, ikuti [panduan launcher Start Menu](docs/WINDOWS_RELEASE.md#preview-otomatis-melalui-start-menu).

## Build dari source

Siapkan SDK .NET **10.0.404** sesuai [global.json](global.json). Jalankan perintah berikut dari root repo di Windows.

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
```

Untuk membuka workspace uji yang terpisah dari data utama, gunakan direktori sementara.

```powershell
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ("itworkboard-" + [guid]::NewGuid())
dotnet run --project src/ITWorkboard.App -c Release --no-build -- --data-root $testRoot
```

Buat ZIP portabel dan SHA-256 dengan `.\tools\Publish-Windows.ps1 -Version 0.1.0-preview.2`. Hasilnya ada di `artifacts/release`.

## Dokumentasi

- [Arsitektur](docs/TECHNICAL_ARCHITECTURE.md) dan [skema data](docs/DATABASE_SCHEMA.md)
- [Design system](docs/DESIGN_SYSTEM.md) dan [hasil audit UI](docs/UI_DESIGN_AUDIT.md)
- [Hubungkan IT Workboard ke Codex atau klien MCP lain](docs/MCP.md)
- [Roadmap](docs/DEVELOPMENT_ROADMAP.md), [changelog](CHANGELOG.md), dan [konteks pengembangan](prompt.md)

Kontributor proyek dapat mengaktifkan hook atribusi dengan `git config --local core.hooksPath .githooks`.
