# Sprint 7 — Backup, restore dan recovery

## Objective

Memastikan data lokal dapat dipulihkan setelah kesalahan, pembaruan atau kegagalan proses.

## Scope dan modul

Storage untuk backup terverifikasi, rotasi, restore SQLite, JSON, pemulihan korup dan marker recovery. Core untuk validasi kontrak. App Pengaturan untuk kontrol data, konfirmasi dan feedback. Acuan [arsitektur](../docs/TECHNICAL_ARCHITECTURE.md), [skema](../docs/DATABASE_SCHEMA.md) dan [strategi tes](../docs/TEST_STRATEGY.md).

## Langkah

1. Implementasikan backup otomatis/manual menggunakan API SQLite, check, publish atomic dan rotasi. Satukan penjagaan pramigrasi dengan validasi yang sama.
2. Implementasikan staging, preview dan penggantian transaksional DB sehat, berikut backup pra-restore.
3. Tambahkan JSON versi dan round-trip, dengan penolakan file invalid sebelum mutasi.
4. Buat mode recovery korup dengan staging/karantina serta marker fase. Jalankan matriks fault dan restart.
5. Tampilkan lokasi, waktu/status backup, konfirmasi penggantian dan pesan recovery.

## Acceptance criteria

- Backup otomatis dan manual mempertahankan histori, termasuk transaksi terakhir dari WAL. Rotasi menghapus backup harian lama hanya setelah backup yang baru valid.
- Restore DB sehat berhasil dari kandidat valid. Percobaan gagal tidak mengubah fingerprint bisnis. Restore penuh meminta konfirmasi.
- Ekspor/impor JSON mempertahankan ID, timestamps, Sampah, catatan, pengaturan dan snapshot. Data invalid/oversize ditolak.
- Sumber korup dipertahankan di karantina. Crash setiap fase terbukti dapat pulih ke kondisi terdokumentasi. Versi tidak didukung memberi pesan dan tindakan yang jelas.

## Tes dan regresi

Jalankan matriks Recovery di [strategi tes](../docs/TEST_STRATEGY.md). Ulangi CRUD, laporan dan handoff dari restore dengan data fixture. Verifikasi tidak ada data pengguna yang digunakan dalam suite.

## Dokumentasi

Tambahkan runbook backup/restore/recovery dan lokasi aktual ke README, catat kontrak JSON dan migrasi, update changelog, roadmap dan gate.

## Bukti

Diisi saat pelaksanaan.
