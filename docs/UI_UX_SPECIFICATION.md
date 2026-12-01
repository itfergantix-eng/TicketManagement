# Spesifikasi UI dan UX

Gunakan Bahasa Indonesia untuk navigasi, feedback, dan laporan HRD. Empat label status mengikuti brief. Nama template AI dalam bahasa Inggris dan isi instruksi dalam Bahasa Indonesia. Waktu tampil sesuai kalender lokal, dengan format tanggal yang mudah dibaca.

## Jendela dan hierarki

```text
IT Workboard                                              [–] [□] [×]
┌──────────────┬─────────────────────────────────────────────────────┐
│ Board        │ Board                        [Cari tiket…] [+ Baru] │
│ Laporan      │ [Aktif 10] [Terlambat 2] [DEFER 3] [Filter] [Urutkan]│
│ AI Handoff   ├───────────┬──────────────┬───────────┬──────────────┤
│              │ TODO    4 │ IN PROGRESS 3│ DEFER   3 │ DONE       8 │
│ Pengaturan   │ Kartu…    │ Kartu…       │ Kartu…    │ Kartu…       │
└──────────────┴───────────┴──────────────┴───────────┴──────────────┘
```

Satu judul per layar dan satu tindakan utama terlihat. Board adalah halaman awal. Navigasi tetap di kiri pada lebar ≥ 1200 DIP. Antara 900 dan 1199 DIP gunakan rail ikon dengan label bantuan. Lebar minimum jendela adalah 800 DIP, tinggi minimum 540 DIP. Pada 800–899 DIP gunakan navigasi ringkas dengan label, dan papan scroll horizontal dengan kolom minimum 220 DIP. Ringkasan dan filter membungkus. Tingkatkan area isi melalui detail panel overlay di ruang sempit dan detail docked 360–420 DIP bila tersedia ≥ 1440 DIP. Gunakan scrolling pada konten, pertahankan judul dan aksi utama. Saat perubahan DPI atau lebar, fokus dan pilihan tetap berlaku.

## Interaksi layar

| Layar | Isi dan perilaku |
| --- | --- |
| Board | Kartu memuat judul, ID, prioritas dan metadata yang terisi. Tampilkan jatuh tempo hanya bila ada. Kolom mencantumkan label status dan jumlah hasil. Tekan kartu untuk detail. Drag mengubah status, memakai ambang gerakan dan highlight target. Drop tidak valid atau batal meninggalkan data dan fokus semula. Menu status tersedia pada kartu dan detail. Cari dengan Ctrl+F di Board, gabungkan filter melalui panel Filter, dan gunakan menu Urutkan tiket. |
| Quick Add | Dialog fokus ke judul dengan Enter menyimpan satu tiket. Tombol “Simpan” setara. Escape menutup dialog jika draft kosong, dan meminta keputusan simpan/buang jika ada draft. Konfirmasi sukses menyebut ID dan menawarkan “Buka tiket”. Jika tiket tersembunyi oleh filter, tampilkan pesan tersebut. |
| Detail | Judul dan status di atas, metadata di area ringkas. Bagian “Ringkasan”, “Investigasi”, dan “Histori” mengikuti urutan kerja. Ringkasan memuat field HRD. Investigasi menampilkan fakta, blocker, hasil diharapkan dan catatan kronologis. Perubahan field disimpan lewat Simpan, sedangkan catatan baru punya aksi sendiri. Saat berpindah dari draft kotor atau mengubah status dengan draft kotor, tawarkan simpan/buang/batal agar snapshot mencerminkan pilihan pengguna. |
| Laporan | Pilih minggu/bulan/kustom, tampilkan tanggal konkret, pilih filter, lalu centang hasil. Setiap baris memuat judul, tanggal dan indikator “Dibuka kembali” bila relevan. Panel preview berisi pilihan template, toggle identitas, format dan aksi ekspor. |
| AI Handoff | Daftar kandidat aktif, filter status, pencarian Ctrl+F, dan pilihan per tiket atau semua hasil. Perubahan filter melepas tiket yang keluar dari hasil. Preview menunjukkan seluruh Markdown sesuai template dan pilihan identitas. Jika data tiket aktif berubah, tombol salin dan ekspor dinonaktifkan sampai pengguna memilih “Muat ulang”. |
| Pengaturan | Tema Sistem/Terang/Gelap, lokasi data, waktu dan hasil backup, mulai backup/restore, ekspor/impor JSON, dan Sampah. Sampah menampilkan objek, status sebelumnya, tanggal hapus dan aksi Pulihkan. |

