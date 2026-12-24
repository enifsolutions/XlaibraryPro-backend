-- Sign-in (step S7): lockout, refresh tokens, default roles and "who did it". Safe to run more than once.
-- "Now" is always passed in by the API, in the library's local time.
-- Passwords never reach the database: only BCrypt hashes made by the API.

BEGIN;

-- Tables ----------------------------------------------------------------------

ALTER TABLE public.tbllibrarian ADD COLUMN IF NOT EXISTS failed_attempts integer NOT NULL DEFAULT 0;
ALTER TABLE public.tbllibrarian ADD COLUMN IF NOT EXISTS locked_until timestamp without time zone;

-- Only the SHA-256 of a refresh token is kept. One family is one sign-in.
CREATE TABLE IF NOT EXISTS public.tblrefresh_token (
    token_hash   character varying(64) PRIMARY KEY,
    librarian_id bigint NOT NULL REFERENCES public.tbllibrarian (librarian_id) ON DELETE CASCADE,
    family_id    uuid NOT NULL,
    created_at   timestamp without time zone NOT NULL,
    expires_at   timestamp without time zone NOT NULL,
    used_at      timestamp without time zone,
    revoked_at   timestamp without time zone
);
CREATE INDEX IF NOT EXISTS idx_refresh_token_librarian ON public.tblrefresh_token (librarian_id);
CREATE INDEX IF NOT EXISTS idx_refresh_token_family ON public.tblrefresh_token (family_id);

-- Default roles. A role that already has the name is left as it is.
INSERT INTO public.tblrole (role_name, can_manage_books, can_manage_members, can_waive_fines, can_manage_staff)
SELECT v.name, v.books, v.members, v.waive, v.staff
FROM (VALUES ('Administrator', true, true, true, true),
             ('Librarian', true, true, false, false)) AS v(name, books, members, waive, staff)
WHERE NOT EXISTS (SELECT 1 FROM public.tblrole r WHERE lower(r.role_name) = lower(v.name));

-- Accounts --------------------------------------------------------------------

CREATE OR REPLACE FUNCTION public.fn_get_librarian(p_librarian_id bigint)
RETURNS TABLE(librarian_id bigint, first_name character varying, last_name character varying, email character varying, role_name character varying, is_active boolean, can_manage_books boolean, can_manage_members boolean, can_waive_fines boolean, can_manage_staff boolean)
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT l.librarian_id, l.first_name, l.last_name, l.email, r.role_name, l.is_active,
           COALESCE(r.can_manage_books, false),
           COALESCE(r.can_manage_members, false),
           COALESCE(r.can_waive_fines, false),
           COALESCE(r.can_manage_staff, false)
    FROM tbllibrarian l
    LEFT JOIN tblrole r ON r.role_id = l.role_id
    WHERE l.librarian_id = p_librarian_id;
END;$$;

-- ADD or UPDATE, keyed by email. A new password clears the lock and ends every sign-in.
CREATE OR REPLACE PROCEDURE public.sp_action_librarian(INOUT v_out integer, IN p_first_name character varying, IN p_last_name character varying, IN p_email character varying, IN p_password_hash character varying, IN p_role_name character varying, IN p_is_active boolean, IN p_action character varying)
LANGUAGE plpgsql AS $$
DECLARE
    v_email   character varying := NULLIF(btrim(p_email), '');
    v_role_id bigint;
    v_id      bigint;
BEGIN
    v_out := 99;
    IF p_action IS NULL OR p_action NOT IN ('ADD', 'UPDATE') OR v_email IS NULL OR p_is_active IS NULL
       OR NULLIF(p_password_hash, '') IS NULL OR NULLIF(btrim(p_first_name), '') IS NULL
       OR NULLIF(btrim(p_last_name), '') IS NULL THEN
        RETURN;
    END IF;
    SELECT r.role_id INTO v_role_id FROM tblrole r WHERE lower(r.role_name) = lower(p_role_name);
    IF NOT FOUND THEN
        RETURN;
    END IF;
    SELECT l.librarian_id INTO v_id FROM tbllibrarian l WHERE lower(l.email) = lower(v_email)
    ORDER BY (l.email = v_email) DESC, l.librarian_id LIMIT 1
    FOR NO KEY UPDATE;

    IF p_action = 'ADD' THEN
        IF v_id IS NOT NULL THEN
            RETURN;
        END IF;
        INSERT INTO tbllibrarian (first_name, last_name, email, password_hash, role_id, is_active)
        VALUES (btrim(p_first_name), btrim(p_last_name), v_email, p_password_hash, v_role_id, p_is_active);
    ELSE
        IF v_id IS NULL THEN
            RETURN;
        END IF;
        UPDATE tbllibrarian SET first_name = btrim(p_first_name), last_name = btrim(p_last_name),
            password_hash = p_password_hash, role_id = v_role_id, is_active = p_is_active,
            failed_attempts = 0, locked_until = NULL
        WHERE librarian_id = v_id;
        UPDATE tblrefresh_token SET revoked_at = LOCALTIMESTAMP WHERE librarian_id = v_id AND revoked_at IS NULL;
    END IF;
    v_out := 1;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_action_librarian', 'SQLSTATE ' || SQLSTATE);
