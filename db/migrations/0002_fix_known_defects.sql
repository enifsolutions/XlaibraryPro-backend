-- Fixes defects 2 to 7 found in the baseline schema. Safe to run more than once.
-- No routine in this file removes a book or a book copy: DELETE marks the row inactive.

BEGIN;

ALTER TABLE public.tblbook        ADD COLUMN IF NOT EXISTS is_active boolean NOT NULL DEFAULT true;
ALTER TABLE public.tblbook_copies ADD COLUMN IF NOT EXISTS is_active boolean NOT NULL DEFAULT true;

-- Master data: generate_id needs the sequence name ---------------------------

CREATE OR REPLACE PROCEDURE public.sp_action_book_status(INOUT v_out integer, IN p_id bigint, IN p_book_status character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblbook_status (book_status_id, book_status) VALUES (generate_id('seq_book_status'), p_book_status);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblbook_status SET book_status = p_book_status WHERE book_status_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_book_type(INOUT v_out integer, IN p_id bigint, IN p_book_type character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblbook_type (book_type_id, book_type) VALUES (generate_id('seq_book_type'), p_book_type);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblbook_type SET book_type = p_book_type WHERE book_type_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_colour_code(INOUT v_out integer, IN p_id bigint, IN p_colour character varying, IN p_rotational_order integer, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblcolour_code (colour_code_id, colour, rotational_order)
        VALUES (generate_id('seq_colour_code'), p_colour, p_rotational_order);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblcolour_code SET colour = p_colour, rotational_order = p_rotational_order WHERE colour_code_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_dewey_class(INOUT v_out integer, IN p_id bigint, IN p_dewey_number character varying, IN p_dewey_caption character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tbldewey_class (dewey_id, dewey_number, dewey_caption)
        VALUES (generate_id('seq_dewey_class'), p_dewey_number, p_dewey_caption);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tbldewey_class SET dewey_number = p_dewey_number, dewey_caption = p_dewey_caption WHERE dewey_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_genre(INOUT v_out integer, IN p_id bigint, IN p_genre_form_name character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblgenre_form (genre_form_id, genre_form_name) VALUES (generate_id('seq_genre_form'), p_genre_form_name);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblgenre_form SET genre_form_name = p_genre_form_name WHERE genre_form_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_language(INOUT v_out integer, IN p_id bigint, IN p_language character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tbllanguage (language_id, language) VALUES (generate_id('seq_language'), p_language);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tbllanguage SET language = p_language WHERE language_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_loan_status(INOUT v_out integer, IN p_id bigint, IN p_loan_status character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblloan_status (loan_status_id, loan_status) VALUES (generate_id('seq_loan_status'), p_loan_status);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblloan_status SET loan_status = p_loan_status WHERE loan_status_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_publisher(INOUT v_out integer, IN p_id bigint, IN p_publisher_name character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblpublisher (publisher_id, publisher_name) VALUES (generate_id('seq_publisher'), p_publisher_name);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblpublisher SET publisher_name = p_publisher_name WHERE publisher_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_shelf_type(INOUT v_out integer, IN p_id bigint, IN p_shelf_type character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblshelf_type (shelf_type_id, shelf_type) VALUES (generate_id('seq_shelf_type'), p_shelf_type);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblshelf_type SET shelf_type = p_shelf_type WHERE shelf_type_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

-- Member status: the table is tblmember_status --------------------------------

CREATE OR REPLACE FUNCTION public.fn_get_all_member_statuses()
RETURNS TABLE(member_status_id bigint, status character varying)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY SELECT ms.member_status_id, ms.status FROM tblmember_status ms ORDER BY ms.status;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_member_status(p_member_status_id bigint)
RETURNS TABLE(member_status_id bigint, status character varying)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY SELECT ms.member_status_id, ms.status FROM tblmember_status ms WHERE ms.member_status_id = p_member_status_id;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_member_status(INOUT v_out integer, IN p_id bigint, IN p_status character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblmember_status (member_status_id, status) VALUES (generate_id('seq_member_status'), p_status);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblmember_status SET status = p_status WHERE member_status_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

-- Authors: birth_date and death_date replace the missing "dates" column -------

DROP PROCEDURE IF EXISTS public.sp_action_author(integer, bigint, character varying, character varying, character varying, character varying, text, character varying);
DROP FUNCTION IF EXISTS public.fn_get_author(bigint);
DROP FUNCTION IF EXISTS public.fn_get_authors();

CREATE OR REPLACE PROCEDURE public.sp_action_author(INOUT v_out integer, IN p_id bigint, IN p_first_name character varying, IN p_middle_name character varying, IN p_last_name character varying, IN p_birth_date date, IN p_death_date date, IN p_notes text, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblauthor (author_id, first_name, middle_name, last_name, birth_date, death_date, notes)
        VALUES (generate_id('seq_author'), p_first_name, p_middle_name, p_last_name, p_birth_date, p_death_date, p_notes);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblauthor
        SET first_name  = p_first_name,
            middle_name = p_middle_name,
            last_name   = p_last_name,
            birth_date  = p_birth_date,
            death_date  = p_death_date,
            notes       = p_notes
        WHERE author_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_author(p_author_id bigint)
RETURNS TABLE(author_id bigint, first_name character varying, middle_name character varying, last_name character varying, birth_date date, death_date date, nationality character varying, biography text, notes text)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT a.author_id, a.first_name, a.middle_name, a.last_name, a.birth_date, a.death_date, a.nationality, a.biography, a.notes
    FROM tblauthor a WHERE a.author_id = p_author_id;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_authors()
RETURNS TABLE(author_id bigint, first_name character varying, middle_name character varying, last_name character varying, birth_date date, death_date date, nationality character varying, biography text, notes text)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT a.author_id, a.first_name, a.middle_name, a.last_name, a.birth_date, a.death_date, a.nationality, a.biography, a.notes
    FROM tblauthor a ORDER BY a.last_name, a.first_name;
END;$$;

-- Student batch: school_year is an integer and batch_name is required ---------

DROP PROCEDURE IF EXISTS public.sp_action_student_batch(integer, bigint, character varying, bigint, integer, character varying);
DROP FUNCTION IF EXISTS public.fn_get_all_student_batches();
DROP FUNCTION IF EXISTS public.fn_get_student_batch(bigint);

CREATE OR REPLACE FUNCTION public.fn_get_all_student_batches()
RETURNS TABLE(student_batch_id bigint, batch_name character varying, school_year integer, colour_code_id bigint, max_books_allowed integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT sb.student_batch_id, sb.batch_name, sb.school_year, sb.colour_code_id, sb.max_books_allowed
    FROM tblstudent_batch sb ORDER BY sb.school_year DESC, sb.batch_name;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_student_batch(p_student_batch_id bigint)
RETURNS TABLE(student_batch_id bigint, batch_name character varying, school_year integer, colour_code_id bigint, max_books_allowed integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT sb.student_batch_id, sb.batch_name, sb.school_year, sb.colour_code_id, sb.max_books_allowed
    FROM tblstudent_batch sb WHERE sb.student_batch_id = p_student_batch_id;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_student_batch(INOUT v_out integer, IN p_id bigint, IN p_batch_name character varying, IN p_school_year integer, IN p_colour_code_id bigint, IN p_max_books_allowed integer, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblstudent_batch (student_batch_id, batch_name, school_year, colour_code_id, max_books_allowed)
        VALUES (generate_id('seq_student_batch'), p_batch_name, p_school_year, p_colour_code_id, p_max_books_allowed);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblstudent_batch
        SET batch_name        = p_batch_name,
            school_year       = p_school_year,
            colour_code_id    = p_colour_code_id,
            max_books_allowed = p_max_books_allowed
        WHERE student_batch_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

-- Book copies: the column is barcode_id and acquisition_date is a date --------

DROP PROCEDURE IF EXISTS public.sp_action_book_copy(integer, bigint, bigint, character varying, bigint, bigint, character varying, timestamp without time zone, character varying, text, character varying);
DROP FUNCTION IF EXISTS public.fn_get_book_copies(bigint);
DROP FUNCTION IF EXISTS public.fn_get_copy_by_barcode(character varying);

CREATE OR REPLACE FUNCTION public.fn_get_book_copies(p_book_id bigint)
RETURNS TABLE(book_copies_id bigint, barcode character varying, book_id bigint, book_status_id bigint, book_status character varying, shelf_type_id bigint, shelf_type character varying, shelf_location character varying, acquisition_date date, condition character varying, notes text)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT bc.book_copies_id, bc.barcode_id, bc.book_id, bc.book_status_id, bs.book_status,
           bc.shelf_type_id, st.shelf_type, bc.shelf_location, bc.acquisition_date, bc.condition, bc.notes
    FROM tblbook_copies bc
    LEFT JOIN tblbook_status bs ON bs.book_status_id = bc.book_status_id
    LEFT JOIN tblshelf_type  st ON st.shelf_type_id  = bc.shelf_type_id
    WHERE bc.book_id = p_book_id AND bc.is_active
    ORDER BY bc.barcode_id;
END;$$;

-- Returns inactive copies too, so that a barcode is never issued twice.
CREATE OR REPLACE FUNCTION public.fn_get_copy_by_barcode(p_barcode character varying)
RETURNS TABLE(book_copies_id bigint, barcode character varying, book_id bigint, book_status character varying, shelf_location character varying, condition character varying, is_active boolean)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT bc.book_copies_id, bc.barcode_id, bc.book_id, bs.book_status, bc.shelf_location, bc.condition, bc.is_active
    FROM tblbook_copies bc
    LEFT JOIN tblbook_status bs ON bs.book_status_id = bc.book_status_id
    WHERE bc.barcode_id = p_barcode;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_available_copies(p_book_id bigint)
RETURNS TABLE(book_copies_id bigint, barcode character varying, shelf_location character varying)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT bc.book_copies_id, bc.barcode_id, bc.shelf_location
    FROM tblbook_copies bc
    JOIN tblbook b ON b.book_id = bc.book_id
    JOIN tblbook_status bs ON bs.book_status_id = bc.book_status_id
    WHERE bc.book_id = p_book_id
      AND bc.is_active
      AND b.is_active
      AND LOWER(bs.book_status) = 'available'
    ORDER BY bc.barcode_id;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_book_copy(INOUT v_out integer, IN p_book_copies_id bigint, IN p_book_id bigint, IN p_barcode character varying, IN p_book_status_id bigint, IN p_shelf_type_id bigint, IN p_shelf_location character varying, IN p_acquisition_date date, IN p_condition character varying, IN p_notes text, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblbook_copies (book_copies_id, book_id, barcode_id, book_status_id, shelf_type_id, shelf_location, acquisition_date, condition, notes)
        VALUES (generate_id('seq_book_copies'), p_book_id, p_barcode, p_book_status_id, p_shelf_type_id, p_shelf_location, p_acquisition_date, p_condition, p_notes);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblbook_copies SET
            barcode_id       = p_barcode,
            book_status_id   = p_book_status_id,
            shelf_type_id    = p_shelf_type_id,
            shelf_location   = p_shelf_location,
            acquisition_date = p_acquisition_date,
            condition        = p_condition,
            notes            = p_notes
        WHERE book_copies_id = p_book_copies_id;
        v_out := 1;
    ELSIF p_action = 'DELETE' THEN
        UPDATE tblbook_copies SET is_active = false WHERE book_copies_id = p_book_copies_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

-- Books: one sp_action_book, soft delete, inactive books hidden from reads ----

DROP PROCEDURE IF EXISTS public.sp_action_book(integer, bigint, character varying, text, character varying, integer, bigint, bigint, bigint, bigint, character varying, character varying, integer, character varying, text, character varying);

CREATE OR REPLACE PROCEDURE public.sp_action_book(INOUT v_out integer, IN p_book_id bigint, IN p_title character varying, IN p_description text, IN p_isbn character varying, IN p_pages integer, IN p_primary_language_id bigint, IN p_book_type_id bigint, IN p_dewey_id bigint, IN p_publisher_id bigint, IN p_place_of_publication character varying, IN p_publication_year character varying, IN p_copyright_year integer, IN p_edition_statement character varying, IN p_notes text, IN p_cover_image_url character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblbook (
            book_id, title, description, isbn, pages,
            primary_language_id, book_type_id, dewey_id, publisher_id,
            place_of_publication, publication_year, copyright_year,
            edition_statement, notes, cover_image_url
        ) VALUES (
            generate_id('seq_book'), p_title, p_description, p_isbn, p_pages,
            p_primary_language_id, p_book_type_id, p_dewey_id, p_publisher_id,
            p_place_of_publication, p_publication_year, p_copyright_year,
            p_edition_statement, p_notes, p_cover_image_url
        );
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblbook SET
            title                = p_title,
            description          = p_description,
            isbn                 = p_isbn,
            pages                = p_pages,
            primary_language_id  = p_primary_language_id,
            book_type_id         = p_book_type_id,
            dewey_id             = p_dewey_id,
            publisher_id         = p_publisher_id,
            place_of_publication = p_place_of_publication,
            publication_year     = p_publication_year,
            copyright_year       = p_copyright_year,
            edition_statement    = p_edition_statement,
            notes                = p_notes,
            cover_image_url      = COALESCE(p_cover_image_url, cover_image_url)
        WHERE book_id = p_book_id;
        v_out := 1;
    ELSIF p_action = 'DELETE' THEN
        UPDATE tblbook SET is_active = false WHERE book_id = p_book_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_action_book', SQLERRM);
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_book(p_book_id bigint)
RETURNS TABLE(id bigint, title character varying, description text, isbn character varying, pages integer, primary_language_id bigint, language_name character varying, book_type_id bigint, book_type_name character varying, dewey_id bigint, dewey_number character varying, dewey_caption character varying, publisher_id bigint, publisher_name character varying, place_of_publication character varying, publication_year character varying, copyright_year integer, edition_statement character varying, notes text, cover_image_url character varying, total_copies integer, available_copies integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT
        b.book_id, b.title, b.description, b.isbn, b.pages,
        b.primary_language_id, l.language,
        b.book_type_id, bt.book_type,
        b.dewey_id, dc.dewey_number, dc.dewey_caption,
        b.publisher_id, p.publisher_name,
        b.place_of_publication, b.publication_year, b.copyright_year,
        b.edition_statement, b.notes, b.cover_image_url,
        COUNT(bc.book_copies_id)::integer,
        COUNT(bc.book_copies_id) FILTER (WHERE bs.book_status = 'Available')::integer
    FROM tblbook b
    LEFT JOIN tbllanguage    l  ON l.language_id     = b.primary_language_id
    LEFT JOIN tblbook_type   bt ON bt.book_type_id   = b.book_type_id
    LEFT JOIN tbldewey_class dc ON dc.dewey_id       = b.dewey_id
    LEFT JOIN tblpublisher   p  ON p.publisher_id    = b.publisher_id
    LEFT JOIN tblbook_copies bc ON bc.book_id        = b.book_id AND bc.is_active
    LEFT JOIN tblbook_status bs ON bs.book_status_id = bc.book_status_id
    WHERE b.book_id = p_book_id AND b.is_active
    GROUP BY b.book_id, l.language, bt.book_type, dc.dewey_number, dc.dewey_caption, p.publisher_name;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_books()
RETURNS TABLE(book_id bigint, title character varying, isbn character varying, pages integer, primary_language_id bigint, language_name character varying, book_type_id bigint, book_type character varying, dewey_id bigint, dewey_number character varying, dewey_caption character varying, publisher_id bigint, publisher_name character varying, publication_year character varying, edition_statement character varying, notes text)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, b.isbn, b.pages, b.primary_language_id, l.language,
           b.book_type_id, bt.book_type, b.dewey_id, dc.dewey_number, dc.dewey_caption,
           b.publisher_id, p.publisher_name, b.publication_year, b.edition_statement, b.notes
    FROM tblbook b
    LEFT JOIN tbllanguage    l  ON l.language_id   = b.primary_language_id
    LEFT JOIN tblbook_type   bt ON bt.book_type_id = b.book_type_id
    LEFT JOIN tbldewey_class dc ON dc.dewey_id     = b.dewey_id
    LEFT JOIN tblpublisher   p  ON p.publisher_id  = b.publisher_id
    WHERE b.is_active
    ORDER BY b.title;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_books_list()
RETURNS TABLE(id bigint, title character varying, isbn character varying, pages integer, primary_language_id bigint, language_name character varying, book_type_id bigint, book_type_name character varying, dewey_id bigint, dewey_number character varying, dewey_caption character varying, publisher_id bigint, publisher_name character varying, publication_year character varying, edition_statement character varying, notes text, total_copies integer, available_copies integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, b.isbn, b.pages, b.primary_language_id, l.language,
           b.book_type_id, bt.book_type, b.dewey_id, dc.dewey_number, dc.dewey_caption,
           b.publisher_id, p.publisher_name, b.publication_year, b.edition_statement, b.notes,
           COUNT(bc.book_copies_id)::integer,
           COUNT(bc.book_copies_id) FILTER (WHERE bs.book_status = 'Available')::integer
    FROM tblbook b
    LEFT JOIN tbllanguage    l  ON l.language_id     = b.primary_language_id
    LEFT JOIN tblbook_type   bt ON bt.book_type_id   = b.book_type_id
    LEFT JOIN tbldewey_class dc ON dc.dewey_id       = b.dewey_id
    LEFT JOIN tblpublisher   p  ON p.publisher_id    = b.publisher_id
    LEFT JOIN tblbook_copies bc ON bc.book_id        = b.book_id AND bc.is_active
    LEFT JOIN tblbook_status bs ON bs.book_status_id = bc.book_status_id
    WHERE b.is_active
    GROUP BY b.book_id, l.language, bt.book_type, dc.dewey_number, dc.dewey_caption, p.publisher_name
    ORDER BY b.title;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_search_books(p_term character varying)
RETURNS TABLE(book_id bigint, title character varying, isbn character varying, publisher_name character varying, publication_year character varying, dewey_number character varying)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT DISTINCT b.book_id, b.title, b.isbn, p.publisher_name, b.publication_year, dc.dewey_number
    FROM tblbook b
    LEFT JOIN tblpublisher    p  ON p.publisher_id = b.publisher_id
    LEFT JOIN tbldewey_class  dc ON dc.dewey_id    = b.dewey_id
    LEFT JOIN tblbook_authors ba ON ba.book_id     = b.book_id
    LEFT JOIN tblauthor       a  ON a.author_id    = ba.author_id
    WHERE b.is_active
      AND (b.title ILIKE '%' || p_term || '%'
           OR b.isbn ILIKE '%' || p_term || '%'
           OR (a.first_name || ' ' || a.last_name) ILIKE '%' || p_term || '%')
    ORDER BY b.title;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_books_by_author(p_author_id bigint)
RETURNS TABLE(book_id bigint, title character varying, isbn character varying, role character varying)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, b.isbn, ba.role
    FROM tblbook b
    JOIN tblbook_authors ba ON ba.book_id = b.book_id
    WHERE ba.author_id = p_author_id AND b.is_active
    ORDER BY b.title;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_books_by_dewey(p_dewey_id bigint)
RETURNS TABLE(book_id bigint, title character varying, isbn character varying)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, b.isbn FROM tblbook b
    WHERE b.dewey_id = p_dewey_id AND b.is_active
    ORDER BY b.title;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_books_by_genre(p_genre_id bigint)
RETURNS TABLE(book_id bigint, title character varying, isbn character varying)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, b.isbn
    FROM tblbook b
    JOIN tblbook_genre_form bg ON bg.book_id = b.book_id
    WHERE bg.genre_form_id = p_genre_id AND b.is_active
    ORDER BY b.title;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_books_by_publisher(p_publisher_id bigint)
RETURNS TABLE(book_id bigint, title character varying, isbn character varying, publication_year character varying)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, b.isbn, b.publication_year FROM tblbook b
    WHERE b.publisher_id = p_publisher_id AND b.is_active
    ORDER BY b.title;
END;$$;

COMMIT;
