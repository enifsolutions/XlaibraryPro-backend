using Dapper;
using FluentAssertions;
using XlibraryPro.Domain.Entities;
using XlibraryPro.Domain.Enums;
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
        var acquired = new DateTime(2024, 5, 6);
        await copies.AddAsync(new BookCopy(0, seed.BookId, barcode, seed.BookStatusId, seed.ShelfTypeId, "C3", BookCondition.Good, acquired));
        var copy = (await copies.GetByBarcodeAsync(barcode))!;
        copy.Id.Should().BeGreaterThan(0);

        var listed = (await copies.GetByBookIdAsync(seed.BookId)).Single(c => c.Id == copy.Id);
        listed.AcquisitionDate.Should().Be(DateOnly.FromDateTime(acquired));
        listed.Barcode.Should().Be(barcode);
        (await copies.GetAvailableCopiesAsync(seed.BookId)).Should().Contain(c => c.Id == copy.Id);
        (await copies.BarcodeExistsAsync(barcode)).Should().BeTrue();
        (await copies.BarcodeExistsAsync(barcode, copy.Id)).Should().BeFalse();

        await copies.UpdateAsync(new BookCopy(copy.Id, seed.BookId, barcode, seed.BookStatusId, seed.ShelfTypeId, "D4", BookCondition.Fair, acquired));
        (await copies.GetByBookIdAsync(seed.BookId)).Single(c => c.Id == copy.Id).ShelfLocation.Should().Be("D4");

        await copies.DeleteAsync(copy.Id);
        (await copies.GetByBarcodeAsync(barcode)).Should().BeNull();
        (await copies.BarcodeExistsAsync(barcode)).Should().BeTrue("a withdrawn copy keeps its barcode");

        await books.DeleteAsync(newId);
        (await books.ExistsAsync(newId)).Should().BeFalse();
        await using var connection = await database.OpenAsync();
        (await connection.ExecuteScalarAsync<bool>("SELECT is_active FROM tblbook WHERE book_id = @newId", new { newId }))
            .Should().BeFalse("delete must keep the row");
    }

    private async Task<RoutineSeed> SeedAsync()
    {
        await using var connection = await database.OpenAsync();
        return await RoutineSeed.CreateAsync(connection);
    }
}