Daftar bulk memakai checkbox dengan nama aksesibel, header pilih semua hasil terfilter, state campuran, dan indikator “N dipilih”. Filter yang berubah memangkas pilihan yang tidak lagi memenuhi syarat. Bila data berubah sesudah preview, tandai perlu refresh dan nonaktifkan copy/ekspor sampai payload diperbarui. Filter/sort tidak pernah mengubah status. Drag tidak mengubah urutan manual. Sort awal “Terbaru diperbarui”; opsi prioritas mengurutkan Urgent sampai Low lalu waktu pembaruan menurun dan ID; due date menempatkan tanggal terdekat di atas, tanpa tanggal di bawah, seri diselesaikan oleh waktu pembaruan menurun dan ID.

Ringkasan Board menampilkan total Aktif, Terlambat, dan DEFER dari seluruh tiket di luar Sampah. Pintasan mengganti filter status dan keterlambatan, dengan kata kunci dan filter lain tetap berlaku. Jumlah kartu per kolom mengikuti hasil filter. Jika hasil baru menyembunyikan pilihan kartu, Board mengosongkan pilihan sambil mempertahankan panel detail yang sudah dibuka.

Laporan mempertahankan pilihan berdasarkan ID event penyelesaian. Pembaruan data mengosongkan pratinjau dan menonaktifkan keluaran sampai pengguna memilih Muat ulang. Jika penyelesaian yang sama masih terlihat setelah pemuatan, pilihannya dipertahankan. Teks tersedia untuk clipboard, sedangkan Markdown dan CSV memakai dialog ekspor. Format CSV memiliki penanda UTF-8 BOM pada file.

## Keyboard dan aksesibilitas

| Shortcut | Aksi |
| --- | --- |
| Ctrl+N | Quick Add |
| Ctrl+F | Fokus pencarian pada layar yang mendukung |
| Ctrl+1 / Ctrl+2 / Ctrl+3 | Board / Laporan / AI Handoff |
| Ctrl+S | Simpan draft detail |
| Enter / Space | Aksi standar pada kontrol yang fokus atau buka detail ketika fokus pada judul kartu |
| Escape | Batalkan drag, tutup popover/dialog/detail sesuai lapisan, lalu kembalikan fokus |

Tab mengikuti urutan logis. Shift+Tab dapat mundur dan fokus dialog modal tidak keluar ke belakang. Shortcut aplikasi tidak menelan input standar multiline. Menu “Pindah status” bisa dijalankan via Tab, Enter dan tombol panah. Tombol ikon punya nama UIA dan tooltip. Status dibedakan melalui label, penanda dan warna. Feedback perubahan penting diumumkan melalui mekanisme UIA live region, tanpa memindah fokus. QA keyboard dan Narrator mengikuti [strategi tes](TEST_STRATEGY.md).

## Keadaan dan feedback

- Board kosong memberi satu aksi “Buat tiket”. Hasil filter kosong memberi “Hapus filter”. Laporan tanpa penyelesaian menampilkan periode yang sedang dipakai.
- Loading yang lama memakai indikator status dengan UI tetap responsif. Aksi berulang dinonaktifkan sampai komit selesai.
- Toast singkat memberi feedback simpan, copy atau ekspor. Kesalahan menampilkan pesan dekat sumber aksi, menyebut tindakan yang dapat dilakukan, dan mempertahankan teks serta pilihan.
- Penghapusan meminta konfirmasi dengan judul tiket dan menjelaskan bahwa tiket akan dipindah ke Sampah. Restore seluruh database menampilkan jumlah data dan meminta konfirmasi penggantian.
- Gunakan screenshot pengujian dengan data sintetis pada jendela sempit dan lebar, dua tema, dan skala Windows, lalu verifikasi aksi yang direpresentasikan screenshot dengan penggunaan nyata.
