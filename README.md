# IT Workboard

Rancangan aplikasi desktop Windows untuk satu operator IT. IT Workboard menyatukan pencatatan request, board empat status, laporan HRD dan handoff AI. Data disimpan lokal. Pengguna memilih apa yang disalin atau diekspor.

Untuk sesi Codex berikutnya, buka workspace ini dan tulis **Kerjakan prompt.md**. Titik awal ada di [prompt.md](prompt.md) dan status resmi ada di [roadmap](docs/DEVELOPMENT_ROADMAP.md).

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

## Build di Windows 11 x64

Gunakan SDK .NET **10.0.404** sesuai `global.json`. PowerShell berikut memakai SDK portabel apabila tersedia di `.tools/dotnet`. SDK global dengan versi yang sama juga didukung. [Unduhan resmi .NET 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

```powershell
$dotnet = if (Test-Path .tools/dotnet/dotnet.exe) {
    (Resolve-Path .tools/dotnet/dotnet.exe).Path
} else {
    'dotnet'
}
& $dotnet restore --locked-mode
& $dotnet build -c Release --no-restore
& $dotnet test -c Release --no-build
```

Uji shell dengan direktori data baru. Untuk membuka workspace utama, hilangkan opsi `--data-root` dan argumennya.

```powershell
$testRoot = [IO.Directory]::CreateTempSubdirectory('itworkboard-smoke-').FullName
$app = 'src/ITWorkboard.App/bin/Release/net10.0-windows/ITWorkboard.App.dll'
& $dotnet $app --data-root $testRoot
```

Shell membuka Board dan mendukung Ctrl+1, Ctrl+2, dan Ctrl+3 untuk Board, Laporan, dan AI Handoff. Di Pengaturan, pilih Sistem, Terang, atau Gelap. Buka ulang dengan `$testRoot` yang sama untuk memeriksa bahwa pilihan tema tersimpan. Untuk menguji lock, jalankan perintah yang sama pada terminal kedua saat jendela pertama terbuka. Jendela kedua akan menampilkan pesan “Workspace sudah terbuka”.

Database utama berada di `%LOCALAPPDATA%\ITWorkboard\data\workboard.db`. Backup pramigrasi tersimpan di `%LOCALAPPDATA%\ITWorkboard\backups\` saat database yang sudah ada membutuhkan migrasi. Folder data dan backup aktual ditampilkan di Pengaturan.
