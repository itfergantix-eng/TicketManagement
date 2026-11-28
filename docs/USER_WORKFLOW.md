# Journey dan workflow

Aktor utama adalah satu operator IT. Peminta tetap menyampaikan pekerjaan melalui WhatsApp, langsung, atau jalur yang sudah dipakai. HRD menerima laporan yang dikirim operator. AI menerima salinan yang sengaja dibagikan operator. Contoh di dokumen ini sintetis.

| Momen | Tujuan pengguna | Interaksi | Tanda berhasil |
| --- | --- | --- | --- |
| Tiba request printer saat sedang bekerja | Mengingat pekerjaan tanpa mengganggu fokus | Ctrl+N, tulis “Printer ruang HR macet”, Enter | Tiket TODO terlihat dengan ID dan waktu. Fokus kembali. |
| Mulai menindaklanjuti | Memahami siapa terdampak dan menentukan langkah | Buka detail, isi requester/departemen dan deskripsi jika tersedia, pindah ke IN PROGRESS | Catatan pekerjaan dapat ditemukan lagi lewat ID atau pencarian. |
| Menunggu vendor | Menyimpan posisi investigasi dan mengingat tindak lanjut | Tambah catatan, isi blocker, pindah ke DEFER. Gunakan filter DEFER ketika review. | Catatan, usia status, dan tanggal jatuh tempo jika ada tetap terlihat. |
| Perlu bantuan AI | Mengemas konteks beberapa tiket aktif | Pilih kandidat terfilter, template, preview, lalu salin atau ekspor | Langkah yang sudah dicoba dan hal yang sedang diblokir tercantum. |
| Menutup pekerjaan | Mencatat hasil untuk pemakaian ulang | Isi ringkasan masalah, tindakan dan resolusi saat tersedia. Pindah DONE. | Sistem menyimpan timestamp dan snapshot penyelesaian dalam satu commit. |
| Review dengan HRD | Mengirim rekap pekerjaan pada periode tertentu | Pilih minggu/bulan/rentang, filter, centang, lihat preview, lalu salin | Tanggal dan hasil terbaca tanpa memeriksa catatan teknis. |
| Masalah muncul kembali | Melanjutkan pekerjaan dengan konteks sebelumnya | Pindahkan tiket DONE ke salah satu status aktif | Tiket kembali ke board aktif dan histori penyelesaian sebelumnya tetap tersedia. |

```mermaid
flowchart TD
    A["Request masuk lewat jalur biasa"] --> B["Quick Add dan simpan sebagai TODO"]
    B --> C["Kerjakan dan tambah catatan"]
    C --> D{"Status pekerjaan"}
    D -->|Menunggu| E["DEFER dan catat blocker"]
    E -->|Tindak lanjut| C
    D -->|Selesai| F["DONE dan rekam snapshot penyelesaian"]
    F --> G["Laporan HRD berdasarkan periode"]
    F -->|Buka kembali| C
    B --> H["Pilih tiket aktif untuk AI"]
    C --> H
    E --> H
    H --> I["Preview lalu copy atau ekspor manual"]
    G --> J["Preview lalu copy atau ekspor manual"]
```

Saat pencarian kosong, tawarkan hapus filter atau Quick Add sesuai keadaan. Bila komit gagal, pertahankan isi edit dan beri tindakan coba lagi. Bila hasil copy tidak tersedia karena clipboard sedang dipakai, preview tetap terbuka dan tersedia ekspor file.
