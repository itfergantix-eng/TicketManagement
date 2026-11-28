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

Diisi saat pelaksanaan.
