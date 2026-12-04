using System.Globalization;
using System.Security.Cryptography;

namespace ITWorkboard.Core;

public sealed class TicketInputException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}

public sealed class TicketService(ITicketStore store, TimeProvider clock, Func<string>? generateId = null)
{
    public IReadOnlyList<TicketSummary> List(bool trashed) => store.ListTickets(trashed);

    public BoardResult QueryBoard(IReadOnlyList<TicketSummary> active, BoardCriteria criteria,
        CancellationToken cancellationToken)
    {
        var term = BoardQuery.SearchTerm(criteria.Search);
        var extra = term.Length == 0 ? null : store.FindBoardTextMatches(term, cancellationToken);
        return BoardQuery.Evaluate(active, criteria with { Search = term },
            DateOnly.FromDateTime(clock.GetLocalNow().DateTime), extra, cancellationToken);
    }

    public TicketDetail Open(string id, bool includeAttachments = false) => store.ReadTicket(id, includeAttachments)
        ?? throw new InvalidOperationException("Tiket sudah berada di Sampah atau tidak tersedia.");

    public byte[] OpenAttachment(string ticketId, string attachmentId) => store.ReadAttachment(ticketId, attachmentId)
        ?? throw new InvalidOperationException("Lampiran sudah tidak tersedia.");

    public TicketSummary Create(string title) => Create(title, "", "");

    public TicketSummary Create(string title, string description, string knownFacts,
        IReadOnlyList<NewTicketAttachment>? attachments = null)
    {
        var fields = Validate(new TicketFields(title, Description: description, KnownFacts: knownFacts));
        attachments ??= [];
        ValidateAttachments(attachments);
        var now = Now();
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var id = generateId?.Invoke() ?? "IT-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(6));
            var ticket = new TicketSummary(id, fields.Title, TicketStatuses.Todo, TicketPriority.Normal, now, now);
            if (store.TryInsertTicket(ticket, fields.Description, fields.KnownFacts, attachments))
            {
                return ticket;
            }
        }

