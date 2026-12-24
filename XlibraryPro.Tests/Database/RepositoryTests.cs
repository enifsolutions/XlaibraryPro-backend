using Dapper;
using FluentAssertions;
using XlibraryPro.Application.Features.Members.DTOs;
using XlibraryPro.Domain.Entities;
using XlibraryPro.Domain.Models.BookCopies;
using XlibraryPro.Domain.Models.Members;
using XlibraryPro.Domain.Models.Settings;
using XlibraryPro.Infrastructure.Persistence.Repositories;
using XlibraryPro.Infrastructure.Persistence.Repositories.MasterData;

namespace XlibraryPro.Tests.Database;

/// <summary>Checks that the C# repositories match the routine signatures and result columns.</summary>
[Collection(DatabaseCollection.Name)]
public class RepositoryTests(TestDatabase database)
{
    [Fact]
    public async Task SimpleMasterData_AddsAndReadsBack()
    {
        var tag = TestDatabase.Unique("repo");

        var languages = new LanguageRepository(database);
        (await languages.ActionAsync(0, tag, "ADD")).Should().Be(1);
        var language = (await languages.GetAllAsync()).Single(x => x.Language == tag);
        (await languages.ActionAsync(language.LanguageId, tag + "u", "UPDATE")).Should().Be(1);
        (await languages.GetByIdAsync(language.LanguageId))!.Language.Should().Be(tag + "u");

        var bookTypes = new BookTypeRepository(database);
        (await bookTypes.ActionAsync(0, tag, "ADD")).Should().Be(1);
        (await bookTypes.GetAllAsync()).Should().Contain(x => x.BookType == tag);

        var bookStatuses = new BookStatusRepository(database);
        (await bookStatuses.ActionAsync(0, tag, "ADD")).Should().Be(1);
        (await bookStatuses.GetAllAsync()).Should().Contain(x => x.BookStatus == tag);

        var shelfTypes = new ShelfTypeRepository(database);
        (await shelfTypes.ActionAsync(0, tag, "ADD")).Should().Be(1);
        (await shelfTypes.GetAllAsync()).Should().Contain(x => x.ShelfType == tag);

        var publishers = new PublisherRepository(database);
        (await publishers.ActionAsync(0, tag, "ADD")).Should().Be(1);
        (await publishers.GetAllAsync()).Should().Contain(x => x.PublisherName == tag);

        var genres = new GenreRepository(database);
        (await genres.ActionAsync(0, tag, "ADD")).Should().Be(1);
        (await genres.GetAllAsync()).Should().Contain(x => x.GenreFormName == tag);

        var loanStatuses = new LoanStatusRepository(database);
        (await loanStatuses.ActionAsync(0, tag, "ADD")).Should().Be(1);
        (await loanStatuses.GetAllAsync()).Should().Contain(x => x.LoanStatus == tag);

        var memberStatuses = new MemberStatusRepository(database);
        (await memberStatuses.ActionAsync(0, tag, "ADD")).Should().Be(1);
        var memberStatus = (await memberStatuses.GetAllAsync()).Single(x => x.Status == tag);
        (await memberStatuses.GetByIdAsync(memberStatus.MemberStatusId)).Should().NotBeNull();

        var dewey = new DeweyClassRepository(database);
        (await dewey.ActionAsync(0, tag, "Caption", "ADD")).Should().Be(1);
        (await dewey.GetAllAsync()).Should().Contain(x => x.DeweyNumber == tag);

        var colours = new ColourCodeRepository(database);
        (await colours.ActionAsync(0, tag, 3, "ADD")).Should().Be(1);
        (await colours.GetAllAsync()).Should().Contain(x => x.Colour == tag && x.RotationalOrder == 3);
    }

    [Fact]
    public async Task Author_KeepsBirthAndDeathDates()
    {
        var tag = TestDatabase.Unique("author");
        var authors = new AuthorRepository(database);
        var born = new DateOnly(1903, 6, 25);
        var died = new DateOnly(1950, 1, 21);

        (await authors.ActionAsync(0, tag, null, "Orwell", born, null, null, "ADD")).Should().Be(1);
        var added = (await authors.GetAllAsync()).Single(a => a.FirstName == tag);
        added.BirthDate.Should().Be(born);
        added.DeathDate.Should().BeNull();

        (await authors.ActionAsync(added.AuthorId, tag, "E", "Orwell", born, died, "note", "UPDATE")).Should().Be(1);
        var updated = await authors.GetByIdAsync(added.AuthorId);
        updated!.DeathDate.Should().Be(died);
        updated.MiddleName.Should().Be("E");
    }

