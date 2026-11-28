# Sprint 3 — Kanban, detail dan status

## Objective

Menjadikan board empat status permukaan kerja utama dengan histori yang tetap utuh saat tiket dibuka kembali.

## Scope dan modul

App untuk layout board, detail adaptif, menu status dan drag/drop. Core/Storage untuk transisi dan CompletionSnapshots. Tambahkan tes unit/storage. Acuan [UI/UX](../docs/UI_UX_SPECIFICATION.md), [skema](../docs/DATABASE_SCHEMA.md), [workflow](../docs/USER_WORKFLOW.md).

## Langkah

1. Ganti daftar awal dengan board yang menjaga akses ke Quick Add, seluruh editor dan Sampah.
2. Buat action transisi tunggal untuk drag, menu kartu dan detail. Periksa draft kotor sebelum mutasi.
3. Commit status, event dan snapshot DONE bersama, lalu perbarui ViewModel.
4. Tampilkan histori dari event dan catatan. Pertahankan state saat drop batal atau gagal.

## Acceptance criteria

- Keempat status tampil dengan jumlah kolom. Drag lintas kolom dan menu keyboard menjalankan aturan yang sama.
- Drop ke asal, drop di luar dan Escape tidak membuat event. Kegagalan SQLite tidak memindah kartu.
- Transisi DONE merekam timestamp dan metadata laporan secara otomatis. Reopen menjaga snapshot. DONE berikutnya menghasilkan event baru.
- Detail, histori dan editor dapat diakses pada lebar minimum dan dengan keyboard. Draft kotor bisa disimpan, dibuang atau dibatalkan.

## Tes dan regresi

Uji seluruh pasangan transisi, no-op, fault sebelum commit, reopen dua kali dan edit detail setelah DONE. Jalankan drag manual dan jalur non-drag keyboard. Ulangi capture, edit, restart dan Sampah Sprint 2.

## Dokumentasi

Perbarui petunjuk board/histori, aturan skema bila berubah, changelog, roadmap dan gate.

## Bukti

28 November 2026 — **COMPLETE**, Windows 11 25H2 x64.

- Restore terkunci dan build Release lulus dengan SDK 10.0.404, tanpa warning atau error. Seluruh 57 tes lulus, termasuk 16 pasangan status, no-op, rollback event dan snapshot, data Sampah, serta dua siklus DONE dan buka kembali.
- Smoke test pada jendela WPF foreground memakai pointer Windows untuk memindahkan kartu antarkolom. Escape, drop di kolom asal, drop di luar board dan fault SQLite mempertahankan status serta histori. Shift+F10 membuka menu kartu. Menu kartu dan detail menjalankan layanan perubahan status yang sama.
- Panel detail terverifikasi pada 800 DIP sebagai overlay dan pada 1480 DIP sebagai panel berdampingan. Opsi simpan, buang dan batal untuk draf diuji. Snapshot hasil DONE mencakup field draf yang disetujui dan snapshot lama tetap utuh.
- Quick Add, edit detail, catatan progres, Sampah dan pemulihan diuji dengan data sintetis. Setelah restart proses, tiket kembali pada kolom DONE dengan jam selesai, histori, catatan dan dua snapshot. Suite Sprint 2 lulus sebagai baseline. Skema tetap versi 1.
- [README](../README.md) mendokumentasikan penggunaan Kanban dan histori. Execution gate menunjuk [Sprint 4](sprint-04.md).
