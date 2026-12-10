-- MI PULPERIA DE BARRIO
-- Proteccion adicional de reservas - Segundo entregable

BEGIN;

SET LOCAL search_path TO user_12;

CREATE OR REPLACE FUNCTION mp_bloquear_truncate_reservas()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    RAISE EXCEPTION
        'No se permite vaciar el historial de reservas.';
END;
$$;

DROP TRIGGER IF EXISTS trg_mp_reservas_no_truncate
ON mp_reservas;

CREATE TRIGGER trg_mp_reservas_no_truncate
BEFORE TRUNCATE ON mp_reservas
FOR EACH STATEMENT
EXECUTE FUNCTION mp_bloquear_truncate_reservas();

COMMIT;