    [Fact]
    public async Task StudentBatch_AddsAndUpdates()
    {
        var tag = TestDatabase.Unique("batch");
        var colours = new ColourCodeRepository(database);
        await colours.ActionAsync(0, tag, 1, "ADD");
        var colourId = (await colours.GetAllAsync()).Single(c => c.Colour == tag).ColourCodeId;
        var batches = new StudentBatchRepository(database);

        (await batches.ActionAsync(0, tag, 2025, colourId, 4, "ADD")).Should().Be(1);
        var added = (await batches.GetAllAsync()).Single(b => b.BatchName == tag);
        added.SchoolYear.Should().Be(2025);

        (await batches.ActionAsync(added.StudentBatchId, tag, 2026, colourId, 6, "UPDATE")).Should().Be(1);
        var updated = await batches.GetByIdAsync(added.StudentBatchId);
        updated!.SchoolYear.Should().Be(2026);
        updated.MaxBooksAllowed.Should().Be(6);
    }

    [Fact]
    public async Task BookAndCopy_FullCycle()
    {
        var seed = await SeedAsync();
        var books = new BookRepository(database);
        var copies = new BookCopyRepository(database);
        var isbn = seed.Tag[..15];

        var newBook = new Book(0, seed.Tag + "-b", seed.LanguageId, seed.BookTypeId, seed.DeweyId, seed.PublisherId, isbn: seed.Tag[..14]);
        var newId = await books.AddAsync(newBook);
        (await books.GetByIdAsync(newId))!.Title.Should().Be(seed.Tag + "-b");

        await books.UpdateAsync(new Book(newId, seed.Tag + "-c", seed.LanguageId, seed.BookTypeId, seed.DeweyId, seed.PublisherId));
        (await books.GetByIdAsync(newId))!.Title.Should().Be(seed.Tag + "-c");

        await books.SyncAuthorsAsync(newId, [seed.AuthorId]);
        await books.SyncGenresAsync(newId, [seed.GenreId]);
        (await books.GetAuthorsAsync(newId)).Should().ContainSingle(a => a.AuthorId == seed.AuthorId);
        (await books.GetGenresAsync(newId)).Should().ContainSingle();

        (await books.GetAllAsync()).Should().Contain(b => b.Id == seed.BookId);
        (await books.SearchAsync(seed.Tag)).Should().Contain(b => b.Id == seed.BookId);
        (await books.GetByAuthorAsync(seed.AuthorId)).Should().Contain(b => b.Id == seed.BookId);
        (await books.GetByGenreAsync(seed.GenreId)).Should().Contain(b => b.Id == seed.BookId);
        (await books.GetByPublisherAsync(seed.PublisherId)).Should().Contain(b => b.Id == seed.BookId);
        (await books.GetByDeweyClassAsync(seed.DeweyId)).Should().Contain(b => b.Id == seed.BookId);
        (await books.GetByIsbnAsync(isbn))!.Id.Should().Be(seed.BookId);
        (await books.IsbnExistsAsync(isbn)).Should().BeTrue();
        (await books.IsbnExistsAsync(isbn, seed.BookId)).Should().BeFalse();

        var barcode = seed.Barcode + "-r";
        var acquired = new DateOnly(2024, 5, 6);
        var write = new BookCopyWriteModel(0, seed.BookId, barcode, seed.BookStatusId, seed.ShelfTypeId, "C3",
            acquired, 725.50m, "Good", "Gift");
        var added = await copies.ActionAsync(write, "ADD");
        added.VOut.Should().Be(1);
        added.BookCopiesId.Should().BeGreaterThan(0);

        var copy = (await copies.GetByIdAsync(added.BookCopiesId))!;
        copy.Barcode.Should().Be(barcode);
        copy.BookTitle.Should().Be(seed.Tag);
        copy.BookStatus.Should().Be("Available");
        copy.ShelfType.Should().Be(seed.Tag);
        copy.AcquisitionDate.Should().Be(acquired);
        copy.PurchasePrice.Should().Be(725.50m);
        copy.Condition.Should().Be("Good");
        copy.Notes.Should().Be("Gift");
        copy.HasOpenLoan.Should().BeFalse();
        (await copies.GetByBarcodeAsync(barcode))!.BookCopiesId.Should().Be(added.BookCopiesId);
        (await copies.GetByBookIdAsync(seed.BookId)).Should().Contain(c => c.BookCopiesId == added.BookCopiesId);
        (await copies.GetAllAsync()).Should().Contain(c => c.BookCopiesId == added.BookCopiesId);

        // The read functions count the copies; the entity must carry those counts.
        var counted = (await books.GetByIdAsync(seed.BookId))!;
        counted.TotalCopies.Should().Be(2);
        counted.AvailableCopies.Should().Be(2);
        (await books.GetAllAsync()).Single(b => b.Id == seed.BookId).TotalCopies.Should().Be(2);

        // Empty optional values are stored as such.
        var bare = new BookCopyWriteModel(added.BookCopiesId, seed.BookId, barcode, seed.BookStatusId, Condition: "Fair");
        (await copies.ActionAsync(bare, "UPDATE")).VOut.Should().Be(1);
        var updated = (await copies.GetByIdAsync(added.BookCopiesId))!;
        updated.Condition.Should().Be("Fair");
        updated.ShelfTypeId.Should().BeNull();
        updated.AcquisitionDate.Should().BeNull();
        updated.PurchasePrice.Should().BeNull();

        (await copies.ActionAsync(new BookCopyWriteModel(added.BookCopiesId), "DELETE")).VOut.Should().Be(1);
        (await copies.GetByIdAsync(added.BookCopiesId)).Should().BeNull();
        (await copies.GetByBarcodeAsync(barcode))!.IsActive.Should().BeFalse("a withdrawn copy keeps its barcode");

        await books.DeleteAsync(newId);
        (await books.ExistsAsync(newId)).Should().BeFalse();
        await using var connection = await database.OpenAsync();
        (await connection.ExecuteScalarAsync<bool>("SELECT is_active FROM tblbook WHERE book_id = @newId", new { newId }))
            .Should().BeFalse("delete must keep the row");
    }

