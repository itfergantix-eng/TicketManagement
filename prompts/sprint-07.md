# Sprint 7 — Backup, restore, recovery dan migrasi Notepad

## Objective

Memastikan data lokal dapat dipulihkan setelah kesalahan, pembaruan atau kegagalan proses dan memindahkan catatan kerja lama dari Notepad.

## Scope dan modul

Storage untuk backup terverifikasi, rotasi, restore SQLite, JSON, impor append, pemulihan korup dan marker recovery. Core untuk validasi kontrak, parser catatan dan preview. App Pengaturan untuk pemilihan file lokal, kontrol data, konfirmasi dan feedback. Acuan [arsitektur](../docs/TECHNICAL_ARCHITECTURE.md), [skema](../docs/DATABASE_SCHEMA.md) dan [strategi tes](../docs/TEST_STRATEGY.md).

Sumber awal adalah `todo.txt` di folder Documents pengguna. Audit struktur menunjukkan UTF-8 dengan heading Markdown beberapa tingkat, bullet, daftar bernomor, paragraf dan tanggal yang tersebar. Ada bagian yang memakai kata “Selesai”, tetapi struktur keseluruhan tidak mengikuti empat kolom board secara tetap. Baca file pilihan secara lokal dan gunakan fixture sintetis untuk pengembangan. Simpan isi sumber di luar Git dan log.

## Langkah

1. Implementasikan backup otomatis/manual menggunakan API SQLite, check, publish atomic dan rotasi. Satukan penjagaan pramigrasi dengan validasi yang sama.
2. Implementasikan staging, preview dan penggantian transaksional DB sehat, berikut backup pra-restore.
3. Tambahkan JSON versi dan round-trip, dengan penolakan file invalid sebelum mutasi.
4. Buat mode recovery korup dengan staging/karantina serta marker fase. Jalankan matriks fault dan restart.
5. Tampilkan lokasi, waktu/status backup, konfirmasi penggantian dan pesan recovery.
6. Setelah backup dan restore terverifikasi, buat parser dengan nomor baris sumber. Kenali bagian dan blok entri, pertahankan teks multiline, serta tampilkan blok informasional dan entri ambigu terpisah dalam preview. Biarkan operator memilih, membetulkan batas entri, judul, status dan tanggal sebelum impor. Simpan tanggal dari teks hanya jika maknanya jelas atau dikonfirmasi.
7. Tentukan migrasi skema untuk metadata asal dan tanggal penyelesaian historis dari catatan. Simpan waktu impor sebagai waktu audit. Bila tanggal penyelesaian tidak diketahui, tandai entri untuk peninjauan dan keluarkan penyelesaian itu dari kandidat laporan periode sampai dikonfirmasi. Masukkan metadata ke backup dan JSON.
8. Tambahkan tiket terpilih ke workspace yang ada dalam satu transaksi sesudah backup pra-impor terverifikasi. Catat identitas batch dan referensi sumber untuk mendeteksi entri yang sudah diimpor. Tampilkan duplikat di preview, termasuk bila file berubah setelah impor sebelumnya. Jalankan dry run pada file pilihan pengguna sebelum impor data sebenarnya.

## Acceptance criteria

- Backup otomatis dan manual mempertahankan histori, termasuk transaksi terakhir dari WAL. Rotasi menghapus backup harian lama hanya setelah backup yang baru valid.
- Restore DB sehat berhasil dari kandidat valid. Percobaan gagal tidak mengubah fingerprint bisnis. Restore penuh meminta konfirmasi.
- Ekspor/impor JSON mempertahankan ID, timestamps, Sampah, catatan, pengaturan dan snapshot. Data invalid/oversize ditolak.
- Sumber korup dipertahankan di karantina. Crash setiap fase terbukti dapat pulih ke kondisi terdokumentasi. Versi tidak didukung memberi pesan dan tindakan yang jelas.
- Preview memperlihatkan calon tiket, rentang baris, status dan tanggal yang diketahui, serta blok yang memerlukan keputusan atau dikecualikan. Operator dapat membatalkan tanpa perubahan database. Catatan lintas baris tidak hilang dan file sumber tidak diubah.
- Impor menambahkan pilihan dengan ID unik, mempertahankan tiket yang sudah ada, dan bersifat atomik. Batch yang sama tidak menggandakan tiket. Kegagalan setelah backup meninggalkan database pada keadaan sebelum impor.
- DONE dengan tanggal eksplisit atau yang dikonfirmasi muncul di periode historis yang sesuai. DONE tanpa tanggal tetap terlihat di board dan dapat ditinjau untuk konfirmasi tanpa membuat laporan seolah-olah selesai pada tanggal impor.

## Tes dan regresi

Jalankan matriks Recovery dan Migrasi Notepad di [strategi tes](../docs/TEST_STRATEGY.md). Ulangi CRUD, laporan dan handoff dari restore dengan data fixture. Gunakan sumber aktual hanya untuk dry run lokal dan verifikasi hasil preview dengan operator. Lakukan perubahan pada workspace utama setelah operator menyetujui batch di preview.

## Dokumentasi

Tambahkan runbook backup, recovery dan impor Notepad ke README. Catat perubahan kontrak JSON, skema, dan query laporan. Update changelog, roadmap dan gate.

## Bukti

Diisi saat pelaksanaan.
