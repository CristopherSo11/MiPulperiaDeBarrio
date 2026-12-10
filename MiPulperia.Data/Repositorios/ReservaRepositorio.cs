using MiPulperia.Model;
using Npgsql;
using System.Data;

namespace MiPulperia.Data.Repositorios;

public class ReservaRepositorio
{
    private readonly ConexionPostgres _conexion;

    public ReservaRepositorio(ConexionPostgres conexion)
    {
        _conexion = conexion;
    }

    public async Task<List<Reserva>> ListarAsync(
    int? idCliente = null)
    {
        var reservas = new List<Reserva>();

        await using var conexion =
            _conexion.CrearConexion();

        await conexion.OpenAsync();

        const string sql = """
            SELECT r.id_reserva,
                   r.id_inventario,
                   r.id_cliente,
                   r.cantidad,
                   r.precio_unitario,
                   r.fecha_reserva,
                   r.fecha_vencimiento,
                   r.estado,
                   c.nombre,
                   s.nombre,
                   p.nombre
            FROM user_12.mp_reservas r
            INNER JOIN user_12.mp_clientes c
                ON c.id_cliente = r.id_cliente
            INNER JOIN user_12.mp_inventarios inv
                ON inv.id_inventario = r.id_inventario
            INNER JOIN user_12.mp_sucursales s
                ON s.id_sucursal = inv.id_sucursal
            INNER JOIN user_12.mp_productos p
                ON p.id_producto = inv.id_producto
            WHERE (@id_cliente IS NULL OR r.id_cliente = @id_cliente)
            ORDER BY r.fecha_reserva DESC,
                    r.id_reserva DESC;
            """;

        await using var comando =
            new NpgsqlCommand(sql, conexion);
        comando.Parameters.Add(
            "id_cliente",
            NpgsqlTypes.NpgsqlDbType.Integer
        ).Value = (object?)idCliente ?? DBNull.Value;
        await using var lector =
            await comando.ExecuteReaderAsync();

        while (await lector.ReadAsync())
        {
            reservas.Add(new Reserva
            {
                IdReserva = lector.GetInt32(0),
                IdInventario = lector.GetInt32(1),
                IdCliente = lector.GetInt32(2),
                Cantidad = lector.GetInt32(3),
                PrecioUnitario = lector.GetDecimal(4),
                FechaReserva = lector.GetDateTime(5),
                FechaVencimiento = lector.GetDateTime(6),
                Estado = lector.GetString(7),
                Cliente = lector.GetString(8),
                Sucursal = lector.GetString(9),
                Producto = lector.GetString(10)
            });
        }

        return reservas;
    }

    
public async Task<int> RegistrarAsync(Reserva reserva)
{
    if (reserva.Cantidad <= 0)
    {
        throw new ArgumentException(
            "La cantidad debe ser mayor que cero.");
    }
    await using var conexion =
        _conexion.CrearConexion();
    await conexion.OpenAsync();
    await using var transaccion =
        await conexion.BeginTransactionAsync(
            IsolationLevel.ReadCommitted);
    try
    {
        // Bloquear el producto para controlar reservas
        // simultaneas entre diferentes sucursales.
        const string sqlBloqueoProducto = """
            SELECT p.id_producto
            FROM user_12.mp_productos p
            INNER JOIN user_12.mp_inventarios inv
                ON inv.id_producto = p.id_producto
            WHERE inv.id_inventario = @id
            FOR UPDATE OF p;
            """;
        await using var bloqueoProducto =
            new NpgsqlCommand(
                sqlBloqueoProducto,
                conexion,
                transaccion);
        bloqueoProducto.Parameters.AddWithValue(
            "id", reserva.IdInventario);
        var resultadoProducto =
            await bloqueoProducto.ExecuteScalarAsync();
        if (resultadoProducto == null)
        {
            throw new ArgumentException(
                "El inventario seleccionado no existe.");
        }
        int idProducto =
            Convert.ToInt32(resultadoProducto);
        // Bloquear el inventario seleccionado.
        const string sqlBloqueo = """
            SELECT id_inventario
            FROM user_12.mp_inventarios
            WHERE id_inventario = @id
            FOR UPDATE;
            """;
        await using var bloqueo =
            new NpgsqlCommand(
                sqlBloqueo, conexion, transaccion);
        bloqueo.Parameters.AddWithValue(
            "id", reserva.IdInventario);
        if (await bloqueo.ExecuteScalarAsync() == null)
        {
            throw new ArgumentException(
                "El inventario seleccionado no existe.");
        }
        // Consultar condiciones del producto.
        const string sqlProducto = """
            SELECT p.precio,
                   p.maximo_reserva,
                   p.horas_reserva,
                   e.disponible,
                   s.activa,
                   p.existencia_minima
            FROM user_12.mp_inventarios inv
            INNER JOIN user_12.mp_productos p
                ON p.id_producto = inv.id_producto
            INNER JOIN user_12.mp_sucursales s
                ON s.id_sucursal = inv.id_sucursal
            INNER JOIN user_12.mp_vw_existencias e
                ON e.id_inventario = inv.id_inventario
            WHERE inv.id_inventario = @id;
            """;
        decimal precio;
        int maximoReserva;
        int horasReserva;
        long disponible;
        bool sucursalActiva;
        int existenciaMinima;
        await using (var comando =
            new NpgsqlCommand(
                sqlProducto, conexion, transaccion))
        {
            comando.Parameters.AddWithValue(
                "id", reserva.IdInventario);
            await using var lector =
                await comando.ExecuteReaderAsync();
            if (!await lector.ReadAsync())
            {
                throw new ArgumentException(
                    "No se encontraron existencias.");
            }
            precio = lector.GetDecimal(0);
            maximoReserva = lector.GetInt32(1);
            horasReserva = lector.GetInt32(2);
            disponible = lector.GetInt64(3);
            sucursalActiva = lector.GetBoolean(4);
            existenciaMinima = lector.GetInt32(5);
        }
        if (!sucursalActiva)
        {
            throw new ArgumentException(
                "La sucursal no se encuentra activa.");
        }
        if (reserva.Cantidad > maximoReserva)
        {
            throw new ArgumentException(
                $"El máximo permitido es de " +
                $"{maximoReserva} unidades por cliente.");
        }
        // Verificar que el cliente exista.
        const string sqlCliente = """
            SELECT EXISTS (
                SELECT 1
                FROM user_12.mp_clientes
                WHERE id_cliente = @id
            );
            """;
        await using var cliente =
            new NpgsqlCommand(
                sqlCliente, conexion, transaccion);
        cliente.Parameters.AddWithValue(
            "id", reserva.IdCliente);
        bool existeCliente =
            (bool)(await cliente.ExecuteScalarAsync()
                ?? false);
        if (!existeCliente)
        {
            throw new ArgumentException(
                "El cliente seleccionado no existe.");
        }
        // Consultar reservas vigentes del mismo
        // cliente y producto en todas las sucursales.
        const string sqlAcumulado = """
            SELECT COALESCE(SUM(r.cantidad), 0)
            FROM user_12.mp_reservas r
            INNER JOIN user_12.mp_inventarios inv
                ON inv.id_inventario = r.id_inventario
            WHERE r.id_cliente = @cliente
              AND inv.id_producto = @producto
              AND r.estado = 'RESERVADO'
              AND r.fecha_vencimiento > clock_timestamp();
            """;
        await using var acumulado =
            new NpgsqlCommand(
                sqlAcumulado, conexion, transaccion);
        acumulado.Parameters.AddWithValue(
            "cliente", reserva.IdCliente);
        acumulado.Parameters.AddWithValue(
            "producto", idProducto);
        long cantidadReservada =
            Convert.ToInt64(
                await acumulado.ExecuteScalarAsync());
        if (cantidadReservada + reserva.Cantidad
            > maximoReserva)
        {
            throw new ArgumentException(
                $"El cliente ya tiene {cantidadReservada} " +
                $"unidades reservadas de este producto. " +
                $"El máximo permitido es de " +
                $"{maximoReserva} unidades.");
        }
        // Validar existencias disponibles.
        if (reserva.Cantidad > disponible)
        {
            throw new ArgumentException(
                $"Existencias insuficientes. " +
                $"Disponibles: {disponible} unidades.");
        }
        // Proteger la existencia minima.
        long cantidadPermitida =
            Math.Max(0L, disponible - existenciaMinima);
        if (reserva.Cantidad > cantidadPermitida)
        {
            throw new ArgumentException(
                $"No se puede realizar la reserva porque " +
                $"debe mantenerse una existencia mínima " +
                $"de {existenciaMinima} unidades. " +
                $"Cantidad reservable: {cantidadPermitida}.");
        }
        // Registrar la reserva.
        const string sqlInsertar = """
            INSERT INTO user_12.mp_reservas
            (
                id_inventario,
                id_cliente,
                cantidad,
                precio_unitario,
                fecha_reserva,
                fecha_vencimiento,
                estado
            )
            VALUES
            (
                @id_inventario,
                @id_cliente,
                @cantidad,
                @precio,
                statement_timestamp(),
                statement_timestamp()
                    + (@horas * INTERVAL '1 hour'),
                'RESERVADO'
            )
            RETURNING id_reserva;
            """;
        await using var insertar =
            new NpgsqlCommand(
                sqlInsertar, conexion, transaccion);
        insertar.Parameters.AddWithValue(
            "id_inventario", reserva.IdInventario);
        insertar.Parameters.AddWithValue(
            "id_cliente", reserva.IdCliente);
        insertar.Parameters.AddWithValue(
            "cantidad", reserva.Cantidad);
        insertar.Parameters.AddWithValue(
            "precio", precio);
        insertar.Parameters.AddWithValue(
            "horas", horasReserva);
        var resultado =
            await insertar.ExecuteScalarAsync();
        await transaccion.CommitAsync();
        return Convert.ToInt32(resultado);
    }
    catch
    {
        await transaccion.RollbackAsync();
        throw;
    }
}