    [Fact]
    public async Task BooksAddedAtTheSameTime_EachGetTheirOwnId()
    {
        var seed = await SeedAsync();
        var books = new BookRepository(database);

        var added = await Task.WhenAll(Enumerable.Range(0, 12).Select(async i =>
        {
            var title = $"{seed.Tag}-p{i}";
            var book = new Book(0, title, seed.LanguageId, seed.BookTypeId, seed.DeweyId, seed.PublisherId);
            return (title, id: await books.AddAsync(book));
        }));

        foreach (var (title, id) in added)
            (await books.GetByIdAsync(id))!.Title.Should().Be(title);
    }

    [Fact]
    public async Task Member_AddsReadsSearchesAndChangesStatus()
    {
        var seed = await SeedAsync();
        var members = new MemberRepository(database);
        var write = new MemberWriteModel(seed.Tag + "-m", "Kumara", "Silva", new DateOnly(2011, 2, 3), "Male",
            "add@example.test", "12 Fort Road, Galle", "0710000001", "0110000002", seed.MemberStatusId,
            seed.BatchId, new DateOnly(2025, 3, 4), 750.50m, "Added note");

        var added = await members.ActionAsync(0, write, "ADD");
        added.VOut.Should().Be(1);
        added.EntranceId.Should().BeGreaterThan(0);

        var read = (await members.GetByIdAsync(added.EntranceId))!;
        AssertStored(read, write);
        read.MaxBooksAllowed.Should().Be(4);
        read.SchoolYear.Should().Be(2025);
        read.FaceVectorStored.Should().BeFalse();

        (await members.GetAllAsync()).Should().Contain(m => m.EntranceId == added.EntranceId);
        (await members.SearchAsync(seed.Tag + "-m silva")).Should().ContainSingle(m => m.EntranceId == added.EntranceId);

        await using var connection = await database.OpenAsync();
        var otherStatus = await connection.ExecuteScalarAsync<long>(
            "SELECT member_status_id FROM tblmember_status WHERE member_status_id <> @current LIMIT 1",
            new { current = seed.MemberStatusId });
        var batches = new StudentBatchRepository(database);
        (await batches.ActionAsync(0, seed.Tag + "-2", 2027, seed.ColourCodeId, 7, "ADD")).Should().Be(1);
        var otherBatch = (await batches.GetAllAsync()).Single(b => b.BatchName == seed.Tag + "-2").StudentBatchId;

        var changed = new MemberWriteModel(seed.Tag + "-u", "Bandara", "Fernando", new DateOnly(2010, 6, 7), "Female",
            "update@example.test", "34 Lake Road, Kandy", "0720000003", "0810000004", otherStatus,
            otherBatch, new DateOnly(2026, 4, 5), 900.25m, "Updated note");
        (await members.ActionAsync(added.EntranceId, changed, "UPDATE")).VOut.Should().Be(1);

        var updated = (await members.GetByIdAsync(added.EntranceId))!;
        AssertStored(updated, changed);
        updated.MaxBooksAllowed.Should().Be(7);
        updated.SchoolYear.Should().Be(2027);

        var cleared = changed with { StudentBatchId = null, DateOfBirth = null, MembershipFee = null, MembershipDate = null };
        (await members.ActionAsync(added.EntranceId, cleared, "UPDATE")).VOut.Should().Be(1);
        var emptied = (await members.GetByIdAsync(added.EntranceId))!;
        AssertStored(emptied, cleared);
        emptied.MaxBooksAllowed.Should().BeNull();

        (await members.ActionAsync(-1, write, "UPDATE")).VOut.Should().Be(99);
        (await members.GetByIdAsync(-1)).Should().BeNull();
    }

