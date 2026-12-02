# Skema database

SQLite. Tanggal waktu disimpan sebagai integer Unix UTC milidetik. Due date berupa tanggal kalender `YYYY-MM-DD`. `PRAGMA user_version` adalah versi migrasi SQLite, sedangkan `formatVersion` menandai kontrak JSON. Gunakan tabel STRICT, parameter query dan transaksi eksplisit. Aktifkan foreign_keys pada setiap koneksi, WAL pada file lokal, synchronous FULL pada koneksi penulis, serta batas tunggu lock. Jangan menyalin file database aktif tanpa sidecar.

| Tabel | Field inti dan aturan | Indeks tambahan |
| --- | --- | --- |
| Tickets | id TEXT PK (`IT-` diikuti 12 digit heksadesimal uppercase acak, retry pada benturan), title, status, priority, requester, department, category, description, known_facts, blockers, expected_outcome, hrd_issue, hrd_action, resolution, created_at, updated_at, due_date opsional, deleted_at opsional. | status/deleted_at, due_date untuk data aktif |
| ProgressNotes | id TEXT PK UUID, ticket_id FK, body, created_at. Append melalui aksi tambah catatan. Tiket membawa semua catatan saat masuk Sampah. | ticket_id, created_at, id |
| TicketEvents | event_id INTEGER PK, ticket_id FK, kind CREATE/STATUS/TRASH/RESTORE, from_status, to_status, occurred_at. Urutan event_id adalah urutan komit untuk satu tiket, termasuk saat jam UTC sama. | ticket_id, event_id |
| CompletionSnapshots | event_id INTEGER PK/FK ke TicketEvents, title, requester, department, category, priority, hrd_issue, hrd_action, resolution. Tepat satu per event STATUS menuju DONE. | Gunakan indeks parsial DONE di TicketEvents pada occurred_at, event_id |
| Settings | key TEXT PK, value TEXT. Pada skema versi 1, key yang didukung adalah `theme` dengan nilai `System`, `Light`, atau `Dark`. Jika belum ada baris `theme`, aplikasi memakai tema Gelap. | PK |
| NotepadImports (v2) | ticket_id FK, batch_id, SHA-256 file dan blok, rentang baris, imported_at, completion_event FK opsional, completed_on opsional. | Hash blok dan event penyelesaian unik |

Field teks opsional direpresentasikan dengan string kosong, due date dan deleted_at menggunakan NULL. Nama kategori/proyek dan departemen bebas dengan autocomplete dari nilai yang sudah dipakai. Status, prioritas, panjang, pola ID, dan batas bidang divalidasi pada Core serta lewat constraint DB jika relevan. Semua field edit teks panjang dibatasi 16.000 karakter per field/note. Metadata pendek dibatasi 120 karakter. Gunakan penanganan pencarian dan perbandingan kategori yang konsisten dengan query filter. Pilihan awal pencarian substring Unicode case-insensitive di aplikasi pada proyeksi daftar, lalu pindah ke indeks hanya setelah profil data memerlukannya. Jangan interpolasi input ke SQL.

Sprint 2 memakai skema versi 1. Core menerima tanggal yang valid dalam format `YYYY-MM-DD`. Adapter SQLite menyimpan tanggal kosong sebagai NULL. Catatan diurutkan menurut waktu pencatatan, dengan ID sebagai pembanding bila timestamp sama. Ketiga event CREATE, TRASH, dan RESTORE commit bersama perubahan tiket yang terkait.

Sprint 4 memakai skema yang sama. Proyeksi Board mencari substring dengan normalisasi Unicode NFC dan perbandingan tanpa membedakan huruf besar dan kecil. Saat ada kata kunci, koneksi baca mengambil deskripsi dan isi catatan dari tiket di luar Sampah. ID, judul, peminta, kategori, dan facet dievaluasi dari proyeksi tiket yang sudah dimuat.

## Invariant

- Tambah tiket membuat Tickets dan event CREATE dengan status TODO dalam satu transaksi. Menambah catatan atau mengedit detail memperbarui updated_at. Event mengikuti status setelah commit.
- Drop/menu menuju status yang sama tidak menambah event. STATUS membutuhkan dua status valid dan berbeda serta sumber yang sesuai dengan status saat ini.
- Setiap perpindahan menuju DONE membuat snapshot dari field laporan dan metadata saat commit. Timestamp penyelesaian adalah occurred_at pada event DONE. UI dapat menampilkan waktu penyelesaian terakhir selama status DONE dan semua penyelesaian di histori. Membuka ulang tidak menghapus event/snapshot.
- Perubahan field yang disetujui saat perpindahan, perubahan status, event, dan snapshot DONE berada dalam satu transaksi. Perubahan field setelah DONE tidak menulis ulang snapshot.
- Waktu laporan dihitung dari batas tanggal lokal menjadi UTC dengan interval setengah terbuka `[awal, awal hari sesudah akhir)`. Gunakan resolusi jam ambigu ke instan pertama dan jam lokal yang tidak valid ke instan valid berikutnya. Tanggal jatuh tempo dianggap overdue sesudah tanggal tersebut dalam kalender lokal, hanya pada status aktif.
- Pilih penyelesaian terbaru di dalam rentang per tiket menurut occurred_at dan event_id, lalu filter metadata snapshot. Hubungkan ke Tickets melalui tiket yang belum dihapus dan tampilkan status sekarang pada daftar pilihan. Handoff memakai detail dan catatan terbaru.
- Query laporan memakai batas UTC untuk event DONE reguler. Untuk event impor Notepad, query memakai tanggal kalender historis `completed_on` dan melewati event yang tanggalnya masih kosong. Kandidat terbaru dalam rentang per tiket menjadi sumber pilihan, filter, dan isi laporan. Status terkini menentukan indikator dibuka kembali. Field laporan diambil dari snapshot.
- Hapus lunak mencatat TRASH dan deleted_at, lalu sembunyikan tiket dari semua kandidat dan board. Restore mengosongkan deleted_at dan mencatat RESTORE, dengan status yang sama. Tidak ada purge permanen di rilis awal.
- Validasi impor dan restore merekonstruksi urutan event per tiket, mencocokkan status akhir dan keadaan Sampah, memeriksa event DONE satu-ke-satu dengan snapshot, serta menolak relasi yang hilang atau nilai di luar skema.

Skema saat ini versi 2. Migrasi pertama membuat tabel dan indeks dasar. Migrasi kedua menambahkan referensi impor Notepad. Runner menyimpan backup pramigrasi terverifikasi sebelum menjalankan rangkaian migrasi untuk database yang sudah ada. Perubahan skema dan `user_version` commit bersama. Event impor menyimpan waktu audit, sedangkan tanggal penyelesaian historis berada di `NotepadImports`. Suite storage menyimulasikan upgrade dengan data di WAL serta kegagalan di tengah migrasi. [Arsitektur](TECHNICAL_ARCHITECTURE.md)

JSON versi 1 adalah objek dengan `formatVersion`, waktu ekspor ISO 8601 `savedAt`, dan larik baris untuk enam tabel di atas. Baris diserialisasi sebagai larik nilai berurutan, dengan string, integer dan null sesuai kolom ekspor. Pemulihan memvalidasi tipe, ukuran, keunikan, relasi dan histori pada database staging.