END;$$;

-- Sign-in ---------------------------------------------------------------------

-- Counts the attempt BEFORE the password is checked, under a row lock, so that guesses made at
-- the same time cannot get more than five checks. The fifth locks the account for 15 minutes;
-- a right password (sp_complete_login) clears the count. v_out is 99 when no check is allowed.
CREATE OR REPLACE PROCEDURE public.sp_begin_login(INOUT v_out integer, INOUT p_id bigint, INOUT p_password_hash character varying, IN p_email character varying, IN p_now timestamp without time zone)
LANGUAGE plpgsql AS $$
DECLARE
    v_user     public.tbllibrarian%ROWTYPE;
    v_attempts integer;
BEGIN
    v_out := 99;
    p_id := NULL;
    p_password_hash := NULL;
    IF p_now IS NULL THEN
        RETURN;
    END IF;

    SELECT * INTO v_user FROM tbllibrarian l WHERE lower(l.email) = lower(btrim(p_email))
    ORDER BY (l.email = btrim(p_email)) DESC, l.librarian_id LIMIT 1
    FOR NO KEY UPDATE;
    IF NOT FOUND OR NOT v_user.is_active OR COALESCE(v_user.locked_until > p_now, false) THEN
        RETURN;
    END IF;

    -- A lock that has run out starts a new count.
    v_attempts := CASE WHEN v_user.locked_until IS NULL THEN v_user.failed_attempts ELSE 0 END + 1;
    UPDATE tbllibrarian SET
        failed_attempts = v_attempts,
        locked_until    = CASE WHEN v_attempts >= 5 THEN p_now + interval '15 minutes' END
    WHERE librarian_id = v_user.librarian_id;

    p_id := v_user.librarian_id;
    p_password_hash := v_user.password_hash;
    v_out := 1;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    p_id := NULL;
    p_password_hash := NULL;
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_begin_login', 'SQLSTATE ' || SQLSTATE);
END;$$;

CREATE OR REPLACE PROCEDURE public.sp_complete_login(INOUT v_out integer, IN p_id bigint, IN p_now timestamp without time zone)
LANGUAGE plpgsql AS $$
BEGIN
    UPDATE tbllibrarian SET failed_attempts = 0, locked_until = NULL, last_login = p_now
    WHERE librarian_id = p_id AND is_active;
    v_out := CASE WHEN FOUND THEN 1 ELSE 99 END;
END;$$;

-- Refresh tokens --------------------------------------------------------------

-- ISSUE  : p_librarian_id and p_new_hash. Starts a family.
-- ROTATE : p_token_hash and p_new_hash. p_librarian_id returns the owner. A token already used may
--          be used again for 60 seconds (parallel requests); later than that it counts as stolen
--          and the whole family is revoked.
-- REVOKE : p_token_hash and its owner p_librarian_id. Revokes the family (sign-out).
-- Every action locks the librarian first, so that a sign-out and a refresh cannot cross.
CREATE OR REPLACE PROCEDURE public.sp_action_refresh_token(INOUT v_out integer, INOUT p_librarian_id bigint, IN p_token_hash character varying, IN p_new_hash character varying, IN p_now timestamp without time zone, IN p_expires timestamp without time zone, IN p_action character varying)
LANGUAGE plpgsql AS $$
DECLARE
    v_owner  bigint;
    v_active boolean;
    v_token  public.tblrefresh_token%ROWTYPE;
