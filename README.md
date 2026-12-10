# Mi Pulpería de Barrio

Sistema de gestión comercial e inventarios desarrollado para el curso de Programación Avanzada de la Universidad Americana (UAM), III Cuatrimestre de 2026.

## Descripción

Mi Pulpería de Barrio es una aplicación web que permite administrar sucursales, clientes, productos, inventarios, reservas y compras de una cadena de establecimientos comerciales.

El sistema incorpora mecanismos de protección de datos, validaciones comerciales, monitoreo de disponibilidad y notificaciones en tiempo real.

## Aplicación publicada

https://mipulperia-cris-e9hfhad2addqckan.westus-01.azurewebsites.net

## Tecnologías utilizadas

- C# y .NET 10
- ASP.NET Core MVC
- PostgreSQL
- Npgsql
- jQuery
- Bootstrap
- Chart.js
- Polly
- SignalR
- Git y GitHub
- GitHub Actions
- Microsoft Azure App Service
- OpenID Connect (OIDC)

## Arquitectura

El proyecto se encuentra dividido en tres capas:

| Proyecto | Responsabilidad |
|---|---|
| MiPulperia.Model | Modelos y entidades del sistema. |
| MiPulperia.Data | Conexión a PostgreSQL y repositorios. |
| MiPulperia.Mvc | Controladores, vistas, servicios y presentación web. |
| Database | Scripts SQL de estructura, datos, vistas y protección. |

## Funcionalidades

### Administración

- Mantenimiento de sucursales.
- Mantenimiento de clientes.
- Mantenimiento de productos con atributos JSON.
- Búsqueda y filtrado de registros mediante jQuery.

### Inventarios

- Registro de ingresos de mercancía.
- Consulta de existencias por sucursal.
- Control de cantidades disponibles, reservadas y compradas.
- Protección del historial de ingresos mediante triggers.

### Reservas y compras

- Registro de reservas por cliente y sucursal.
- Validación de disponibilidad de productos.
- Validación de cantidad máxima acumulada por cliente.
- Control de existencia mínima.
- Cálculo automático del vencimiento.
- Compra de reservas vigentes.
- Cancelación automática de reservas vencidas.
- Protección del historial de operaciones.
- Control transaccional de las operaciones.

### Consultas maestro-detalle

- Búsqueda de clientes por nombre.
- Historial de reservas ordenado cronológicamente.
- Consulta de productos por nombre.
- Disponibilidad de productos por sucursal.

### Resiliencia y comunicación

- Circuit Breaker mediante Polly.
- Monitoreo periódico de sucursales.
- Recuperación automática de circuitos.
- Notificaciones en tiempo real mediante SignalR.
- Identificación visual de sucursales temporalmente no disponibles.
- Simulación de fallos en ambiente de desarrollo.

### Dashboard administrativo

- Indicadores generales del sistema.
- Estadísticas de reservas y compras.
- Gráficos de inventario por sucursal.
- Monitoreo de disponibilidad.
- Accesos directos a los módulos administrativos.

## Instalación y ejecución local

### Requisitos

- .NET SDK 10.
- Git.
- PostgreSQL.
- Visual Studio Code o Visual Studio.
- Acceso autorizado a la base de datos.

### Clonar el repositorio

```bash
git clone https://github.com/CristopherSo11/MiPulperiaDeBarrio.git
cd MiPulperiaDeBarrio
git checkout segunda-entrega
```

### Configurar la conexión

Configurar la cadena de conexión mediante User Secrets:

```bash
dotnet user-secrets set "ConnectionStrings:PostgreSQL" "Host=SERVIDOR;Database=BASE_DE_DATOS;Username=USUARIO;Password=CONTRASENA;Search Path=ESQUEMA;SSL Mode=Require" --project MiPulperia.Mvc
```

Los valores deben sustituirse por las credenciales correspondientes. No se deben almacenar contraseñas en el repositorio.

Para una instalación nueva, revisar y ejecutar los scripts correspondientes de la carpeta Database en un esquema autorizado.

### Restaurar dependencias

```bash
dotnet restore MiPulperiaDeBarrio.slnx
```

### Compilar

```bash
dotnet build MiPulperiaDeBarrio.slnx --configuration Release
```

### Ejecutar

```bash
dotnet run --project MiPulperia.Mvc
```

## Integración y despliegue continuo

El proyecto utiliza GitHub Actions para automatizar:

- Restauración de dependencias.
- Compilación de la solución.
- Generación de artefactos.
- Publicación de la aplicación.
- Autenticación con Azure mediante OIDC.
- Despliegue automático en Azure App Service.

## Seguridad e integridad de datos

- Consultas SQL parametrizadas.
- Credenciales administradas mediante User Secrets y variables de entorno.
- Restricciones de integridad en PostgreSQL.
- Triggers de protección del historial.
- Transacciones y bloqueos para operaciones de reserva.

## Limitaciones y mejoras futuras

- Implementación de autenticación y autorización de usuarios.
- Penalización temporal de clientes con reservas vencidas recurrentes.
- Infraestructura independiente para cada sucursal.
- Las pruebas de desconexión individual se realizan mediante simulación.
- El plan gratuito de Azure puede suspender los procesos en segundo plano durante períodos de inactividad.

La aplicación corresponde a un proyecto académico y no está destinada al manejo de información comercial real sin controles adicionales de seguridad.

## Información académica

- Universidad Americana (UAM).
- Carrera: Ingeniería en Sistemas.
- Curso: Programación Avanzada.
- Profesor: MSc. Héctor Egérico Fernández Méndez.
- Período: III Cuatrimestre de 2026.
- Segundo entregable.

## Autor

Cristopher Solano

Proyecto académico desarrollado en 2026.