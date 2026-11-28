# Product requirements

IT Workboard membantu satu operator IT menangkap request, menyimpan konteks investigasi, melaporkan pekerjaan selesai kepada HRD, dan menyerahkan konteks pekerjaan aktif ke AI. Target awal adalah Windows 11 x64, berupa aplikasi lokal tanpa akun, portal peminta, server, integrasi WhatsApp, telemetri aplikasi, atau transport AI otomatis. Pengembangan dan distribusi paket dapat memakai jaringan. Alur runtime utama harus berjalan tanpa jaringan.

## Prioritas dan kriteria produk

| ID | Prioritas | Kebutuhan | Kriteria |
| --- | --- | --- | --- |
| P01 | Inti | CRUD dan Quick Add | Judul saja cukup untuk membuat TODO. ID dan waktu dibuat saat simpan. Edit detail dan catatan. Hapus lunak dan pulihkan dari Sampah. |
| P02 | Inti | Board dan detail | TODO, IN PROGRESS, DEFER dan DONE. Pindah status dengan drag/drop dan menu. Catat tiap transisi, rekam DONE otomatis dan simpan histori saat dibuka ulang. |
| P03 | Inti | Temukan dan prioritaskan | Search ID, judul, deskripsi, requester, kategori/proyek, dan catatan. Filter status, prioritas, kategori/proyek, departemen, overdue. Sort terbaru, prioritas, atau jatuh tempo. |
| P04 | Inti | Laporan HRD | Minggu, bulan, dan tanggal kustom. Filter kategori/proyek, departemen, prioritas. Pilih per item atau semua hasil, preview, copy, export Markdown dan CSV. Template mingguan dan bulanan. |
| P05 | Inti | AI Handoff | Pilih TODO, IN PROGRESS, DEFER satu per satu atau sekaligus. Lima template, preview, copy, dan export Markdown. |
| P06 | Inti | Data lokal tahan gangguan dan bisa dimigrasikan | Commit otomatis per aksi, migrasi skema, cek integritas, backup otomatis dan manual, restore, JSON round-trip, proteksi penghapusan, dan impor catatan Notepad lewat preview. |
| P07 | Inti | Penggunaan desktop | Navigasi keyboard, alternatif drag, layout adaptif, tema Sistem/Terang/Gelap, umpan balik untuk keadaan loading/error/success dan data kosong. |
| P08 | Pendukung | Ringkasan operasional | Jumlah active, overdue jika ada due date, dan DEFER sebagai pintasan ke filter. Jumlah per status di board, jumlah selesai untuk periode di Laporan. Histori terbaru per tiket tersedia di detail. |

Dashboard tersendiri, grafik workload, feed aktivitas global, lampiran berkas, dan notifikasi proaktif ditunda. Catatan teks dapat memuat referensi file lokal sebagai teks. Lampiran menambah persoalan backup dan pengungkapan data serta belum terbukti penting untuk capture atau laporan. Tinjau ulang setelah uji penggunaan.

Untuk beralih dari Notepad, operator dapat memilih file `todo.txt`, meninjau calon tiket dan bagian yang ambigu, lalu mengimpor baris terpilih. Pekerjaan selesai tanpa tanggal yang dapat dipastikan tetap terlihat pada board DONE dan histori. Laporan periode menyertakan penyelesaian tersebut setelah tanggal historis dikonfirmasi. [Migrasi di Sprint 7](../prompts/sprint-07.md)

## Aturan tiket

Judul satu baris 1–160 karakter setelah trim. Default status TODO dan prioritas Normal. Prioritas Urgent, High, Normal, Low. Requester, departemen, kategori/proyek, deskripsi, due date, fakta diketahui, blocker, dan hasil yang diharapkan opsional. Catatan investigasi adalah entri bertanggal. Ringkasan masalah untuk HRD, tindakan, dan resolusi adalah field terpisah. Status DONE dapat dicapai dengan field laporan yang belum terisi, dengan indikator kelengkapan di detail dan preview. Pembaruan draft disimpan saat pengguna menyimpan. Perpindahan status, Quick Add, penghapusan, dan pemulihan commit langsung.

## Laporan HRD

Periode memakai kalender lokal Windows saat membuat laporan. Minggu mulai Senin dan bulan mengikuti bulan kalender. Sediakan preset Minggu ini, Minggu lalu, Bulan ini, dan Bulan lalu. Buka Laporan dengan Minggu ini sebagai preset awal. Rentang kustom menyertakan kedua tanggal yang dipilih. Template mingguan dan bulanan memberi judul sesuai audiens, sementara periode kustom dapat memakai salah satunya dengan label “Periode”. Jumlah tiket selalu dihitung dari pilihan efektif.