BEGIN
    v_out := 99;
    IF p_action IS NULL OR p_action NOT IN ('ISSUE', 'ROTATE', 'REVOKE') OR p_now IS NULL THEN
        RETURN;
    END IF;

    IF p_action = 'ISSUE' THEN
        v_owner := p_librarian_id;
    ELSE
        SELECT t.librarian_id INTO v_owner FROM tblrefresh_token t WHERE t.token_hash = p_token_hash;
        IF NOT FOUND OR (p_action = 'REVOKE' AND v_owner IS DISTINCT FROM p_librarian_id) THEN
            RETURN;
        END IF;
    END IF;

    SELECT l.is_active INTO v_active FROM tbllibrarian l WHERE l.librarian_id = v_owner FOR NO KEY UPDATE;
    IF NOT FOUND THEN
        RETURN;
    END IF;

    IF p_action = 'ISSUE' THEN
        IF NOT v_active THEN
            RETURN;
        END IF;
        INSERT INTO tblrefresh_token (token_hash, librarian_id, family_id, created_at, expires_at)
        VALUES (p_new_hash, v_owner, gen_random_uuid(), p_now, p_expires);
        v_out := 1;
        RETURN;
    END IF;

    SELECT * INTO v_token FROM tblrefresh_token t WHERE t.token_hash = p_token_hash;
    IF NOT FOUND THEN
        RETURN;
    END IF;

    IF p_action = 'REVOKE' THEN
        UPDATE tblrefresh_token SET revoked_at = p_now WHERE family_id = v_token.family_id AND revoked_at IS NULL;
        v_out := 1;
        RETURN;
    END IF;

    IF v_token.revoked_at IS NOT NULL OR v_token.expires_at <= p_now THEN
        RETURN;
    END IF;
    IF NOT v_active OR COALESCE(v_token.used_at + interval '60 seconds' < p_now, false) THEN
        UPDATE tblrefresh_token SET revoked_at = p_now WHERE family_id = v_token.family_id AND revoked_at IS NULL;
        RETURN;
    END IF;

    UPDATE tblrefresh_token SET used_at = COALESCE(used_at, p_now) WHERE token_hash = p_token_hash;
    INSERT INTO tblrefresh_token (token_hash, librarian_id, family_id, created_at, expires_at)
    VALUES (p_new_hash, v_owner, v_token.family_id, p_now, p_expires);
    p_librarian_id := v_owner;
    v_out := 1;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_action_refresh_token', 'SQLSTATE ' || SQLSTATE);
END;$$;

-- Who did it ------------------------------------------------------------------

-- The API sets xlib.librarian_id on its connection before a loan or fine write. Triggers copy it,
-- so the routines of earlier migrations keep their signatures (they are replayed every time).
CREATE OR REPLACE FUNCTION public.fn_current_librarian()
RETURNS bigint
LANGUAGE plpgsql AS $$
BEGIN
    RETURN (SELECT l.librarian_id FROM tbllibrarian l
            WHERE l.librarian_id = NULLIF(current_setting('xlib.librarian_id', true), '')::bigint);
END;$$;

CREATE OR REPLACE FUNCTION public.trg_fn_record_librarian()
RETURNS trigger
LANGUAGE plpgsql AS $$
DECLARE
    v_id bigint := fn_current_librarian();
BEGIN
    IF v_id IS NULL THEN
        RETURN NEW;
    END IF;
    IF TG_TABLE_NAME = 'tblloan' THEN
        IF TG_OP = 'INSERT' THEN
            NEW.issued_by := v_id;
        ELSIF OLD.return_date IS NULL AND NEW.return_date IS NOT NULL THEN
            NEW.returned_by := v_id;
        END IF;
    ELSIF TG_TABLE_NAME = 'tblrenewal' THEN
        NEW.renewed_by := v_id;
    ELSIF NEW.waived AND NOT OLD.waived THEN
        NEW.waived_by := v_id;
    END IF;
    RETURN NEW;
END;$$;

CREATE OR REPLACE TRIGGER trg_loan_librarian
BEFORE INSERT OR UPDATE OF return_date ON public.tblloan
FOR EACH ROW EXECUTE FUNCTION public.trg_fn_record_librarian();

CREATE OR REPLACE TRIGGER trg_renewal_librarian
BEFORE INSERT ON public.tblrenewal
FOR EACH ROW EXECUTE FUNCTION public.trg_fn_record_librarian();

CREATE OR REPLACE TRIGGER trg_fine_librarian
BEFORE UPDATE OF waived ON public.tblfine
FOR EACH ROW EXECUTE FUNCTION public.trg_fn_record_librarian();

COMMIT;
