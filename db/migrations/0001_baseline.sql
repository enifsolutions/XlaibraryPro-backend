-- Baseline schema (schema only) generated from the live schema dump.
-- Safe to run again: it does nothing when the schema is already there.

DO $baseline$
BEGIN
IF to_regclass('public.tblbook') IS NOT NULL THEN
    RETURN;
END IF;


CREATE EXTENSION IF NOT EXISTS "uuid-ossp" WITH SCHEMA public;

CREATE FUNCTION public.fn_get_all_authors() RETURNS TABLE(author_id bigint, first_name character varying, middle_name character varying, last_name character varying, birth_date date, death_date date, nationality character varying, biography text, notes text)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT
        a.author_id,
        a.first_name,
        a.middle_name,
        a.last_name,
        a.birth_date,
        a.death_date,
        a.nationality,
        a.biography,
        a.notes
    FROM tblAuthor a
    ORDER BY a.last_name, a.first_name;
END;
$$;

CREATE FUNCTION public.fn_get_all_book_statuses() RETURNS TABLE(book_status_id bigint, book_status character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT bs.book_status_id, bs.book_status FROM tblBook_status bs ORDER BY bs.book_status;
END;$$;

CREATE FUNCTION public.fn_get_all_book_types() RETURNS TABLE(book_type_id bigint, book_type character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT bt.book_type_id, bt.book_type FROM tblBook_type bt ORDER BY bt.book_type;
END;$$;

CREATE FUNCTION public.fn_get_all_colour_codes() RETURNS TABLE(colour_code_id bigint, colour character varying, rotational_order integer)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT cc.colour_code_id, cc.colour, cc.rotational_order
    FROM tblColour_code cc ORDER BY cc.rotational_order;
END;$$;

CREATE FUNCTION public.fn_get_all_dewey_classes() RETURNS TABLE(dewey_id bigint, dewey_number character varying, dewey_caption character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT dc.dewey_id, dc.dewey_number, dc.dewey_caption FROM tblDewey_class dc ORDER BY dc.dewey_number;
END;$$;

CREATE FUNCTION public.fn_get_all_genres() RETURNS TABLE(genre_form_id bigint, genre_form_name character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT g.genre_form_id, g.genre_form_name FROM tblGenre_form g ORDER BY g.genre_form_name;
END;$$;

CREATE FUNCTION public.fn_get_all_languages() RETURNS TABLE(language_id bigint, language character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT l.language_id, l.language FROM tblLanguage l ORDER BY l.language;
END;$$;

CREATE FUNCTION public.fn_get_all_loan_statuses() RETURNS TABLE(loan_status_id bigint, loan_status character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT ls.loan_status_id, ls.loan_status FROM tblLoan_status ls ORDER BY ls.loan_status;
END;$$;

CREATE FUNCTION public.fn_get_all_member_statuses() RETURNS TABLE(member_status_id bigint, status character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT ms.member_status_id, ms.status FROM tblMember_satus ms ORDER BY ms.status;
END;$$;

CREATE FUNCTION public.fn_get_all_publishers() RETURNS TABLE(publisher_id bigint, publisher_name character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT p.publisher_id, p.publisher_name FROM tblPublisher p ORDER BY p.publisher_name;
END;$$;

CREATE FUNCTION public.fn_get_all_shelf_types() RETURNS TABLE(shelf_type_id bigint, shelf_type character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT st.shelf_type_id, st.shelf_type FROM tblShelf_type st ORDER BY st.shelf_type;
END;$$;

CREATE FUNCTION public.fn_get_all_student_batches() RETURNS TABLE(student_batch_id bigint, school_year character varying, colour_code_id bigint, max_books_allowed integer)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT sb.student_batch_id, sb.school_year, sb.colour_code_id, sb.max_books_allowed
    FROM tblStudent_batch sb ORDER BY sb.school_year DESC;
END;$$;

CREATE FUNCTION public.fn_get_author(p_author_id bigint) RETURNS TABLE(author_id bigint, first_name character varying, middle_name character varying, last_name character varying, dates character varying, notes text)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT a.author_id, a.first_name, a.middle_name, a.last_name, a.dates, a.notes
    FROM tblAuthor a WHERE a.author_id = p_author_id;
END;$$;

CREATE FUNCTION public.fn_get_authors() RETURNS TABLE(author_id bigint, first_name character varying, middle_name character varying, last_name character varying, dates character varying, notes text)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT a.author_id, a.first_name, a.middle_name, a.last_name, a.dates, a.notes
    FROM tblAuthor a
    ORDER BY a.last_name, a.first_name;
END;
$$;

CREATE FUNCTION public.fn_get_available_copies(p_book_id bigint) RETURNS TABLE(book_copies_id bigint, barcode character varying, shelf_location character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT bc.book_copies_id, bc.barcode, bc.shelf_location
    FROM tblbook_copies bc
    JOIN tblBook_status bs ON bs.book_status_id = bc.book_status_id
    WHERE bc.book_id = p_book_id
      AND LOWER(bs.book_status) = 'available'
    ORDER BY bc.barcode;
END;
$$;

CREATE FUNCTION public.fn_get_book(p_book_id bigint) RETURNS TABLE(id bigint, title character varying, description text, isbn character varying, pages integer, primary_language_id bigint, language_name character varying, book_type_id bigint, book_type_name character varying, dewey_id bigint, dewey_number character varying, dewey_caption character varying, publisher_id bigint, publisher_name character varying, place_of_publication character varying, publication_year character varying, copyright_year integer, edition_statement character varying, notes text, cover_image_url character varying, total_copies integer, available_copies integer)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT
        b.book_id              AS id,
        b.title,
        b.description,
        b.isbn,
        b.pages,
        b.primary_language_id,
        l.language             AS language_name,
        b.book_type_id,
        bt.book_type           AS book_type_name,
        b.dewey_id,
        dc.dewey_number,
        dc.dewey_caption,
        b.publisher_id,
        p.publisher_name,
        b.place_of_publication,
        b.publication_year,
        b.copyright_year,
        b.edition_statement,
        b.notes,
        b.cover_image_url,
        COUNT(bc.book_copies_id)::integer AS total_copies,
        COUNT(bc.book_copies_id) FILTER (WHERE bs.book_status = 'Available')::integer AS available_copies
    FROM tblbook b
    LEFT JOIN tbllanguage    l  ON l.language_id     = b.primary_language_id
    LEFT JOIN tblbook_type   bt ON bt.book_type_id   = b.book_type_id
    LEFT JOIN tbldewey_class dc ON dc.dewey_id       = b.dewey_id
    LEFT JOIN tblpublisher   p  ON p.publisher_id    = b.publisher_id
    LEFT JOIN tblbook_copies bc ON bc.book_id        = b.book_id
    LEFT JOIN tblbook_status bs ON bs.book_status_id = bc.book_status_id
    WHERE b.book_id = p_book_id
    GROUP BY b.book_id, b.title, b.description, b.isbn, b.pages,
             b.primary_language_id, l.language, b.book_type_id, bt.book_type,
             b.dewey_id, dc.dewey_number, dc.dewey_caption, b.publisher_id,
             p.publisher_name, b.place_of_publication, b.publication_year,
             b.copyright_year, b.edition_statement, b.notes, b.cover_image_url;
END;
$$;

CREATE FUNCTION public.fn_get_book_authors(p_book_id bigint) RETURNS TABLE(author_id bigint, first_name character varying, middle_name character varying, last_name character varying, role character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT
        a.author_id,
        a.first_name,
        a.middle_name,
        a.last_name,
        ba.role
    FROM tblbook_authors ba
    JOIN tblauthor a ON a.author_id = ba.author_id
    WHERE ba.book_id = p_book_id;
END;
$$;

CREATE FUNCTION public.fn_get_book_copies(p_book_id bigint) RETURNS TABLE(book_copies_id bigint, barcode character varying, book_id bigint, book_status_id bigint, book_status character varying, shelf_type_id bigint, shelf_type character varying, shelf_location character varying, acquisition_date timestamp without time zone, condition character varying, notes text)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT
        bc.book_copies_id,
        bc.barcode,
        bc.book_id,
        bc.book_status_id,
        bs.book_status,
        bc.shelf_type_id,
        st.shelf_type,
        bc.shelf_location,
        bc.acquisition_date,
        bc.condition::VARCHAR,
        bc.notes::VARCHAR
    FROM tblbook_copies bc
    LEFT JOIN tblBook_status bs ON bs.book_status_id = bc.book_status_id
    LEFT JOIN tblShelf_type  st ON st.shelf_type_id  = bc.shelf_type_id
    WHERE bc.book_id = p_book_id
    ORDER BY bc.barcode;
END;
$$;

CREATE FUNCTION public.fn_get_book_genres(p_book_id bigint) RETURNS TABLE(genre_form_id bigint, genre_form_name character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT
        g.genre_form_id,
        g.genre_form_name
    FROM tblbook_genre_form bg
    JOIN tblgenre_form g ON g.genre_form_id = bg.genre_form_id
    WHERE bg.book_id = p_book_id;
END;
$$;

CREATE FUNCTION public.fn_get_book_status(p_book_status_id bigint) RETURNS TABLE(book_status_id bigint, book_status character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT bs.book_status_id, bs.book_status FROM tblBook_status bs WHERE bs.book_status_id = p_book_status_id;
END;$$;

CREATE FUNCTION public.fn_get_book_statuses() RETURNS TABLE(book_status_id bigint, book_status character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT bs.book_status_id, bs.book_status FROM tblBook_status bs ORDER BY bs.book_status;
END;
$$;

CREATE FUNCTION public.fn_get_book_type(p_book_type_id bigint) RETURNS TABLE(book_type_id bigint, book_type character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT bt.book_type_id, bt.book_type FROM tblBook_type bt WHERE bt.book_type_id = p_book_type_id;
END;$$;

CREATE FUNCTION public.fn_get_book_types() RETURNS TABLE(book_type_id bigint, book_type character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT bt.book_type_id, bt.book_type FROM tblBook_type bt ORDER BY bt.book_type;
END;
$$;

CREATE FUNCTION public.fn_get_books() RETURNS TABLE(book_id bigint, title character varying, isbn character varying, pages integer, primary_language_id bigint, language_name character varying, book_type_id bigint, book_type character varying, dewey_id bigint, dewey_number character varying, dewey_caption character varying, publisher_id bigint, publisher_name character varying, publication_year character varying, edition_statement character varying, notes text)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT
        b.book_id,
        b.title,
        b.isbn,
        b.pages,
        b.primary_language_id,
        l.language         AS language_name,
        b.book_type_id,
        bt.book_type,
        b.dewey_id,
        dc.dewey_number,
        dc.dewey_caption,
        b.publisher_id,
        p.publisher_name,
        b.publication_year,
        b.edition_statement,
        b.notes
    FROM tblbook b
    LEFT JOIN tbllanguage    l  ON l.language_id   = b.primary_language_id
    LEFT JOIN tblbook_type   bt ON bt.book_type_id = b.book_type_id
    LEFT JOIN tbldewey_class dc ON dc.dewey_id     = b.dewey_id
    LEFT JOIN tblpublisher   p  ON p.publisher_id  = b.publisher_id
    ORDER BY b.title;
END;
$$;

CREATE FUNCTION public.fn_get_books_by_author(p_author_id bigint) RETURNS TABLE(book_id bigint, title character varying, isbn character varying, role character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, b.isbn, ba.role
    FROM tblbook b
    JOIN tblbook_authors ba ON ba.book_id = b.book_id
    WHERE ba.author_id = p_author_id
    ORDER BY b.title;
END;
$$;

CREATE FUNCTION public.fn_get_books_by_dewey(p_dewey_id bigint) RETURNS TABLE(book_id bigint, title character varying, isbn character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, b.isbn
    FROM tblbook b
    WHERE b.dewey_id = p_dewey_id
    ORDER BY b.title;
END;
$$;

CREATE FUNCTION public.fn_get_books_by_genre(p_genre_id bigint) RETURNS TABLE(book_id bigint, title character varying, isbn character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, b.isbn
    FROM tblbook b
    JOIN tblbook_genre_form bg ON bg.book_id = b.book_id
    WHERE bg.genre_form_id = p_genre_id
    ORDER BY b.title;
END;
$$;

CREATE FUNCTION public.fn_get_books_by_publisher(p_publisher_id bigint) RETURNS TABLE(book_id bigint, title character varying, isbn character varying, publication_year character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, b.isbn, b.publication_year
    FROM tblbook b
    WHERE b.publisher_id = p_publisher_id
    ORDER BY b.title;
END;
$$;

CREATE FUNCTION public.fn_get_books_list() RETURNS TABLE(id bigint, title character varying, isbn character varying, pages integer, primary_language_id bigint, language_name character varying, book_type_id bigint, book_type_name character varying, dewey_id bigint, dewey_number character varying, dewey_caption character varying, publisher_id bigint, publisher_name character varying, publication_year character varying, edition_statement character varying, notes text, total_copies integer, available_copies integer)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT
        b.book_id              AS id,
        b.title,
        b.isbn AS isbn_value,
        b.pages,
        b.primary_language_id,
        l.language             AS language_name,
        b.book_type_id,
        bt.book_type           AS book_type_name,
        b.dewey_id,
        dc.dewey_number,
        dc.dewey_caption,
        b.publisher_id,
        p.publisher_name,
        b.publication_year,
        b.edition_statement,
        b.notes,
        COUNT(bc.book_copies_id)::integer                                           AS total_copies,
        COUNT(bc.book_copies_id) FILTER (WHERE bs.book_status = 'Available')::integer AS available_copies
    FROM tblbook b
    LEFT JOIN tbllanguage    l  ON l.language_id   = b.primary_language_id
    LEFT JOIN tblbook_type   bt ON bt.book_type_id = b.book_type_id
    LEFT JOIN tbldewey_class dc ON dc.dewey_id     = b.dewey_id
    LEFT JOIN tblpublisher   p  ON p.publisher_id  = b.publisher_id
    LEFT JOIN tblbook_copies bc ON bc.book_id      = b.book_id
    LEFT JOIN tblbook_status bs ON bs.book_status_id = bc.book_status_id
    GROUP BY b.book_id, b.title, b.isbn, b.pages, b.primary_language_id,
             l.language, b.book_type_id, bt.book_type, b.dewey_id,
             dc.dewey_number, dc.dewey_caption, b.publisher_id,
             p.publisher_name, b.publication_year, b.edition_statement, b.notes
    ORDER BY b.title;
END;
$$;

CREATE FUNCTION public.fn_get_colour_code(p_colour_code_id bigint) RETURNS TABLE(colour_code_id bigint, colour character varying, rotational_order integer)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT cc.colour_code_id, cc.colour, cc.rotational_order
    FROM tblColour_code cc WHERE cc.colour_code_id = p_colour_code_id;
END;$$;

CREATE FUNCTION public.fn_get_copy_by_barcode(p_barcode character varying) RETURNS TABLE(book_copies_id bigint, barcode character varying, book_id bigint, book_status character varying, shelf_location character varying, condition character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT
        bc.book_copies_id,
        bc.barcode,
        bc.book_id,
        bs.book_status,
        bc.shelf_location,
        bc.condition::VARCHAR
    FROM tblbook_copies bc
    LEFT JOIN tblBook_status bs ON bs.book_status_id = bc.book_status_id
    WHERE bc.barcode = p_barcode;
END;
$$;

CREATE FUNCTION public.fn_get_dewey_class(p_dewey_id bigint) RETURNS TABLE(dewey_id bigint, dewey_number character varying, dewey_caption character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT dc.dewey_id, dc.dewey_number, dc.dewey_caption FROM tblDewey_class dc WHERE dc.dewey_id = p_dewey_id;
END;$$;

CREATE FUNCTION public.fn_get_dewey_classes() RETURNS TABLE(dewey_id bigint, dewey_number character varying, dewey_caption character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT dc.dewey_id, dc.dewey_number, dc.dewey_caption FROM tblDewey_class dc ORDER BY dc.dewey_number;
END;
$$;

CREATE FUNCTION public.fn_get_genre(p_genre_form_id bigint) RETURNS TABLE(genre_form_id bigint, genre_form_name character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT g.genre_form_id, g.genre_form_name FROM tblGenre_form g WHERE g.genre_form_id = p_genre_form_id;
END;$$;

CREATE FUNCTION public.fn_get_genres() RETURNS TABLE(genre_form_id bigint, genre_form_name character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT g.genre_form_id, g.genre_form_name::VARCHAR FROM tblGenre_form g ORDER BY g.genre_form_name::VARCHAR;
END;
$$;

CREATE FUNCTION public.fn_get_language(p_language_id bigint) RETURNS TABLE(language_id bigint, language character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT l.language_id, l.language FROM tblLanguage l WHERE l.language_id = p_language_id;
END;$$;

CREATE FUNCTION public.fn_get_languages() RETURNS TABLE(language_id bigint, language character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT l.language_id, l.language FROM tblLanguage l ORDER BY l.language;
END;
$$;

CREATE FUNCTION public.fn_get_loan_status(p_loan_status_id bigint) RETURNS TABLE(loan_status_id bigint, loan_status character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT ls.loan_status_id, ls.loan_status FROM tblLoan_status ls WHERE ls.loan_status_id = p_loan_status_id;
END;$$;

CREATE FUNCTION public.fn_get_member_status(p_member_status_id bigint) RETURNS TABLE(member_status_id bigint, status character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT ms.member_status_id, ms.status FROM tblMember_satus ms WHERE ms.member_status_id = p_member_status_id;
END;$$;

CREATE FUNCTION public.fn_get_publisher(p_publisher_id bigint) RETURNS TABLE(publisher_id bigint, publisher_name character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT p.publisher_id, p.publisher_name FROM tblPublisher p WHERE p.publisher_id = p_publisher_id;
END;$$;

CREATE FUNCTION public.fn_get_publishers() RETURNS TABLE(publisher_id bigint, publisher_name character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT p.publisher_id, p.publisher_name FROM tblPublisher p ORDER BY p.publisher_name;
END;
$$;

CREATE FUNCTION public.fn_get_shelf_type(p_shelf_type_id bigint) RETURNS TABLE(shelf_type_id bigint, shelf_type character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT st.shelf_type_id, st.shelf_type FROM tblShelf_type st WHERE st.shelf_type_id = p_shelf_type_id;
END;$$;

CREATE FUNCTION public.fn_get_shelf_types() RETURNS TABLE(shelf_type_id bigint, shelf_type character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT st.shelf_type_id, st.shelf_type FROM tblShelf_type st ORDER BY st.shelf_type;
END;
$$;

CREATE FUNCTION public.fn_get_student_batch(p_student_batch_id bigint) RETURNS TABLE(student_batch_id bigint, school_year character varying, colour_code_id bigint, max_books_allowed integer)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT sb.student_batch_id, sb.school_year, sb.colour_code_id, sb.max_books_allowed
    FROM tblStudent_batch sb WHERE sb.student_batch_id = p_student_batch_id;
END;$$;

CREATE FUNCTION public.fn_search_authors(p_name character varying) RETURNS TABLE(author_id bigint, first_name character varying, last_name character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT a.author_id, a.first_name, a.last_name
    FROM tblAuthor a
    WHERE (a.first_name || ' ' || a.last_name) ILIKE '%' || p_name || '%'
    ORDER BY a.last_name;
END;
$$;

CREATE FUNCTION public.fn_search_books(p_term character varying) RETURNS TABLE(book_id bigint, title character varying, isbn character varying, publisher_name character varying, publication_year character varying, dewey_number character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT DISTINCT
        b.book_id,
        b.title,
        b.isbn,
        p.publisher_name,
        b.publication_year,
        dc.dewey_number
    FROM tblbook b
    LEFT JOIN tblPublisher   p  ON p.publisher_id  = b.publisher_id
    LEFT JOIN tblDewey_class dc ON dc.dewey_id     = b.dewey_id
    LEFT JOIN tblbook_authors ba ON ba.book_id     = b.book_id
    LEFT JOIN tblAuthor       a  ON a.author_id    = ba.author_id
    WHERE
        b.title ILIKE '%' || p_term || '%'
        OR b.isbn ILIKE '%' || p_term || '%'
        OR (a.first_name || ' ' || a.last_name) ILIKE '%' || p_term || '%'
    ORDER BY b.title;
END;
$$;

CREATE FUNCTION public.fn_search_dewey(p_term character varying) RETURNS TABLE(dewey_id bigint, dewey_number character varying, dewey_caption character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY
    SELECT dc.dewey_id, dc.dewey_number, dc.dewey_caption
    FROM tblDewey_class dc
    WHERE dc.dewey_number ILIKE '%' || p_term || '%'
       OR dc.dewey_caption ILIKE '%' || p_term || '%'
    ORDER BY dc.dewey_number;
END;
$$;

CREATE FUNCTION public.fn_update_member_timestamp() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$;

CREATE FUNCTION public.generate_id(seq_name text) RETURNS bigint
    LANGUAGE plpgsql
    AS $$
DECLARE
    date_part   BIGINT;
    seq_part    BIGINT;
BEGIN
    date_part := TO_NUMBER(TO_CHAR(NOW(), 'YYYYMMDD'), '99999999');
    seq_part  := NEXTVAL(seq_name);
    RETURN (date_part * 100000000) + seq_part;
END;
$$;

CREATE PROCEDURE public.sp_action_author(INOUT v_out integer, IN p_id bigint, IN p_first_name character varying, IN p_middle_name character varying, IN p_last_name character varying, IN p_dates character varying, IN p_notes text, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblAuthor(author_id, first_name, middle_name, last_name, dates, notes)
        VALUES(generate_id(), p_first_name, p_middle_name, p_last_name, p_dates, p_notes);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblAuthor
        SET first_name  = p_first_name,
            middle_name = p_middle_name,
            last_name   = p_last_name,
            dates       = p_dates,
            notes       = p_notes
        WHERE author_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_book(INOUT v_out integer, IN p_book_id bigint, IN p_title character varying, IN p_description text, IN p_isbn character varying, IN p_pages integer, IN p_primary_language_id bigint, IN p_book_type_id bigint, IN p_dewey_id bigint, IN p_publisher_id bigint, IN p_place_of_publication character varying, IN p_publication_year character varying, IN p_copyright_year integer, IN p_edition_statement character varying, IN p_notes text, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblbook (
            book_id, title, description, isbn, pages,
            primary_language_id, book_type_id, dewey_id, publisher_id,
            place_of_publication, publication_year, copyright_year,
            edition_statement, notes
        ) VALUES (
            generate_id('seq_book'), p_title, p_description, p_isbn, p_pages,
            p_primary_language_id, p_book_type_id, p_dewey_id, p_publisher_id,
            p_place_of_publication, p_publication_year, p_copyright_year,
            p_edition_statement, p_notes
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
            notes                = p_notes
        WHERE book_id = p_book_id;
        v_out := 1;
    ELSIF p_action = 'DELETE' THEN
        DELETE FROM tblbook WHERE book_id = p_book_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_action_book', SQLERRM);
END;
$$;

CREATE PROCEDURE public.sp_action_book(INOUT v_out integer, IN p_book_id bigint, IN p_title character varying, IN p_description text, IN p_isbn character varying, IN p_pages integer, IN p_primary_language_id bigint, IN p_book_type_id bigint, IN p_dewey_id bigint, IN p_publisher_id bigint, IN p_place_of_publication character varying, IN p_publication_year character varying, IN p_copyright_year integer, IN p_edition_statement character varying, IN p_notes text, IN p_cover_image_url character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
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
        DELETE FROM tblbook WHERE book_id = p_book_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_action_book', SQLERRM);
END;
$$;

CREATE PROCEDURE public.sp_action_book_author(INOUT v_out integer, IN p_book_id bigint, IN p_author_id bigint, IN p_role character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblbook_authors (book_id, author_id, role)
        VALUES (p_book_id, p_author_id, p_role)
        ON CONFLICT DO NOTHING;
        v_out := 1;

    ELSIF p_action = 'DELETE' THEN
        DELETE FROM tblbook_authors
        WHERE book_id = p_book_id AND author_id = p_author_id AND role = p_role;
        v_out := 1;

    ELSE
        v_out := 99;
    END IF;

EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;
$$;

CREATE PROCEDURE public.sp_action_book_copy(INOUT v_out integer, IN p_book_copies_id bigint, IN p_book_id bigint, IN p_barcode character varying, IN p_book_status_id bigint, IN p_shelf_type_id bigint, IN p_shelf_location character varying, IN p_acquisition_date timestamp without time zone, IN p_condition character varying, IN p_notes text, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblbook_copies (
            book_copies_id, book_id, barcode, book_status_id,
            shelf_type_id, shelf_location, acquisition_date, condition, notes
        ) VALUES (
            generate_id(), p_book_id, p_barcode, p_book_status_id,
            p_shelf_type_id, p_shelf_location, p_acquisition_date, p_condition, p_notes
        );
        v_out := 1;

    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblbook_copies SET
            barcode          = p_barcode,
            book_status_id   = p_book_status_id,
            shelf_type_id    = p_shelf_type_id,
            shelf_location   = p_shelf_location,
            acquisition_date = p_acquisition_date,
            condition        = p_condition,
            notes            = p_notes
        WHERE book_copies_id = p_book_copies_id;
        v_out := 1;

    ELSIF p_action = 'DELETE' THEN
        DELETE FROM tblbook_copies WHERE book_copies_id = p_book_copies_id;
        v_out := 1;

    ELSE
        v_out := 99;
    END IF;

EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;
$$;

CREATE PROCEDURE public.sp_action_book_genre(INOUT v_out integer, IN p_book_id bigint, IN p_genre_id bigint, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblbook_genre_form (book_id, genre_form_id)
        VALUES (p_book_id, p_genre_id)
        ON CONFLICT DO NOTHING;
        v_out := 1;

    ELSIF p_action = 'DELETE' THEN
        DELETE FROM tblbook_genre_form
        WHERE book_id = p_book_id AND genre_form_id = p_genre_id;
        v_out := 1;

    ELSE
        v_out := 99;
    END IF;

EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;
$$;

CREATE PROCEDURE public.sp_action_book_status(INOUT v_out integer, IN p_id bigint, IN p_book_status character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblBook_status(book_status_id, book_status)
        VALUES(generate_id(), p_book_status);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblBook_status SET book_status = p_book_status WHERE book_status_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_book_type(INOUT v_out integer, IN p_id bigint, IN p_book_type character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblBook_type(book_type_id, book_type)
        VALUES(generate_id(), p_book_type);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblBook_type SET book_type = p_book_type WHERE book_type_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_colour_code(INOUT v_out integer, IN p_id bigint, IN p_colour character varying, IN p_rotational_order integer, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblColour_code(colour_code_id, colour, rotational_order)
        VALUES(generate_id(), p_colour, p_rotational_order);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblColour_code
        SET colour           = p_colour,
            rotational_order = p_rotational_order
        WHERE colour_code_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_dewey_class(INOUT v_out integer, IN p_id bigint, IN p_dewey_number character varying, IN p_dewey_caption character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblDewey_class(dewey_id, dewey_number, dewey_caption)
        VALUES(generate_id(), p_dewey_number, p_dewey_caption);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblDewey_class
        SET dewey_number = p_dewey_number, dewey_caption = p_dewey_caption
        WHERE dewey_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_genre(INOUT v_out integer, IN p_id bigint, IN p_genre_form_name character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblGenre_form(genre_form_id, genre_form_name)
        VALUES(generate_id(), p_genre_form_name);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblGenre_form SET genre_form_name = p_genre_form_name WHERE genre_form_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_language(INOUT v_out integer, IN p_id bigint, IN p_language character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblLanguage(language_id, language)
        VALUES(generate_id(), p_language);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblLanguage SET language = p_language WHERE language_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_loan_status(INOUT v_out integer, IN p_id bigint, IN p_loan_status character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblLoan_status(loan_status_id, loan_status)
        VALUES(generate_id(), p_loan_status);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblLoan_status SET loan_status = p_loan_status WHERE loan_status_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_member_status(INOUT v_out integer, IN p_id bigint, IN p_status character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblMember_satus(member_status_id, status)
        VALUES(generate_id(), p_status);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblMember_satus SET status = p_status WHERE member_status_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_publisher(INOUT v_out integer, IN p_id bigint, IN p_publisher_name character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblPublisher(publisher_id, publisher_name)
        VALUES(generate_id(), p_publisher_name);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblPublisher SET publisher_name = p_publisher_name WHERE publisher_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_shelf_type(INOUT v_out integer, IN p_id bigint, IN p_shelf_type character varying, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblShelf_type(shelf_type_id, shelf_type)
        VALUES(generate_id(), p_shelf_type);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblShelf_type SET shelf_type = p_shelf_type WHERE shelf_type_id = p_id;
        v_out := 1;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
END;$$;

CREATE PROCEDURE public.sp_action_student_batch(INOUT v_out integer, IN p_id bigint, IN p_school_year character varying, IN p_colour_code_id bigint, IN p_max_books_allowed integer, IN p_action character varying)
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF p_action = 'ADD' THEN
        INSERT INTO tblStudent_batch(student_batch_id, school_year, colour_code_id, max_books_allowed)
        VALUES(generate_id(), p_school_year, p_colour_code_id, p_max_books_allowed);
        v_out := 1;
    ELSIF p_action = 'UPDATE' THEN
        UPDATE tblStudent_batch
        SET school_year       = p_school_year,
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

CREATE PROCEDURE public.sp_sync_book_authors(IN p_book_id bigint, IN p_author_ids bigint[])
    LANGUAGE plpgsql
    AS $$
BEGIN
    DELETE FROM tblbook_authors WHERE book_id = p_book_id;
    INSERT INTO tblbook_authors (book_id, author_id, role)
    SELECT p_book_id, unnest(p_author_ids), 'Author';
END;
$$;

CREATE PROCEDURE public.sp_sync_book_genres(IN p_book_id bigint, IN p_genre_ids bigint[])
    LANGUAGE plpgsql
    AS $$
BEGIN
    DELETE FROM tblbook_genre_form WHERE book_id = p_book_id;
    INSERT INTO tblbook_genre_form (book_id, genre_form_id)
    SELECT p_book_id, unnest(p_genre_ids);
END;
$$;

CREATE SEQUENCE public.seq_audit_log
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_author
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_book
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_book_copies
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_book_status
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_book_type
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_close_day
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_colour_code
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_dewey_class
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_fine
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_genre_form
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_language
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_librarian
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_loan
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_loan_status
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_member
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_member_status
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_notification
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_publisher
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_renewal
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_reservation
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_role
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_shelf_type
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE SEQUENCE public.seq_student_batch
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    MAXVALUE 99999999
    CACHE 1
    CYCLE;

CREATE TABLE public.tblauditlog (
    log_id bigint DEFAULT public.generate_id('seq_audit_log'::text) NOT NULL,
    librarian_id bigint,
    action character varying(50) NOT NULL,
    table_name character varying(100) NOT NULL,
    record_id bigint,
    old_value text,
    new_value text,
    created_at timestamp without time zone DEFAULT now() NOT NULL
);

CREATE TABLE public.tblauthor (
    author_id bigint DEFAULT public.generate_id('seq_author'::text) NOT NULL,
    first_name character varying(100) NOT NULL,
    middle_name character varying(100),
    last_name character varying(100) NOT NULL,
    birth_date date,
    death_date date,
    nationality character varying(100),
    biography text,
    notes text
);

CREATE TABLE public.tblbook (
    book_id bigint DEFAULT public.generate_id('seq_book'::text) NOT NULL,
    title character varying(500) NOT NULL,
    description text,
    isbn character varying(20),
    pages integer,
    primary_language_id bigint,
    secondary_language_id bigint,
    book_type_id bigint,
    dewey_id bigint,
    publisher_id bigint,
    place_of_publication character varying(200),
    publication_year character varying(10),
    copyright_year integer,
    edition_statement character varying(200),
    cover_image_url character varying(500),
    total_copies integer DEFAULT 0 NOT NULL,
    notes text
);

CREATE TABLE public.tblbook_authors (
    book_id bigint NOT NULL,
    author_id bigint NOT NULL,
    role character varying(100)
);

CREATE TABLE public.tblbook_copies (
    book_copies_id bigint DEFAULT public.generate_id('seq_book_copies'::text) NOT NULL,
    barcode_id character varying(100),
    rfid_tag character varying(100),
    book_id bigint NOT NULL,
    book_status_id bigint,
    shelf_type_id bigint,
    shelf_location character varying(100),
    acquisition_date date,
    purchase_price numeric(10,2),
    last_audited_date date,
    condition character varying(50),
    notes text
);

CREATE TABLE public.tblbook_genre_form (
    book_id bigint NOT NULL,
    genre_form_id bigint NOT NULL
);

CREATE TABLE public.tblbook_status (
    book_status_id bigint DEFAULT public.generate_id('seq_book_status'::text) NOT NULL,
    book_status character varying(100) NOT NULL
);

CREATE TABLE public.tblbook_type (
    book_type_id bigint DEFAULT public.generate_id('seq_book_type'::text) NOT NULL,
    book_type character varying(100) NOT NULL
);

CREATE TABLE public.tblclose_day (
    close_day_id bigint DEFAULT public.generate_id('seq_close_day'::text) NOT NULL,
    close_date date,
    reason character varying(300),
    is_recurring boolean DEFAULT false NOT NULL,
    recurrence_day integer,
    CONSTRAINT tblclose_day_recurrence_day_check CHECK (((recurrence_day >= 0) AND (recurrence_day <= 6)))
);

CREATE TABLE public.tblcolour_code (
    colour_code_id bigint DEFAULT public.generate_id('seq_colour_code'::text) NOT NULL,
    colour character varying(50) NOT NULL,
    rotational_order integer NOT NULL
);

CREATE TABLE public.tbldewey_class (
    dewey_id bigint DEFAULT public.generate_id('seq_dewey_class'::text) NOT NULL,
    dewey_number character varying(20) NOT NULL,
    dewey_caption character varying(300) NOT NULL,
    dewey_parent_id bigint
);

CREATE TABLE public.tblerror_log (
    id bigint NOT NULL,
    err_date timestamp without time zone DEFAULT now(),
    procedure character varying(100),
    error text
);

CREATE SEQUENCE public.tblerror_log_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;

ALTER SEQUENCE public.tblerror_log_id_seq OWNED BY public.tblerror_log.id;

CREATE TABLE public.tblfine (
    fine_id bigint DEFAULT public.generate_id('seq_fine'::text) NOT NULL,
    loan_id bigint NOT NULL,
    entrance_id bigint NOT NULL,
    fine_amount numeric(10,2) DEFAULT 0.00 NOT NULL,
    amount_paid numeric(10,2) DEFAULT 0.00 NOT NULL,
    payment_date timestamp without time zone,
    reason character varying(300),
    receipt_number bigint,
    waived boolean DEFAULT false NOT NULL,
    waived_by bigint,
    notes text
);

CREATE TABLE public.tblgenre_form (
    genre_form_id bigint DEFAULT public.generate_id('seq_genre_form'::text) NOT NULL,
    genre_form_name character varying(200) NOT NULL
);

CREATE TABLE public.tbllanguage (
    language_id bigint DEFAULT public.generate_id('seq_language'::text) NOT NULL,
    language character varying(100) NOT NULL
);

CREATE TABLE public.tbllibrarian (
    librarian_id bigint DEFAULT public.generate_id('seq_librarian'::text) NOT NULL,
    first_name character varying(100) NOT NULL,
    last_name character varying(100) NOT NULL,
    email character varying(200) NOT NULL,
    password_hash character varying(500) NOT NULL,
    role_id bigint,
    is_active boolean DEFAULT true NOT NULL,
    created_at timestamp without time zone DEFAULT now() NOT NULL,
    last_login timestamp without time zone
);

CREATE TABLE public.tblloan (
    loan_id bigint DEFAULT public.generate_id('seq_loan'::text) NOT NULL,
    issue_date timestamp without time zone DEFAULT now() NOT NULL,
    due_date timestamp without time zone NOT NULL,
    return_date timestamp without time zone,
    book_copies_id bigint NOT NULL,
    entrance_id bigint NOT NULL,
    loan_status_id bigint,
    issued_by bigint,
    returned_by bigint,
    renewal_count integer DEFAULT 0 NOT NULL,
    overdue_notified boolean DEFAULT false NOT NULL,
    notes character varying(500)
);

CREATE TABLE public.tblloan_status (
    loan_status_id bigint DEFAULT public.generate_id('seq_loan_status'::text) NOT NULL,
    loan_status character varying(100) NOT NULL
);

CREATE TABLE public.tblmember (
    entrance_id bigint DEFAULT public.generate_id('seq_member'::text) NOT NULL,
    first_name character varying(100) NOT NULL,
    middle_name character varying(100),
    last_name character varying(100) NOT NULL,
    date_of_birth date,
    gender character varying(20),
    email character varying(200),
    address text,
    phone_primary character varying(30),
    phone_secondary character varying(30),
    face_image_url character varying(500),
    member_status_id bigint,
    student_batch_id bigint,
    membership_date date,
    membership_fee numeric(10,2),
    created_at timestamp without time zone DEFAULT now() NOT NULL,
    updated_at timestamp without time zone DEFAULT now() NOT NULL,
    notes text
);

CREATE TABLE public.tblmember_status (
    member_status_id bigint DEFAULT public.generate_id('seq_member_status'::text) NOT NULL,
    status character varying(100) NOT NULL
);

CREATE TABLE public.tblnotification (
    notification_id bigint DEFAULT public.generate_id('seq_notification'::text) NOT NULL,
    entrance_id bigint,
    type character varying(50) NOT NULL,
    message text NOT NULL,
    is_read boolean DEFAULT false NOT NULL,
    sent_at timestamp without time zone DEFAULT now() NOT NULL
);

CREATE TABLE public.tblpublisher (
    publisher_id bigint DEFAULT public.generate_id('seq_publisher'::text) NOT NULL,
    publisher_name character varying(300) NOT NULL,
    publisher_country character varying(100),
    publisher_email character varying(200),
    publisher_website character varying(300)
);

CREATE TABLE public.tblrenewal (
    renewal_id bigint DEFAULT public.generate_id('seq_renewal'::text) NOT NULL,
    loan_id bigint NOT NULL,
    renewed_by bigint,
    renewal_date timestamp without time zone DEFAULT now() NOT NULL,
    old_due_date timestamp without time zone NOT NULL,
    new_due_date timestamp without time zone NOT NULL
);

CREATE TABLE public.tblreservation (
    reservation_id bigint DEFAULT public.generate_id('seq_reservation'::text) NOT NULL,
    book_id bigint NOT NULL,
    entrance_id bigint NOT NULL,
    reserved_date timestamp without time zone DEFAULT now() NOT NULL,
    expiry_date timestamp without time zone NOT NULL,
    status character varying(50) DEFAULT 'pending'::character varying NOT NULL
);

CREATE TABLE public.tblrole (
    role_id bigint DEFAULT public.generate_id('seq_role'::text) NOT NULL,
    role_name character varying(100) NOT NULL,
    can_manage_books boolean DEFAULT false NOT NULL,
    can_manage_members boolean DEFAULT false NOT NULL,
    can_waive_fines boolean DEFAULT false NOT NULL,
    can_manage_staff boolean DEFAULT false NOT NULL
);

CREATE TABLE public.tblshelf_type (
    shelf_type_id bigint DEFAULT public.generate_id('seq_shelf_type'::text) NOT NULL,
    shelf_type character varying(100) NOT NULL
);

CREATE TABLE public.tblstudent_batch (
    student_batch_id bigint DEFAULT public.generate_id('seq_student_batch'::text) NOT NULL,
    batch_name character varying(200) NOT NULL,
    school_year integer NOT NULL,
    colour_code_id bigint,
    max_books_allowed integer DEFAULT 3 NOT NULL
);

ALTER TABLE ONLY public.tblerror_log ALTER COLUMN id SET DEFAULT nextval('public.tblerror_log_id_seq'::regclass);

ALTER TABLE ONLY public.tblauditlog
    ADD CONSTRAINT tblauditlog_pkey PRIMARY KEY (log_id);

ALTER TABLE ONLY public.tblauthor
    ADD CONSTRAINT tblauthor_pkey PRIMARY KEY (author_id);

ALTER TABLE ONLY public.tblbook_authors
    ADD CONSTRAINT tblbook_authors_pkey PRIMARY KEY (book_id, author_id);

ALTER TABLE ONLY public.tblbook_copies
    ADD CONSTRAINT tblbook_copies_barcode_id_key UNIQUE (barcode_id);

ALTER TABLE ONLY public.tblbook_copies
    ADD CONSTRAINT tblbook_copies_pkey PRIMARY KEY (book_copies_id);

ALTER TABLE ONLY public.tblbook_copies
    ADD CONSTRAINT tblbook_copies_rfid_tag_key UNIQUE (rfid_tag);

ALTER TABLE ONLY public.tblbook_genre_form
    ADD CONSTRAINT tblbook_genre_form_pkey PRIMARY KEY (book_id, genre_form_id);

ALTER TABLE ONLY public.tblbook
    ADD CONSTRAINT tblbook_pkey PRIMARY KEY (book_id);

ALTER TABLE ONLY public.tblbook_status
    ADD CONSTRAINT tblbook_status_pkey PRIMARY KEY (book_status_id);

ALTER TABLE ONLY public.tblbook_type
    ADD CONSTRAINT tblbook_type_pkey PRIMARY KEY (book_type_id);

ALTER TABLE ONLY public.tblclose_day
    ADD CONSTRAINT tblclose_day_pkey PRIMARY KEY (close_day_id);

ALTER TABLE ONLY public.tblcolour_code
    ADD CONSTRAINT tblcolour_code_pkey PRIMARY KEY (colour_code_id);

ALTER TABLE ONLY public.tbldewey_class
    ADD CONSTRAINT tbldewey_class_pkey PRIMARY KEY (dewey_id);

ALTER TABLE ONLY public.tblerror_log
    ADD CONSTRAINT tblerror_log_pkey PRIMARY KEY (id);

ALTER TABLE ONLY public.tblfine
    ADD CONSTRAINT tblfine_pkey PRIMARY KEY (fine_id);

ALTER TABLE ONLY public.tblgenre_form
    ADD CONSTRAINT tblgenre_form_pkey PRIMARY KEY (genre_form_id);

ALTER TABLE ONLY public.tbllanguage
    ADD CONSTRAINT tbllanguage_pkey PRIMARY KEY (language_id);

ALTER TABLE ONLY public.tbllibrarian
    ADD CONSTRAINT tbllibrarian_email_key UNIQUE (email);

ALTER TABLE ONLY public.tbllibrarian
    ADD CONSTRAINT tbllibrarian_pkey PRIMARY KEY (librarian_id);

ALTER TABLE ONLY public.tblloan
    ADD CONSTRAINT tblloan_pkey PRIMARY KEY (loan_id);

ALTER TABLE ONLY public.tblloan_status
    ADD CONSTRAINT tblloan_status_pkey PRIMARY KEY (loan_status_id);

ALTER TABLE ONLY public.tblmember
    ADD CONSTRAINT tblmember_pkey PRIMARY KEY (entrance_id);

ALTER TABLE ONLY public.tblmember_status
    ADD CONSTRAINT tblmember_status_pkey PRIMARY KEY (member_status_id);

ALTER TABLE ONLY public.tblnotification
    ADD CONSTRAINT tblnotification_pkey PRIMARY KEY (notification_id);

ALTER TABLE ONLY public.tblpublisher
    ADD CONSTRAINT tblpublisher_pkey PRIMARY KEY (publisher_id);

ALTER TABLE ONLY public.tblrenewal
    ADD CONSTRAINT tblrenewal_pkey PRIMARY KEY (renewal_id);

ALTER TABLE ONLY public.tblreservation
    ADD CONSTRAINT tblreservation_pkey PRIMARY KEY (reservation_id);

ALTER TABLE ONLY public.tblrole
    ADD CONSTRAINT tblrole_pkey PRIMARY KEY (role_id);

ALTER TABLE ONLY public.tblrole
    ADD CONSTRAINT tblrole_role_name_key UNIQUE (role_name);

ALTER TABLE ONLY public.tblshelf_type
    ADD CONSTRAINT tblshelf_type_pkey PRIMARY KEY (shelf_type_id);

ALTER TABLE ONLY public.tblstudent_batch
    ADD CONSTRAINT tblstudent_batch_pkey PRIMARY KEY (student_batch_id);

CREATE INDEX idx_audit_librarian ON public.tblauditlog USING btree (librarian_id);

CREATE INDEX idx_audit_table ON public.tblauditlog USING btree (table_name, record_id);

CREATE INDEX idx_book_copies_barcode ON public.tblbook_copies USING btree (barcode_id);

CREATE INDEX idx_book_copies_book_id ON public.tblbook_copies USING btree (book_id);

CREATE INDEX idx_book_copies_rfid ON public.tblbook_copies USING btree (rfid_tag);

CREATE INDEX idx_book_isbn ON public.tblbook USING btree (isbn);

CREATE INDEX idx_book_title ON public.tblbook USING btree (title);

CREATE INDEX idx_fine_loan ON public.tblfine USING btree (loan_id);

CREATE INDEX idx_fine_member ON public.tblfine USING btree (entrance_id);

CREATE INDEX idx_loan_copy ON public.tblloan USING btree (book_copies_id);

CREATE INDEX idx_loan_due_date ON public.tblloan USING btree (due_date);

CREATE INDEX idx_loan_member ON public.tblloan USING btree (entrance_id);

CREATE INDEX idx_loan_status ON public.tblloan USING btree (loan_status_id);

CREATE INDEX idx_member_batch ON public.tblmember USING btree (student_batch_id);

CREATE INDEX idx_member_email ON public.tblmember USING btree (email);

CREATE INDEX idx_member_name ON public.tblmember USING btree (last_name, first_name);

CREATE INDEX idx_notification_member ON public.tblnotification USING btree (entrance_id);

CREATE INDEX idx_reservation_book ON public.tblreservation USING btree (book_id);

CREATE INDEX idx_reservation_member ON public.tblreservation USING btree (entrance_id);

CREATE TRIGGER trg_member_updated_at BEFORE UPDATE ON public.tblmember FOR EACH ROW EXECUTE FUNCTION public.fn_update_member_timestamp();

ALTER TABLE ONLY public.tblauditlog
    ADD CONSTRAINT tblauditlog_librarian_id_fkey FOREIGN KEY (librarian_id) REFERENCES public.tbllibrarian(librarian_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblbook_authors
    ADD CONSTRAINT tblbook_authors_author_id_fkey FOREIGN KEY (author_id) REFERENCES public.tblauthor(author_id) ON DELETE CASCADE;

ALTER TABLE ONLY public.tblbook_authors
    ADD CONSTRAINT tblbook_authors_book_id_fkey FOREIGN KEY (book_id) REFERENCES public.tblbook(book_id) ON DELETE CASCADE;

ALTER TABLE ONLY public.tblbook
    ADD CONSTRAINT tblbook_book_type_id_fkey FOREIGN KEY (book_type_id) REFERENCES public.tblbook_type(book_type_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblbook_copies
    ADD CONSTRAINT tblbook_copies_book_id_fkey FOREIGN KEY (book_id) REFERENCES public.tblbook(book_id) ON DELETE CASCADE;

ALTER TABLE ONLY public.tblbook_copies
    ADD CONSTRAINT tblbook_copies_book_status_id_fkey FOREIGN KEY (book_status_id) REFERENCES public.tblbook_status(book_status_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblbook_copies
    ADD CONSTRAINT tblbook_copies_shelf_type_id_fkey FOREIGN KEY (shelf_type_id) REFERENCES public.tblshelf_type(shelf_type_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblbook
    ADD CONSTRAINT tblbook_dewey_id_fkey FOREIGN KEY (dewey_id) REFERENCES public.tbldewey_class(dewey_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblbook_genre_form
    ADD CONSTRAINT tblbook_genre_form_book_id_fkey FOREIGN KEY (book_id) REFERENCES public.tblbook(book_id) ON DELETE CASCADE;

ALTER TABLE ONLY public.tblbook_genre_form
    ADD CONSTRAINT tblbook_genre_form_genre_form_id_fkey FOREIGN KEY (genre_form_id) REFERENCES public.tblgenre_form(genre_form_id) ON DELETE CASCADE;

ALTER TABLE ONLY public.tblbook
    ADD CONSTRAINT tblbook_primary_language_id_fkey FOREIGN KEY (primary_language_id) REFERENCES public.tbllanguage(language_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblbook
    ADD CONSTRAINT tblbook_publisher_id_fkey FOREIGN KEY (publisher_id) REFERENCES public.tblpublisher(publisher_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblbook
    ADD CONSTRAINT tblbook_secondary_language_id_fkey FOREIGN KEY (secondary_language_id) REFERENCES public.tbllanguage(language_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tbldewey_class
    ADD CONSTRAINT tbldewey_class_dewey_parent_id_fkey FOREIGN KEY (dewey_parent_id) REFERENCES public.tbldewey_class(dewey_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblfine
    ADD CONSTRAINT tblfine_entrance_id_fkey FOREIGN KEY (entrance_id) REFERENCES public.tblmember(entrance_id) ON DELETE RESTRICT;

ALTER TABLE ONLY public.tblfine
    ADD CONSTRAINT tblfine_loan_id_fkey FOREIGN KEY (loan_id) REFERENCES public.tblloan(loan_id) ON DELETE RESTRICT;

ALTER TABLE ONLY public.tblfine
    ADD CONSTRAINT tblfine_waived_by_fkey FOREIGN KEY (waived_by) REFERENCES public.tbllibrarian(librarian_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tbllibrarian
    ADD CONSTRAINT tbllibrarian_role_id_fkey FOREIGN KEY (role_id) REFERENCES public.tblrole(role_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblloan
    ADD CONSTRAINT tblloan_book_copies_id_fkey FOREIGN KEY (book_copies_id) REFERENCES public.tblbook_copies(book_copies_id) ON DELETE RESTRICT;

ALTER TABLE ONLY public.tblloan
    ADD CONSTRAINT tblloan_entrance_id_fkey FOREIGN KEY (entrance_id) REFERENCES public.tblmember(entrance_id) ON DELETE RESTRICT;

ALTER TABLE ONLY public.tblloan
    ADD CONSTRAINT tblloan_issued_by_fkey FOREIGN KEY (issued_by) REFERENCES public.tbllibrarian(librarian_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblloan
    ADD CONSTRAINT tblloan_loan_status_id_fkey FOREIGN KEY (loan_status_id) REFERENCES public.tblloan_status(loan_status_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblloan
    ADD CONSTRAINT tblloan_returned_by_fkey FOREIGN KEY (returned_by) REFERENCES public.tbllibrarian(librarian_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblmember
    ADD CONSTRAINT tblmember_member_status_id_fkey FOREIGN KEY (member_status_id) REFERENCES public.tblmember_status(member_status_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblmember
    ADD CONSTRAINT tblmember_student_batch_id_fkey FOREIGN KEY (student_batch_id) REFERENCES public.tblstudent_batch(student_batch_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblnotification
    ADD CONSTRAINT tblnotification_entrance_id_fkey FOREIGN KEY (entrance_id) REFERENCES public.tblmember(entrance_id) ON DELETE CASCADE;

ALTER TABLE ONLY public.tblrenewal
    ADD CONSTRAINT tblrenewal_loan_id_fkey FOREIGN KEY (loan_id) REFERENCES public.tblloan(loan_id) ON DELETE CASCADE;

ALTER TABLE ONLY public.tblrenewal
    ADD CONSTRAINT tblrenewal_renewed_by_fkey FOREIGN KEY (renewed_by) REFERENCES public.tbllibrarian(librarian_id) ON DELETE SET NULL;

ALTER TABLE ONLY public.tblreservation
    ADD CONSTRAINT tblreservation_book_id_fkey FOREIGN KEY (book_id) REFERENCES public.tblbook(book_id) ON DELETE CASCADE;

ALTER TABLE ONLY public.tblreservation
    ADD CONSTRAINT tblreservation_entrance_id_fkey FOREIGN KEY (entrance_id) REFERENCES public.tblmember(entrance_id) ON DELETE CASCADE;

ALTER TABLE ONLY public.tblstudent_batch
    ADD CONSTRAINT tblstudent_batch_colour_code_id_fkey FOREIGN KEY (colour_code_id) REFERENCES public.tblcolour_code(colour_code_id) ON DELETE SET NULL;

END
$baseline$;
