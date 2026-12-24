# Live schema compared with the SQL in this repository (step S0)

Source compared: the live schema export used to create `db/migrations/0001_baseline.sql`.

Before S0 this repository held no `.sql` files. The only SQL was inside C# (repository query strings and comments), so the differences are between that code and the schema.

| Area | Schema (baseline) | C# expected | Resolved by |
|---|---|---|---|
| ID generation | `generate_id(seq_name text)` only | routines called `generate_id()` | 0002 |
| Member status table | `tblmember_status` | routines used `tblmember_satus` | 0002 |
| Author dates | `birth_date`, `death_date` | routines and C# used `dates` | 0002, C# now `BirthDate` / `DeathDate` |
| Book copy barcode | `barcode_id`, `acquisition_date date` | routines used `barcode`, timestamp | 0002, `DateOnly` in C# |
| Student batch | `school_year integer`, `batch_name NOT NULL` | text year, no batch name | 0002, C# updated |
| `sp_action_book` | two overloads, hard delete | 17-argument form | 0002 keeps one, soft delete |
| Soft delete | no `is_active` on books or copies | hard delete | 0002 adds `is_active` |
| Book ids in search and by-author/genre/publisher/dewey | `book_id` | `id` | C# aliases `book_id AS id` |
| Book copy reads | `shelf_type` text, `book_copies_id` | object-typed `ShelfType`, `Id` | C# selects explicit columns |
| Member routines | none | none yet | step S1 |
| Loan settings | no table | none yet | step S2 |
