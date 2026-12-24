-- Fines (step S5): raised on a late return, then paid in full or waived. Safe to run more than once.
-- The fine is raised by a trigger; sp_action_loan is redefined only to change one lock.
-- "Now" is always passed in by the API, in the library's local time.

BEGIN;

-- Columns and safeguards ------------------------------------------------------

-- What the fine was worked out from: closed days and the rate can change later.
ALTER TABLE public.tblfine ADD COLUMN IF NOT EXISTS days_overdue integer;
ALTER TABLE public.tblfine ADD COLUMN IF NOT EXISTS rate_per_day numeric(10,2);
ALTER TABLE public.tblfine ADD COLUMN IF NOT EXISTS waived_date timestamp without time zone;

CREATE UNIQUE INDEX IF NOT EXISTS uq_fine_loan ON public.tblfine (loan_id);
CREATE UNIQUE INDEX IF NOT EXISTS uq_fine_receipt ON public.tblfine (receipt_number);

CREATE SEQUENCE IF NOT EXISTS public.seq_receipt AS bigint;

-- Start after any receipt already stored; never move the sequence back.
SELECT setval('public.seq_receipt', f.highest)
FROM (SELECT max(receipt_number) AS highest FROM public.tblfine) f, public.seq_receipt s
WHERE f.highest > s.last_value OR (f.highest = s.last_value AND NOT s.is_called);

-- Raising a fine --------------------------------------------------------------

-- Open days after the due date, up to and including the return, times today's rate.
-- Nothing is written when that comes to nothing, or when the loan already has a fine.
CREATE OR REPLACE FUNCTION public.fn_raise_fine(p_loan_id bigint)
RETURNS void
LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO tblfine (loan_id, entrance_id, fine_amount, days_overdue, rate_per_day)
    SELECT l.loan_id, l.entrance_id,
           LEAST(d.days * s.fine_rate_per_day, 99999999.99),
           d.days, s.fine_rate_per_day
    FROM tblloan l
    JOIN tblloan_setting s ON s.loan_setting_id = 1
    CROSS JOIN LATERAL (SELECT fn_open_days_between(l.due_date::date, l.return_date::date) AS days) d
    WHERE l.loan_id = p_loan_id
      AND l.return_date::date > l.due_date::date
      AND d.days > 0
      AND s.fine_rate_per_day > 0
    ON CONFLICT (loan_id) DO NOTHING;
END;$$;

CREATE OR REPLACE FUNCTION public.trg_fn_loan_fine()
RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    PERFORM fn_raise_fine(NEW.loan_id);
    RETURN NULL;
END;$$;

-- Late returns made before this step get their fine once, when the trigger is first
-- created. A later run must not fine a return that was free at the time.
DO $$
DECLARE
    v_first boolean := NOT EXISTS (SELECT 1 FROM pg_trigger
                                   WHERE tgname = 'trg_loan_fine' AND tgrelid = 'public.tblloan'::regclass);
BEGIN
    CREATE OR REPLACE TRIGGER trg_loan_fine
    AFTER UPDATE OF return_date ON public.tblloan
    FOR EACH ROW WHEN (OLD.return_date IS NULL AND NEW.return_date IS NOT NULL)
    EXECUTE FUNCTION public.trg_fn_loan_fine();

    IF v_first THEN
        PERFORM fn_raise_fine(l.loan_id) FROM tblloan l
        WHERE l.return_date::date > l.due_date::date
        ORDER BY l.return_date, l.loan_id;
    END IF;
END;$$;

-- Reads -----------------------------------------------------------------------

