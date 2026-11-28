# Riset produk dan teknis

Tanggal audit dan riset 28 November 2026. Tahap ini memakai brief pengguna, inspeksi lokal, katalog plugin, dan dokumentasi primer. Belum ada wawancara, studi waktu, instalasi, prototipe, atau benchmark. Rekomendasi performa bersifat hipotesis dan diuji sesuai [strategi tes](TEST_STRATEGY.md).

## Audit workspace

| Area | Hasil observasi |
| --- | --- |
| Workspace | E:\TicketManagement kosong saat audit, termasuk file tersembunyi. Git tersedia, dan pemeriksaan status menyatakan folder belum merupakan repo Git. |
| Windows | x64, build 26200, DisplayVersion 25H2, EditionID Professional. PowerShell 7.6.9. |
| CLI | Git 2.54.0.windows.1, rg tersedia, Node 24.22.3 berasal dari runtime Codex. npm, winget, dan MSBuild tidak ditemukan pada PATH sesi. |
| .NET | dotnet tidak ditemukan pada PATH maupun dua lokasi instalasi standar yang dicek. SDK .NET 10 perlu tersedia sebelum build Sprint 1 dapat diverifikasi. |
| Rust | rustup mengenali nama toolchain stable MSVC, tetapi pemanggilan default gagal dan pemanggilan eksplisit melaporkan manifest hilang. Kesiapan build Rust belum terpenuhi. |
| Akses | Akses tulis mencakup workspace. Jaringan dan instalasi di luar workspace dapat memerlukan persetujuan. Belum ada percobaan instalasi. |

## Analisis pengguna

| Aktivitas | Frekuensi perkiraan | Friksi dan risiko | Respons produk |
| --- | --- | --- | --- |
| Menangkap request WhatsApp atau lisan | Per request, sering saat interupsi | Konteks hilang ketika pindah ke aplikasi pencatatan atau harus mengisi formulir | Quick Add judul saja, simpan dan kembali ke pekerjaan |
| Menentukan pekerjaan berikutnya | Harian | Daftar teks menyembunyikan prioritas, overdue, dan pekerjaan yang lama ditunda | Empat kolom, pencarian, dan filter DEFER atau overdue |
| Investigasi dan tindak lanjut | Berulang per tiket | Rekonstruksi langkah, fakta, dan blocker menghabiskan waktu | Catatan bertanggal, metadata opsional, histori perubahan status |
| Menyusun laporan | Mingguan dan bulanan | Membaca ulang catatan, mengingat tanggal selesai, menulis ulang untuk HRD | Tanggal selesai otomatis, snapshot penyelesaian, preview dan bulk copy |
| Meminta bantuan AI | Saat buntu atau saat review backlog | Berulang menyalin konteks dan menjelaskan percobaan yang sudah dilakukan | Paket tiket aktif terpilih dengan lima template lokal |

Rekonstruksi investigasi dan laporan diperkirakan paling mahal secara kumulatif. Brief menunjukkan submission spreadsheet sudah gagal diadopsi. Pertahankan jalur komunikasi penyampai request. Hindari login, konfigurasi SLA, workflow approval, input metadata wajib, dan dashboard terpisah. HRD memerlukan masalah, tindakan, hasil dan tanggal dengan identitas yang relevan. AI memerlukan fakta, riwayat langkah, blocker dan hasil yang diharapkan. Prioritaskan capture, board, dan dua alur bulk yang berangkat dari data yang sama. Lihat [journey](USER_WORKFLOW.md) dan [PRD](PRD.md).

Validasi dengan pemilik pada tes penerimaan menggunakan contoh yang disamarkan. Ukur waktu dari interupsi ke capture, jumlah langkah memilih tiket untuk dua keluaran, kemudahan menemukan tiket yang lama ditunda, dan kecukupan contoh laporan dan handoff. Belum ada baseline Notepad terukur.

## Produk pembanding

