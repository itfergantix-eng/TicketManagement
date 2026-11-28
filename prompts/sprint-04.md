# Sprint 4 — Search, filter, sort dan ringkasan

## Objective

Memudahkan operator menemukan tiket dan meninjau pekerjaan aktif tanpa dashboard terpisah.

## Scope dan modul

App untuk input pencarian, filter, sort, ringkasan dan state hasil kosong. Core/Storage untuk proyeksi query, aturan overdue dan opsi facet dari data. Tambahkan tes unit/storage. Acuan [PRD](../docs/PRD.md), [UI/UX](../docs/UI_UX_SPECIFICATION.md) dan [strategi tes](../docs/TEST_STRATEGY.md).

## Langkah

1. Implementasikan query ID, judul, deskripsi, requester, kategori/proyek dan catatan.
2. Gabungkan facet status, kategori/proyek, departemen, prioritas dan overdue. Pakai kalender lokal untuk due date.
3. Implementasikan sort deterministik serta pintasan Aktif/Terlambat/DEFER. Cantumkan jumlah penyaringan di board.
4. Jalankan query di luar thread UI, abaikan hasil stale dan sediakan reset filter.

## Acceptance criteria

- Ctrl+F memfokuskan search; query Unicode tidak sensitif kapital. Kombinasi facet beririsan dan tiket Sampah dikecualikan.
- Sort terbaru, prioritas dan due date stabil. Filter/sort tidak mengubah status atau event.
- Jatuh tempo hari ini belum terlambat. Selesai tidak dihitung overdue. Pintasan membuka pemilihan yang sesuai.
- Hasil baru tidak ditimpa query terlambat. Board kosong dan hasil filter kosong memiliki aksi berbeda.

## Tes dan regresi

Uji pencarian catatan dan karakter Unicode, semua facet, seri sort, nilai kosong, tanggal boundary, query race, dan perubahan jumlah setelah drag. Ulangi CRUD, drag, histori dan reopen.

## Dokumentasi

Perbarui daftar interaksi pencarian dan filter, changelog, roadmap serta gate.

## Bukti

28 November 2026 — **COMPLETE**, Windows 11 25H2 x64.

- Restore terkunci dan build Release lulus dengan SDK 10.0.404, tanpa warning atau error. Seluruh 74 tes lulus, terdiri dari 31 Core dan 43 Storage. Suite mencakup Unicode NFC, isi catatan dan deskripsi, filter beririsan, urutan deterministik saat seri, tanggal kosong, batas hari lokal, serta pengecualian Sampah.
- Smoke test WPF memverifikasi fokus Ctrl+F melalui binding, tiga pengurutan, semua facet, pintasan ringkasan, serta aksi berbeda untuk workspace kosong dan filter tanpa hasil. Proses pencarian, filter, dan pengurutan tidak menambah event. Quick Add memberi tahu ketika filter menyembunyikan tiket yang baru tersimpan.
- Uji konkurensi menahan query lama hingga hasil baru diterapkan, lalu mengizinkan query lama selesai meskipun sudah dibatalkan. Hasil terbaru tetap tampil. Uji pointer Windows memindahkan tiket terlambat dari DEFER ke DONE dan memverifikasi perubahan hitungan setelah commit.
- Regresi Windows untuk Quick Add, drag, pembatalan, gagal tulis, panel detail, histori DONE, buka kembali, Sampah, dan restart lulus pada build yang sama. Board dan pencarian tetap dapat digunakan pada jendela minimum 800×540 DIP. Skema tetap versi 1.
- Alur operator tercatat di [README](../README.md). Execution gate menunjuk [Sprint 5](sprint-05.md).
