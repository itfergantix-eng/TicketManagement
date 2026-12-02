# Changelog

## Belum dirilis

### Sprint 8 — 2026-12-02

- Menambahkan build ZIP Windows x64 self-contained, checksum SHA-256, dan panduan instalasi, pembaruan, serta rollback.
- Menambahkan smoke UIA3 untuk paket hasil ekstraksi dan pengukuran pada fixture referensi.
- Memuat daftar Board dan Sampah dalam satu pembaruan per daftar saat startup dan restore, sambil mempertahankan pembaruan per tiket saat pengeditan.

### Sprint 7 — 2026-12-01

- Menambahkan backup SQLite harian dan manual terverifikasi, rotasi tujuh hari, restore transaksional, ekspor dan restore JSON, serta pemulihan database rusak dengan karantina.
- Menambahkan pratinjau impor Notepad dengan pemilihan dan koreksi rentang, backup pra-impor, deteksi blok duplikat, dan penambahan tiket atomik.
- Menyimpan metadata impor pada skema SQLite versi 2 dan memakai tanggal historis yang dikonfirmasi pada laporan.
- Menyelesaikan migrasi lokal 25 tiket dalam dua batch terverifikasi dengan backup pra-impor. Tanggal selesai yang belum dikonfirmasi tetap tersedia untuk peninjauan.

### Sprint 6 — 2026-12-01

- Menambahkan AI Handoff dengan filter, pilihan tiket aktif, lima template, dan pratinjau Markdown yang dapat dibuat offline.
- Menambahkan kontrol privasi untuk peminta dan departemen, pembatas Markdown untuk konteks tiket, serta copy dan ekspor file sesuai pratinjau.
- Menonaktifkan keluaran saat data tiket berubah sampai kandidat dimuat ulang.

### Sprint 5 — 2026-11-28

- Menambahkan laporan HRD mingguan, bulanan, dan rentang kustom dari snapshot penyelesaian.
- Menambahkan filter, pilihan individual dan bulk, serta pratinjau teks, Markdown, dan CSV dengan identitas yang perlu diaktifkan.
- Menambahkan copy clipboard dan ekspor file atomik. Data yang berubah memerlukan pemuatan ulang sebelum keluaran tersedia.

### Sprint 4 — 2026-11-28

- Menambahkan pencarian Board melalui Ctrl+F, termasuk pencarian Unicode pada deskripsi dan catatan progres.
- Menambahkan kombinasi filter, tiga pengurutan stabil, reset filter, dan state hasil kosong.
- Menambahkan ringkasan serta pintasan Aktif, Terlambat, dan DEFER. Query lama tidak dapat menimpa hasil terbaru.

### Sprint 3 — 2026-11-28

- Mengganti daftar awal dengan Kanban empat kolom, jumlah tiket per status, drag-and-drop, dan menu status yang dapat diakses lewat keyboard.
- Menambahkan panel detail adaptif dengan tab Ringkasan, Investigasi, dan Histori.
- Menyimpan status, event, snapshot DONE, serta perubahan draf yang disetujui dalam satu transaksi. Histori penyelesaian tetap tersedia saat tiket dibuka kembali.

### Sprint 2 — 2026-11-28

- Menambahkan Quick Add melalui Ctrl+N, daftar tiket, editor detail, dan catatan progres bertanggal.
- Menambahkan penghapusan lunak dengan konfirmasi serta pemulihan dari Sampah.
- Menambahkan validasi field, retry benturan ID, serta tes persistensi dan rollback SQLite.
- Menyimpan konfigurasi hook Git repo untuk atribusi co-author Amerta1090.

### Sprint 1 — 2026-11-28

- Menambahkan solution Windows x64 dengan SDK .NET yang dipin, NuGet resmi dan package lock.
- Membangun shell Board, Laporan, AI Handoff dan Pengaturan dengan navigasi adaptif, shortcut, serta preferensi tema lokal.
- Menambahkan skema SQLite versi 1, lock satu instance per folder data, cek integritas, dan backup pramigrasi terverifikasi dengan rollback transaksional.
- Menambahkan tes untuk lokasi data, persistensi tema, integritas, lock instance, backup dan migrasi.
- Menjadwalkan impor catatan Notepad dengan preview dan backup di Sprint 7.

### Sprint 0 — 2026-11-28

- Menyusun riset workflow, kompetitor, desktop stack, penyimpanan dan tooling.
- Menetapkan blueprint produk, aturan data, arah visual, strategi tes, dan roadmap Sprint 0–8.
- Membuat execution gate dan prompt mandiri per sprint.
- Memverifikasi struktur dokumen dan menetapkan Sprint 0 COMPLETE. Sprint 1 belum dimulai.

Bukti verifikasi Sprint 0 dicatat dalam [prompt sprint](prompts/sprint-00.md).
