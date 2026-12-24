-- Adds the missing member routines (defect 1). Safe to run more than once.
-- Members are never deleted: a member leaves by a status change.
-- The schema has no face vector column, so face_vector_stored is always false.
-- face_image_url is neither read nor written by these routines.
-- Errors are logged with their SQLSTATE only, so that no member data reaches tblerror_log.

BEGIN;

CREATE OR REPLACE FUNCTION public.fn_get_all_members()
RETURNS TABLE(entrance_id bigint, first_name character varying, middle_name character varying, last_name character varying, email character varying, phone_primary character varying, phone_secondary character varying, member_status_id bigint, member_status character varying, student_batch_id bigint, batch_name character varying, school_year integer, colour character varying, max_books_allowed integer, membership_date date, membership_fee numeric, face_vector_stored boolean)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT m.entrance_id, m.first_name, m.middle_name, m.last_name, m.email, m.phone_primary, m.phone_secondary,
           m.member_status_id, ms.status, m.student_batch_id, sb.batch_name, sb.school_year, cc.colour,
           sb.max_books_allowed, m.membership_date, m.membership_fee, false
    FROM tblmember m
    LEFT JOIN tblmember_status ms ON ms.member_status_id = m.member_status_id
    LEFT JOIN tblstudent_batch sb ON sb.student_batch_id = m.student_batch_id
    LEFT JOIN tblcolour_code   cc ON cc.colour_code_id   = sb.colour_code_id
    ORDER BY m.last_name, m.first_name, m.entrance_id;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_member(p_entrance_id bigint)
RETURNS TABLE(entrance_id bigint, first_name character varying, middle_name character varying, last_name character varying, date_of_birth date, gender character varying, email character varying, address text, phone_primary character varying, phone_secondary character varying, member_status_id bigint, member_status character varying, student_batch_id bigint, batch_name character varying, school_year integer, colour character varying, max_books_allowed integer, membership_date date, membership_fee numeric, notes text, face_vector_stored boolean)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT m.entrance_id, m.first_name, m.middle_name, m.last_name, m.date_of_birth, m.gender, m.email, m.address,
           m.phone_primary, m.phone_secondary, m.member_status_id, ms.status, m.student_batch_id, sb.batch_name,
           sb.school_year, cc.colour, sb.max_books_allowed, m.membership_date, m.membership_fee, m.notes, false
    FROM tblmember m
    LEFT JOIN tblmember_status ms ON ms.member_status_id = m.member_status_id
    LEFT JOIN tblstudent_batch sb ON sb.student_batch_id = m.student_batch_id
    LEFT JOIN tblcolour_code   cc ON cc.colour_code_id   = sb.colour_code_id
    WHERE m.entrance_id = p_entrance_id;
END;$$;

-- strpos instead of ILIKE: "%" and "_" typed by the librarian are ordinary characters.
CREATE OR REPLACE FUNCTION public.fn_search_members(p_term character varying)
RETURNS TABLE(entrance_id bigint, first_name character varying, middle_name character varying, last_name character varying, email character varying, phone_primary character varying, phone_secondary character varying, member_status_id bigint, member_status character varying, student_batch_id bigint, batch_name character varying, school_year integer, colour character varying, max_books_allowed integer, membership_date date, membership_fee numeric, face_vector_stored boolean)
LANGUAGE plpgsql AS $$
DECLARE
    v_term text := lower(btrim(COALESCE(p_term, '')));
BEGIN
    RETURN QUERY
    SELECT m.*
    FROM fn_get_all_members() m
    WHERE strpos(lower(concat_ws(' ', m.first_name, m.middle_name, m.last_name)), v_term) > 0
       OR strpos(lower(concat_ws(' ', m.first_name, m.last_name)), v_term) > 0
       OR strpos(lower(COALESCE(m.email, '')), v_term) > 0
       OR strpos(COALESCE(m.phone_primary, ''), v_term) > 0
       OR strpos(COALESCE(m.phone_secondary, ''), v_term) > 0
       OR strpos(lower(COALESCE(m.member_status, '')), v_term) > 0
       OR m.entrance_id::text = v_term
    ORDER BY m.last_name, m.first_name, m.entrance_id;
END;$$;

-- p_id returns the new entrance_id after ADD. UPDATE replaces every editable column.
CREATE OR REPLACE PROCEDURE public.sp_action_member(INOUT v_out integer, INOUT p_id bigint, IN p_first_name character varying, IN p_middle_name character varying, IN p_last_name character varying, IN p_date_of_birth date, IN p_gender character varying, IN p_email character varying, IN p_address text, IN p_phone_primary character varying, IN p_phone_secondary character varying, IN p_member_status_id bigint, IN p_student_batch_id bigint, IN p_membership_date date, IN p_membership_fee numeric, IN p_notes text, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action IS NULL OR p_action NOT IN ('ADD', 'UPDATE')
       OR btrim(COALESCE(p_first_name, '')) = ''
       OR btrim(COALESCE(p_last_name, '')) = ''
       OR p_member_status_id IS NULL THEN
        v_out := 99;
    ELSIF p_action = 'ADD' THEN
        INSERT INTO tblmember (
            entrance_id, first_name, middle_name, last_name, date_of_birth, gender, email, address,
            phone_primary, phone_secondary, member_status_id, student_batch_id, membership_date, membership_fee, notes
        ) VALUES (
            generate_id('seq_member'), p_first_name, p_middle_name, p_last_name, p_date_of_birth, p_gender, p_email, p_address,
            p_phone_primary, p_phone_secondary, p_member_status_id, p_student_batch_id, p_membership_date, p_membership_fee, p_notes
        ) RETURNING entrance_id INTO p_id;
        v_out := 1;
    ELSE
        UPDATE tblmember SET
            first_name       = p_first_name,
            middle_name      = p_middle_name,
            last_name        = p_last_name,
            date_of_birth    = p_date_of_birth,
            gender           = p_gender,
            email            = p_email,
            address          = p_address,
            phone_primary    = p_phone_primary,
            phone_secondary  = p_phone_secondary,
            member_status_id = p_member_status_id,
            student_batch_id = p_student_batch_id,
            membership_date  = p_membership_date,
            membership_fee   = p_membership_fee,
            notes            = p_notes
        WHERE entrance_id = p_id;
        v_out := CASE WHEN FOUND THEN 1 ELSE 99 END;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_action_member', 'SQLSTATE ' || SQLSTATE);
END;$$;

-- A member needs a status. A new database has none, so give it the three the app uses.
INSERT INTO public.tblmember_status (member_status_id, status)
SELECT public.generate_id('seq_member_status'), seed.status
FROM (VALUES ('Active'), ('Inactive'), ('Suspended')) AS seed(status)
WHERE NOT EXISTS (SELECT 1 FROM public.tblmember_status);

COMMIT;
