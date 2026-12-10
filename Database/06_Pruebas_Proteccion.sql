-- MI PULPERIA DE BARRIO
-- Pruebas de proteccion del historial

BEGIN;

SET LOCAL search_path TO user_12;
SET LOCAL lock_timeout = '5s';

DO $$
DECLARE
    prueba RECORD;
    v_ingreso INTEGER;
    v_reserva INTEGER;
BEGIN
    SELECT MIN(id_ingreso)
    INTO v_ingreso
    FROM mp_ingresos;

    SELECT MIN(id_reserva)
    INTO v_reserva
    FROM mp_reservas;

    IF v_ingreso IS NULL OR v_reserva IS NULL THEN
        RAISE EXCEPTION
            'No existen registros para realizar las pruebas.';
    END IF;

    FOR prueba IN
        SELECT *
        FROM (VALUES
            (
                'UPDATE ingresos',
                format(
                    'UPDATE mp_ingresos SET cantidad = 999 WHERE id_ingreso = %s',
                    v_ingreso
                ),
                'Operacion no permitida: los ingresos de inventario son inmutables.'
            ),
            (
                'DELETE ingresos',
                format(
                    'DELETE FROM mp_ingresos WHERE id_ingreso = %s',
                    v_ingreso
                ),
                'Operacion no permitida: los ingresos de inventario son inmutables.'
            ),
            (
                'TRUNCATE ingresos',
                'TRUNCATE TABLE mp_ingresos',
                'Operacion no permitida: los ingresos de inventario son inmutables.'
            ),
            (
                'UPDATE reservas',
                format(
                    'UPDATE mp_reservas SET cantidad = 999 WHERE id_reserva = %s',
                    v_reserva
                ),
                'Modificacion de reserva no permitida.'
            ),
            (
                'DELETE reservas',
                format(
                    'DELETE FROM mp_reservas WHERE id_reserva = %s',
                    v_reserva
                ),
                'No se permite eliminar reservas.'
            ),
            (
                'TRUNCATE reservas',
                'TRUNCATE TABLE mp_reservas',
                'No se permite vaciar el historial de reservas.'
            )
        ) AS p(nombre, comando, mensaje)
    LOOP
        BEGIN
            EXECUTE prueba.comando;

            RAISE EXCEPTION USING
                ERRCODE = 'P0002',
                MESSAGE = 'La operacion no fue bloqueada.';

        EXCEPTION
            WHEN OTHERS THEN
                IF SQLSTATE = 'P0001'
                   AND SQLERRM = prueba.mensaje THEN

                    RAISE NOTICE
                        'PRUEBA EXITOSA: % bloqueado',
                        prueba.nombre;
                ELSE
                    RAISE WARNING
                        'PRUEBA NO SUPERADA: % - %',
                        prueba.nombre,
                        SQLERRM;
                END IF;
        END;
    END LOOP;
END;
$$;

ROLLBACK;