    [Fact]
    public async Task EveryMasterDataEntity_ReadsOneAndUpdates()
    {
        var tag = TestDatabase.Unique("edit");
        var next = tag + "u";

        var languages = new LanguageRepository(database);
        await languages.ActionAsync(0, tag, "ADD");
        var languageId = (await languages.GetAllAsync()).Single(x => x.Language == tag).LanguageId;
        (await languages.ActionAsync(languageId, next, "UPDATE")).Should().Be(1);
        (await languages.GetByIdAsync(languageId))!.Language.Should().Be(next);

        var bookTypes = new BookTypeRepository(database);
        await bookTypes.ActionAsync(0, tag, "ADD");
        var bookTypeId = (await bookTypes.GetAllAsync()).Single(x => x.BookType == tag).BookTypeId;
        (await bookTypes.ActionAsync(bookTypeId, next, "UPDATE")).Should().Be(1);
        (await bookTypes.GetByIdAsync(bookTypeId))!.BookType.Should().Be(next);

        var bookStatuses = new BookStatusRepository(database);
        await bookStatuses.ActionAsync(0, tag, "ADD");
        var bookStatusId = (await bookStatuses.GetAllAsync()).Single(x => x.BookStatus == tag).BookStatusId;
        (await bookStatuses.ActionAsync(bookStatusId, next, "UPDATE")).Should().Be(1);
        (await bookStatuses.GetByIdAsync(bookStatusId))!.BookStatus.Should().Be(next);

        var shelfTypes = new ShelfTypeRepository(database);
        await shelfTypes.ActionAsync(0, tag, "ADD");
        var shelfTypeId = (await shelfTypes.GetAllAsync()).Single(x => x.ShelfType == tag).ShelfTypeId;
        (await shelfTypes.ActionAsync(shelfTypeId, next, "UPDATE")).Should().Be(1);
        (await shelfTypes.GetByIdAsync(shelfTypeId))!.ShelfType.Should().Be(next);

        var publishers = new PublisherRepository(database);
        await publishers.ActionAsync(0, tag, "ADD");
        var publisherId = (await publishers.GetAllAsync()).Single(x => x.PublisherName == tag).PublisherId;
        (await publishers.ActionAsync(publisherId, next, "UPDATE")).Should().Be(1);
        (await publishers.GetByIdAsync(publisherId))!.PublisherName.Should().Be(next);

        var genres = new GenreRepository(database);
        await genres.ActionAsync(0, tag, "ADD");
        var genreId = (await genres.GetAllAsync()).Single(x => x.GenreFormName == tag).GenreFormId;
        (await genres.ActionAsync(genreId, next, "UPDATE")).Should().Be(1);
        (await genres.GetByIdAsync(genreId))!.GenreFormName.Should().Be(next);

        var loanStatuses = new LoanStatusRepository(database);
        await loanStatuses.ActionAsync(0, tag, "ADD");
        var loanStatusId = (await loanStatuses.GetAllAsync()).Single(x => x.LoanStatus == tag).LoanStatusId;
        (await loanStatuses.ActionAsync(loanStatusId, next, "UPDATE")).Should().Be(1);
        (await loanStatuses.GetByIdAsync(loanStatusId))!.LoanStatus.Should().Be(next);

        var memberStatuses = new MemberStatusRepository(database);
        await memberStatuses.ActionAsync(0, tag, "ADD");
        var memberStatusId = (await memberStatuses.GetAllAsync()).Single(x => x.Status == tag).MemberStatusId;
        (await memberStatuses.ActionAsync(memberStatusId, next, "UPDATE")).Should().Be(1);
        (await memberStatuses.GetByIdAsync(memberStatusId))!.Status.Should().Be(next);

        var dewey = new DeweyClassRepository(database);
        await dewey.ActionAsync(0, tag, "Caption", "ADD");
        var deweyId = (await dewey.GetAllAsync()).Single(x => x.DeweyNumber == tag).DeweyId;
        (await dewey.ActionAsync(deweyId, next, "Changed", "UPDATE")).Should().Be(1);
        (await dewey.GetByIdAsync(deweyId)).Should().BeEquivalentTo(new { DeweyNumber = next, DeweyCaption = "Changed" });

        var colours = new ColourCodeRepository(database);
        await colours.ActionAsync(0, tag, 1, "ADD");
        var colourId = (await colours.GetAllAsync()).Single(x => x.Colour == tag).ColourCodeId;
        (await colours.ActionAsync(colourId, next, 2, "UPDATE")).Should().Be(1);
        (await colours.GetByIdAsync(colourId)).Should().BeEquivalentTo(new { Colour = next, RotationalOrder = 2 });
    }

