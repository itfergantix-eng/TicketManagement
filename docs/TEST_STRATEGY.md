# Strategi verifikasi

Gunakan data sintetis dan root data temporer pada setiap tes. Tidak ada data pribadi atau dump produksi pada fixture. Catat perintah, versi SDK, fixture, hasil dan kendala dalam laporan sprint. Kegagalan acceptance criteria menjaga sprint sebagai IN PROGRESS atau BLOCKED.

## Lapisan dan regresi yang wajib dicakup

| Cakupan | Metode dan kasus |
| --- | --- |
| Aturan tiket | xUnit untuk judul kosong/panjang, trim, ID benturan paksa, prioritas default, validasi tanggal, no-op status, reopen, soft delete/restore, dan penerapan draft. |
| Persistensi | DB SQLite nyata untuk reopen proses, event dan snapshot satu transaksi, fault sebelum commit, schema upgrade fixture lama, schema terlalu baru, foreign key, lock instance dan percobaan ulang. |
| Filter dan sort | Kombinasi pencarian Unicode/case, filter irisan, due date hari ini versus kemarin, field kosong, filter Sampah, tie breaker, hasil stale, dan perubahan pilihan saat filter berubah. |
| HRD | Fixture UTC di batas Senin/bulan/tengah malam, custom satu hari, jam ambigu/tidak valid dari zona uji, multi-DONE pada periode sama, reopen lintas bulan, filter berdasarkan snapshot terakhir, identitas opt-in, field kosong, Markdown dan CSV quote/newline/formula, dan copy cocok dengan preview. |
| AI | Fixture untuk tiga status aktif, DONE/Sampah dikecualikan, kelima template, urutan catatan, field kosong, opt-in, teks dengan backtick dan Unicode, konsistensi preview-copy, dan kegagalan clipboard/file yang dapat diulang. |
| Recovery | Backup DB dengan transaksi WAL, rotasi tujuh salinan, kegagalan validasi/rename, backup pra-migrasi, corrupt dan versi asing, restore sehat, payload JSON duplikat/relasi salah/oversize, round-trip identitas dan waktu, serta injeksi fault pada setiap fase karantina. Bandingkan fingerprint data sebelum kegagalan. |
| Migrasi Notepad | Fixture sintetis UTF-8 dengan heading, bullet, daftar bernomor, paragraf, metadata ambigu, dan DONE tanpa tanggal. Uji preview tanpa perubahan DB, koreksi pilihan, impor append atomik, penolakan duplikasi impor, integritas sumber, filter laporan dan persistensi lewat backup serta JSON. |
| UI | Smoke FlaUI interaktif untuk capture, edit, status via keyboard, filter, laporan, AI, Sampah dan restore. Manual untuk drag/drop, dialog native, paste ke Notepad, Narrator, fokus dan kontras. |
| Distribusi | Windows 11 x64 bersih tanpa SDK dan Desktop Runtime global, jaringan dinonaktifkan, ekstrak ZIP dan jalankan, CRUD dan copy nyata, backup/restore, upgrade fixture, rollback salinan pramigrasi. Verifikasi hash dan dokumentasi. |

Saat build tersedia jalankan `dotnet restore --locked-mode`, `dotnet build -c Release --no-restore`, `dotnet test -c Release --no-build` untuk suite unit/storage. Suite UI berjalan melalui project khusus dengan flag lingkungan interaktif serta lokasi biner dan data temp eksplisit. Dokumentasikan perintah aktual pada [README](../README.md) saat project tersedia. Untuk uji aksesibilitas, jalankan jalur keyboard lengkap dan verifikasi pohon UIA serta nama kontrol. Audit jendela di 800×540 dan 1440×900 DIP, skala 100%, 150% dan high contrast. Verifikasi preferensi reduced motion.

## Acceptance rilis dan performa

Gunakan mesin referensi Windows 11 x64 dengan SSD dan catat CPU, RAM, build Windows, konfigurasi, setup cold/warm dan profile. Dataset 5.000 tiket, 25.000 catatan dan histori representatif. Pada build Release final, ukur lima startup cold sampai board siap dengan target median ≤ 2 detik, lalu lima pencarian dan perubahan filter dengan target median ≤ 300 ms sampai hasil terlihat. Ukur commit Quick Add ≤ 300 ms median dan working set idle ≤ 200 MiB setelah 30 detik. Target merupakan anggaran desain yang diverifikasi pada Sprint 8. Tinjau hasil dengan pemilik bila mesin representatif berbeda.

Gunakan lima contoh request satu kalimat untuk capture dan contoh laporan/handoff dengan tiga tiket yang dipilih dari daftar berisi minimal 15 kandidat. Catat waktu, kesalahan dan apakah penerima masih perlu meminta informasi yang sudah tersedia. Uji pembukaan app offline dari paket final. Release membutuhkan seluruh tes relevan lulus, manual QA terdokumentasi, recovery dan paket terverifikasi, ketiadaan regresi kritis serta hasil penerimaan operator. Gunakan status proyek di [roadmap](DEVELOPMENT_ROADMAP.md).
