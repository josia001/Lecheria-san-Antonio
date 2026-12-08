# Lechería San Antonio

API ASP.NET Core con SQL Server para gestionar fichas de reses, alimentación, eventos sanitarios, partos y genealogía, y consultar el resumen financiero. Incluye HU-12, HU-13 y HU-18 junto con las funciones existentes y la autenticación del equipo. El proyecto de inicio es **Lecheria.Web**.

## Ejecutar desde Visual Studio

1. Inicia SQL Server y revisa `ConnectionStrings.DefaultConnection` en `Lecheria.Web/appsettings.json`. La configuración publicada usa LocalDB y la base `LecheriaSanAntonioDB`. Si ya usas una base de ganado separada, configura `ConnectionStrings:Lecheria` con su conexión.
2. Abre **Lecheria-san-Antonio.sln**, haz clic derecho en **Lecheria.Web → Establecer como proyecto de inicio** y selecciona el perfil **https**.
3. Presiona **F5** y abre Swagger en [https://localhost:7220/swagger](https://localhost:7220/swagger). El perfil **http** usa [http://localhost:5021/swagger](http://localhost:5021/swagger). Swagger se habilita en el entorno Development.

También puedes iniciar el proyecto desde la carpeta de la solución.

```powershell
dotnet run --project Lecheria.Web --launch-profile https
```

Configura `Jwt:Key` en los secretos de usuario de `Lecheria.Web` con una clave Base64 de al menos 32 bytes. `Jwt:Issuer` y `Jwt:Audience` están en la configuración del proyecto. La autenticación utiliza las migraciones de `LecheriaDbContext` y los usuarios existentes del equipo.

## Uso de la API

| Método y ruta | Resultado |
| --- | --- |
| `POST /api/reses` | `201` con la res creada y su dirección en el encabezado `Location`. |
| `GET /api/reses/{id}` | `200` con la ficha de la res, o `404` si no existe. |
| `PUT /api/reses/{id}` | `200` con la ficha actualizada, `400` para datos inválidos y `404` si la res no existe. |
| `POST /api/reses/{resId}/eventos-sanitarios` | `201` con el evento registrado y su dirección en `Location`. |
| `GET /api/reses/{resId}/eventos-sanitarios/{id}` | `200` con un evento de esa res, o `404` si no existe. |
| `POST /api/reses/{madreId}/partos` | `201` con el parto y las fichas de sus crías (HU-12). |
| `GET /api/reses/{madreId}/partos/{id}` | `200` con un parto registrado para esa madre. |
| `GET /api/reses/{id}/genealogia` | `200` con progenitores conocidos y descendencia directa (HU-13). |
| `GET /api/reportes/resumen-financiero?desde=2026-12-01&hasta=2026-12-31` | `200` con ventas, costos y resultado del período (HU-18). |

Para registrar una res en Swagger o Postman, envía `POST /api/reses` con `Content-Type: application/json` y sus datos.

```json
{
  "codigo": "RES-EJEMPLO-001",
  "raza": "Holstein",
  "sexo": "Hembra",
  "fechaNacimiento": "2024-01-15",
  "peso": 420,
  "estado": "Activa"
}
```

El código debe ser único y tener un máximo de 120 caracteres tras quitar espacios de los extremos. La raza es obligatoria, el nacimiento debe ser válido y el peso debe ser positivo. Swagger muestra los valores admitidos para `sexo` y `estado`.

La respuesta contiene `id`, `codigo`, `raza`, `sexo`, `fechaNacimiento`, `edadAnios`, `peso` y `estado`. Utiliza el `id` devuelto para consultar `GET /api/reses/{id}`. La edad se calcula a partir de la fecha de nacimiento.

Para actualizar la ficha, envía a `PUT /api/reses/{id}` los seis campos del registro con sus valores completos. La actualización conserva el identificador y valida que el código pertenezca únicamente a esa res.

Para registrar un evento sanitario, inicia sesión con un usuario de rol `Veterinario` o `Administrador` y coloca su token en **Authorize** de Swagger. Envía el identificador de la res en la ruta y el siguiente JSON.

```json
{
  "tipo": "Vacuna",
  "fecha": "2026-11-18",
  "descripcion": "Vacunación registrada por el veterinario."
}
```

Los tipos admitidos son `Vacuna`, `Tratamiento` y `Observacion`. Fecha, tipo y descripción son obligatorios. La respuesta incluye `id`, `resId`, `tipo`, `fecha` y `descripcion`. Utiliza el enlace `Location` para consultar el evento guardado. Las rutas sanitarias devuelven `401` si falta autenticación y `403` si el usuario carece del rol requerido.

Los errores devuelven JSON con `400` para datos inválidos o código duplicado, `404` para una ficha inexistente y `415` si el POST usa un tipo de contenido distinto de JSON.

## Partos, genealogía y resumen financiero

Para registrar un parto, autorízate como `Administrador` o `Encargado de Ganadería`. Usa el identificador de una hembra existente como `madreId` y envía el siguiente cuerpo. La fecha se usa como nacimiento de las crías. Si conoces al padre, agrega `padreId` con el identificador de un macho registrado.

```json
{
  "fecha": "2026-12-07",
  "padreId": null,
  "crias": [
    { "codigo": "CRIA-001", "raza": "Holstein", "sexo": "Hembra", "peso": 35 }
  ]
}
```

Cada cría necesita un código único, raza, sexo y peso válido. El registro guarda el parto y todas sus crías en una transacción. Un dato inválido o un código repetido rechaza la operación completa. Las nuevas fichas quedan activas y vinculadas a la madre, al padre conocido y al parto.

La genealogía muestra las relaciones directas de la res e identifica los progenitores desconocidos. Admite los roles `Administrador`, `Encargado de Ganadería` y `Veterinario`.

El resumen financiero requiere el rol `Administrador`. Incluye los movimientos desde el inicio de `desde` hasta el final de `hasta`, y calcula `resultado = totalVentas - totalCostos`. Devuelve ceros y un aviso cuando el período no contiene movimientos. Los importes proceden de las tablas `Venta` y `Costo`, creadas como soporte de la consulta.

## Actualizar el esquema

Para trabajar con los registros actuales, conserva la conexión a la base existente. El proyecto utiliza la tabla de reses y conserva los datos de SQL Server.

Con `DefaultConnection`, el arranque aplica las migraciones de `LecheriaDb`, incluida la tabla `EventoSanitario`. Las migraciones de usuarios y roles pertenecen a `LecheriaDbContext` y se administran por separado. Si utilizas la conexión heredada `Lecheria`, el arranque agrega la tabla sanitaria a la base de ganado existente. La cuenta SQL necesita permisos para esos cambios de esquema.

La migración de HU-12/HU-13/HU-18 agrega las relaciones de filiación, los partos y las tablas financieras. Las reses anteriores conservan sus fichas y comienzan con progenitores desconocidos. El inicializador de la conexión heredada `Lecheria` también incorpora esta ampliación.

## Pruebas

`Lecheria.Test/OperacionTests.cs` comprueba el registro, la consulta y la persistencia de eventos sanitarios, incluida la ampliación de una base anterior. Define `Lecheria__SqlServerPruebas` con una conexión a una instancia de pruebas que permita crear y eliminar bases temporales, y ejecuta `dotnet test`.
