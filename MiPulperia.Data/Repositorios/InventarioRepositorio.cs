using MiPulperia.Model;
using Npgsql;

namespace MiPulperia.Data.Repositorios;

public class InventarioRepositorio
{
    private readonly ConexionPostgres _conexion;

    public InventarioRepositorio(
        ConexionPostgres conexion)
    {
        _conexion = conexion;
    }

    public async Task<List<Existencia>> ListarAsync()
    {
        var existencias = new List<Existencia>();

        await using var conexion =
            _conexion.CrearConexion();

        await conexion.OpenAsync();

        const string sql = """
            SELECT id_inventario,
                   id_sucursal,
                   sucursal,
                   id_producto,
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
            """;

        await using var comando =
            new NpgsqlCommand(sql, conexion);

        await using var lector =
            await comando.ExecuteReaderAsync();

        while (await lector.ReadAsync())
        {
            existencias.Add(new Existencia
            {
                IdInventario = lector.GetInt32(0),
                IdSucursal = lector.GetInt32(1),
                Sucursal = lector.GetString(2),
                IdProducto = lector.GetInt32(3),
                CodigoProducto = lector.GetString(4),
                Producto = lector.GetString(5),
                Precio = lector.GetDecimal(6),
                ExistenciaMinima = lector.GetInt32(7),
                TotalIngresado = lector.GetInt64(8),
                TotalReservado = lector.GetInt64(9),
                TotalComprado = lector.GetInt64(10),
                Disponible = lector.GetInt64(11)
            });
        }

        return existencias;
    }
}