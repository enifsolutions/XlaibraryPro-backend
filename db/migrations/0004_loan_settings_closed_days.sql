-- Loan settings (defect 8) and closed days. Safe to run more than once.
-- Closed days are never removed: DELETE marks the row inactive.
-- recurrence_day is 0 (Sunday) to 6 (Saturday), as in EXTRACT(dow).

BEGIN;

-- Loan settings: exactly one row ----------------------------------------------

CREATE TABLE IF NOT EXISTS public.tblloan_setting (
    loan_setting_id   smallint      NOT NULL DEFAULT 1,
    loan_period_days  integer       NOT NULL DEFAULT 14,
    max_books         integer       NOT NULL DEFAULT 3,
    fine_rate_per_day numeric(10,2) NOT NULL DEFAULT 50,
    max_renewals      integer       NOT NULL DEFAULT 2,
    updated_at        timestamp     NOT NULL DEFAULT now(),
    CONSTRAINT tblloan_setting_pkey PRIMARY KEY (loan_setting_id),
    CONSTRAINT tblloan_setting_single_row CHECK (loan_setting_id = 1),
    CONSTRAINT tblloan_setting_period_check CHECK (loan_period_days BETWEEN 1 AND 365),
    CONSTRAINT tblloan_setting_books_check CHECK (max_books BETWEEN 1 AND 50),
    CONSTRAINT tblloan_setting_rate_check CHECK (fine_rate_per_day BETWEEN 0 AND 100000),
    CONSTRAINT tblloan_setting_renewals_check CHECK (max_renewals BETWEEN 0 AND 10)
);

INSERT INTO public.tblloan_setting (loan_setting_id) VALUES (1) ON CONFLICT (loan_setting_id) DO NOTHING;

CREATE OR REPLACE FUNCTION public.fn_get_loan_settings()
RETURNS TABLE(loan_period_days integer, max_books integer, fine_rate_per_day numeric, max_renewals integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT s.loan_period_days, s.max_books, s.fine_rate_per_day, s.max_renewals
    FROM tblloan_setting s WHERE s.loan_setting_id = 1;
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_action_loan_setting(INOUT v_out integer, IN p_loan_period_days integer, IN p_max_books integer, IN p_fine_rate_per_day numeric, IN p_max_renewals integer, IN p_action character varying)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_action = 'UPDATE' THEN
        UPDATE tblloan_setting SET
            loan_period_days  = p_loan_period_days,
            max_books         = p_max_books,
            fine_rate_per_day = p_fine_rate_per_day,
            max_renewals      = p_max_renewals,
            updated_at        = now()
        WHERE loan_setting_id = 1;
        v_out := CASE WHEN FOUND THEN 1 ELSE 99 END;
    ELSE
        v_out := 99;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_action_loan_setting', 'SQLSTATE ' || SQLSTATE);
END;$$;

-- Closed days: a specific date, or every week on one day ----------------------

ALTER TABLE public.tblclose_day ADD COLUMN IF NOT EXISTS is_active boolean NOT NULL DEFAULT true;

CREATE OR REPLACE FUNCTION public.fn_get_closed_days()
RETURNS TABLE(close_day_id bigint, close_date date, reason character varying, is_recurring boolean, recurrence_day integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT c.close_day_id, c.close_date, c.reason, c.is_recurring, c.recurrence_day
    FROM tblclose_day c WHERE c.is_active
    ORDER BY c.is_recurring DESC, c.recurrence_day, c.close_date;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_closed_day(p_close_day_id bigint)
RETURNS TABLE(close_day_id bigint, close_date date, reason character varying, is_recurring boolean, recurrence_day integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT c.close_day_id, c.close_date, c.reason, c.is_recurring, c.recurrence_day
    FROM tblclose_day c WHERE c.close_day_id = p_close_day_id AND c.is_active;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_is_closed_day(p_date date)
RETURNS boolean
LANGUAGE plpgsql AS $$
BEGIN
    RETURN EXISTS (
        SELECT 1 FROM tblclose_day c
        WHERE c.is_active
          AND CASE WHEN c.is_recurring THEN c.recurrence_day = EXTRACT(dow FROM p_date)::integer
                   ELSE c.close_date = p_date END);
END;$$;

-- A recurring day has no date and a dated day has no weekday. Duplicates are refused,
-- and at least one weekday must stay open or no due date could ever be found.
CREATE OR REPLACE PROCEDURE public.sp_action_closed_day(INOUT v_out integer, INOUT p_id bigint, IN p_close_date date, IN p_reason character varying, IN p_is_recurring boolean, IN p_recurrence_day integer, IN p_action character varying)
LANGUAGE plpgsql AS $$
DECLARE
    v_date date    := CASE WHEN p_is_recurring THEN NULL ELSE p_close_date END;
    v_day  integer := CASE WHEN p_is_recurring THEN p_recurrence_day ELSE NULL END;
BEGIN
    -- One writer at a time, held until commit, so the checks below cannot race.
    PERFORM pg_advisory_xact_lock(hashtext('sp_action_closed_day'));

    IF p_action = 'DELETE' THEN
        UPDATE tblclose_day SET is_active = false WHERE close_day_id = p_id AND is_active;
        v_out := CASE WHEN FOUND THEN 1 ELSE 99 END;
        RETURN;
    END IF;

    IF p_action IS NULL OR p_action NOT IN ('ADD', 'UPDATE')
       OR p_is_recurring IS NULL
       OR (v_date IS NULL AND v_day IS NULL)
       OR v_day NOT BETWEEN 0 AND 6
       OR EXISTS (
            SELECT 1 FROM tblclose_day c
            WHERE c.is_active
              AND (p_action = 'ADD' OR c.close_day_id <> p_id)
              AND c.is_recurring = p_is_recurring
              AND (c.recurrence_day = v_day OR c.close_date = v_date))
       OR (p_is_recurring AND (
            SELECT count(DISTINCT c.recurrence_day) FROM tblclose_day c
            WHERE c.is_active AND c.is_recurring
              AND (p_action = 'ADD' OR c.close_day_id <> p_id)) >= 6) THEN
        v_out := 99;
    ELSIF p_action = 'ADD' THEN
        INSERT INTO tblclose_day (close_day_id, close_date, reason, is_recurring, recurrence_day)
        VALUES (generate_id('seq_close_day'), v_date, p_reason, p_is_recurring, v_day)
        RETURNING close_day_id INTO p_id;
        v_out := 1;
    ELSE
        UPDATE tblclose_day SET
            close_date     = v_date,
            reason         = p_reason,
            is_recurring   = p_is_recurring,
            recurrence_day = v_day
        WHERE close_day_id = p_id AND is_active;
        v_out := CASE WHEN FOUND THEN 1 ELSE 99 END;
    END IF;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_action_closed_day', 'SQLSTATE ' || SQLSTATE);
END;$$;

COMMIT;
