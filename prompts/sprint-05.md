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

Diisi saat pelaksanaan.
