-- Book copies (step S3). Safe to run more than once, also on a loaded database.
-- Copies are never removed: DELETE marks the row inactive and the barcode stays reserved.
-- Only a loan may set the status 'Issued'.

BEGIN;

-- Barcode uniqueness ----------------------------------------------------------

-- The live schema already has this constraint. Where it is missing, later duplicates
-- are renamed (the row with the lowest ID keeps the barcode) so that it can be added.
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint
                   WHERE conname = 'tblbook_copies_barcode_id_key'
                     AND conrelid = 'public.tblbook_copies'::regclass) THEN
        UPDATE public.tblbook_copies bc
        SET barcode_id = left(bc.barcode_id, 75) || '-DUP-' || bc.book_copies_id
        WHERE EXISTS (SELECT 1 FROM public.tblbook_copies o
                      WHERE o.barcode_id = bc.barcode_id AND o.book_copies_id < bc.book_copies_id);
        ALTER TABLE public.tblbook_copies ADD CONSTRAINT tblbook_copies_barcode_id_key UNIQUE (barcode_id);
    END IF;
END$$;

-- The older procedure stored barcodes untrimmed, which a scan cannot find. A value is
-- trimmed only where no other row holds it; of several padded copies the lowest ID wins.
UPDATE public.tblbook_copies bc
SET barcode_id = btrim(bc.barcode_id)
WHERE bc.barcode_id <> btrim(bc.barcode_id)
  AND btrim(bc.barcode_id) <> ''
  AND NOT EXISTS (SELECT 1 FROM public.tblbook_copies o
                  WHERE o.book_copies_id <> bc.book_copies_id
                    AND btrim(o.barcode_id) = btrim(bc.barcode_id)
                    AND (o.barcode_id = btrim(o.barcode_id) OR o.book_copies_id < bc.book_copies_id));

-- Copy statuses ---------------------------------------------------------------

INSERT INTO public.tblbook_status (book_status_id, book_status)
SELECT generate_id('seq_book_status'), v.name
FROM (VALUES ('Available'), ('Issued'), ('Damaged')) AS v(name)
WHERE NOT EXISTS (SELECT 1 FROM public.tblbook_status s WHERE lower(s.book_status) = lower(v.name));

-- Reads -----------------------------------------------------------------------

CREATE OR REPLACE VIEW public.vw_book_copy AS
SELECT bc.book_copies_id,
       bc.barcode_id AS barcode,
       bc.book_id,
       b.title       AS book_title,
       bt.book_type,
       bc.book_status_id,
       bs.book_status,
       bc.shelf_type_id,
       st.shelf_type,
       bc.shelf_location,
       bc.acquisition_date,
       bc.purchase_price,
       bc.condition,
       bc.notes,
       bc.is_active,
       b.is_active   AS book_is_active,
       EXISTS (SELECT 1 FROM public.tblloan l
               WHERE l.book_copies_id = bc.book_copies_id AND l.return_date IS NULL) AS has_open_loan
FROM public.tblbook_copies bc
JOIN public.tblbook b             ON b.book_id         = bc.book_id
LEFT JOIN public.tblbook_type bt  ON bt.book_type_id   = b.book_type_id
LEFT JOIN public.tblbook_status bs ON bs.book_status_id = bc.book_status_id
LEFT JOIN public.tblshelf_type st ON st.shelf_type_id  = bc.shelf_type_id;

-- 0002 recreates the next two on every replay, so they are dropped first.
DROP FUNCTION IF EXISTS public.fn_get_book_copies(bigint);
DROP FUNCTION IF EXISTS public.fn_get_copy_by_barcode(character varying);

CREATE OR REPLACE FUNCTION public.fn_get_all_book_copies()
RETURNS SETOF public.vw_book_copy
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT * FROM vw_book_copy v WHERE v.is_active AND v.book_is_active
    ORDER BY v.barcode;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_book_copies(p_book_id bigint)
RETURNS SETOF public.vw_book_copy
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT * FROM vw_book_copy v WHERE v.book_id = p_book_id AND v.is_active AND v.book_is_active
    ORDER BY v.barcode;
END;$$;

