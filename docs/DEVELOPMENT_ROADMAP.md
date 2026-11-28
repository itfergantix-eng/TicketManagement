# Roadmap pengembangan

Roadmap ini menyimpan status resmi. [prompt.md](../prompt.md) adalah satu-satunya pintu masuk pengembangan. Kerjakan satu sprint berurutan per sesi dan audit sebelum memperbarui status.

| Sprint | Hasil | Requirement | Status |
| --- | --- | --- | --- |
| [0](../prompts/sprint-00.md) | Riset, blueprint dan execution gate | Dasar P01–P08 | COMPLETE |
| [1](../prompts/sprint-01.md) | Setup, shell, tema dan fondasi SQLite | P06, P07 | COMPLETE |
| [2](../prompts/sprint-02.md) | Quick Add, daftar, CRUD, catatan dan Sampah | P01 | NOT STARTED |
| [3](../prompts/sprint-03.md) | Kanban, detail, drag/drop dan histori penyelesaian | P02 | NOT STARTED |
| [4](../prompts/sprint-04.md) | Pencarian, filter, sort dan ringkasan operasional | P03, P08 | NOT STARTED |
| [5](../prompts/sprint-05.md) | Kandidat periode, laporan HRD dan ekspor | P04 | NOT STARTED |
| [6](../prompts/sprint-06.md) | AI Handoff dan lima template | P05 | NOT STARTED |
| [7](../prompts/sprint-07.md) | Backup, restore, JSON, recovery dan migrasi catatan Notepad | P06 | NOT STARTED |
| [8](../prompts/sprint-08.md) | Polish, acceptance Windows, paket dan rilis | P01–P08 | NOT STARTED |

Status valid adalah NOT STARTED, IN PROGRESS, BLOCKED dan COMPLETE. COMPLETE hanya jika scope dan acceptance terpenuhi, tes relevan lulus, regresi kritis tidak ditemukan, bukti audit tersedia, dan dokumentasi serta changelog diperbarui. Untuk hasil selain COMPLETE, catat bukti, sisa pekerjaan dan langkah pemulihan dalam prompt sprint dan perbarui pointer di execution gate. Jika risiko teknis dari sprint sebelumnya mencegah sprint berjalan, perbaiki penyebabnya di dalam scope perubahan yang tercatat. Jangan membuka sprint yang sudah selesai tanpa alasan teknis yang dicatat.

Setiap sprint mengandalkan semua sprint sebelumnya. Prioritas fitur dan batas produk ada di [PRD](PRD.md), keputusan perubahan scope di [Decision Log](DECISION_LOG.md), dan penerimaan rilis di [Test Strategy](TEST_STRATEGY.md).
