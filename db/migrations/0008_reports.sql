-- Reports and dashboard (step S6): read functions only. Safe to run more than once.
-- "Today" is always passed in by the API, in the library's local time.
-- Changing a signature or a result column later needs DROP FUNCTION first.

BEGIN;

-- One row of headline figures. Copies and books that were removed are not counted.
CREATE OR REPLACE FUNCTION public.fn_get_library_summary(p_today date)
RETURNS TABLE(total_books integer, total_copies integer, issued_copies integer, total_members integer, active_members integer, active_loans integer, overdue_loans integer, pending_fine_amount numeric, pending_fine_count integer, loans_this_month integer, loans_last_month integer, fines_collected_this_month numeric, fines_collected_last_month numeric)
LANGUAGE plpgsql AS $$
DECLARE
    v_month date := date_trunc('month', p_today)::date;
    v_last  date := (date_trunc('month', p_today) - interval '1 month')::date;
    v_next  date := (date_trunc('month', p_today) + interval '1 month')::date;
BEGIN
    RETURN QUERY
    SELECT
        (SELECT count(*)::integer FROM tblbook b WHERE b.is_active),
        (SELECT count(*)::integer FROM tblbook_copies c JOIN tblbook b ON b.book_id = c.book_id
          WHERE c.is_active AND b.is_active),
        (SELECT count(*)::integer FROM tblloan l
           JOIN tblbook_copies c ON c.book_copies_id = l.book_copies_id
           JOIN tblbook b ON b.book_id = c.book_id
          WHERE l.return_date IS NULL AND c.is_active AND b.is_active),
        (SELECT count(*)::integer FROM tblmember),
        (SELECT count(*)::integer FROM tblmember m
           JOIN tblmember_status s ON s.member_status_id = m.member_status_id
          WHERE lower(s.status) = 'active'),
        (SELECT count(*)::integer FROM tblloan l WHERE l.return_date IS NULL),
        (SELECT count(*)::integer FROM tblloan l WHERE l.return_date IS NULL AND l.due_date::date < p_today),
        (SELECT COALESCE(sum(f.fine_amount), 0) FROM tblfine f WHERE NOT f.waived AND f.payment_date IS NULL),
        (SELECT count(*)::integer FROM tblfine f WHERE NOT f.waived AND f.payment_date IS NULL),
        (SELECT count(*)::integer FROM tblloan l WHERE l.issue_date >= v_month AND l.issue_date < v_next),
        (SELECT count(*)::integer FROM tblloan l WHERE l.issue_date >= v_last AND l.issue_date < v_month),
        (SELECT COALESCE(sum(f.amount_paid), 0) FROM tblfine f WHERE f.payment_date >= v_month AND f.payment_date < v_next),
        (SELECT COALESCE(sum(f.amount_paid), 0) FROM tblfine f WHERE f.payment_date >= v_last AND f.payment_date < v_month);
END;$$;

-- The last p_months calendar months, ending with the month of p_today; empty months are zero.
-- Collected: paid in that month. Pending: raised by a return in that month and still unpaid.
CREATE OR REPLACE FUNCTION public.fn_get_monthly_activity(p_today date, p_months integer)
RETURNS TABLE(month_start date, loans integer, returns integer, fines_collected numeric, fines_pending numeric)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT m.first_day,
           (SELECT count(*)::integer FROM tblloan l
             WHERE l.issue_date >= m.first_day AND l.issue_date < m.next_first),
           (SELECT count(*)::integer FROM tblloan l
             WHERE l.return_date >= m.first_day AND l.return_date < m.next_first),
           (SELECT COALESCE(sum(f.amount_paid), 0) FROM tblfine f
             WHERE f.payment_date >= m.first_day AND f.payment_date < m.next_first),
           (SELECT COALESCE(sum(f.fine_amount), 0) FROM tblfine f
              JOIN tblloan l ON l.loan_id = f.loan_id
             WHERE NOT f.waived AND f.payment_date IS NULL
               AND l.return_date >= m.first_day AND l.return_date < m.next_first)
    FROM (SELECT (date_trunc('month', p_today) - make_interval(months => g.n))::date AS first_day,
                 (date_trunc('month', p_today) - make_interval(months => g.n - 1))::date AS next_first
          FROM generate_series(0, p_months - 1) AS g(n)) m
    ORDER BY m.first_day;
END;$$;

-- Catalogue titles (not copies) per book type.
CREATE OR REPLACE FUNCTION public.fn_get_books_by_type()
RETURNS TABLE(book_type character varying, book_count integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT COALESCE(t.book_type, 'Not set')::character varying, count(*)::integer
    FROM tblbook b
    LEFT JOIN tblbook_type t ON t.book_type_id = b.book_type_id
    WHERE b.is_active
    GROUP BY 1
    ORDER BY 2 DESC, 1;
END;$$;

-- Most borrowed titles by loans issued from p_from up to p_today. Removed books keep their history.
CREATE OR REPLACE FUNCTION public.fn_get_top_books(p_from date, p_today date, p_limit integer)
RETURNS TABLE(book_id bigint, book_title character varying, loan_count integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT b.book_id, b.title, count(*)::integer
    FROM tblloan l
    JOIN tblbook_copies c ON c.book_copies_id = l.book_copies_id
    JOIN tblbook b ON b.book_id = c.book_id
    WHERE l.issue_date >= p_from AND l.issue_date < p_today + 1
    GROUP BY b.book_id, b.title
    ORDER BY 3 DESC, 2, 1
    LIMIT p_limit;
END;$$;

-- The dashboard's short lists: the newest loans, or the longest overdue ones.
CREATE OR REPLACE FUNCTION public.fn_get_dashboard_loans(p_today date, p_overdue_only boolean, p_limit integer)
RETURNS TABLE(loan_id bigint, member_name text, book_title character varying, due_date date, loan_status text, days_overdue integer)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT l.loan_id,
           concat_ws(' ', m.first_name, m.middle_name, m.last_name),
           b.title,
           l.due_date::date,
           CASE WHEN l.return_date IS NOT NULL THEN 'Returned'
                WHEN l.due_date::date < p_today THEN 'Overdue'
                ELSE 'Active' END,
           CASE WHEN l.return_date IS NULL AND l.due_date::date < p_today
                THEN fn_open_days_between(l.due_date::date, p_today) ELSE 0 END
    FROM tblloan l
    JOIN tblmember m      ON m.entrance_id    = l.entrance_id
    JOIN tblbook_copies c ON c.book_copies_id = l.book_copies_id
    JOIN tblbook b        ON b.book_id        = c.book_id
    WHERE NOT p_overdue_only OR (l.return_date IS NULL AND l.due_date::date < p_today)
    ORDER BY CASE WHEN p_overdue_only THEN l.due_date END,
             CASE WHEN NOT p_overdue_only THEN l.issue_date END DESC,
             l.loan_id DESC
    LIMIT p_limit;
END;$$;

COMMIT;
