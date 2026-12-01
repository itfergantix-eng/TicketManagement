# Sprint 5 — Bulk reporting HRD

## Objective

Menghasilkan rekap yang siap ditempel dari penyelesaian yang dipilih dalam satu periode.

## Scope dan modul

Core untuk periode dan formatter plain text, Markdown, CSV. Storage untuk kandidat snapshot dan atomic export. App untuk filter, bulk selection, preview, clipboard dan dialog file. Tambahkan tes batas waktu/golden file. Acuan [PRD](../docs/PRD.md), [skema](../docs/DATABASE_SCHEMA.md), [UI/UX](../docs/UI_UX_SPECIFICATION.md).

## Langkah

1. Ubah minggu, bulan atau kustom ke rentang UTC. Pilih event DONE terakhir dalam rentang per tiket, lalu filter metadata snapshot.
2. Buat daftar checkbox, pilih semua hasil saat ini, seleksi individual dan pruning. Tampilkan indikator kondisi tiket sekarang.
3. Implementasikan template mingguan/bulanan, field HRD ringkas, toggle identitas dan preview per format.
4. Hubungkan copy plain text dan ekspor Markdown/CSV ke payload preview yang sesuai. Jalankan save atomik dan penanganan error.

## Acceptance criteria

- Periode dan facet menghasilkan kandidat yang benar untuk reopen, dua DONE dalam satu periode dan penyelesaian ulang lintas periode. Tiket Sampah dikecualikan.
- Perubahan filter memotong pilihan yang tersembunyi. Pengguna melihat jumlah pilihan dan preview sebelum tindakan. Payload stale menonaktifkan tindakan sampai refresh.
- Copy dan ekspor persis mengikuti preview format masing-masing. Identitas tersembunyi secara default. Catatan investigasi tidak masuk laporan.
- CSV membuka teks Unicode dengan quoting yang benar dan nilai teks pengguna tidak dievaluasi sebagai rumus umum spreadsheet. Error clipboard/file tidak menghilangkan seleksi.

## Tes dan regresi

Gunakan semua kasus HRD pada [strategi tes](../docs/TEST_STRATEGY.md), termasuk perubahan jam serta snapshot, dua template, dan paste manual. Ulangi transisi DONE/reopen, pencarian, Sampah dan restart.

## Dokumentasi

Tambahkan contoh sintetis mingguan/bulanan dan cara ekspor di README, catat keputusan perubahan format, update changelog, roadmap dan gate.

## Bukti

28 November 2026 — **COMPLETE**, Windows 11 25H2 x64.

- Restore terkunci dan build Release lulus dengan SDK 10.0.404, tanpa warning atau error. Seluruh 89 tes lulus, terdiri dari 42 Core dan 47 Storage. Tes mencakup batas Senin, bulan kabisat, hari kustom, tengah malam ambigu dan tidak valid, DONE berulang, buka kembali lintas bulan, metadata historis, dan Sampah.
- Smoke test WPF memverifikasi periode konkret, indikator dibuka kembali, pilihan individual dan bulk, checkbox campuran, pruning setelah filter, dan identitas opt-in. Perubahan dari Board mengosongkan pratinjau dan memblokir keluaran sampai pemuatan ulang. Periode kustom satu hari mengikutkan penyelesaian pada hari tersebut.
- Clipboard Windows dan tempel ke bidang teks menghasilkan teks pratinjau yang sama. Dialog simpan Windows menghasilkan Markdown dan CSV yang sama dengan pratinjau. File CSV memakai UTF-8 BOM, quoting multiline, dan netralisasi nilai berawalan rumus. Clipboard terkunci dan tujuan file terkunci mempertahankan pilihan. File lama juga tetap utuh ketika penulisan gagal.
- Tampilan laporan dengan periode kustom lulus di 800×540 DIP setelah konten dapat digulir dan ruang pratinjau bertambah. Regresi pencarian, drag Kanban, DONE dan buka kembali, histori, Sampah, dan restart lulus di build yang sama. Skema tetap versi 1.
- [README](../README.md) memuat contoh sintetis dan langkah ekspor. Execution gate menunjuk [Sprint 6](sprint-06.md).
