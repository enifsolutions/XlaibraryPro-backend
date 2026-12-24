-- Loans (step S4): issue, return, renew and the overdue list. Safe to run more than once.
-- "Today" and "now" are always passed in by the API, in the library's local time.
-- Overdue is worked out from due_date and is never stored.
-- No fine rows are written here; due_date and return_date are kept so that they can be (step S5).

BEGIN;

-- Safeguards ------------------------------------------------------------------

-- One open loan per copy.
CREATE UNIQUE INDEX IF NOT EXISTS uq_loan_open_copy ON public.tblloan (book_copies_id) WHERE return_date IS NULL;

INSERT INTO public.tblloan_status (loan_status_id, loan_status)
SELECT generate_id('seq_loan_status'), v.name
FROM (VALUES ('Active'), ('Returned')) AS v(name)
WHERE NOT EXISTS (SELECT 1 FROM public.tblloan_status s WHERE lower(s.loan_status) = lower(v.name));

-- Dates -----------------------------------------------------------------------

-- The date p_days open days after p_from. NULL when it cannot be found within ten years.
CREATE OR REPLACE FUNCTION public.fn_loan_due_date(p_from date, p_days integer)
RETURNS date
LANGUAGE plpgsql AS $$
DECLARE
    v_date date    := p_from;
    v_open integer := 0;
BEGIN
    IF p_from IS NULL OR p_days IS NULL OR p_days < 1 THEN
        RETURN NULL;
    END IF;
    FOR i IN 1..3660 LOOP
        v_date := v_date + 1;
        IF NOT fn_is_closed_day(v_date) THEN
            v_open := v_open + 1;
            IF v_open = p_days THEN
                RETURN v_date;
            END IF;
        END IF;
    END LOOP;
    RETURN NULL;
END;$$;

-- Open days after p_from, up to and including p_to.
CREATE OR REPLACE FUNCTION public.fn_open_days_between(p_from date, p_to date)
RETURNS integer
LANGUAGE plpgsql AS $$
BEGIN
    RETURN (SELECT count(*)::integer FROM generate_series(1, p_to - p_from) AS g(n)
            WHERE NOT fn_is_closed_day(p_from + g.n));
END;$$;

-- Reads -----------------------------------------------------------------------