        throw new InvalidOperationException("ID tiket belum dapat dibuat. Coba simpan lagi.");
    }

    public TicketAttachmentUpdate AddAttachments(string id, IReadOnlyList<NewTicketAttachment> attachments)
    {
        if (attachments.Count == 0)
            throw new TicketInputException(nameof(TicketDetail.Attachments), "Pilih file untuk ditambahkan.");
        ValidateAttachments(attachments);
        return store.AddAttachments(id, attachments, Now())
            ?? throw new InvalidOperationException("Tiket sudah berada di Sampah atau tidak tersedia.");
    }

    private static void ValidateAttachments(IReadOnlyList<NewTicketAttachment> attachments)
    {
        if (attachments.Count > TicketAttachmentLimits.FileCount ||
            attachments.Sum(attachment => (long)attachment.Content.Length) > TicketAttachmentLimits.TotalBytes)
            throw new TicketInputException(nameof(TicketDetail.Attachments), "Maksimal 5 lampiran dengan ukuran total 25 MiB.");
        foreach (var attachment in attachments)
        {
            if (attachment.FileName.Length > 255 || attachment.FileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                !TicketAttachmentLimits.SupportsExtension(Path.GetExtension(attachment.FileName).ToLowerInvariant()) ||
                attachment.Content.Length is 0 or > TicketAttachmentLimits.FileBytes)
                throw new TicketInputException(nameof(TicketDetail.Attachments),
                    "Pilih gambar, PDF, LOG, atau TXT dengan ukuran antara 1 byte dan 10 MiB per file.");
        }
    }

    public TicketSummary Save(string id, TicketFields fields) => store.UpdateTicket(id, Validate(fields), Now())
        ?? throw new InvalidOperationException("Tiket sudah berada di Sampah atau tidak tersedia.");

    public TicketSummary SetDueDate(string id, DateOnly? dueDate) => store.UpdateDueDate(id, dueDate, Now())
        ?? throw new InvalidOperationException("Tiket sudah berada di Sampah atau tidak tersedia.");

    public ProgressNote AddNote(string id, string body)
    {
        body = Clean(body, 16_000, nameof(ProgressNote.Body), "Catatan");
        if (body.Length == 0)
        {
            throw new TicketInputException(nameof(ProgressNote.Body), "Isi catatan sebelum menambahkan.");
        }

        var note = new ProgressNote(Guid.NewGuid().ToString("D"), body, Now());
        if (!store.AppendNote(id, note))
        {
            throw new InvalidOperationException("Tiket sudah berada di Sampah atau tidak tersedia.");
        }

        return note;
    }

    public TicketSummary MoveToTrash(string id) => ChangeTrash(id, true);

    public TicketSummary Restore(string id) => ChangeTrash(id, false);

    public TicketTransition ChangeStatus(string id, string targetStatus, TicketFields? draft = null)
    {
        if (!TicketStatuses.All.Contains(targetStatus))
        {
            throw new TicketInputException(nameof(TicketSummary.Status), "Pilih status tiket yang tersedia.");
        }

        return store.ChangeStatus(id, targetStatus, draft is null ? null : Validate(draft), Now())
            ?? throw new InvalidOperationException("Tiket sudah berada di Sampah atau tidak tersedia.");
    }

    private TicketSummary ChangeTrash(string id, bool trashed) => store.SetTrashed(id, trashed, Now())
        ?? throw new InvalidOperationException("Keadaan tiket sudah berubah. Buka kembali daftar tiket.");

    private DateTimeOffset Now() => DateTimeOffset.FromUnixTimeMilliseconds(clock.GetUtcNow().ToUnixTimeMilliseconds());

    internal static TicketFields Validate(TicketFields fields)
    {
        var date = fields.DueDate.Trim();
        if (date.Length > 0 && !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _))
        {
            throw new TicketInputException(nameof(fields.DueDate), "Gunakan tanggal yang valid dengan format YYYY-MM-DD.");
        }

        if (!Enum.IsDefined(fields.Priority))
        {
            throw new TicketInputException(nameof(fields.Priority), "Pilih prioritas yang tersedia.");
        }

        return fields with
        {
            Title = CleanTitle(fields.Title), DueDate = date,
            Requester = Clean(fields.Requester, 120, nameof(fields.Requester), "Peminta"),
            Department = Clean(fields.Department, 120, nameof(fields.Department), "Departemen"),
            Category = Clean(fields.Category, 120, nameof(fields.Category), "Kategori atau proyek"),
            Description = Clean(fields.Description, 16_000, nameof(fields.Description), "Deskripsi"),
            KnownFacts = Clean(fields.KnownFacts, 16_000, nameof(fields.KnownFacts), "Fakta diketahui"),
            Blockers = Clean(fields.Blockers, 16_000, nameof(fields.Blockers), "Kendala"),
            ExpectedOutcome = Clean(fields.ExpectedOutcome, 16_000, nameof(fields.ExpectedOutcome), "Hasil diharapkan"),
            HrdIssue = Clean(fields.HrdIssue, 16_000, nameof(fields.HrdIssue), "Ringkasan masalah"),
            HrdAction = Clean(fields.HrdAction, 16_000, nameof(fields.HrdAction), "Tindakan"),
            Resolution = Clean(fields.Resolution, 16_000, nameof(fields.Resolution), "Resolusi")
        };
    }

    private static string CleanTitle(string title)
    {
        title = Clean(title, 160, nameof(TicketFields.Title), "Judul");
        if (title.Length == 0 || title.Contains('\r') || title.Contains('\n'))
        {
            throw new TicketInputException(nameof(TicketFields.Title), "Isi judul tiket dalam satu baris.");
        }

        return title;
    }

    private static string Clean(string value, int maximum, string field, string label)
    {
        value = value.Trim();
        if (value.Length > maximum || value.Contains('\0'))
        {
            throw new TicketInputException(field, $"{label} maksimal {maximum:N0} karakter dan harus berupa teks valid.");
        }

        return value;
    }
}
