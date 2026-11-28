CREATE TABLE Tickets (
    id TEXT PRIMARY KEY CHECK (length(id) = 15 AND substr(id, 1, 3) = 'IT-'
        AND substr(id, 4) NOT GLOB '*[^0-9A-F]*'),
    title TEXT NOT NULL CHECK (length(trim(title)) BETWEEN 1 AND 160
        AND instr(title, char(10)) = 0 AND instr(title, char(13)) = 0),
    status TEXT NOT NULL DEFAULT 'TODO' CHECK (status IN ('TODO', 'IN PROGRESS', 'DEFER', 'DONE')),
    priority TEXT NOT NULL DEFAULT 'Normal' CHECK (priority IN ('Urgent', 'High', 'Normal', 'Low')),
    requester TEXT NOT NULL DEFAULT '' CHECK (length(requester) <= 120),
    department TEXT NOT NULL DEFAULT '' CHECK (length(department) <= 120),
    category TEXT NOT NULL DEFAULT '' CHECK (length(category) <= 120),
    description TEXT NOT NULL DEFAULT '' CHECK (length(description) <= 16000),
    known_facts TEXT NOT NULL DEFAULT '' CHECK (length(known_facts) <= 16000),
    blockers TEXT NOT NULL DEFAULT '' CHECK (length(blockers) <= 16000),
    expected_outcome TEXT NOT NULL DEFAULT '' CHECK (length(expected_outcome) <= 16000),
    hrd_issue TEXT NOT NULL DEFAULT '' CHECK (length(hrd_issue) <= 16000),
    hrd_action TEXT NOT NULL DEFAULT '' CHECK (length(hrd_action) <= 16000),
    resolution TEXT NOT NULL DEFAULT '' CHECK (length(resolution) <= 16000),
    created_at INTEGER NOT NULL,
    updated_at INTEGER NOT NULL,
    due_date TEXT CHECK (due_date IS NULL OR (
        due_date GLOB '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'
        AND date(due_date) IS due_date AND substr(due_date, 1, 4) <> '0000'
    )),
    deleted_at INTEGER
) STRICT;

CREATE INDEX IX_Tickets_Status_DeletedAt ON Tickets (status, deleted_at);
CREATE INDEX IX_Tickets_ActiveDueDate ON Tickets (due_date)
    WHERE deleted_at IS NULL AND status <> 'DONE' AND due_date IS NOT NULL;

CREATE TABLE ProgressNotes (
    id TEXT PRIMARY KEY CHECK (length(id) = 36),
    ticket_id TEXT NOT NULL REFERENCES Tickets(id),
    body TEXT NOT NULL CHECK (length(trim(body)) BETWEEN 1 AND 16000 AND length(body) <= 16000),
    created_at INTEGER NOT NULL
) STRICT;

CREATE INDEX IX_ProgressNotes_Ticket_CreatedAt ON ProgressNotes (ticket_id, created_at, id);

CREATE TABLE TicketEvents (
    event_id INTEGER PRIMARY KEY,
    ticket_id TEXT NOT NULL REFERENCES Tickets(id),
    kind TEXT NOT NULL CHECK (kind IN ('CREATE', 'STATUS', 'TRASH', 'RESTORE')),
    from_status TEXT CHECK (from_status IN ('TODO', 'IN PROGRESS', 'DEFER', 'DONE')),
    to_status TEXT NOT NULL CHECK (to_status IN ('TODO', 'IN PROGRESS', 'DEFER', 'DONE')),
    occurred_at INTEGER NOT NULL,
    CHECK (
        (kind = 'CREATE' AND from_status IS NULL AND to_status = 'TODO')
        OR (kind = 'STATUS' AND from_status IS NOT NULL AND from_status <> to_status)
        OR (kind IN ('TRASH', 'RESTORE') AND from_status IS NOT NULL AND from_status = to_status)
    )
) STRICT;

CREATE INDEX IX_TicketEvents_Ticket_Event ON TicketEvents (ticket_id, event_id);
CREATE INDEX IX_TicketEvents_Done_OccurredAt ON TicketEvents (occurred_at, event_id)
    WHERE kind = 'STATUS' AND to_status = 'DONE';

CREATE TABLE CompletionSnapshots (
    event_id INTEGER PRIMARY KEY REFERENCES TicketEvents(event_id),
    title TEXT NOT NULL CHECK (length(title) BETWEEN 1 AND 160),
    requester TEXT NOT NULL CHECK (length(requester) <= 120),
    department TEXT NOT NULL CHECK (length(department) <= 120),
    category TEXT NOT NULL CHECK (length(category) <= 120),
    priority TEXT NOT NULL CHECK (priority IN ('Urgent', 'High', 'Normal', 'Low')),
    hrd_issue TEXT NOT NULL CHECK (length(hrd_issue) <= 16000),
    hrd_action TEXT NOT NULL CHECK (length(hrd_action) <= 16000),
    resolution TEXT NOT NULL CHECK (length(resolution) <= 16000)
) STRICT;

CREATE TABLE Settings (
    key TEXT PRIMARY KEY CHECK (key = 'theme'),
    value TEXT NOT NULL CHECK (value IN ('System', 'Light', 'Dark'))
) STRICT;
