# IT Workboard MCP

Server lokal ini memberi klien MCP akses baca ke workspace IT Workboard melalui STDIO. Aplikasi Windows dapat tetap terbuka saat server berjalan. Pilih workspace dengan argumen `--data-root`, yaitu folder yang berisi `data/workboard.db`.

## Tool

| Tool | Fungsi |
| --- | --- |
| `search_tickets` | Daftar tiket atau cari ID, judul, dan kategori. Parameter opsionalnya `query`, `status`, `limit` (1–50), dan `offset`. Hasil berisi `nextOffset` untuk halaman berikutnya. |
| `get_ticket` | Baca metadata satu tiket dengan parameter `id`. Gunakan `includeContent: true` untuk cuplikan deskripsi, investigasi, resolusi, dan maksimal lima catatan terbaru. Field teks menandai apakah cuplikannya terpotong. |
| `list_ticket_attachments` | Daftar ID lampiran, nama file, tipe, dan ukuran untuk `ticketId`. Isi file tidak ikut dikirim. |
| `read_ticket_attachment` | Buka satu lampiran dengan `ticketId` dan `attachmentId` dari daftar. Gambar dikirim sebagai gambar MCP. PDF mengembalikan teks dari halaman `page` (default 1). LOG dan TXT mengembalikan cuplikan teks. |

Tool membaca tiket di luar Sampah, termasuk DONE. Peminta dan departemen dikecualikan dari keluaran. Judul, kategori, deskripsi, catatan, dan isi lampiran bisa memuat informasi internal. Klien AI yang membaca hasil dapat mengirimkannya ke layanan model sesuai pengaturannya. Gunakan workspace uji saat mencoba klien baru.

Pembacaan teks lampiran mengembalikan hingga 8.000 karakter UTF-16 per panggilan. Gunakan `nextOffset` sebagai `offset` untuk meneruskan. Untuk PDF, `totalPages` menunjukkan jumlah halaman. PDF hasil scan tanpa lapisan teks perlu dibuka di Workboard. Rendering gambar mengikuti dukungan klien MCP.

## Build

Dari root repo di Windows, gunakan SDK di `global.json`.

```powershell
dotnet restore ITWorkboard.slnx --locked-mode
dotnet build src/ITWorkboard.Mcp -c Release --no-restore
$dotnet = (Get-Command dotnet).Source
$server = (Resolve-Path 'src/ITWorkboard.Mcp/bin/Release/net10.0/ITWorkboard.Mcp.dll').Path
```

Untuk distribusi mandiri Windows x64, jalankan `dotnet publish src/ITWorkboard.Mcp -c Release -r win-x64 --self-contained -o artifacts/mcp/win-x64`. Di konfigurasi klien, ganti command dengan `ITWorkboard.Mcp.exe` dan sisakan argumen `--data-root` serta folder workspace.

## Codex

Untuk pembatasan ke satu repo, tambahkan konfigurasi berikut ke `.codex/config.toml` lokal pada project tepercaya. Gunakan lokasi absolut untuk ketiga path. Simpan konfigurasi yang berisi path pribadi di luar commit.

```toml
[mcp_servers.it_workboard]
command = 'C:\Program Files\dotnet\dotnet.exe'
args = ['C:\path\ITWorkboard.Mcp.dll', '--data-root', 'C:\path\workspace-uji']
default_tools_approval_mode = "prompt"
```

Untuk workspace utama, folder standarnya adalah `%LOCALAPPDATA%\ITWorkboard`. Buka sesi Codex baru setelah konfigurasi ditambahkan. Contoh permintaan untuk workspace uji adalah “Pakai `it_workboard` untuk menampilkan 5 tiket IN PROGRESS.”

Contoh penggunaan lampiran adalah “Tampilkan daftar lampiran tiket IT-000000000001” lalu “Buka file diagnostik.log dari tiket itu.” Konfigurasi di atas meminta persetujuan sebelum Codex menjalankan tool.

Jika sengaja menginginkan akses di semua project pengguna, alternatifnya adalah `codex mcp add it_workboard -- $dotnet $server --data-root $workspace` setelah mengisi `$workspace` dengan path absolut.

## Klien MCP lain

Daftarkan server jenis STDIO dengan command dan argumen yang sama. Contoh format umum untuk klien yang memakai `mcpServers`.

```json
{
  "mcpServers": {
    "it_workboard": {
      "command": "C:/Program Files/dotnet/dotnet.exe",
      "args": ["C:/path/ITWorkboard.Mcp.dll", "--data-root", "C:/path/workspace-uji"]
    }
  }
}
```