| Produk | Praktik yang teramati | Penerapan pada IT Workboard |
| --- | --- | --- |
| Linear | Pembuatan lewat shortcut, ID, pencarian issue, pemilihan beberapa item, toolbar bulk dan activity. | Quick Add, buka detail dari hasil query, histori status, checkbox dan jumlah data yang siap disalin. [Issues](https://linear.app/docs/creating-issues), [Search](https://linear.app/docs/search) |
| Trello | Pindah kartu antardaftar, keyboard dan filter board, ekspor JSON/CSV. | Drag lintas kolom dengan alternatif menu status, filter yang terlihat, serta pemisahan laporan dari backup. [Move cards](https://support.atlassian.com/trello/docs/moving-cards-or-lists/), [Keyboard](https://support.atlassian.com/trello/docs/keyboard-shortcuts-in-trello/), [Export](https://support.atlassian.com/trello/docs/exporting-data-from-trello) |
| Todoist | Quick Add dan shortcut capture, pencarian, serta pengayaan opsional saat capture. | Fokus langsung ke judul, Ctrl+N dan Ctrl+F. Metadata boleh diisi kemudian. [Quick Add](https://www.todoist.com/help/todoist/features/use-task-quick-add-in-todoist-va4Lhpzz), [Shortcuts](https://www.todoist.com/help/todoist/features/use-keyboard-shortcuts-in-todoist-Wyovn2) |
| TickTick | Tampilan Kanban untuk mengelompokkan pekerjaan dalam kolom. | Status dan jumlah terlihat dari judul kolom. Pertahankan satu board sebagai permukaan kerja. [Kanban View](https://help.ticktick.com/articles/7055782353376903168) |
| Obsidian | Catatan Markdown sebagai file lokal yang bisa diakses langsung. | File Markdown untuk portabilitas keluaran. Transaksi relasional menangani histori tiket dan snapshot laporan. [Data storage](https://obsidian.md/help/data-storage) |
| Notion | Ekspor Markdown dan CSV. Akses offline pada desktop dapat disiapkan per halaman. | Format keluaran berbeda untuk dokumen dan spreadsheet. Seluruh board dan histori IT Workboard tersedia secara lokal sejak awal. [Export](https://www.notion.com/help/export-your-content), [Offline](https://www.notion.com/help/use-pages-offline) |
| Microsoft To Do | My Day menyempitkan fokus kerja dan pekerjaan tetap tersimpan setelah siklus harian. | Ringkasan kecil yang bisa membuka daftar active, overdue, atau DEFER. Hindari ritual reset atau pilih tugas harian tambahan. [My Day](https://support.microsoft.com/en-us/todo/my-day-and-suggestions) |

Laporan HRD dan handoff AI merupakan rancangan dari brief. Praktik pembanding yang dipakai adalah pemilihan terfilter dan ekspor, dengan format isi yang dibedakan menurut kebutuhan penerima.

## Alternatif stack Windows

| Opsi | Runtime, startup, memori | Biaya pengembangan dan pemeliharaan | Distribusi offline |
| --- | --- | --- | --- |
| Tauri 2 + Rust + UI web | Memakai WebView2, sehingga installer dapat lebih ringan jika runtime sudah tersedia. Startup dan memori aplikasi belum diukur. | Rust, MSVC dan frontend JS menambah dua toolchain dan batas IPC. UI web memberi akses ekosistem komponen. | MSI/NSIS dan opsi membawa installer WebView2 offline atau runtime tetap dengan tambahan ukuran. [Prerequisites](https://v2.tauri.app/start/prerequisites/), [Installer](https://v2.tauri.app/distribute/windows-installer/) |
| Electron + TypeScript | Chromium, Node, main dan renderer menambah payload dan berpotensi menambah memori idle. Runtime UI konsisten antar mesin. | DX web tinggi. Perlu menjaga main/preload/renderer, isolasi, dan patch Electron. | Electron Forge dapat merakit installer Squirrel.Windows dan artefak pembaruan. [Process model](https://www.electronjs.org/docs/latest/tutorial/process-model), [Security](https://www.electronjs.org/docs/latest/tutorial/security), [Forge](https://www.electronforge.io/config/makers/squirrel.windows) |
| .NET + WinUI 3 | UI Fluent berbasis Windows App SDK. Distribusi self-contained membawa runtime. Performa aktual belum diukur. | Interaksi Windows modern, dengan konfigurasi deployment dan runtime Windows App SDK tambahan. | MSIX atau unpackaged self-contained dengan persyaratan sesuai mode. [Deployment](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/deploy-overview), [Unpackaged](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/unpackage-winui-app) |
| .NET 10 LTS + WPF | Windows native desktop, satu proses aplikasi yang dirancang tanpa browser tertanam. Startup dan memori perlu pengukuran paket. | C#/XAML, binding dan UI Automation dengan kontrol bawaan. Styling Fluent dan UI kustom perlu QA visual serta aksesibilitas. | Publish folder win-x64 self-contained dalam ZIP, upgrade manual dengan data di LocalAppData. Runtime ikut paket dan patch dikirim lewat rilis baru. [WPF](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/), [Fluent theme](https://github.com/dotnet/wpf/blob/main/Documentation/docs/using-fluent.md), [Publishing](https://learn.microsoft.com/en-us/dotnet/core/deploying/), [.NET support](https://dotnet.microsoft.com/en-us/platform/support/policy) |

**Rekomendasi** C#/.NET 10 LTS dan WPF untuk produk Windows x64. Alasan utama adalah satu ekosistem desktop, kontrol Windows yang bisa diperiksa melalui UI Automation, dan distribusi offline sederhana. Pasangkan CommunityToolkit.Mvvm untuk MVVM, WPF Resources dan Fluent untuk token serta kontrol, WPF drag/drop dan animasi opacity ringan bawaan, Microsoft.Data.Sqlite untuk transaksi eksplisit, xUnit untuk tes unit dan database nyata, dan FlaUI UIA3 pada Windows untuk smoke test interaktif. Evaluasi aksesibilitas dengan Narrator dan alat inspeksi UIA. [MVVM Toolkit](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/), [Drag/drop](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/drag-and-drop-overview), [xUnit](https://xunit.net/docs/getting-started/v3/getting-started), [FlaUI](https://github.com/FlaUI/FlaUI), [Accessibility Insights](https://accessibilityinsights.io/docs/windows/overview/)

Untuk alternatif UI web, React menyediakan komposisi UI, Radix menyediakan primitif komponen dan dnd-kit menyediakan alur drag. Kombinasi itu masuk akal untuk Electron/Tauri, tetapi menambah toolchain dan perlu QA fokus serta drag di dalam WebView. Animasi CSS cukup untuk alternatif web, dan Playwright menyediakan dukungan Electron yang masih ditandai eksperimental. Untuk WPF, prioritaskan kontrol standar dan token XAML daripada membawa suite kontrol atau pustaka animasi sejak awal. [React](https://react.dev/), [Radix](https://www.radix-ui.com/primitives), [dnd-kit](https://dndkit.com/), [Playwright Electron](https://playwright.dev/docs/api/class-electron)

## Penyimpanan

| Pilihan | Evaluasi |
| --- | --- |
| SQLite | Relasi, indeks rentang dan transaksi atomik untuk tiket, catatan, histori, dan snapshot. API backup bisa membuat salinan konsisten. Pilihan utama. |
| JSON tunggal | Mudah dipindah dan dibaca. Perlu membangun ulang indeks, koordinasi penulis, dan atomic write untuk setiap perubahan. Gunakan sebagai format pertukaran. |
| Direktori Markdown | Mudah diakses dari editor. Konsistensi transaksi antarfile, pencarian lintas data, dan restore histori perlu mekanisme tambahan. Gunakan sebagai format keluaran. |

Gunakan Microsoft.Data.Sqlite langsung dengan migrasi SQL berurutan. EF Core menawarkan mapping dan migrasi, tetapi skema kecil ini cocok untuk query yang tampak langsung, terutama laporan per event dan validasi restore. Uji migrasi dan transaksi dengan file SQLite nyata. [SQLite WAL](https://www.sqlite.org/wal.html), [Backup API](https://www.sqlite.org/backup.html), [PRAGMA](https://www.sqlite.org/pragma.html), [Provider transactions](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/transactions), [Provider backup](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/backup)

## Skills, plugin, MCP, dan developer tooling

Verifikasi lokal dilakukan melalui registri sesi dan keberadaan file skill yang tercantum. Verifikasi katalog plugin memakai Plugin Management. Status ini khusus sesi audit.

| Prioritas | Tooling dan status | Penilaian |
| --- | --- | --- |
| Wajib untuk build dan verifikasi | .NET 10 SDK belum ditemukan. Git dan PowerShell tersedia. Dependensi NuGet belum dipasang. | Compile, review lokal, tes nyata, publish. Sprint 1 memverifikasi SDK dan restore dari NuGet resmi serta mencatat versi terkunci. |
| Wajib untuk QA rilis | xUnit dan FlaUI direkomendasikan, belum dipasang. Narrator dan inspeksi UIA perlu diverifikasi saat QA. | xUnit mencakup aturan domain dan SQLite nyata. FlaUI cocok untuk smoke test desktop, perlu sesi Windows interaktif. Narrator memvalidasi alur yang sulit diwakili assertion. |
| Digunakan pada blueprint | OpenAI Docs dan Plugin Management tersedia dan file skill terverifikasi. | Rujukan kemampuan Codex dan status katalog. Operasional aplikasi tetap lokal. [Skills](https://developers.openai.com/plugins/concepts/skills), [MCP](https://developers.openai.com/plugins/concepts/mcp-server) |
| Opsional untuk QA visual | Skill Computer Use terverifikasi lokal. Tool UI tersedia pada sesi ini. | Berguna untuk menjalankan app, memeriksa tampilan di Windows, dan melengkapi bukti manual. Jalankan UIA untuk tes berulang. |
| Opsional untuk desain | Figma dan Product Design terdaftar, keduanya belum terpasang. | Figma bernilai jika perlu file kolaboratif dan token bersama. Product Design berguna untuk eksplorasi alur dari prototipe atau screenshot. Spesifikasi XAML dan uji app desktop mencukupi tahap ini. [Katalog plugin](https://chatgpt.com/plugins), [Panduan desain Windows](https://learn.microsoft.com/en-us/windows/apps/design/) |
| Opsional untuk review | GitHub terdaftar dan belum terpasang. | Berguna jika repo remote dan PR kelak tersedia. Review diff, build, dan tes dapat berjalan lokal. |
| Di luar kebutuhan stack | Skill Playwright upstream ditemukan, tidak tercantum sebagai skill lokal pada sesi ini. OpenAI Developers terverifikasi lewat dokumentasi publik, instalasi tidak diverifikasi. | Playwright berorientasi web, sedangkan WPF perlu UIA. Plugin OpenAI Developers untuk integrasi API, sementara handoff memakai clipboard/file. Situs, konektor data, MCP eksternal, dan pustaka animasi khusus tidak diperlukan. [Playwright skill upstream](https://github.com/openai/skills/blob/main/skills/.curated/playwright/SKILL.md), [OpenAI Developers](https://developers.openai.com/learn/developers-codex-plugin) |

Tidak ada tooling yang dipasang pada Sprint 0. Sebelum instalasi yang membutuhkan izin, minta persetujuan sesuai mekanisme lingkungan. Bila SDK dibatasi, catat hasil investigasi dan pertahankan status Sprint 1 sampai build dan tes dapat dijalankan.
