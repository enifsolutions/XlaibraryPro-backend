# Gap analysis (step S0)

State of each module from database to UI. "API repo" paths are relative to this repository; "web" paths are relative to `XlibraryPro-frontend`.

Status: **done** = works end to end at that layer, **partial** = exists with gaps, **missing** = not there.

## Summary

| Module | Database | API | Web UI |
|---|---|---|---|
| Books | done | partial | partial |
| Book copies | done | missing (repository only) | partial (mock) |
| Master data | partial | done | partial (mock page; book form uses the API) |
| Members | partial (tables only) | missing | partial (mock) |
| Loans | partial (tables only) | missing | partial (mock) |
| Fines | partial (tables only) | missing | partial (mock) |
| Reservations | partial (table only) | missing | missing |
| Loan settings / closed days | partial / missing | missing | partial (mock) |
| Auth / librarians / roles | partial (tables only) | missing | partial (mock users) |
| Dashboard / reports | missing | missing | partial (mock) |
| Audit / error log / notifications | partial (tables only) | missing | missing |

## Books

- Database: done. `tblbook`, `sp_action_book`, `fn_get_books*`, `fn_search_books` (`db/migrations/0001_baseline.sql`, `0002_fix_known_defects.sql`). Delete is soft (`is_active`).
- API: partial. `XlibraryPro.API/Controllers/BooksController.cs` (list, get, search, create, update, delete, bulk upload), `XlibraryPro.Infrastructure/Persistence/Repositories/BookRepository.cs`.
  - `TotalCopies` / `AvailableCopies` are computed from copies that are never loaded, so `GetBooksHandler.cs` and `GetBookByIdHandler.cs` report 0.
  - FluentValidation validators are registered but there is no MediatR validation pipeline, so they do not run on requests.
- Web: partial. `src/app/(protected-pages)/books/page.tsx`, `books/BookFormPage.tsx`, `src/hooks/use-books.ts`.
  - `booksApi.search` in `src/services/ApiService.ts` sends `q`; the API expects `term`.
  - The list expects fields such as `bookId` and `primaryLanguage`; check them against `BookDto.cs`.

## Book copies

- Database: done. `tblbook_copies`, `sp_action_book_copy`, `fn_get_book_copies`, `fn_get_available_copies`, `fn_get_copy_by_barcode`.
- API: missing. `BookCopyRepository.cs` exists; there are no endpoints (`/books/{id}/copies`, `/book-copies`). `GetByIdAsync` calls `fn_get_book_copies(0)`, so it always returns nothing.
- Web: partial. `src/app/(protected-pages)/books/copies/page.tsx` uses mock data; `ApiService.ts` already calls the missing endpoints.

## Master data

- Database: partial. All lookup routines work after migration 0002. No routines for closed days, roles or loan settings.
- API: done for the twelve lookups. `XlibraryPro.API/Controllers/MasterDataController.cs`, `XlibraryPro.Application/Features/MasterData/**`. Same validator pipeline gap as Books.
- Web: partial. `src/app/(protected-pages)/master-data/page.tsx` is entirely mock data with no API calls. `src/hooks/use-master-data.ts` is used by the book form. Author dates are now `birthDate` / `deathDate`; student batches now need `batchName`.

## Members

- Database: partial. `tblmember`, `tblmember_status`, `tblstudent_batch`; member routines are missing (known defect 1, step S1).
- API: missing (`Features/Members` holds only placeholders).
- Web: partial. `members/page.tsx`, `members/new/page.tsx` use mock data and static options.

## Loans

- Database: partial. `tblloan`, `tblloan_status`, `tblrenewal`, `tblclose_day`; no routines.
- API: missing (`Features/Loans` placeholders).
- Web: partial. `loans/page.tsx`, `loans/issue/page.tsx`, `loans/overdue/page.tsx` use mock data; loan period and closed days are hardcoded in `loans/issue/page.tsx`.

## Fines

- Database: partial. `tblfine`; no routines.
- API: missing (`Features/Fines` placeholders).
- Web: partial. `fines/page.tsx` uses mock data.

## Reservations

- Database: partial (`tblreservation`). API: placeholders only. Web: no page.

## Settings and loan rules

- Database: no loan settings table (known defect 8, step S2).
- Web: `settings/page.tsx` is static.

## Auth

- Database: `tbllibrarian`, `tblrole`; no routines.
- API: missing. No authentication or authorisation on any endpoint, including upload.
- Web: `src/app/(auth-pages)/**`, `src/app/api/auth/**` use mock users in `src/mock/data/authData.ts`.

## Dashboard and reports

- API: missing. Web: `dashboard/page.tsx`, `reports/page.tsx` use mock figures.

## Cross-cutting

- `XlibraryPro.API/Program.cs` allows any CORS origin.
- `XlibraryPro.API/Middleware/ExceptionMiddleware.cs` returns `ex.Message` to the caller.
- Uploaded cover images are tracked in git under `XlibraryPro.API/wwwroot/images/covers/`.
- Licences to review: FluentAssertions 8 (tests) needs a paid licence for commercial use; EPPlus 7 is set to `NonCommercial` in `Infrastructure/Services/BookFileParser.cs`.
- Web: `src/middleware.ts` uses a file convention that Next.js 16 deprecates in favour of `proxy`.
