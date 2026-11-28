# Sprint 2 — Quick Add dan CRUD tiket

## Objective

Mengganti pencatatan Notepad dengan capture cepat dan penyimpanan konteks pekerjaan.

## Scope dan modul

App untuk Quick Add, daftar awal, editor dan Sampah. Core untuk use case, field dan validasi. Storage untuk Tickets, ProgressNotes, dan event CREATE/TRASH/RESTORE. Tambahkan tes unit/storage. Acuan [PRD](../docs/PRD.md), [skema](../docs/DATABASE_SCHEMA.md) dan [UI/UX](../docs/UI_UX_SPECIFICATION.md).

## Langkah

1. Buat validasi field serta generator ID dengan retry benturan dan clock yang dapat diuji.
2. Simpan tiket awal dan event CREATE secara atomik. Hubungkan Ctrl+N, fokus judul, Enter dan feedback pasca-commit.
3. Tambahkan daftar, editor metadata dan field HRD/investigasi. Simpan draft dengan aksi eksplisit, simpan catatan melalui aksi append.
4. Buat konfirmasi hapus lunak, Sampah dan pemulihan penuh. Pertahankan draft bila tulis gagal.

## Acceptance criteria

- Judul valid menghasilkan satu tiket TODO/Normal dengan ID unik dan timestamp, terlihat setelah restart.
- Semua field opsional bisa diedit dan bertahan setelah restart. Validasi kosong/panjang/tanggal memberi pesan pada field.
- Catatan bertanggal muncul kronologis. Simpan yang gagal mempertahankan draft dan tidak meninggalkan data parsial.
- Tiket dalam Sampah hilang dari daftar. Pulihkan mengembalikan tiket, catatan, status dan histori dengan ID yang sama.

## Tes dan regresi

Unit untuk trim dan batas input, benturan ID yang diinjeksikan, enum/due-date; integrasi DB untuk transaksi, restart, trash dan restore. Manual keyboard untuk Ctrl+N, Enter, Esc, Ctrl+S, pesan simpan dan fokus. Ulangi startup, migrasi, navigasi dan tema Sprint 1.

## Dokumentasi

Tambahkan cara capture/edit/Sampah pada README, catat constraint yang berubah, update changelog, roadmap dan gate.

## Bukti

Diisi saat pelaksanaan.
