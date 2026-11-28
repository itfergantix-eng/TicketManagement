# IT Workboard

Rancangan aplikasi desktop Windows untuk satu operator IT. IT Workboard menyatukan pencatatan request, board empat status, laporan HRD dan handoff AI. Data disimpan lokal. Pengguna memilih apa yang disalin atau diekspor.

Untuk sesi Codex berikutnya, buka workspace ini dan tulis **Kerjakan prompt.md**. Titik awal ada di [prompt.md](prompt.md) dan status resmi ada di [roadmap](docs/DEVELOPMENT_ROADMAP.md). Blueprint ini mendahului source dan executable.

| Dokumen | Fungsi |
| --- | --- |
| [Research](docs/RESEARCH.md) | Audit workspace dan tooling, riset pembanding, pemilihan stack |
| [PRD](docs/PRD.md) | Scope, field, aturan periode, isi laporan dan handoff |
| [Workflow](docs/USER_WORKFLOW.md) | Journey operator dan diagram alur |
| [Architecture](docs/TECHNICAL_ARCHITECTURE.md) | Modul, transaksi, penyimpanan lokal, recovery dan distribusi |
| [Database schema](docs/DATABASE_SCHEMA.md) | Skema, batas data dan invariant |
| [UI/UX](docs/UI_UX_SPECIFICATION.md) | Layout, interaksi, navigasi dan kondisi layar |
| [Design system](docs/DESIGN_SYSTEM.md) | Token, komponen, state, gerak dan aksesibilitas |
| [Test strategy](docs/TEST_STRATEGY.md) | Tes otomatis/manual, dataset dan release acceptance |
| [Decision log](docs/DECISION_LOG.md) | Alasan dan dampak keputusan proyek |
| [Changelog](CHANGELOG.md) | Jejak perubahan per sprint |

Rancangan stack memakai .NET 10 LTS, WPF dan SQLite. Path yang direncanakan untuk data adalah `%LOCALAPPDATA%\ITWorkboard\data\workboard.db` dan backup lokal di `%LOCALAPPDATA%\ITWorkboard\backups\`. Petunjuk build ditambahkan setelah Sprint 1 memverifikasi proyek.