-- Both filters are optional.
CREATE OR REPLACE FUNCTION public.fn_get_fines(p_fine_id bigint, p_loan_id bigint)
RETURNS TABLE(fine_id bigint, loan_id bigint, entrance_id bigint, member_name text, barcode character varying, book_title character varying, due_date date, return_date date, days_overdue integer, rate_per_day numeric, fine_amount numeric, amount_paid numeric, payment_date date, receipt_number bigint, fine_status text, waive_reason character varying, waived_date date, notes text)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT f.fine_id,
           f.loan_id,
           f.entrance_id,
           concat_ws(' ', m.first_name, m.middle_name, m.last_name),
           c.barcode_id,
           b.title,
           l.due_date::date,
           l.return_date::date,
           f.days_overdue,
           f.rate_per_day,
           f.fine_amount,
           f.amount_paid,
           f.payment_date::date,
           f.receipt_number,
           CASE WHEN f.waived THEN 'Waived' WHEN f.payment_date IS NOT NULL THEN 'Paid' ELSE 'Pending' END,
           CASE WHEN f.waived THEN f.reason END,
           f.waived_date::date,
           f.notes
    FROM tblfine f
    JOIN tblloan l        ON l.loan_id        = f.loan_id
    JOIN tblmember m      ON m.entrance_id    = f.entrance_id
    JOIN tblbook_copies c ON c.book_copies_id = l.book_copies_id
    JOIN tblbook b        ON b.book_id        = c.book_id
    WHERE (p_fine_id IS NULL OR f.fine_id = p_fine_id)
      AND (p_loan_id IS NULL OR f.loan_id = p_loan_id)
    ORDER BY (f.waived OR f.payment_date IS NOT NULL), l.return_date DESC, f.fine_id;
END;$$;

-- Writes ----------------------------------------------------------------------

-- PAY takes the whole amount and gives a receipt number. WAIVE needs p_waive_reason.
-- When refused, v_out is 99 and p_reason says why. The row lock makes concurrent calls queue up.
CREATE OR REPLACE PROCEDURE public.sp_action_fine(INOUT v_out integer, INOUT p_reason character varying, IN p_id bigint, IN p_now timestamp without time zone, IN p_waive_reason character varying, IN p_notes character varying, IN p_action character varying)
LANGUAGE plpgsql AS $$
DECLARE
    v_fine public.tblfine%ROWTYPE;
    v_text character varying := NULLIF(btrim(p_waive_reason), '');
BEGIN
    v_out := 99;
    p_reason := NULL;

    IF p_action IS NULL OR p_action NOT IN ('PAY', 'WAIVE') OR p_now IS NULL THEN
        p_reason := 'BAD_REQUEST';
        RETURN;
    END IF;

    SELECT * INTO v_fine FROM tblfine f WHERE f.fine_id = p_id FOR UPDATE;
    IF NOT FOUND THEN
        p_reason := 'NO_FINE';
        RETURN;
    END IF;
    IF v_fine.waived THEN
        p_reason := 'WAIVED';
        RETURN;
    END IF;
    IF v_fine.payment_date IS NOT NULL THEN
        p_reason := 'ALREADY_PAID';
        RETURN;
    END IF;

    IF p_action = 'PAY' THEN
        UPDATE tblfine SET
            amount_paid    = fine_amount,
            payment_date   = p_now,
            receipt_number = nextval('public.seq_receipt'),
            notes          = COALESCE(NULLIF(btrim(p_notes), ''), notes)
        WHERE fine_id = p_id;
    ELSE
        IF v_text IS NULL THEN
            p_reason := 'NO_REASON';
            RETURN;
        END IF;
        UPDATE tblfine SET waived = true, waived_date = p_now, reason = v_text WHERE fine_id = p_id;
    END IF;
    v_out := 1;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    p_reason := 'FAILED';
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_action_fine', 'SQLSTATE ' || SQLSTATE);
END;$$;

-- Loans -----------------------------------------------------------------------

-- sp_action_loan from 0006 with one change: the member is locked FOR NO KEY UPDATE. A return holds
-- the copy while the fine insert takes FOR KEY SHARE on the member, so FOR UPDATE here deadlocks
-- against an issue waiting for that copy.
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

        SELECT * INTO v_member FROM tblmember m WHERE m.entrance_id = p_entrance_id FOR NO KEY UPDATE;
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
