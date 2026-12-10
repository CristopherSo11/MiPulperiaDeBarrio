
-- MI PULPERIA DE BARRIO
-- Segundo entregable
-- Ampliacion del catalogo y datos de demostracion

BEGIN;

SET LOCAL search_path TO user_12;

-- Evitar ejecuciones simultaneas de este script
SELECT pg_advisory_xact_lock(1207);

-- ==========================================
-- 1. NUEVOS PRODUCTOS
-- ==========================================

INSERT INTO mp_productos
(
    codigo,
    nombre,
    descripcion,
    precio,
    atributos,
    maximo_reserva,
    horas_reserva,
    existencia_minima
)
VALUES
(
    'FRI-001',
    'Frijoles negros 900 g',
    'Frijoles negros seleccionados',
    1450,
    '{"categoria":"Alimentos","peso":"900 g","tipo":"Negro","origen":"Costa Rica"}',
    5, 24, 3
),
(
    'AZU-001',
    'Azucar 1 kg',
    'Azucar blanca refinada',
    950,
    '{"categoria":"Alimentos","peso":"1 kg","tipo":"Blanca"}',
    5, 24, 3
),
(
    'ACE-001',
    'Aceite vegetal 900 ml',
    'Aceite vegetal para cocinar',
    1850,
    '{"categoria":"Alimentos","contenido":"900 ml","tipo":"Vegetal"}',
    3, 24, 2
),
(
    'PAS-001',
    'Pasta espagueti 250 g',
    'Pasta de trigo tipo espagueti',
    650,
    '{"categoria":"Alimentos","peso":"250 g","ingrediente":"Trigo"}',
    6, 24, 3
),
(
    'LEC-001',
    'Leche entera 1 L',
    'Leche entera pasteurizada',
    1100,
    '{"categoria":"Bebidas","contenido":"1 L","tipo":"Entera","refrigeracion":true}',
    4, 12, 3
),
(
    'JUG-001',
    'Jugo de naranja 1 L',
    'Bebida de naranja',
    1350,
    '{"categoria":"Bebidas","contenido":"1 L","sabor":"Naranja","refrigeracion":true}',
    3, 12, 2
),
(
    'REF-001',
    'Coca-Cola 2 L',
    'Bebida gaseosa sabor cola',
    1750,
    '{"categoria":"Bebidas","marca":"Coca-Cola","contenido":"2 L","gasificada":true}',
    4, 24, 3
),
(
    'AGU-001',
    'Agua embotellada 600 ml',
    'Agua potable sin gas',
    550,
    '{"categoria":"Bebidas","contenido":"600 ml","gasificada":false}',
    6, 1, 2
),
(
    'DET-001',
    'Detergente 1 kg',
    'Detergente en polvo para ropa',
    2850,
    '{"categoria":"Limpieza","peso":"1 kg","presentacion":"Polvo","aroma":"Lavanda"}',
    3, 48, 2
),
(
    'JAB-001',
    'Jabon para platos 500 ml',
    'Jabon liquido desengrasante',
    1250,
    '{"categoria":"Limpieza","contenido":"500 ml","aroma":"Limon","presentacion":"Liquido"}',
    3, 48, 2
),
(
    'PAP-001',
    'Papel higienico 4 rollos',
    'Papel higienico de doble hoja',
    2100,
    '{"categoria":"Hogar","rollos":4,"capas":2,"color":"Blanco"}',
    4, 48, 3
),
(
    'CLO-001',
    'Cloro 1 L',
    'Cloro de uso domestico',
    850,
    '{"categoria":"Limpieza","contenido":"1 L","uso":"Domestico"}',
    3, 24, 2
),
(
    'CAM-001',
    'Camiseta basica negra',
    'Camiseta de algodon para adulto',
    6500,
    '{"categoria":"Ropa","color":"Negro","talla":"M","material":"Algodon"}',
    2, 48, 1
),
(
    'DEN-001',
    'Pasta dental 100 ml',
    'Crema dental sabor menta',
    1650,
    '{"categoria":"Cuidado personal","contenido":"100 ml","sabor":"Menta","fluor":true}',
    3, 24, 2
),
(
    'CHA-001',
    'Champu 400 ml',
    'Champu para uso diario',
    3450,
    '{"categoria":"Cuidado personal","contenido":"400 ml","tipo_cabello":"Normal"}',
    2, 48, 2
)
ON CONFLICT (codigo) DO NOTHING;


