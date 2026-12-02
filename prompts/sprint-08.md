# Sprint 8 — Polish, penerimaan dan rilis Windows

## Objective

Menghasilkan paket offline Windows x64 yang dapat dipakai dan dipulihkan secara nyata.

## Scope dan modul

App untuk polish, aksesibilitas dan interaksi. Tests UI Windows dan suite regresi. Tools PowerShell untuk publish/hash dan artefak rilis. Acuan [strategi tes](../docs/TEST_STRATEGY.md), [design system](../docs/DESIGN_SYSTEM.md), [arsitektur](../docs/TECHNICAL_ARCHITECTURE.md).

## Langkah

1. Tinjau pengalaman seluruh layar, tema, DPI, high contrast, reduced motion, fokus dan Narrator. Perbaiki regresi kritis.
2. Jalankan suite unit/storage dan smoke FlaUI pada desktop interaktif. Catat pengukuran performa dan uji use case operator dengan fixture.
3. Publish Release win-x64 self-contained dan buat ZIP serta checksum. Uji pada Windows bersih offline, lalu uji upgrade, restore dan rollback.
4. Dokumentasikan pemasangan, pemindahan versi, lokasi data/backup, status penandatanganan, dan temuan penerimaan.

## Acceptance criteria

- Semua sprint sebelumnya COMPLETE, tes relevan lulus, jalur keyboard/drag/copy/recovery diuji, tanpa regresi kritis.
- Seluruh anggaran performa dan uji penerimaan [strategi tes](../docs/TEST_STRATEGY.md) diverifikasi. Catat perangkat, jumlah percobaan dan hasil.
- ZIP self-contained, SHA-256 dan catatan rilis dapat dipakai. Profil Windows bersih dapat menjalankan paket offline, melakukan capture, reporting/handoff, backup, restore dan upgrade.
- Data existing aman pada upgrade dan rollback menggunakan salinan yang tepat. Laporkan hasil recovery dan status signing.
- Pengguna dapat mengulangi instalasi, pembaruan dan pemulihan dengan petunjuk workspace.

## Tes dan regresi

Jalankan seluruh matriks di [strategi tes](../docs/TEST_STRATEGY.md), termasuk pengujian offline, restore dan pengukuran dengan dataset referensi. Cek paket hasil ekstraksi yang akan didistribusikan, bukan hanya build developer.

## Dokumentasi

Perbarui README dan petunjuk rilis/recovery, bukti penerimaan, changelog, roadmap dan execution gate. Pakai kalimat berikut persis pada final hanya setelah seluruh kriteria rilis lulus:

**PROJECT TELAH SELESAI.**

## Bukti

Kandidat lokal `0.1.0-rc.3` diuji pada 2 Desember 2026. Mesin uji memakai Windows 11 Pro x64 build 26200, AMD Ryzen 5 3400G, RAM 13,96 GiB, SSD NVMe, SDK .NET 10.0.404 dan runtime bundel 10.0.15. Fixture berisi 5.000 tiket, 25.000 catatan, dan snapshot penyelesaian sintetis. Root uji dibuat terpisah dari workspace operator.

- ZIP self-contained berhasil dibuat dan diekstrak. SHA-256 hasil verifikasi `8e1d55843b1907d79f3455ae7f008ede1ba63a84619316b440ad7adda13dced5`. Authenticode executable `NotSigned`. Paket dan checksum berada di `artifacts/release`.
- Paket hasil ekstraksi membuka workspace baru di AppContainer tanpa kemampuan jaringan, membuat database dan backup harian, lalu menutup dengan bersih. Trace menunjukkan runtime dimuat dari folder paket. Uji ini memakai host pengembangan dalam isolasi AppContainer.
- Paket yang sama membuka fixture SQLite v1 di AppContainer, memigrasikannya ke v2 dan mempertahankan tiket, catatan, Sampah, histori, snapshot DONE serta tema. Salinan pramigrasi berhasil dibuka kembali dengan aplikasi v1 yang dibangun dari commit Sprint 6 pada root rollback terpisah.
- UIA3 memverifikasi Quick Add lewat keyboard dan dialog, pencarian catatan, filter Aktif lewat keyboard, lalu pratinjau laporan dan handoff dari masing-masing tiga kandidat. Durasi otomatis dari navigasi sampai pratinjau siap adalah 472 ms untuk laporan dan 571 ms untuk handoff.
- Restore dependensi terkunci dan build Release lulus tanpa warning atau error. Semua 111 tes otomatis lulus (53 Core, 58 Storage). Smoke WPF pada build pengembangan lulus untuk tema dan restart, CRUD dan Sampah, jalur drag dan menu status, filter, clipboard, Laporan HRD, AI Handoff, backup, dan konfirmasi restore. Harness CRUD lama sempat menunjuk daftar dan dialog yang sudah diganti Kanban. Rerun dengan selector Kanban lulus, termasuk catatan dan field setelah restart.
- Audit token tema terang dan gelap mendapat rasio minimum 6,14:1 pada pasangan teks yang diperiksa dan 4,18:1 pada outline atau fokus terhadap permukaan. Pemeriksaan ini memakai warna token, sedangkan pemeriksaan visual sistem masih termasuk penerimaan manual.

| Pengukuran RC3 | Percobaan | Hasil | Target |
| --- | --- | --- | --- |
| Startup cold process sampai jumlah tiket Board tampil | 2.688, 1.640, 1.556, 1.603, 1.314 ms | median 1.603 ms | ≤ 2.000 ms |
| Pencarian istilah dalam catatan sampai satu hasil tampil | 280, 267, 264, 308, 270 ms | median 270 ms | ≤ 300 ms |
| Filter Aktif sampai jumlah hasil tampil | 131, 121, 120, 106, 117 ms | median 120 ms | ≤ 300 ms |
| Commit Quick Add sampai jumlah tiket bertambah | 144, 154, 145, 143, 153 ms | median 145 ms | ≤ 300 ms |
| Capture satu judul dari membuka dialog sampai tiket tampil | 422, 603, 592, 597, 630 ms | median 597 ms | ≤ 10.000 ms |
| Working set idle setelah 30 detik | 1 | 159,4 MiB | ≤ 200 MiB |

Setiap startup memakai proses baru dengan fixture yang sama. Cache file OS tidak dikosongkan. Perbandingan awal RC1 menggunakan mesin dan ukuran fixture yang sama dengan median startup 2.705 ms. Pengisian Board secara batch mengurangi pembaruan tampilan saat membuka workspace.

Sprint 8 masih IN PROGRESS. Penerimaan end-to-end di Windows 11 bersih dan offline masih perlu dijalankan pada mesin atau VM terpisah. Host saat ini tidak menyediakan Windows Sandbox atau alat Hyper-V. Audit manual 150% DPI, high contrast, reduced motion, Narrator, paste ke Notepad, dan penilaian operator atas hasil laporan/handoff belum selesai. [Panduan instalasi, pemulihan, dan rollback](../docs/WINDOWS_RELEASE.md)