    public async Task ComprarAsync(int idReserva)
{
    await using var conexion =
        _conexion.CrearConexion();

    await conexion.OpenAsync();

    const string sql = """
        UPDATE user_12.mp_reservas
        SET estado = 'COMPRADO'
        WHERE id_reserva = @id
          AND estado = 'RESERVADO'
          AND fecha_vencimiento > clock_timestamp();
        """;

    await using var comando =
        new NpgsqlCommand(sql, conexion);

    comando.Parameters.AddWithValue(
        "id", idReserva);

    int filasAfectadas =
        await comando.ExecuteNonQueryAsync();

    if (filasAfectadas == 0)
    {
        throw new ArgumentException(
            "La reserva no existe, ha vencido " +
            "o ya fue procesada.");
    }
}
public async Task<int> CancelarVencidasAsync(
    CancellationToken cancellationToken = default)
{
    await using var conexion =
        _conexion.CrearConexion();
    await conexion.OpenAsync(cancellationToken);
    const string sql = """
        UPDATE user_12.mp_reservas
        SET estado = 'CANCELADO'
        WHERE estado = 'RESERVADO'
          AND fecha_vencimiento <= clock_timestamp();
        """;
    await using var comando =
        new NpgsqlCommand(sql, conexion);
    return await comando.ExecuteNonQueryAsync(
        cancellationToken);
}
}