Unit pelaporan adalah penyelesaian yang terjadi pada periode. Ambil DONE terakhir **di dalam periode** per tiket di luar Sampah, lalu terapkan filter terhadap metadata snapshot tersebut. Tiket yang sekarang dibuka ulang tetap muncul untuk pekerjaan yang memang selesai pada periode itu, disertai indikator “Dibuka kembali” di daftar. Tiket dalam Sampah dikecualikan. Penyelesaian baru pada bulan berikutnya muncul pada laporan bulan berikutnya. Isi DONE berasal dari snapshot, sehingga perubahan detail sesudahnya tidak menulis ulang histori. Nilai kosong ditandai “Belum dicatat” untuk masalah, tindakan, atau hasil. Requester/departemen opsional dengan toggle penyertaan identitas yang mati secara default.

Preview HRD menampilkan tiga format dari pilihan yang sama. Format teks siap disalin, sementara Markdown dan CSV tersedia sebagai ekspor. Tombol copy atau ekspor mengikuti format yang sedang ditampilkan. Isi mencakup judul laporan, rentang, jumlah, serta per tiket tanggal selesai, nama pekerjaan, masalah, tindakan dan hasil. Catatan investigasi dan deskripsi teknis internal tidak diikutkan. CSV satu baris per tiket dengan kolom ID, tanggal selesai, judul, masalah, tindakan, hasil dan kolom identitas hanya jika dipilih. Gunakan UTF-8 BOM, quoting CSV yang benar dan netralisasi awalan formula pada nilai teks pengguna. Urutkan tanggal selesai menurun, lalu ID. Copy menggunakan teks siap WhatsApp atau dokumen. Keluaran dibuat dari snapshot preview yang dipilih.

Contoh output teks dari satu tiket sintetis:

> Laporan IT Mingguan | 23–29 November 2026 | 1 pekerjaan
>
> 26 November — Printer ruang HR
>
> Masalah — Dokumen tidak keluar dari antrean.
>
> Tindakan — Antrean dibersihkan dan printer diuji.
>
> Hasil — Pencetakan kembali normal.

Template bulanan memakai judul “Laporan IT Bulanan” dan rentang bulan, serta mempertahankan urutan per tiket yang sama.

## AI Handoff

Kandidat adalah tiket belum dihapus dalam TODO, IN PROGRESS, DEFER. Keluaran Markdown memuat ID, judul, status, prioritas, requester, departemen, kategori/proyek, deskripsi, fakta, catatan investigasi kronologis, blocker, dan hasil yang diharapkan. Field kosong bertanda “Belum dicatat”. Requester tetap tampil sebagai field tetapi nilai requester/departemen disembunyikan secara default. Toggle identitas mengubah preview sebelum berbagi. Urutkan prioritas, waktu pembuatan, lalu ID. Semua template memakai bagian data yang sama, dengan arahan singkat berbeda:

| Template | Permintaan pada AI |
| --- | --- |
| General Task Review | Ringkas objek kerja, urutkan prioritas, dan beri langkah berikutnya serta batas ketidakpastian. |
| Problem Analysis | Bedakan fakta dan dugaan,susun hipotesis, serta cara aman memvalidasi masing-masing. |
| Technical Investigation | Susun investigasi defensif, pemeriksaan yang aman dan dapat dikembalikan, serta bukti yang diperlukan. |
| AI Agent Prompt Preparation | Siapkan prompt per tiket yang berisi tujuan, konteks, batasan, tindakan yang diizinkan, dan kriteria selesai. |
| Pending Task Review | Kelompokkan pekerjaan menurut blocker, ketergantungan, dan keputusan berikutnya. |

Blok data tiket diberi pembatas yang aman untuk Markdown dan ditandai sebagai konteks. Template meminta pembaca memperlakukan isi tiket sebagai data dan menyatakan hal yang belum diketahui. Tidak ada API, konektor AI, atau pengiriman otomatis. File dan clipboard mengikuti preview yang disetujui pengguna.

## Ukuran keberhasilan

Uji lima kali capture satu judul, dengan target median ≤ 10 detik. Uji penyusunan laporan atau handoff sederhana dalam ≤ 60 detik dari daftar yang sudah berisi data dengan tugas representatif. Mintakan pemilik menilai apakah contoh laporan dapat diteruskan dan handoff cukup untuk melanjutkan analisis. Metode dan batas kualitas teknis ada di [Test Strategy](TEST_STRATEGY.md).