-- ==========================================
-- 2. INVENTARIOS POR SUCURSAL
-- ==========================================

INSERT INTO mp_inventarios
(
    id_sucursal,
    id_producto
)
SELECT
    s.id_sucursal,
    p.id_producto
FROM mp_sucursales s
CROSS JOIN mp_productos p
WHERE s.nombre IN
(
    'Pulperia Cartago',
    'Pulperia San Jose',
    'Pulperia Heredia'
)
AND p.codigo IN
(
    'FRI-001', 'AZU-001', 'ACE-001',
    'PAS-001', 'LEC-001', 'JUG-001',
    'REF-001', 'AGU-001', 'DET-001',
    'JAB-001', 'PAP-001', 'CLO-001',
    'CAM-001', 'DEN-001', 'CHA-001'
)
ON CONFLICT (id_sucursal, id_producto)
DO NOTHING;


-- ==========================================
-- 3. INGRESOS DE INVENTARIO
-- ==========================================

WITH cantidades AS
(
    SELECT *
    FROM
    (
        VALUES
        -- Codigo, Cartago, San Jose, Heredia

        ('FRI-001', 35, 25, 18),
        ('AZU-001', 40, 30, 20),
        ('ACE-001',  2, 18, 12),
        ('PAS-001', 30, 22, 15),
        ('LEC-001', 25, 20, 14),
        ('JUG-001', 18, 12,  8),
        ('REF-001', 30, 25, 20),
        ('AGU-001', 50, 40, 30),
        ('DET-001',  3, 15, 10),
        ('JAB-001', 20, 15, 12),
        ('PAP-001', 24, 18, 15),
        ('CLO-001', 16, 12,  0),
        ('CAM-001', 10,  6,  4),
        ('DEN-001', 20, 15, 10),
        ('CHA-001', 12,  8,  6)

    ) AS datos
    (
        codigo,
        cartago,
        san_jose,
        heredia
    )
),
ingresos_demo AS
(
    SELECT
        i.id_inventario,
        p.codigo,
        s.id_sucursal,

        CASE s.nombre
            WHEN 'Pulperia Cartago'
                THEN c.cartago
            WHEN 'Pulperia San Jose'
                THEN c.san_jose
            WHEN 'Pulperia Heredia'
                THEN c.heredia
        END AS cantidad,

        CONCAT(
            'DEMO-E2-',
            p.codigo,
            '-S',
            s.id_sucursal
        ) AS referencia

    FROM mp_inventarios i

    INNER JOIN mp_productos p
        ON p.id_producto = i.id_producto

    INNER JOIN mp_sucursales s
        ON s.id_sucursal = i.id_sucursal

    INNER JOIN cantidades c
        ON c.codigo = p.codigo

    WHERE s.nombre IN
    (
        'Pulperia Cartago',
        'Pulperia San Jose',
        'Pulperia Heredia'
    )
)

INSERT INTO mp_ingresos
(
    id_inventario,
    cantidad,
    referencia
)
SELECT
    d.id_inventario,
    d.cantidad,
    d.referencia
FROM ingresos_demo d
WHERE d.cantidad > 0

AND NOT EXISTS
(
    SELECT 1
    FROM mp_ingresos ingreso
    WHERE ingreso.id_inventario = d.id_inventario
    AND ingreso.referencia = d.referencia
);

COMMIT;


-- ==========================================
-- 4. VERIFICACION DE RESULTADOS
-- ==========================================

SELECT
    COUNT(*) AS total_productos
FROM user_12.mp_productos;

SELECT
    COUNT(*) AS total_inventarios
FROM user_12.mp_inventarios;

SELECT
    COUNT(*) AS ingresos_demostracion,
    SUM(cantidad) AS unidades_ingresadas
FROM user_12.mp_ingresos
WHERE referencia LIKE 'DEMO-E2-%';

SELECT
    sucursal,
    codigo_producto,
    producto,
    precio,
    existencia_minima,
    total_ingresado,
    total_reservado,
    total_comprado,
    disponible
FROM user_12.mp_vw_existencias
ORDER BY sucursal, producto;
