# Panduan penggunaan IT Workboard

## Quick Add, detail, dan Sampah

1. Tekan **Ctrl+N** atau klik **Buat tiket**. Isi judul dan, jika perlu, tambahkan deskripsi serta konteks. Tekan **Enter** dari kolom judul atau klik **Simpan**. Tiket tersimpan sebagai TODO dan dipilih di Board. Deskripsi tampil di detail, dan konteks tampil sebagai **Fakta diketahui** di tab **Investigasi**.
2. Klik ganda kartu, pilih **Buka tiket**, atau tekan **Enter** pada kartu terpilih. Di detail, pilih **Edit tiket** untuk langsung menuju deskripsi. Judul dan field lain bisa diedit dari tab terkait. Tekan **Simpan perubahan** atau **Ctrl+S**. Isi jatuh tempo hanya jika diperlukan, dengan format `YYYY-MM-DD`.
3. Gunakan **Tambah catatan** untuk menyimpan catatan progres secara terpisah. Detail menampilkan catatan menurut waktu pencatatan.
4. Pilih **Pindah ke Sampah** dari detail untuk menghapus lunak. Buka **Pengaturan → Sampah**, pilih tiket, lalu klik **Pulihkan** untuk mengembalikannya ke Board.

Saat membuat tiket, gunakan **Tambah file** untuk memilih gambar, PDF, LOG, atau TXT. Batasnya lima file, 10 MiB per file, dan 25 MiB total. Gunakan **Lepas** untuk membatalkan pilihan sebelum menyimpan. Dari detail, buka tab **Lampiran** dan pilih **Buka**. Workboard membuka salinan file dengan aplikasi Windows dan menyimpan salinan awalnya di workspace.

Untuk tiket yang sudah tersimpan, pilih **Lampiran → Tambah file** di detail. File tersimpan setelah kamu mengonfirmasi pilihan di dialog Windows. Perubahan judul, deskripsi, atau konteks tetap disimpan melalui **Simpan perubahan**.

## Kanban, status, dan histori

- Seret kartu ke kolom TODO, IN PROGRESS, DEFER, atau DONE. Pratinjau kartu mengikuti kursor, dan status berubah setelah kartu dilepas di kolom tujuan. Tekan **Esc** untuk membatalkan. Dari keyboard, fokuskan kartu dan tekan **Shift+F10**, pilih status dengan tombol panah, lalu tekan **Enter**. Menu **Pindah status** juga tersedia di panel detail.
- Jika detail belum disimpan, tentukan apakah perubahan disimpan bersama status baru, dibuang, atau perpindahan dibatalkan. Draf catatan progres tetap tersedia sampai ditambahkan atau dibuang secara terpisah.
- Panel detail tampil sebagai overlay pada jendela sempit dan berdampingan dengan Kanban pada lebar mulai 1440 DIP. Tab **Histori** menampilkan perubahan status, perpindahan ke dan dari Sampah, serta catatan progres.
- Pindah ke DONE mencatat waktu dan data laporan saat itu. Buka kembali tiket dengan memindahkannya ke status lain. Histori penyelesaian sebelumnya tetap bisa dilihat.

## Pencarian dan filter Board

- Tekan **Ctrl+F** untuk fokus ke pencarian. Cari bagian dari ID, judul, deskripsi, peminta, kategori, atau catatan progres. Pencarian mengenali variasi kapitalisasi dan bentuk Unicode yang setara.
- Buka **Filter** untuk menyaring status, kategori atau proyek, departemen, prioritas, dan keterlambatan. Semua filter yang dipilih berlaku bersama. **Hapus filter** mengembalikan semua tiket yang tersedia sambil mempertahankan pengurutan.
- Klik **Aktif**, **Terlambat**, atau **DEFER** untuk mengganti penyaringan status dan keterlambatan. Kata kunci, kategori, departemen, serta prioritas tetap berlaku. Klik pintasan yang sama lagi untuk menonaktifkannya.
- Ringkasan menghitung seluruh tiket di luar Sampah. Jumlah pada kolom mengikuti hasil pencarian dan filter. Tiket jatuh tempo hari ini dan tiket DONE berada di luar hitungan terlambat.

## Laporan HRD

1. Buka **Laporan** lewat navigasi atau **Ctrl+2**. Pilih minggu, bulan, atau rentang kustom dengan tanggal `YYYY-MM-DD`. Minggu dimulai Senin dan rentang kustom menyertakan kedua tanggal.
2. Saring kategori atau proyek, departemen, atau prioritas. Centang tiket atau gunakan **Pilih semua hasil**. Penyelesaian yang berada di luar filter terlepas dari pilihan.
3. Pilih template dan tinjau hasil. Nyalakan **Sertakan peminta dan departemen** jika kedua field tersebut boleh dibagikan.
4. Pilih **Teks** dan klik **Salin teks** untuk clipboard. Pilih **Markdown** atau **CSV** dan klik **Ekspor file** untuk menyimpan format yang terlihat. Jika data berubah, pilih **Muat ulang** sebelum menyalin atau mengekspor.

