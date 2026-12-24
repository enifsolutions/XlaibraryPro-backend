-- Loan list paging and search (step S8). Safe to run more than once. New functions only:
-- fn_get_loans (0006) is unchanged and still reads a single loan.

BEGIN;

-- One page of loans. p_status is NULL (all), 'active' (open, not overdue), 'overdue' or 'returned'.
-- p_search matches the member name, book title or barcode as plain text (no wildcards).
-- A page past the end gives the last page. total_count is the number of matching loans.
-- The member's phone is filled in for 'overdue' only; the API drops it except on the overdue list.
CREATE OR REPLACE FUNCTION public.fn_get_loans_page(p_today date, p_status text, p_search text, p_page integer, p_page_size integer)
RETURNS TABLE(loan_id bigint, entrance_id bigint, member_name text, member_phone character varying, book_copies_id bigint, barcode character varying, book_title character varying, issue_date date, due_date date, return_date date, loan_status text, renewal_count integer, max_renewals integer, is_overdue boolean, days_overdue integer, total_count bigint)
LANGUAGE plpgsql AS $$
DECLARE
    v_term  text    := lower(NULLIF(btrim(p_search), ''));
    v_size  integer := GREATEST(COALESCE(p_page_size, 1), 1);
    v_page  bigint  := GREATEST(COALESCE(p_page, 1), 1);
    v_total bigint;
BEGIN
    SELECT count(*) INTO v_total
    FROM tblloan l
    JOIN tblmember m      ON m.entrance_id    = l.entrance_id
    JOIN tblbook_copies c ON c.book_copies_id = l.book_copies_id
    JOIN tblbook b        ON b.book_id        = c.book_id
    WHERE (p_status IS NULL
           OR (p_status = 'returned' AND l.return_date IS NOT NULL)
           OR (p_status = 'overdue'  AND l.return_date IS NULL AND l.due_date::date < p_today)
           OR (p_status = 'active'   AND l.return_date IS NULL AND l.due_date::date >= p_today))
      AND (v_term IS NULL
           OR position(v_term IN lower(concat_ws(' ', m.first_name, m.middle_name, m.last_name))) > 0
           OR position(v_term IN lower(b.title)) > 0
           OR position(v_term IN lower(c.barcode_id)) > 0);

    v_page := LEAST(v_page, GREATEST((v_total + v_size - 1) / v_size, 1));

    RETURN QUERY
    SELECT l.loan_id,
           l.entrance_id,
           concat_ws(' ', m.first_name, m.middle_name, m.last_name),
           CASE WHEN p_status = 'overdue' THEN m.phone_primary END,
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
                THEN fn_open_days_between(l.due_date::date, p_today) ELSE 0 END,
           v_total
    FROM tblloan l
    JOIN tblmember m      ON m.entrance_id    = l.entrance_id
    JOIN tblbook_copies c ON c.book_copies_id = l.book_copies_id
    JOIN tblbook b        ON b.book_id        = c.book_id
    WHERE (p_status IS NULL
           OR (p_status = 'returned' AND l.return_date IS NOT NULL)
           OR (p_status = 'overdue'  AND l.return_date IS NULL AND l.due_date::date < p_today)
           OR (p_status = 'active'   AND l.return_date IS NULL AND l.due_date::date >= p_today))
      AND (v_term IS NULL
           OR position(v_term IN lower(concat_ws(' ', m.first_name, m.middle_name, m.last_name))) > 0
           OR position(v_term IN lower(b.title)) > 0
           OR position(v_term IN lower(c.barcode_id)) > 0)
    ORDER BY (l.return_date IS NOT NULL), l.due_date, l.loan_id
    LIMIT v_size OFFSET (v_page - 1) * v_size;
END;$$;

-- The figures on the loans and overdue pages, over every loan.
CREATE OR REPLACE FUNCTION public.fn_get_loan_summary(p_today date)
RETURNS TABLE(total_loans integer, active_loans integer, overdue_loans integer, returned_loans integer, overdue_members integer, overdue_days integer, max_days_overdue integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    WITH loans AS (
        SELECT l.entrance_id AS member_id,
               l.return_date IS NOT NULL AS returned,
               l.return_date IS NULL AND l.due_date::date < p_today AS late,
               CASE WHEN l.return_date IS NULL AND l.due_date::date < p_today
                    THEN fn_open_days_between(l.due_date::date, p_today) ELSE 0 END AS days
        FROM tblloan l
    )
    SELECT count(*)::integer,
           count(*) FILTER (WHERE NOT x.returned AND NOT x.late)::integer,
           count(*) FILTER (WHERE x.late)::integer,
           count(*) FILTER (WHERE x.returned)::integer,
           count(DISTINCT x.member_id) FILTER (WHERE x.late)::integer,
           COALESCE(sum(x.days), 0)::integer,
           COALESCE(max(x.days), 0)::integer
    FROM loans x;
END;$$;

COMMIT;
