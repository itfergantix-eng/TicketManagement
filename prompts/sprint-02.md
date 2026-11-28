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

28 November 2026 — **COMPLETE**, Windows 11 25H2 x64.

- Restore terkunci dan build Release lulus dengan SDK 10.0.404, tanpa warning atau error. `dotnet test -c Release --no-build` lulus 37 tes, terdiri dari 17 Core dan 20 Storage. Tes mencakup validasi, benturan ID, pembukaan ulang SQLite, metadata dan catatan, serta rollback bila penulisan tiket, event atau catatan gagal. Tes startup, migrasi dan lock Sprint 1 tetap lulus.
- Smoke test WPF menggunakan dua proses dan root temporer yang sama. Quick Add membuka dialog dengan fokus pada judul, memvalidasi input kosong, menjaga draf saat SQLite menolak tulis, dan memilih tiket di Board setelah tersimpan. Editor memvalidasi tanggal, menjaga draf saat simpan gagal, dan menambah catatan bertanggal. Konfirmasi pindah ke Sampah, pemulihan dengan ID yang sama, dan persistensi tiket, catatan, serta tema setelah restart terverifikasi.
- Ctrl+N, Ctrl+S dan shortcut navigasi diuji lewat binding WPF. Enter dan Escape diperiksa melalui perilaku tombol default dan cancel, termasuk konfirmasi pembuangan draf. Smoke test dijalankan secara programatis.
- Skema tetap versi 1. [README](../README.md) memuat alur penggunaan dan pengaturan hook co-author. Hook aktif di repo ini dan dua eksekusi pada pesan yang sama menghasilkan satu trailer. Execution gate menunjuk [Sprint 3](sprint-03.md).
