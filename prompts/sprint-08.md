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

Diisi saat pelaksanaan.