Contoh mingguan sintetis

> Laporan IT Mingguan | 23–29 November 2026 | 1 pekerjaan
>
> 26 November — Printer ruang HR
>
> Masalah — Dokumen tidak keluar dari antrean.
>
> Tindakan — Antrean dibersihkan dan printer diuji.
>
> Hasil — Pencetakan kembali normal.

Judul template bulanan untuk contoh yang sama adalah **Laporan IT Bulanan | 1–30 November 2026 | 1 pekerjaan**. CSV memakai UTF-8 dengan BOM agar teks Unicode terbaca saat dibuka di spreadsheet.

## AI Handoff

1. Buka **AI Handoff** dengan **Ctrl+3**. Tekan **Ctrl+F** untuk mencari tiket atau gunakan filter status. Daftar memuat TODO, IN PROGRESS, dan DEFER.
2. Centang tiket satu per satu atau klik **Pilih semua hasil**. Pilihan yang keluar dari filter dilepas.
3. Pilih **General Task Review**, **Problem Analysis**, **Technical Investigation**, **AI Agent Prompt Preparation**, atau **Pending Task Review**. Cek deskripsi dan catatan di pratinjau. Jika peminta dan departemen boleh dibagikan, centang **Sertakan peminta dan departemen**. Periksa juga teks bebas sebelum membagikannya karena dapat memuat identitas.
4. Klik **Salin Markdown** untuk menempel sendiri di tujuan yang dipilih, atau **Ekspor Markdown** untuk memilih lokasi file `.md`. Pembuatan keluaran berjalan offline. Jika data tiket berubah, klik **Muat ulang** dan tinjau kembali hasilnya.

Contoh potongan konteks sintetis dari template **Problem Analysis**

````markdown
# Problem Analysis

## Konteks tiket

```text
Judul — Printer ruang uji
Status — IN PROGRESS
Peminta — Disembunyikan
Fakta diketahui — Lampu status menyala.
Kendala — Belum dicatat
Hasil yang diharapkan — Halaman uji tercetak.
```
````

## Backup, restore, dan recovery

- Buka **Pengaturan → Lokasi data** untuk melihat folder backup dan status terakhir. Aplikasi menyimpan hingga tujuh backup harian terverifikasi. Gunakan **Buat backup** untuk menyimpan salinan SQLite `.db` ke lokasi pilihan. Backup manual dan backup penjagaan sebelum migrasi, restore, atau impor berada di luar rotasi harian.
- Gunakan **Pulihkan backup** atau **Pulihkan dari JSON**, lalu periksa jumlah tiket, jumlah catatan, dan waktu salinan. Konfirmasi untuk mengganti isi workspace. Salinan data lama dibuat di folder backup sebelum penggantian.
- Jika database rusak dan workspace gagal dibuka, pilih **Pilih backup untuk pemulihan** pada layar startup. Setelah konfirmasi, data lama beserta file pendamping SQLite tersimpan dalam folder `quarantine-…` di root workspace. Jika proses terhenti, buka kembali aplikasi atau klik **Coba lagi**. Pertahankan folder karantina dan file `recovery.pending` selama pemulihan.
- **Ekspor JSON** memakai kontrak versi 1 untuk workspace tanpa lampiran dan versi 2 jika ada lampiran. Batas ekspor dan impor JSON adalah 50 MiB. Untuk workspace yang lebih besar, gunakan backup SQLite. Jika versi database belum didukung, gunakan versi IT Workboard yang sesuai.

## Migrasi catatan Notepad

1. Buka **Pengaturan → Impor catatan Notepad**, pilih file catatan seperti `todo.txt`, lalu tinjau calon tiket, blok yang perlu keputusan, dan bagian informasi. Daftar dimulai tanpa pilihan.
2. Klik blok untuk melihat teks asli. Ubah nomor awal dan akhir lalu klik **Tinjau rentang** jika satu tiket perlu mencakup beberapa blok atau hanya sebagian blok.
3. Isi judul dan status, lalu masukkan tanggal dalam format `YYYY-MM-DD` jika maknanya jelas. Tekan **Simpan pilihan** untuk tiap tiket. Rentang yang pernah diimpor ditandai jika teksnya masih sama, termasuk bila nomor baris berubah.
4. Klik **Impor pilihan** setelah memeriksa jumlah dan konfirmasikan. Aplikasi membuat backup pra-impor, lalu menambahkan tiket terpilih ke workspace dalam satu transaksi. File catatan tetap utuh.
5. Tiket DONE tanpa tanggal selesai tersedia di Board. Buka **Tinjau tanggal selesai** di Pengaturan untuk mencatat tanggal historis saat sudah diketahui. Penyelesaian tersebut masuk ke laporan periode yang sesuai setelah tanggal dicatat.
