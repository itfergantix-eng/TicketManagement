# Kerjakan prompt.md

Entry point pengembangan IT Workboard. Pakai file ini saat pengguna menulis **Kerjakan prompt.md**. Status resmi ada di [roadmap](docs/DEVELOPMENT_ROADMAP.md). Seluruh konteks yang dibutuhkan harus tersedia di workspace.

## Posisi

- Sprint terakhir COMPLETE: [Sprint 6](prompts/sprint-06.md), AI Handoff dan lima template.
- Sprint aktif: [Sprint 7](prompts/sprint-07.md), backup, restore, JSON, recovery dan migrasi catatan Notepad. Status IN PROGRESS sambil menunggu peninjauan batch aktual oleh operator.
- SDK 10.0.404 dipin di `global.json`. Gunakan SDK portabel di `.tools/dotnet` jika tersedia atau SDK global yang sama. [Perintah build dan regresi shell](README.md)

## Prosedur tiap sesi pengembangan

1. Baca file ini, lalu [roadmap](docs/DEVELOPMENT_ROADMAP.md). Cocokkan pointer dengan status resmi dan identifikasi sprint terakhir COMPLETE.
2. Pilih sprint pertama yang belum COMPLETE. Lanjutkan sprint IN PROGRESS atau selesaikan blocker jika berwenang. Baca prompt sprint sebelumnya dan sprint terpilih, termasuk bukti tes dan dokumen acuan masing-masing.
3. Audit implementasi dan `git status --short --branch`. Jika folder belum repo, catat hasil dan gunakan inspeksi file lokal. Jika sudah ada perubahan pengguna, pertahankan dan bedakan dari diff sprint.
4. Periksa acceptance dan tes sprint sebelumnya. Jalankan smoke/regresi relevan atau catat bila tidak bisa dijalankan dan dampaknya. Jika regression mencegah sprint berjalan, diagnosis dan perbaiki dalam scope yang dapat dipertanggungjawabkan.
5. Tandai sprint terpilih IN PROGRESS. Kerjakan hanya sprint itu sesuai objective, scope dan kriteria. Putuskan pilihan teknis berdasarkan dokumen, catat perubahan yang memengaruhi scope. Minta informasi bisnis yang benar-benar hilang atau izin yang diwajibkan.
6. Jalankan tes sprint dan regresi setelah perubahan. Audit hasil aktual serta perubahan dokumentasi. Simpan bukti run dan hasil pada bagian Bukti sprint. Jika ada cek wajib yang gagal/belum dilakukan, status tetap IN PROGRESS atau BLOCKED.
7. Perbarui dokumen yang terdampak, [CHANGELOG](CHANGELOG.md), status roadmap, dan bagian Posisi di file ini. Jika COMPLETE, tunjuk sprint berikutnya. Jika belum, tunjuk sprint yang sama dan kondisi lanjut. Akhiri sesi tanpa memulai sprint berikutnya.

Ringkasan akhir memuat sprint yang dikerjakan, fitur hasil, hasil pengujian, dokumen yang diubah, status proyek dan langkah berikutnya. Jangan mengklaim release selesai sampai seluruh roadmap COMPLETE, termasuk acceptance paket Windows offline dan verifikasi backup/restore. Setelah rilis benar-benar terverifikasi, gunakan kalimat persis yang disyaratkan pada [Sprint 8](prompts/sprint-08.md).

Setiap commit baru proyek sampai rilis mencantumkan `Co-authored-by: Amerta1090 <125855921+Amerta1090@users.noreply.github.com>`. Aktifkan hook repo melalui `git config --local core.hooksPath .githooks` pada clone baru, dan periksa trailer commit sebelum melaporkan atau melakukan push.

Batas produk dan aturan domain ada di [PRD](docs/PRD.md). Arsitektur, rancangan UI dan peta dokumen ada di [README](README.md).
