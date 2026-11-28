# Catatan keputusan

| ID | Tanggal | Keputusan dan alasan | Konsekuensi |
| --- | --- | --- | --- |
| D01 | 2026-11-28 | Satu operator, penyampaian request tetap melalui jalur berjalan. Brief menyebut submission spreadsheet gagal diadopsi. | Quick Add title-only. Portal, akun dan integrasi intake berada di luar scope. |
| D02 | 2026-11-28 | Pilih .NET 10 LTS/WPF setelah membandingkan Tauri, Electron dan WinUI. Produk khusus Windows dengan kebutuhan UIA dan distribusi offline. | SDK perlu tersedia untuk Sprint 1. Visual dan performa baru dapat divalidasi dari build. Lihat [riset](RESEARCH.md). |
| D03 | 2026-11-28 | SQLite dengan migrasi SQL eksplisit dan snapshot DONE untuk tanggal serta isi laporan historis. | Laporan memilih DONE terakhir dalam periode per tiket. Reopen mempertahankan histori. [Skema](DATABASE_SCHEMA.md) |
| D04 | 2026-11-28 | Preview untuk kedua jenis keluaran, identitas opsional secara default, dan transport manual. | HRD menerima field laporan ringkas. Handoff memakai konteks investigasi serta template. [PRD](PRD.md) |
| D05 | 2026-11-28 | Sampah dapat dipulihkan, backup SQLite dan JSON versi terpisah, release ZIP self-contained. | Data berada di LocalAppData dan tidak ikut folder versi. Recovery dipastikan dengan tes injeksi fault. [Arsitektur](TECHNICAL_ARCHITECTURE.md) |
| D06 | 2026-11-28 | Dashboard khusus dan lampiran ditunda. | Ringkasan papan dan filter untuk review harian menjadi permukaan produktivitas. |
| D07 | 2026-11-28 | Antarmuka Bahasa Indonesia, kalender Windows dan minggu mulai Senin, target awal Windows 11 x64. | Diuji pada Sprint 8. Istilah status dan nama template dipertahankan. |
| D08 | 2026-11-28 | Tambahkan migrasi catatan Notepad ke Sprint 7 agar operator dapat membawa riwayat lama setelah backup dan pemulihan tersedia. | Impor lokal bersifat append, memakai preview dan konfirmasi untuk entri ambigu, serta menjaga laporan periode dari tanggal penyelesaian yang tidak diketahui. [Prompt Sprint 7](../prompts/sprint-07.md) |

Perubahan keputusan berikutnya mencatat tanggal, alasan, dampak pada scope dan sprint serta kontrak yang perlu diperbarui.