CREATE OR REPLACE FUNCTION public.fn_get_book_copy(p_book_copies_id bigint)
RETURNS SETOF public.vw_book_copy
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT * FROM vw_book_copy v WHERE v.book_copies_id = p_book_copies_id AND v.is_active AND v.book_is_active;
END;$$;

-- Returns withdrawn copies too, so that a barcode is never issued twice.
CREATE OR REPLACE FUNCTION public.fn_get_copy_by_barcode(p_barcode character varying)
RETURNS SETOF public.vw_book_copy
LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT * FROM vw_book_copy v WHERE v.barcode = btrim(p_barcode);
END;$$;

-- Writes ----------------------------------------------------------------------

-- 0002 recreates the old signature on every replay.
DROP PROCEDURE IF EXISTS public.sp_action_book_copy(integer, bigint, bigint, character varying, bigint, bigint, character varying, date, character varying, text, character varying);

-- The book and the barcode of a copy are fixed once it has been added.
CREATE OR REPLACE PROCEDURE public.sp_action_book_copy(INOUT v_out integer, INOUT p_id bigint, IN p_book_id bigint, IN p_barcode character varying, IN p_book_status_id bigint, IN p_shelf_type_id bigint, IN p_shelf_location character varying, IN p_acquisition_date date, IN p_purchase_price numeric, IN p_condition character varying, IN p_notes text, IN p_action character varying)
LANGUAGE plpgsql AS $$
DECLARE
    v_barcode   character varying := NULLIF(btrim(p_barcode), '');
    v_old       public.tblbook_copies%ROWTYPE;
    v_issued    boolean;
    v_open_loan boolean;
BEGIN
    v_out := 99;

    SELECT lower(s.book_status) = 'issued' INTO v_issued
    FROM tblbook_status s WHERE s.book_status_id = p_book_status_id;

    IF p_action = 'ADD' THEN
        IF v_barcode IS NULL OR v_issued IS DISTINCT FROM false
           OR NOT EXISTS (SELECT 1 FROM tblbook b WHERE b.book_id = p_book_id AND b.is_active) THEN
            RETURN;
        END IF;
        INSERT INTO tblbook_copies (book_copies_id, book_id, barcode_id, book_status_id, shelf_type_id,
            shelf_location, acquisition_date, purchase_price, condition, notes)
        VALUES (generate_id('seq_book_copies'), p_book_id, v_barcode, p_book_status_id, p_shelf_type_id,
            p_shelf_location, p_acquisition_date, p_purchase_price, p_condition, p_notes)
        RETURNING book_copies_id INTO p_id;
        v_out := 1;
        RETURN;
    END IF;

    IF p_action IS NULL OR p_action NOT IN ('UPDATE', 'DELETE') THEN
        RETURN;
    END IF;

    -- Locked until commit, so a loan cannot be opened between the checks and the write.
    SELECT * INTO v_old FROM tblbook_copies c WHERE c.book_copies_id = p_id AND c.is_active FOR UPDATE;
    IF NOT FOUND THEN
        RETURN;
    END IF;
    v_open_loan := EXISTS (SELECT 1 FROM tblloan l WHERE l.book_copies_id = p_id AND l.return_date IS NULL);

    IF p_action = 'DELETE' THEN
        IF v_open_loan THEN
            RETURN;
        END IF;
        UPDATE tblbook_copies SET is_active = false WHERE book_copies_id = p_id;
    ELSE
        IF v_issued IS NULL
           OR (v_barcode IS NOT NULL AND v_barcode IS DISTINCT FROM btrim(v_old.barcode_id))
           OR (p_book_status_id IS DISTINCT FROM v_old.book_status_id AND (v_issued OR v_open_loan)) THEN
            RETURN;
        END IF;
        UPDATE tblbook_copies SET
            book_status_id   = p_book_status_id,
            shelf_type_id    = p_shelf_type_id,
            shelf_location   = p_shelf_location,
            acquisition_date = p_acquisition_date,
            purchase_price   = p_purchase_price,
            condition        = p_condition,
            notes            = p_notes
        WHERE book_copies_id = p_id;
    END IF;
    v_out := 1;
EXCEPTION WHEN OTHERS THEN
    v_out := 99;
    INSERT INTO tblerror_log (err_date, procedure, error)
    VALUES (NOW(), 'sp_action_book_copy', 'SQLSTATE ' || SQLSTATE);
END;$$;

COMMIT;
