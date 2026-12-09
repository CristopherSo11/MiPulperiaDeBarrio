using MiPulperia.Model;
using Npgsql;

namespace MiPulperia.Data.Repositorios;

public class IngresoRepositorio
{
    private readonly ConexionPostgres _conexion;

    public IngresoRepositorio(
        ConexionPostgres conexion)
    {
        _conexion = conexion;
    }

    public async Task<List<Ingreso>> ListarAsync()
    {
        var ingresos = new List<Ingreso>();

        await using var conexion =
            _conexion.CrearConexion();

        await conexion.OpenAsync();

        const string sql = """
            SELECT i.id_ingreso,
                   i.id_inventario,
                   i.cantidad,
                   i.fecha_ingreso,
                   i.referencia,
                   s.nombre,
                   p.nombre
            FROM user_12.mp_ingresos i
            INNER JOIN user_12.mp_inventarios inv
                ON inv.id_inventario = i.id_inventario
            INNER JOIN user_12.mp_sucursales s
                ON s.id_sucursal = inv.id_sucursal
            INNER JOIN user_12.mp_productos p
                ON p.id_producto = inv.id_producto
            ORDER BY i.fecha_ingreso DESC,
                     i.id_ingreso DESC;
            """;

        await using var comando =
            new NpgsqlCommand(sql, conexion);

        await using var lector =
            await comando.ExecuteReaderAsync();

        while (await lector.ReadAsync())
        {
            ingresos.Add(new Ingreso
            {
                IdIngreso = lector.GetInt32(0),
                IdInventario = lector.GetInt32(1),
                Cantidad = lector.GetInt32(2),
                FechaIngreso = lector.GetDateTime(3),

                Referencia = lector.IsDBNull(4)
                    ? null
                    : lector.GetString(4),

                Sucursal = lector.GetString(5),
                Producto = lector.GetString(6)
            });
        }

        return ingresos;
    }

    public async Task<int> RegistrarAsync(Ingreso ingreso)
    {
        if (ingreso.Cantidad <= 0)
        {
            throw new ArgumentException(
                "La cantidad debe ser mayor que cero.");
        }

        await using var conexion =
            _conexion.CrearConexion();

        await conexion.OpenAsync();

        const string sql = """
            INSERT INTO user_12.mp_ingresos
            (
                id_inventario,
                cantidad,
                fecha_ingreso,
                referencia
            )
            VALUES
            (
                @id_inventario,
                @cantidad,
                NOW(),
                @referencia
            )
            RETURNING id_ingreso;
            """;

        await using var comando =
            new NpgsqlCommand(sql, conexion);

        comando.Parameters.AddWithValue(
            "id_inventario", ingreso.IdInventario);

        comando.Parameters.AddWithValue(
            "cantidad", ingreso.Cantidad);

        comando.Parameters.Add(
            "referencia",
            NpgsqlTypes.NpgsqlDbType.Varchar
        ).Value = (object?)ingreso.Referencia ?? DBNull.Value;

        var resultado =
            await comando.ExecuteScalarAsync();

        return Convert.ToInt32(resultado);
    }
}