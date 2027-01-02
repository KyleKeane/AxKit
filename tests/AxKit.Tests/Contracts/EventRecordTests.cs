using AxKit.Core.Contracts;

namespace AxKit.Tests.Contracts;

/// <summary>
/// What one event carries, what produced it, where it may go and which consent lets it leave its window. Each reading is
/// tried on planted rows as well.
/// </summary>
[Trait("Holds", "contracts")]
public sealed class EventRecordTests
{
    private static readonly PathStep[] ByHand = [PathStep.Hands];

    private static readonly EventMarks Plain = new(EventPrivacy.Plain, ProgramsMayRead: true, ReportKeeps.Words);

    [Fact]
    public void Every_field_step_consent_and_reader_has_one_row_and_none_is_confirmed()
    {
        Assert.Equal(Enum.GetValues<RecordField>(), EventRecordTable.Fields.Select(row => row.Id));
        Assert.Equal(Enum.GetValues<PathStep>(), EventRecordTable.Steps.Select(row => row.Id));
        Assert.Equal(Enum.GetValues<ConsentKind>(), EventRecordTable.Consents.Select(row => row.Id));
        Assert.Equal(Enum.GetValues<RecordReader>(), EventRecordTable.Readers.Select(row => row.Id));

        Assert.DoesNotContain(EventRecordTable.Fields, row => row.Confirmed);
        Assert.DoesNotContain(EventRecordTable.Steps, row => row.Confirmed);
        Assert.DoesNotContain(EventRecordTable.Consents, row => row.Confirmed);
        Assert.DoesNotContain(EventRecordTable.Readers, row => row.Confirmed);
    }

    [Fact]
    public void There_are_ten_steps_and_eight_consents()
    {
        // The maintainer, 2026-12-25. What is not sorted is no step, and counts as one of the consents.
        Assert.Equal(10, EventRecordTable.Steps.Count(row => row.Id != PathStep.Unsorted));
        Assert.Equal(8, EventRecordTable.Consents.Count);
    }

    [Fact]
    public void What_an_AI_wrote_or_asked_for_is_marked()
    {
        Assert.Equal([PathStep.ModelLocal, PathStep.ModelCloud, PathStep.Door], EventRecordTable.Steps.Where(row => row.AsAnAis).Select(row => row.Id));
        Assert.True(EventRecordTable.IsAnAis([PathStep.Hands, PathStep.Door], null));
        Assert.True(EventRecordTable.IsAnAis(ByHand, PathStep.ModelCloud));
        Assert.False(EventRecordTable.IsAnAis(ByHand, PathStep.Program));
        Assert.True(EventRecordTable.Of(RecordField.Ai).Outside);
    }

    [Fact]
    public void Nothing_private_has_a_place_in_a_view_for_a_program_outside()
    {
        Assert.Equal(
            [
                RecordField.NeverLeaves, RecordField.RecordedAs, RecordField.Lines, RecordField.ProtectedApp, RecordField.WithheldNow, RecordField.ReadableNow, RecordField.RecordsWords,
                RecordField.ProgramsMayRead, RecordField.ReportKeeps,
            ],
            EventRecordTable.Fields.Where(row => !row.Outside).Select(row => row.Id));
    }

    [Fact]
    public void A_protected_apps_event_reaches_axKits_own_handler_alone()
    {
        Assert.Equal([RecordReader.Handler], Reached(EventRecordTable.Readers, Plain with { Privacy = EventPrivacy.Protected }));
        Assert.Equal([RecordReader.Handler], Reached(EventRecordTable.Readers, Plain with { Privacy = EventPrivacy.Private }));
        Assert.Equal([RecordReader.Handler, RecordReader.ReadingProgram, RecordReader.Report], Reached(EventRecordTable.Readers, Plain));

        // A program the user names for events comes after release 6. Planted as built, it still gets nothing of a
        // protected app, and nothing whose path or consent nobody said.
        var route = EventRecordTable.Of(RecordReader.Route) with { InThisRelease = true };
        Assert.True(EventRecordTable.MayReach(route, Plain, ByHand, ConsentKind.Own));
        Assert.False(EventRecordTable.MayReach(route, Plain with { Privacy = EventPrivacy.Protected }, ByHand, ConsentKind.Own));
        Assert.False(EventRecordTable.MayReach(route, Plain, [PathStep.Unsorted], ConsentKind.Own));
        Assert.False(EventRecordTable.MayReach(route, Plain, ByHand, ConsentKind.Unsorted));
        Assert.False(EventRecordTable.MayReach(route, Plain, ByHand, ConsentKind.Password));
    }

    [Fact]
    public void A_program_hears_nothing_of_a_window_it_may_not_read()
    {
        var reader = EventRecordTable.Of(RecordReader.ReadingProgram);
        Assert.True(EventRecordTable.MayReach(reader, Plain, ByHand, ConsentKind.Own));
        Assert.False(EventRecordTable.MayReach(reader, Plain with { ProgramsMayRead = false }, ByHand, ConsentKind.Own));
        Assert.Equal([RecordReader.Handler, RecordReader.Report], Reached(EventRecordTable.Readers, Plain with { ProgramsMayRead = false }));
    }

    [Fact]
    public void A_report_keeps_the_shorter_words_where_there_are_some_and_nothing_private()
    {
        Assert.Equal(ReportKeeps.Words, EventRecordTable.KeptInAReport(EventPrivacy.Plain, recordsWords: true, hasRecordedAs: false));
        Assert.Equal(ReportKeeps.Recorded, EventRecordTable.KeptInAReport(EventPrivacy.Plain, recordsWords: true, hasRecordedAs: true));
        Assert.Equal(ReportKeeps.Nothing, EventRecordTable.KeptInAReport(EventPrivacy.Plain, recordsWords: false, hasRecordedAs: true));
        Assert.Equal(ReportKeeps.Nothing, EventRecordTable.KeptInAReport(EventPrivacy.Private, recordsWords: true, hasRecordedAs: true));
        Assert.Equal(ReportKeeps.Nothing, EventRecordTable.KeptInAReport(EventPrivacy.Protected, recordsWords: true, hasRecordedAs: true));

        var report = EventRecordTable.Of(RecordReader.Report);
        Assert.True(EventRecordTable.MayReach(report, Plain with { ReportKeeps = ReportKeeps.Recorded }, ByHand, ConsentKind.Own));
        Assert.False(EventRecordTable.MayReach(report, Plain with { ReportKeeps = ReportKeeps.Nothing }, ByHand, ConsentKind.Own));
    }

    [Fact]
    public void The_pages_have_a_line_for_every_row()
    {
        Assert.Equal(EventRecordTable.Fields.Count + 2, Lines(EventRecordTable.Page()));
        Assert.Equal(EventRecordTable.Steps.Count + 2, Lines(EventRecordTable.StepsPage()));
        Assert.Equal(EventRecordTable.Consents.Count + 2, Lines(EventRecordTable.ConsentsPage()));
        Assert.Equal(EventRecordTable.Readers.Count + 2, Lines(EventRecordTable.ReadersPage()));
    }

    private static List<RecordReader> Reached(IEnumerable<RecordReaderRow> readers, EventMarks marks) =>
        [.. readers.Where(reader => EventRecordTable.MayReach(reader, marks, ByHand, ConsentKind.Own)).Select(reader => reader.Id)];

    private static int Lines(string page) => page.Split('\n').Count(line => line.StartsWith("| ", StringComparison.Ordinal));
}
