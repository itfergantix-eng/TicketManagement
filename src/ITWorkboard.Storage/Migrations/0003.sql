CREATE TABLE TicketAttachments (
    id TEXT PRIMARY KEY CHECK (length(id) = 32),
    ticket_id TEXT NOT NULL REFERENCES Tickets(id),
    file_name TEXT NOT NULL CHECK (length(file_name) BETWEEN 1 AND 255
        AND instr(file_name, '/') = 0 AND instr(file_name, char(92)) = 0 AND instr(file_name, char(0)) = 0),
    extension TEXT NOT NULL CHECK (extension IN ('.png','.jpg','.jpeg','.webp','.bmp','.gif','.pdf','.log','.txt')
        AND lower(substr(file_name, -length(extension))) = extension),
    content BLOB NOT NULL CHECK (length(content) BETWEEN 1 AND 10485760)
) STRICT;

CREATE INDEX IX_TicketAttachments_Ticket ON TicketAttachments(ticket_id, id);
