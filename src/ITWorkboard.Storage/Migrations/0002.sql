CREATE TABLE NotepadImports (
    ticket_id TEXT PRIMARY KEY REFERENCES Tickets(id),
    batch_id TEXT NOT NULL CHECK (length(batch_id) = 32),
    source_hash TEXT NOT NULL CHECK (length(source_hash) = 64),
    entry_hash TEXT NOT NULL UNIQUE CHECK (length(entry_hash) = 64),
    first_line INTEGER NOT NULL CHECK (first_line > 0),
    last_line INTEGER NOT NULL CHECK (last_line >= first_line),
    imported_at INTEGER NOT NULL,
    completion_event INTEGER UNIQUE REFERENCES CompletionSnapshots(event_id),
    completed_on TEXT CHECK (completed_on IS NULL OR (
        completion_event IS NOT NULL AND length(completed_on) = 10 AND date(completed_on) IS completed_on
        AND substr(completed_on, 1, 4) <> '0000'
    ))
) STRICT;