-- The member's phone is filled in for the overdue list only, which is used to chase returns.
CREATE OR REPLACE FUNCTION public.fn_get_loans(p_today date, p_loan_id bigint, p_overdue_only boolean)
RETURNS TABLE(loan_id bigint, entrance_id bigint, member_name text, member_phone character varying, book_copies_id bigint, barcode character varying, book_title character varying, issue_date date, due_date date, return_date date, loan_status text, renewal_count integer, max_renewals integer, is_overdue boolean, days_overdue integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT l.loan_id,
           l.entrance_id,
           concat_ws(' ', m.first_name, m.middle_name, m.last_name),
           CASE WHEN p_overdue_only THEN m.phone_primary END,
           l.book_copies_id,
           c.barcode_id,
           b.title,
           l.issue_date::date,
           l.due_date::date,
           l.return_date::date,
           CASE WHEN l.return_date IS NULL THEN 'Active' ELSE 'Returned' END,
           l.renewal_count,
           (SELECT s.max_renewals FROM tblloan_setting s WHERE s.loan_setting_id = 1),
           l.return_date IS NULL AND l.due_date::date < p_today,
           CASE WHEN l.return_date IS NULL AND l.due_date::date < p_today
                THEN fn_open_days_between(l.due_date::date, p_today) ELSE 0 END
    FROM tblloan l
    JOIN tblmember m      ON m.entrance_id    = l.entrance_id
    JOIN tblbook_copies c ON c.book_copies_id = l.book_copies_id
    JOIN tblbook b        ON b.book_id        = c.book_id
    WHERE (p_loan_id IS NULL OR l.loan_id = p_loan_id)
      AND (NOT p_overdue_only OR (l.return_date IS NULL AND l.due_date::date < p_today))
    ORDER BY (l.return_date IS NOT NULL), l.due_date, l.loan_id;
END;$$;

-- What the issue screen needs to know about a member, and nothing more.
CREATE OR REPLACE FUNCTION public.fn_get_borrower(p_entrance_id bigint)
RETURNS TABLE(entrance_id bigint, member_name text, member_status character varying, batch_name character varying, school_year integer, colour character varying, open_loans integer, max_books integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT m.entrance_id,
           concat_ws(' ', m.first_name, m.middle_name, m.last_name),
           ms.status,
           sb.batch_name,
           sb.school_year,
           cc.colour,
           (SELECT count(*)::integer FROM tblloan l WHERE l.entrance_id = m.entrance_id AND l.return_date IS NULL),
           COALESCE(sb.max_books_allowed,
                    (SELECT s.max_books FROM tblloan_setting s WHERE s.loan_setting_id = 1))
    FROM tblmember m
    LEFT JOIN tblmember_status ms ON ms.member_status_id = m.member_status_id
    LEFT JOIN tblstudent_batch sb ON sb.student_batch_id = m.student_batch_id
    LEFT JOIN tblcolour_code   cc ON cc.colour_code_id   = sb.colour_code_id
    WHERE m.entrance_id = p_entrance_id;
END;$$;

-- The due date a loan issued on p_today would get.
CREATE OR REPLACE FUNCTION public.fn_get_new_due_date(p_today date)
RETURNS TABLE(due_date date, loan_period_days integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT fn_loan_due_date(p_today, s.loan_period_days), s.loan_period_days
    FROM tblloan_setting s WHERE s.loan_setting_id = 1;
END;$$;

-- Writes ----------------------------------------------------------------------

-- ISSUE needs p_entrance_id and p_barcode. RETURN needs p_id (the loan) or p_barcode.
-- RENEW needs p_id. p_id returns the loan. When refused, v_out is 99 and p_reason says why.
-- Rows are locked in one order (member, copy, loan) so that concurrent calls queue up.
CREATE OR REPLACE PROCEDURE public.sp_action_loan(INOUT v_out integer, INOUT p_id bigint, INOUT p_reason character varying, IN p_entrance_id bigint, IN p_barcode character varying, IN p_now timestamp without time zone, IN p_notes character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
DECLARE
    v_today     date := p_now::date;
    v_barcode   character varying := NULLIF(btrim(p_barcode), '');
    v_member    public.tblmember%ROWTYPE;
    v_copy      public.tblbook_copies%ROWTYPE;
    v_loan      public.tblloan%ROWTYPE;
    v_settings  public.tblloan_setting%ROWTYPE;
    v_copy_id   bigint;
    v_status_id bigint;
    v_limit     integer;
    v_due       date;
BEGIN
    v_out := 99;
    p_reason := NULL;

    IF p_action IS NULL OR p_action NOT IN ('ISSUE', 'RETURN', 'RENEW') OR p_now IS NULL THEN
        p_reason := 'BAD_REQUEST';
        RETURN;
    END IF;

    SELECT * INTO v_settings FROM tblloan_setting s WHERE s.loan_setting_id = 1;
    IF NOT FOUND THEN
        p_reason := 'NO_SETTINGS';
        RETURN;
    END IF;

    IF p_action = 'ISSUE' THEN
        p_id := NULL;

        SELECT * INTO v_member FROM tblmember m WHERE m.entrance_id = p_entrance_id FOR UPDATE;
        IF NOT FOUND THEN
            p_reason := 'NO_MEMBER';
            RETURN;
        END IF;
        IF NOT EXISTS (SELECT 1 FROM tblmember_status s
                       WHERE s.member_status_id = v_member.member_status_id AND lower(s.status) = 'active') THEN
            p_reason := 'MEMBER_NOT_ACTIVE';
            RETURN;
        END IF;

        -- The batch limit; the library-wide one is for members without a batch.
        v_limit := COALESCE(
            (SELECT b.max_books_allowed FROM tblstudent_batch b WHERE b.student_batch_id = v_member.student_batch_id),
            v_settings.max_books);
        IF (SELECT count(*) FROM tblloan l WHERE l.entrance_id = p_entrance_id AND l.return_date IS NULL) >= v_limit THEN
            p_reason := 'LIMIT';
            RETURN;
        END IF;

        SELECT * INTO v_copy FROM tblbook_copies c WHERE c.barcode_id = v_barcode FOR UPDATE;
        IF NOT FOUND THEN
            p_reason := 'NO_COPY';
            RETURN;
        END IF;
        IF NOT v_copy.is_active THEN
            p_reason := 'COPY_REMOVED';
            RETURN;
        END IF;
        PERFORM 1 FROM tblbook b WHERE b.book_id = v_copy.book_id AND b.is_active FOR SHARE;
        IF NOT FOUND THEN
            p_reason := 'BOOK_REMOVED';
            RETURN;
        END IF;
        IF EXISTS (SELECT 1 FROM tblloan l WHERE l.book_copies_id = v_copy.book_copies_id AND l.return_date IS NULL) THEN
            p_reason := 'ON_LOAN';
            RETURN;
        END IF;
        IF NOT EXISTS (SELECT 1 FROM tblbook_status s
                       WHERE s.book_status_id = v_copy.book_status_id AND lower(s.book_status) = 'available') THEN
            p_reason := 'NOT_AVAILABLE';
            RETURN;
        END IF;

        v_due := fn_loan_due_date(v_today, v_settings.loan_period_days);
        IF v_due IS NULL THEN
            p_reason := 'NO_DUE_DATE';
            RETURN;
        END IF;

        SELECT s.book_status_id INTO v_status_id FROM tblbook_status s
        WHERE lower(s.book_status) = 'issued'
        ORDER BY (s.book_status = 'Issued') DESC, s.book_status_id LIMIT 1;
        IF v_status_id IS NULL THEN
            p_reason := 'STATUS_MISSING';
            RETURN;
        END IF;

        INSERT INTO tblloan (loan_id, issue_date, due_date, book_copies_id, entrance_id, loan_status_id, notes)
        VALUES (generate_id('seq_loan'), p_now, v_due, v_copy.book_copies_id, p_entrance_id,
                (SELECT s.loan_status_id FROM tblloan_status s WHERE lower(s.loan_status) = 'active'
                 ORDER BY s.loan_status_id LIMIT 1),
                NULLIF(btrim(p_notes), ''))
        RETURNING loan_id INTO p_id;
        UPDATE tblbook_copies SET book_status_id = v_status_id WHERE book_copies_id = v_copy.book_copies_id;
        v_out := 1;
        RETURN;
    END IF;

    -- RETURN and RENEW: find the loan, lock its copy, then lock the loan and look again.
    IF p_action = 'RETURN' AND COALESCE(p_id, 0) = 0 THEN
        SELECT c.book_copies_id INTO v_copy_id FROM tblbook_copies c WHERE c.barcode_id = v_barcode;
        IF NOT FOUND THEN
            p_reason := 'NO_COPY';
            RETURN;
        END IF;
        SELECT l.loan_id INTO p_id FROM tblloan l WHERE l.book_copies_id = v_copy_id AND l.return_date IS NULL;
        IF NOT FOUND THEN
            p_reason := 'NOT_ON_LOAN';
            RETURN;
        END IF;
    ELSE
        SELECT l.book_copies_id INTO v_copy_id FROM tblloan l WHERE l.loan_id = p_id;
        IF NOT FOUND THEN
            p_reason := 'NO_LOAN';
            RETURN;
        END IF;
    END IF;

    PERFORM 1 FROM tblbook_copies c WHERE c.book_copies_id = v_copy_id FOR UPDATE;
    SELECT * INTO v_loan FROM tblloan l WHERE l.loan_id = p_id FOR UPDATE;
    IF NOT FOUND THEN
        p_reason := 'NO_LOAN';
        RETURN;
    END IF;
    IF v_loan.return_date IS NOT NULL THEN
        p_reason := 'ALREADY_RETURNED';
        RETURN;
    END IF;

    IF p_action = 'RETURN' THEN
        SELECT s.book_status_id INTO v_status_id FROM tblbook_status s
        WHERE lower(s.book_status) = 'available'
        ORDER BY (s.book_status = 'Available') DESC, s.book_status_id LIMIT 1;
        IF v_status_id IS NULL THEN
            p_reason := 'STATUS_MISSING';
            RETURN;
        END IF;
        UPDATE tblloan SET
            return_date    = p_now,
            loan_status_id = (SELECT s.loan_status_id FROM tblloan_status s WHERE lower(s.loan_status) = 'returned'
                              ORDER BY s.loan_status_id LIMIT 1)
        WHERE loan_id = p_id;
        UPDATE tblbook_copies SET book_status_id = v_status_id WHERE book_copies_id = v_copy_id;
        v_out := 1;
        RETURN;
    END IF;

    IF v_loan.due_date::date < v_today THEN
        p_reason := 'OVERDUE';
        RETURN;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM tblmember m
                   JOIN tblmember_status s ON s.member_status_id = m.member_status_id
                   WHERE m.entrance_id = v_loan.entrance_id AND lower(s.status) = 'active') THEN
        p_reason := 'MEMBER_NOT_ACTIVE';
        RETURN;
    END IF;
    IF v_loan.renewal_count >= v_settings.max_renewals THEN
        p_reason := 'NO_RENEWALS';
        RETURN;
    END IF;
    v_due := fn_loan_due_date(v_today, v_settings.loan_period_days);
    IF v_due IS NULL THEN
        p_reason := 'NO_DUE_DATE';
        RETURN;
    END IF;
    -- A renewal that would not move the date is not used up.
    IF v_due <= v_loan.due_date::date THEN
        p_reason := 'NOT_LATER';
        RETURN;
    END IF;

    INSERT INTO tblrenewal (renewal_id, loan_id, renewal_date, old_due_date, new_due_date)
    VALUES (generate_id('seq_renewal'), p_id, p_now, v_loan.due_date, v_due);
    UPDATE tblloan SET due_date = v_due, renewal_count = renewal_count + 1, overdue_notified = false
    WHERE loan_id = p_id;
    v_out := 1;
EXCEPTION
    WHEN unique_violation THEN
        v_out := 99;
        p_reason := 'ON_LOAN';
    WHEN OTHERS THEN
        v_out := 99;
        p_reason := 'FAILED';
        INSERT INTO tblerror_log (err_date, procedure, error)
        VALUES (NOW(), 'sp_action_loan', 'SQLSTATE ' || SQLSTATE);
END;$$;

COMMIT;
