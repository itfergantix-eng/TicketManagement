# Design system

IT Workboard menggunakan Premium Spatial Workspace. Layer kanvas, sidebar, toolbar, lajur, dan kartu memberi kedalaman yang berbeda. Jendela memakai chrome Windows dan layout diukur dalam DIP.

## Token semantik

| Peran | Gelap | Terang |
| --- | --- | --- |
| Kanvas | #111923 | #F1F4F7 |
| Sidebar | #151F2B | #E8EDF2 |
| Permukaan utama | #192531 | #FFFFFF |
| Permukaan terangkat | #223342 | #F8FAFC |
| Aksen | #35C9B0 | #087F73 |
| Teks utama | #F1F5F9 | #18232E |
| Teks sekunder | #A6B2C0 | #657586 |
| Teks redup | #778797 | #8795A3 |
| Garis pemisah | #344454 | #DCE3EA |

[Gelap](../src/ITWorkboard.App/Themes/Dark.xaml) dan [Terang](../src/ITWorkboard.App/Themes/Light.xaml) mendefinisikan warna, alpha, highlight, dan bayangan. Komponen mengakses brush dengan DynamicResource. Teks sekunder penting memakai ReadableSecondaryBrush, yang bernilai #536477 pada tema Terang. Status memakai slate, biru, amber, dan zamrud. Prioritas memakai slate, biru netral, amber, dan koral dengan pasangan warna teks dan latar. Label mendampingi setiap penanda warna.

Tema Gelap menjadi default. Pemilihan Terang, Gelap, atau Sistem tersimpan di pengaturan SQLite. Tema dibaca sebelum jendela pertama muncul. High contrast memakai warna sistem.

## Komponen

- Sidebar 248 DIP, bisa dilipat ke 72 DIP. Layar di bawah 900 DIP memakai navigasi atas. Pengaturan dan palet perintah berada di bagian bawah sidebar vertikal.
- Board memakai padding horizontal 24 DIP dan jarak antarlajur 16 DIP. Kartu memakai radius 13 DIP dan inset 15 × 14 DIP. Panel memakai radius 18 DIP, panel dialog radius 20 DIP.
- Segoe UI Variable dengan fallback Segoe UI untuk teks. Judul halaman 34 DIP, judul bagian 16 DIP, isi utama 14 DIP. Consolas menandai ID tiket, angka, dan pintasan. Segoe Fluent Icons dengan fallback Segoe MDL2 Assets untuk ikon.
- Kartu menampilkan judul hingga dua baris, ID, kategori, peminta, prioritas, dan jatuh tempo sesuai data yang tersedia. Tooltip dan detail menyediakan judul lengkap. Fokus keyboard, hover, dan pilihan mempunyai indikator masing-masing.
- Lajur membedakan keadaan kosong dan keadaan tanpa hasil filter. Workspace kosong memakai satu pesan di Board.
- Permukaan glass memakai alpha, gradasi ambient, stroke tipis, dan bayangan selektif. Kontrol WPF tetap menyediakan keyboard dan UI Automation.

## Motion

[WorkspaceMotion](../src/ITWorkboard.App/WorkspaceMotion.cs) menyimpan timing dan easing. Durasi press 120 ms, hover 160 ms, dropdown dan umpan balik drop 200 ms, modal 280 ms, sidebar 300 ms, dan navigasi pointer 320 ms. Fokus, filter, toast, jumlah tiket, dan loading memakai opacity atau render transform. Lebar sidebar dianimasikan saat pengguna melipat atau membukanya. Timer shimmer berhenti ketika tampilan startup disembunyikan. Preferensi animasi Windows dan high contrast mengontrol motion. Navigasi keyboard tetap langsung.
