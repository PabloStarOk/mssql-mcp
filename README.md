# mssql-mcp

Servidor [MCP](https://modelcontextprotocol.io) **local y de solo lectura** para SQL Server 2022. Un cliente MCP (por ejemplo Claude Code) le pide ver las bases de datos, las tablas, la estructura de una tabla, el texto de una vista o procedimiento, o ejecutar un `SELECT`, y el servidor responde sin poder modificar nada.

- Proceso local por `stdio`: no abre puertos ni expone HTTP.
- Binario nativo (NativeAOT, Runtime Async) de unos 33 MB; sin runtime de .NET instalado en la máquina que lo usa.

## Tabla de contenidos

- [Inicio rápido](#inicio-rápido)
  - [1. Requisitos](#1-requisitos)
  - [2. Obtener el binario](#2-obtener-el-binario)
  - [3. Configurar el cliente MCP](#3-configurar-el-cliente-mcp)
- [Herramientas](#herramientas)
- [Configuración](#configuración)
- [Probar sin cliente MCP](#probar-sin-cliente-mcp)
- [Seguridad](#seguridad)
- [Limitaciones conocidas](#limitaciones-conocidas)
- [Pruebas](#pruebas)
- [Estructura](#estructura)
- [Licencia](#licencia)

## Inicio rápido

### 1. Requisitos

- **SQL Server 2022** y un **login de solo lectura**: rol `db_datareader` y permiso `VIEW DEFINITION` en cada base de datos que quieras exponer, nada más (ver [Seguridad](#seguridad)). El servidor se niega a trabajar con un login que pueda escribir.
- **Para usar el binario:** en Linux, la librería ICU (`libicu`), porque SqlClient necesita globalización. En Windows, ICU viene con el sistema, pero el `.exe` necesita la DLL `Microsoft.Data.SqlClient.SNI.dll` en su misma carpeta (viene en el `.zip` de Releases). No hace falta instalar .NET.
- **Un cliente MCP**, por ejemplo Claude Code.
- **Solo si compilas tú mismo:** el SDK de .NET 11 (preview, ver `global.json`) y, para el enlazado nativo, `gcc` en Linux (no hace falta `clang`) o las herramientas de C++ de Visual Studio en Windows.

### 2. Obtener el binario

**Opción A: descargarlo.** Los binarios compilados están en la sección [Releases](../../releases) del repositorio.

- **Linux:** descarga `mssql-mcp`, déjalo en una ruta fija y dale permiso de ejecución:

  ```bash
  chmod +x mssql-mcp
  ```

- **Windows:** descarga el archivo `.zip` y descomprímelo en una carpeta fija. Contiene `mssql-mcp.exe` y `Microsoft.Data.SqlClient.SNI.dll`. **Los dos archivos deben quedar en la misma carpeta**: la DLL (la capa nativa de red de SqlClient) no se puede incluir dentro del ejecutable, y sin ella `mssql-mcp.exe` no puede conectarse a SQL Server. En la configuración del cliente MCP, `command` apunta al `.exe`.

**Opción B: compilarlo.**

```bash
git clone https://github.com/PabloStarOk/mssql-mcp.git
cd mssql-mcp
```

Linux:

```bash
dotnet publish src/MssqlMcp/MssqlMcp.csproj -c Release -r linux-x64
# binario: src/MssqlMcp/bin/Release/net11.0/linux-x64/publish/mssql-mcp
```

Windows (PowerShell o `cmd`):

```powershell
dotnet publish src/MssqlMcp/MssqlMcp.csproj -c Release -r win-x64
# binario: src\MssqlMcp\bin\Release\net11.0\win-x64\publish\mssql-mcp.exe
```

En Windows, `Microsoft.Data.SqlClient.SNI.dll` no se compila dentro del ejecutable: si copias `mssql-mcp.exe` a otro lugar, copia también esa DLL y déjala en la misma carpeta (los dos archivos están en la carpeta `publish`).

NativeAOT en Windows necesita las **herramientas de C++** para enlazar el binario nativo: instala Visual Studio o las *Build Tools for Visual Studio* con la carga de trabajo **"Desarrollo para el escritorio con C++"** (*Desktop development with C++*: compilador y enlazador MSVC y Windows SDK). Sin ellas la publicación falla al enlazar. Hay que compilar en Windows: desde Linux no se puede compilar el binario de Windows.

Para desarrollar sin publicar: `dotnet run --project src/MssqlMcp`.

### 3. Configurar el cliente MCP

Con la cadena de conexión del login de solo lectura (ver [Configuración](#configuración) para el resto de ajustes y las recomendaciones sobre la cadena).

**Claude Code, desde la línea de comandos:**

```bash
claude mcp add mssql \
  --env 'MssqlMcp__ConnectionString=Server=mi-servidor,1433;Database=MiBase;User Id=mcp_reader;Password=...;Encrypt=True;Connect Timeout=5' \
  -- /ruta/a/mssql-mcp
```

**Cualquier cliente MCP con configuración JSON** (por ejemplo `.mcp.json` de Claude Code):

```json
{
  "mcpServers": {
    "mssql": {
      "command": "/ruta/a/mssql-mcp",
      "args": [],
      "env": {
        "MssqlMcp__ConnectionString": "Server=mi-servidor,1433;Database=MiBase;User Id=mcp_reader;Password=...;Encrypt=True;Connect Timeout=5",
        "MssqlMcp__MaxResponseBytes": "65536"
      }
    }
  }
}
```

Al abrir el cliente, el servidor comprueba la conexión y el login; si algo falla se detiene con un mensaje claro en el log (`stderr`). Para probarlo sin cliente, ver [Probar sin cliente MCP](#probar-sin-cliente-mcp).

## Herramientas

| Herramienta | Parámetros | Devuelve |
|---|---|---|
| `list_databases` | ninguno | `name`, `state`, `collation` |
| `list_tables` | `database?`, `schema?`, `includeViews?` (false), `nameLike?` (patrón LIKE) | `schema`, `name`, `type` (`TABLE`/`VIEW`), `estimatedRows` (de los metadatos, vacío en vistas) |
| `describe_table` | `database?`, `schema`, `table` | columnas (tipo T-SQL, nulabilidad, default, identidad, columna calculada), clave primaria, claves foráneas, índices |
| `get_definition` | `database?`, `schema`, `name` | texto T-SQL de una vista, procedimiento, función o trigger (recortado si supera el límite) |
| `run_query` | `database?`, `sql` | filas de **una** sentencia `SELECT` (se permiten CTE) |

Todas devuelven dos canales: `content` (una línea de resumen y los datos en CSV, barato en tokens) y `structuredContent` (JSON tipado con esquema de salida). Los errores llegan como `isError: true` con `{ code, message }`.

Detalles de `run_query`:

- **No hay límite de filas.** El modelo las limita con `TOP`; si no lo hace, el resultado se corta al llegar a `MaxResponseBytes` y la respuesta trae `truncated: true`.
- Los `bigint`, `decimal`, `money` y las fechas salen como texto para no perder precisión; `geography`, `geometry` y `hierarchyid` salen como `<tipo no soportado: ...>` (usa `col.ToString()` en la consulta).
- La consulta corre dentro de una transacción que siempre se revierte y con el tiempo máximo `TimeoutSeconds`. Si el cliente cancela la petición, la consulta se cancela en el servidor.

## Configuración

Los ajustes están en la sección `MssqlMcp` y salen de las fuentes normales de .NET: variables de entorno (lo habitual, las define el cliente MCP en su bloque `env`), argumentos de línea de comandos y `appsettings.json` del directorio de trabajo. Prioridad: argumentos > entorno > archivo. En variables de entorno las claves anidadas usan `__`; en argumentos, `:`.

El nombre del binario es `mssql-mcp`, pero la sección de configuración y el prefijo de las variables de entorno siguen siendo `MssqlMcp` (`MssqlMcp__ConnectionString`).

| Variable de entorno | Argumento | Por defecto | Significado |
|---|---|---|---|
| `MssqlMcp__ConnectionString` | `--MssqlMcp:ConnectionString` | obligatoria | Cadena de conexión de `Microsoft.Data.SqlClient` |
| `MssqlMcp__MaxResponseBytes` | `--MssqlMcp:MaxResponseBytes` | 65536 | Límite de la respuesta en bytes (>= 1024); al superarlo se corta y se marca `truncated` |
| `MssqlMcp__MaxCellChars` | `--MssqlMcp:MaxCellChars` | 4000 | Límite por celda de texto o binario (>= 16) |
| `MssqlMcp__TimeoutSeconds` | `--MssqlMcp:TimeoutSeconds` | 30 | Tiempo máximo de cada consulta, de 1 a 3600 |
| `MssqlMcp__LogLevel` | `--MssqlMcp:LogLevel` | `Information` | `Trace`, `Debug`, `Information`, `Warning`, `Error` o `Critical` |
| `MssqlMcp__RequireReadOnlyLogin` | `--MssqlMcp:RequireReadOnlyLogin` | `true` | Con `false` no se comprueba que el login sea de solo lectura (ver [Seguridad](#seguridad)) |
| `MssqlMcp__VerifyConnectionOnStartup` | `--MssqlMcp:VerifyConnectionOnStartup` | `true` | Con `false` el arranque no abre ninguna conexión: se abre al usar la primera herramienta |

Un valor inválido o una cadena de conexión ausente **detiene el servidor al arrancar** con un mensaje en español (código de salida 134).

Recomendaciones para la cadena de conexión:

```
Server=mi-servidor,1433;Database=MiBase;User Id=mcp_reader;Password=...;Encrypt=True;Connect Timeout=5
```

- **`Connect Timeout=5`** (o similar): el servidor comprueba la conexión al arrancar y espera la respuesta. Con el valor por defecto de SqlClient (15 s) un servidor inalcanzable tarda unos 14 s en fallar; con 5 s falla pronto y el cliente MCP no parece colgado.
- Si la contraseña contiene `;`, `"`, `'` o `=`, va entre comillas dentro de la cadena (`Password='a;b"c'`); si no, el servidor se detiene con "la cadena de conexión no es válida".
- Usa `Encrypt=True` con un certificado válido; `TrustServerCertificate=True` solo en desarrollo local.
- La contraseña vive en el entorno del cliente MCP: nunca en el repositorio ni en los logs.
- **`MssqlMcp__VerifyConnectionOnStartup=false`:** el servidor responde a `initialize` de inmediato (unos 43 ms en pruebas locales, frente a unos 80 ms) y, con un servidor inalcanzable, no espera el `Connect Timeout`; el primer error de conexión llega entonces como resultado de la primera herramienta. Con `RequireReadOnlyLogin=true` el login se sigue comprobando, pero en esa primera llamada (devuelve `Forbidden`) y no al arrancar.

## Probar sin cliente MCP

`scripts/mcp-call.sh` hace el saludo del protocolo, envía una petición y muestra la respuesta:

```bash
export MssqlMcp__ConnectionString='...'
scripts/mcp-call.sh list
scripts/mcp-call.sh call list_tables '{"schema":"sales"}'
scripts/mcp-call.sh call run_query '{"sql":"SELECT TOP 5 * FROM sales.Orders"}'
```

## Seguridad

La garantía real es **el login de la base de datos**; el resto es defensa en profundidad.

1. **Login de solo lectura (tu responsabilidad).** Usa un login dedicado con el rol `db_datareader` y el permiso `VIEW DEFINITION` en cada base de datos que quieras exponer, y nada más. Nunca `sa`, nunca `db_owner`. Cada base de datos adicional necesita su propio usuario para ese login.
   - El servidor **se niega a trabajar con un login que pueda escribir**: al arrancar y la primera vez que usa cada base de datos revisa los permisos efectivos (`sysadmin`, `db_owner`, `INSERT`, `UPDATE`, `DELETE`, `ALTER`, `CONTROL`, `EXECUTE`, `CREATE TABLE`, `ALTER ANY SCHEMA`, `TAKE OWNERSHIP`). Si encuentra alguno, se detiene (o devuelve `Forbidden` para esa base) nombrando el permiso.
   - Se puede desactivar con `MssqlMcp__RequireReadOnlyLogin=false` (por omisión es `true`). Entonces el servidor no consulta los permisos del login, ni al arrancar ni al usar otra base de datos, y lo avisa con una línea de nivel `warning` en el log al arrancar. Úsalo solo con un login que ya sabes que es de solo lectura: con la comprobación desactivada, un login con `sysadmin` o `db_owner` se acepta sin avisar más que esa línea. El ahorro es una consulta de catálogo por base de datos (en pruebas locales, 1 o 2 ms en total sobre unos 80 ms de arranque).
   - Límite: la comprobación mira permisos de base de datos; un `GRANT INSERT ON sales.Orders` a nivel de objeto no lo ve. Concede solo `db_datareader`.
2. **Validación antes de ejecutar** (ScriptDom, el analizador oficial de T-SQL): el texto debe analizarse sin errores y ser una **única sentencia `SELECT`**, sin `INTO`, sin `OPENROWSET`/`OPENQUERY`/`OPENDATASOURCE`/`OPENXML`, sin nombres `sp_*`/`xp_*`, sin `NEXT VALUE FOR` y sin nombres de cuatro partes con servidor vinculado. Lo rechazado nunca llega a SQL Server.
3. **Ejecución:** transacción que siempre se revierte, tiempo máximo y lectura en flujo que se detiene al llegar al límite de bytes.
4. **Los nombres de base de datos, esquema y objeto viajan como parámetros**, nunca concatenados en SQL.
5. **Logs:** JSON por línea a `stderr` (`stdout` es del protocolo). El texto SQL no se registra, solo su longitud y una huella SHA-256 corta; nunca se registran valores de resultados, la cadena de conexión ni trazas de pila.

Un objeto que el login no puede ver se comporta como inexistente (`NotFound`); no hay lista de denegación: el acceso a los objetos lo controlan los permisos del login.

## Limitaciones conocidas

- Tipos CLR (`geography`, `geometry`, `hierarchyid`) no se leen.
- Una celda `varchar(max)` o `varbinary(max)` se lee completa antes de aplicar `MaxCellChars`.
- `describe_table` no limita su tamaño (una tabla con cientos de columnas es larga pero válida).
- `get_definition` cubre vistas, procedimientos, funciones y triggers de tabla; los triggers de base de datos y los módulos CLR no se encuentran.
- SDK de .NET 11 en preview: una actualización puede cambiar el comportamiento de Runtime Async; la publicación AOT es parte de la verificación de cada cambio.
- Aviso `NU1903`: `Microsoft.Bcl.Cryptography` 10.0.15 (dependencia transitiva de SqlClient) tiene un aviso de seguridad conocido (GHSA-jhxf-6qff-p2jg). El aviso no rompe la compilación y la corrección no se ha verificado.
- El analizador T-SQL (ScriptDom) añade unos 7 MB al binario (33 MB en total).

## Pruebas

```bash
dotnet test --project tests/MssqlMcp.Tests.Unit/MssqlMcp.Tests.Unit.csproj
```

Solo pruebas unitarias (xUnit v3 y Moq): validador, formato de tipos y CSV, servicios con puertos simulados, mapeo de errores, configuración y manejo central de excepciones.

## Estructura

```
src/MssqlMcp/
  Server/            adaptadores MCP
    Databases/ Tables/ Definitions/ Queries/   una herramienta por carpeta
    Common/          respuestas (CSV y JSON), manejo central de excepciones, contexto JSON
  Application/       casos de uso, sin dependencias de SQL Server
    Databases/ Tables/ Definitions/ Queries/   servicio, DTOs y errores de cada recurso (Queries incluye el validador SQL)
    Common/          Results, Output (CSV y formato de celdas), Options, Schema, Security
  Infrastructure/    SqlClient (ADO.NET)
    SqlServer/       fábrica de conexiones, lectura de metadatos, sonda de permisos, mapeo de errores
    Queries/         ejecutor de consultas y lectura de valores
    Configuration/ Logging/
  Program.cs
tests/MssqlMcp.Tests.Unit/   refleja las carpetas de src
scripts/mcp-call.sh
```

El proyecto y el espacio de nombres se llaman `MssqlMcp`; el ejecutable resultante, `mssql-mcp`.

Las dependencias van hacia adentro: `Server → Application ← Infrastructure`. Solo `Infrastructure` conoce SqlClient.

## Licencia

[MIT](LICENSE).
