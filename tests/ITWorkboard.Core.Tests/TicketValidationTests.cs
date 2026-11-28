using ITWorkboard.Core;
using Xunit;

namespace ITWorkboard.Core.Tests;

public sealed class TicketValidationTests
{
    [Fact]
    public void TrimsFieldsAndPreservesMultilineNotesInDetails()
    {
        var fields = TicketService.Validate(new TicketFields("  Printer HR  ", Requester: " Rani ",
            DueDate: " 2028-02-29 ", Description: " Cek antrean\nUji cetak "));

        Assert.Equal("Printer HR", fields.Title);
        Assert.Equal("Rani", fields.Requester);
        Assert.Equal("2028-02-29", fields.DueDate);
        Assert.Equal("Cek antrean\nUji cetak", fields.Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t ")]
    [InlineData("judul\nlanjutan")]
    [InlineData("tidak\0valid")]
    public void InvalidTitlesHaveFieldError(string title)
    {
        Assert.Equal(nameof(TicketFields.Title),
            Assert.Throws<TicketInputException>(() => TicketService.Validate(new(title))).Field);
    }

    [Theory]
    [InlineData("2026-02-29")]
    [InlineData("2026-04-31")]
    [InlineData("28/11/2026")]
    [InlineData("2026-2-01")]
    public void DueDateRequiresAnActualIsoDate(string value)
    {
        Assert.Equal(nameof(TicketFields.DueDate),
            Assert.Throws<TicketInputException>(() => TicketService.Validate(new("Printer", DueDate: value))).Field);
    }

    [Fact]
    public void ValidatesPriorityAndTextLimits()
    {
        var fields = new TicketFields(new string('A', 160), Category: new string('B', 120),
            Resolution: new string('C', 16_000));
        Assert.Equal(fields, TicketService.Validate(fields));
        Assert.Equal("Title", Assert.Throws<TicketInputException>(() => TicketService.Validate(fields with
            { Title = fields.Title + "A" })).Field);
        Assert.Equal("Category", Assert.Throws<TicketInputException>(() => TicketService.Validate(fields with
            { Category = fields.Category + "A" })).Field);
        Assert.Equal("Resolution", Assert.Throws<TicketInputException>(() => TicketService.Validate(fields with
            { Resolution = fields.Resolution + "A" })).Field);
        Assert.Equal("Priority", Assert.Throws<TicketInputException>(() => TicketService.Validate(fields with
            { Priority = (TicketPriority)99 })).Field);
    }
}
