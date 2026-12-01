# Sprint 6 — AI Handoff

## Objective

Menghasilkan konteks siap dibagikan untuk beberapa tiket aktif dalam satu alur lokal.

## Scope dan modul

Core untuk formatter dan lima template, Storage untuk proyeksi tiket dan catatan, App untuk pemilihan/preview/copy/ekspor. Gunakan ulang komponen bulk dan adapter ekspor Sprint 5. Acuan [PRD](../docs/PRD.md) dan [UI/UX](../docs/UI_UX_SPECIFICATION.md).

## Langkah

1. Bentuk kandidat dari tiga status aktif, filter status dan pencarian.
2. Hubungkan checkbox, pilih semua terfilter, penyegaran payload dan kontrol privasi identitas.
3. Bangun lima template dengan payload dan urutan kanonik. Lindungi pembatas Markdown dari isi tiket.
4. Hubungkan copy dan ekspor Markdown, pastikan output berasal dari tampilan preview dan dibuat sepenuhnya offline.

## Acceptance criteria

- TODO, IN PROGRESS, DEFER tersedia. DONE/Sampah tidak ikut pilihan atau payload.
- Lima template sesuai PRD. Semua field relevan tercantum, catatan berurutan, nilai kosong diberi label, identitas hanya tampil setelah opt-in.
- Preview dan ekspor/copy konsisten untuk karakter khusus, beberapa tiket, dan perubahan filter. Stale preview memerlukan refresh.
- Handoff selesai dengan jaringan dinonaktifkan. Pengguna memilih tujuan paste atau file.

## Tes dan regresi

Golden output per template, pembatas Markdown, Unicode, urutan, privasi dan perubahan status saat preview. Uji kegagalan copy/file. Ulangi bulk reporting, clipboard dan format HRD Sprint 5.

## Dokumentasi

Tambahkan contoh sintetis handoff dan panduan manual di README, update changelog, roadmap dan gate.

## Bukti

Verifikasi 1 Desember 2026 pada Windows x64 dengan SDK .NET 10.0.404 dan fixture sintetis.

- Build Release lulus dengan 0 warning dan 0 error. Seluruh 97 tes otomatis lulus, terdiri dari 49 tes Core dan 48 tes Storage. Kasus baru mencakup golden output kelima template, urutan tiket dan catatan, pembatas Markdown, Unicode, privasi, dan proyeksi database yang tidak menulis histori.
- Smoke WPF membuka Handoff dengan tiga status aktif, menguji pilihan individual dan semua hasil, pemangkasan pilihan saat filter berubah, pencarian Unicode pada catatan, kontrol identitas, kelima template, dan tampilan pada jendela 800 × 540 DIP.
- Clipboard dan dialog Simpan Windows menghasilkan keluaran persis seperti pratinjau. Clipboard terkunci dan tujuan file terkunci menampilkan pesan kegagalan dengan pilihan tetap tersedia. Perubahan status tiket terpilih ke DONE di Board mengosongkan pratinjau dan menonaktifkan keluaran sampai pemuatan ulang.
- Smoke offline menjalankan WPF dalam AppContainer sementara tanpa kemampuan jaringan. Probe TCP ke listener lokal gagal di AppContainer dan lulus dari proses kontrol sebelum dan sesudah run. Pemilihan tiket, pencarian, kelima template, pratinjau, dan penulisan file Markdown UTF-8 yang sama persis lulus. Clipboard dan dialog Simpan diuji pada smoke desktop terpisah.
- Regresi WPF Sprint 5 lulus, termasuk pemilihan bulk, filter, clipboard, ekspor Markdown dan CSV melalui dialog Simpan, kegagalan tulis, pratinjau kedaluwarsa, dan layout minimum.