    [Fact]
    public async Task LoanSettings_AreReadAndReplaced()
    {
        var repo = new LoanSettingRepository(database);
        var before = (await repo.GetAsync())!;
        try
        {
            var changed = new LoanSettingModel { LoanPeriodDays = 9, MaxBooks = 4, FineRatePerDay = 17.25m, MaxRenewals = 1 };
            (await repo.ActionAsync(changed, "UPDATE")).Should().Be(1);
            (await repo.GetAsync()).Should().BeEquivalentTo(changed);
        }
        finally
        {
            await repo.ActionAsync(before, "UPDATE");
        }
    }

    [Fact]
    public async Task ClosedDays_AreAddedChangedAndRemoved()
    {
        var repo = new ClosedDayRepository(database);
        var tag = TestDatabase.Unique("closed");
        // A date no earlier run has used.
        var date = new DateOnly(2100, 1, 1).AddDays(Random.Shared.Next(0, 200_000));

        var added = await repo.ActionAsync(new ClosedDayModel { CloseDate = date, Reason = tag }, "ADD");
        added.VOut.Should().Be(1);
        added.CloseDayId.Should().BeGreaterThan(0);
        (await repo.GetByIdAsync(added.CloseDayId))!.CloseDate.Should().Be(date);
        (await repo.GetAllAsync()).Should().Contain(d => d.CloseDayId == added.CloseDayId);

        var changed = new ClosedDayModel { CloseDayId = added.CloseDayId, CloseDate = date.AddDays(1), Reason = null };
        (await repo.ActionAsync(changed, "UPDATE")).VOut.Should().Be(1);
        (await repo.GetByIdAsync(added.CloseDayId)).Should().BeEquivalentTo(changed);

        (await repo.ActionAsync(new ClosedDayModel { CloseDayId = added.CloseDayId }, "DELETE")).VOut.Should().Be(1);
        (await repo.GetByIdAsync(added.CloseDayId)).Should().BeNull();
    }

    private static void AssertStored(MemberDetailModel read, MemberWriteModel written)
    {
        read.FirstName.Should().Be(written.FirstName);
        read.MiddleName.Should().Be(written.MiddleName);
        read.LastName.Should().Be(written.LastName);
        read.DateOfBirth.Should().Be(written.DateOfBirth);
        read.Gender.Should().Be(written.Gender);
        read.Email.Should().Be(written.Email);
        read.Address.Should().Be(written.Address);
        read.PhonePrimary.Should().Be(written.PhonePrimary);
        read.PhoneSecondary.Should().Be(written.PhoneSecondary);
        read.MemberStatusId.Should().Be(written.MemberStatusId);
        read.StudentBatchId.Should().Be(written.StudentBatchId);
        read.MembershipDate.Should().Be(written.MembershipDate);
        read.MembershipFee.Should().Be(written.MembershipFee);
        read.Notes.Should().Be(written.Notes);
        MemberDetailDto.From(read).Should().BeEquivalentTo(read);
    }

    private async Task<RoutineSeed> SeedAsync()
    {
        await using var connection = await database.OpenAsync();
        return await RoutineSeed.CreateAsync(connection);
    }
}
