# Plan de Implementación: Disponibilidad de Turnos por Odontólogo y Fecha

## 1. Resumen y supuestos confirmados

Se implementará un nuevo endpoint `GET /api/turnos/disponibles` que exponga horarios libres para un odontólogo en una fecha dada, utilizando la grilla estándar (mañana 08:00–12:00, tarde 16:00–20:00, bloques de 30 min). El cálculo se realizará en memoria en `TurnosService` cruzando la grilla con turnos activos no cancelados. Si la fecha es hoy, se descartarán bloques cuya hora de inicio ya pasó. El frontend consumirá el endpoint para mostrar slots clickeables en el modal de solicitud de turno. No se crearán nuevas tablas ni se modificarán esquemas de base de datos.

## 2. Tabla de orden de ejecución

| ID | Tarea | Capa | Dependencias | Estimación |
|---|---|---|---|---|
| T-01 | Mejorar `ConsultarHuecosDisponiblesAsync` con bloques dobles y filtrado de fecha actual | Aplicación | Ninguna | 20 min |
| T-02 | Agregar `ObtenerHorariosDisponiblesAsync` a `ITurnosService` e implementar en `TurnosService` | Aplicación | T-01 | 25 min |
| T-03 | Agregar endpoint `GET /api/turnos/disponibles` en `TurnosController` | WebAPI | T-02 | 15 min |
| T-04 | Crear/actualizar DTO de respuesta para horarios disponibles | Aplicación | T-02 | 10 min |
| T-05 | Actualizar `CapaDePresentacion/app.js` para consumir disponibilidad y renderizar selector | Presentación | T-03 | 30 min |
| T-06 | Agregar pruebas unitarias para nuevo comportamiento | Pruebas | T-02 | 25 min |

## 3. Detalle de tareas

### T-01 — Mejorar `ConsultarHuecosDisponiblesAsync` con bloques dobles y filtrado de fecha actual

**Objetivo:** Actualizar el método existente para que utilice la grilla horaria estándar de dos bloques (mañana 08:00–12:00, tarde 16:00–20:00) en lugar de un bloque continuo 08:00–18:00. El método mantendrá el parámetro `DuracionMinutos` para compatibilidad hacia atrás, pero internamente invocará `AgendaDiaria.ObtenerHuecosDisponibles` dos veces (uno por bloque matutino y otro por bloque vespertino) y combinará los resultados. El filtrado de fecha actual (ocultar horas pasadas cuando `fecha == hoy`) ya está implementado en `AgendaDiaria.ObtenerHuecosDisponibles` y no requiere cambios adicionales.

**Dependencias:** Ninguna (tarea foundation)

**Archivos a tocar:** `CapaAplicacion/ServiciosAplicacion/TurnosService.cs` (línea 190-220)

**Cambios concretos:** En el método `ConsultarHuecosDisponiblesAsync`, reemplazar la única llamada a `agenda.ObtenerHuecosDisponibles(TimeSpan.FromHours(8), TimeSpan.FromHours(18), ...)` por dos llamadas:
- `agenda.ObtenerHuecosDisponibles(TimeSpan.FromHours(8), TimeSpan.FromHours(12), TimeSpan.FromMinutes(request.DuracionMinutos))` para la mañana
- `agenda.ObtenerHuecosDisponibles(TimeSpan.FromHours(16), TimeSpan.FromHours(20), TimeSpan.FromMinutes(request.DuracionMinutos))` para la tarde
- Combinar las listas resultantes y devolverlas como `List<IntervaloTiempoDto>`

**Criterio de aceptación verificable:** 
- Una prueba unitaria con agenda vacía devuelve 8:00-12:00 y 16:00-20:00 como dos rangos separados (4 horas totales, 8 bloques de 30 min).
- Una prueba con un turno ocupado de 09:00-09:30 en la mañana devuelve los huecos restantes: 08:00-09:00 y 09:30-12:00 y 16:00-20:00.

**Riesgos:** Cambiar el horario por defecto de 08:00-18:00 a 08:00-12:00 + 16:00-20:00 podría afectar a llamadas existentes al endpoint `/huecos` que esperen el rango completo. Mitigar asegurando que el parámetro `duracionMinutos` siga funcionando y que la nueva firma sea opcional/retrocompatible.

**Estimación:** 20 min.

---

### T-02 — Agregar `ObtenerHorariosDisponiblesAsync` a `ITurnosService` e implementar en `TurnosService`

**Objetivo:** Exponer un nuevo método asíncrono `ObtenerHorariosDisponiblesAsync` en la interfaz de servicio y su implementación en `TurnosService` que calcule horarios disponibles usando la grilla fija de 30 minutos sobre los bloques 08:00-12:00 y 16:00-20:00, sin requerir `duracionMinutos` en la firma (usa valor fijo 30). Este método será la base del nuevo endpoint `/disponibles`.

**Dependencias:** T-01 (el método interno ya estará actualizado)

**Archivos a tocar:** 
- `CapaAplicacion/Interfaces/ITurnosService.cs` (línea 25)
- `CaplaAplicacion/ServiciosAplicacion/TurnosService.cs` (después de línea 220)

**Cambios concretos en `ITurnosService.cs`:** Agregar firma:
```csharp
Task<List<IntervaloTiempoDto>> ObtenerHorariosDisponiblesAsync(int odontologoId, DateOnly fecha, CancellationToken cancellationToken = default);
```

**Cambios concretos en `TurnosService.cs`:** Implementar el método que:
- Valida que `odontologoId > 0` y `fecha` no sea nula
- Consulta los turnos no cancelados del día usando `_repositorioTurnos.ObtenerTurnosDelDiaAsync`
- Crea una `AgendaDiaria` con los turnos
- Llama a `agenda.ObtenerHuecosDisponibles` para la mañana (08:00-12:00) y la tarde (16:00-20:00) con duración mínima de 30 minutos
- Combina y devuelve los huecos como `List<IntervaloTiempoDto>`

**Criterio de aceptación verificable:** 
- Una prueba unitaria con 1 turno ocupado de 09:00 a 09:30 devuelve huecos: 08:30 y 09:30 (mañana) y 16:00-20:00 (tarde), en total 4 bloques disponibles.
- La firma coincide exactamente con `ITurnosService.ObtenerHorariosDisponiblesAsync`.

**Riesgos:** Si el repositorio no retorna turnos para la fecha, el método debe devolver la jornada completa sin lanzar excepción.

**Estimación:** 25 min.

---

### T-03 — Agregar endpoint `GET /api/turnos/disponibles` en `TurnosController`

**Objetivo:** Exponer el nuevo contrato HTTP `GET /api/turnos/disponibles?odontologoId={id}&fecha={yyyy-MM-dd}` que retorne la lista de franjas libres para que el paciente pueda seleccionar sin ingresar fechas/horas manualmente.

**Dependencias:** T-02 (el método de servicio estará disponible)

**Archivos a tocar:** `CapaWebApi/Controllers/TurnosController.cs` (después de la acción `ConsultarHuecos` en línea 67-84)

**Cambios concretos:** Agregar nuevo acción después del endpoint existente `ConsultarHuecos`:
```csharp
[HttpGet("disponibles")]
[Authorize(Roles = "Admin,Odontologo,Recepcionista,Paciente")]
public async Task<ActionResult<List<IntervaloTiempoDto>>> ObtenerDisponibles(
    [FromQuery] int odontologoId,
    [FromQuery] string fecha,
    CancellationToken cancellationToken)
{
    if (odontologoId <= 0) return BadRequest("odntologoId inválido");
    if (!DateOnly.TryParse(fecha, out var fechaParseada)) return BadRequest("Formato de fecha inválido, use yyyy-MM-dd");
    var request = new ConsultarHuecosRequestDto { OdontologoId = odontologoId, Fecha = fechaParseada, DuracionMinutos = 30 };
    var horarios = await _turnosService.ObtenerHorariosDisponiblesAsync(request, cancellationToken);
    return Ok(horarios);
}
```

**Criterio de aceptación verificable:** 
- `GET /api/turnos/disponibles?odontologoId=1&fecha=2024-05-20` con JWT paciente retorna `200 OK` con lista de `IntervaloTiempoDto`.
- `GET /api/turnos/disponibles?odontologoId=1&fecha=2024-05-20` con JWT admin también retorna `200 OK`.
- `GET /api/turnos/disponibles?odontologoId=0` retorna `400 Bad Request`.
- `GET /api/turnos/disponibles?odontologoId=1&fecha=invalid` retorna `400 Bad Request`.

**Riesgos:** El parámetro `fecha` viene como string de query string; asegurar parsing correcto con `DateOnly.TryParse`. El endpoint existente `/huecos` debe seguir funcionando sin cambios.

**Estimación:** 15 min.

---

### T-04 — Crear/actualizar DTO de respuesta para horarios disponibles

**Objetivo:** El método ya devuelve `List<IntervaloTiempoDto>` que está definido en el proyecto. No se requiere nuevo DTO; el existente cubre la necesidad. Verificar que `IntervaloTiempoDto` tenga las propiedades `Inicio` y `Fin` de tipo `DateTime` para ser serializado correctamente en JSON.

**Dependencias:** T-02 (el método retornará este tipo)

**Archivos a tocar:** Ninguno (DTO existente en `CapaAplicacion/DtosOutput/IntervaloTiempoDto.cs`)

**Cambios concretos:** Verificar contenido de `IntervaloTiempoDto.cs`:
```csharp
public record IntervaloTiempoDto(DateTime Inicio, DateTime Fin);
```
Si no existe, crear el record en la ubicación adecuada.

**Criterio de aceptación verificable:** 
- El endpoint retorna JSON con objetos `{ "inicio": "2024-05-20T08:00:00", "fin": "2024-05-20T08:30:00" }` entre otros.

**Riesgos:** Ninguno (usar DTO existente).

**Estimación:** 10 min. (solo verificación, no cambio).

---

### T-05 — Actualizar `CapaDePresentacion/app.js` para consumir disponibilidad y renderizar selector

**Objetivo:** Modificar la lógica del portal paciente para que, al abrir el modal "Solicitar turno", consuma el nuevo endpoint `GET /api/turnos/disponibles` y muestra una grilla de horarios disponibles en lugar de exigir al paciente ingresar `fechaHoraInicio` y `fechaHoraFin` manualmente. El selector incluirá un campo de fecha con valor por defecto "hoy" y una lista de botones o un `<select>` con los horarios libres disponibles.

**Dependencias:** T-03 (el endpoint estará disponible)

**Archivos a tocar:** `CapaDePresentacion/assets/js/app.js` (líneas 1272-1358, función `configurarEventosPaciente`)

**Cambios concretos:** En la función `configurarEventosPaciente`, modificar el listener del formulario `formSolicitarTurno` para:
1. Al abrir el modal, hacer una llamada `Api.get("turnos/disponibles?odontologoId=" + odontologoId + "&fecha=" + todayKey)` para obtener los huecos disponibles
2. Renderizar los horarios disponibles como una lista de botones `<button class="form-input button button-small">08:00 - 08:30</button>` o `<option>` en un `<select>` debajo del campo de fecha
3. Al seleccionar un horario, completar automáticamente los campos `fechaHoraInicio` y `fechaHoraFin` con los valores del bloque seleccionado (inicio y fin del bloque de 30 min)
4. Mantener la validación de campos requeridos pero basándose en la selección del horario, no en entrada libre

**Criterio de aceptación verificable:** 
- Cuando un paciente paciente logueado abre el modal "Solicitar turno" con un odontólogo y fecha seleccionada, se muestra una grilla de bloques libres (ej. 08:00-08:30, 08:30-09:00, 09:30-10:00, 16:00-16:30, 16:30-17:00, 17:00-17:30, 17:30-18:00, 18:00-18:30, 18:30-19:00, 19:00-20:00) dependiendo de la disponibilidad real.
- Al hacer clic en un bloque, los campos de fecha/hora se llenan automáticamente y el botón "Solicitar turno" está habilitado.
- Si la fecha es hoy y ya pasó la hora actual, los bloques pasados aparecen "deshabilitados" o ocultos.

**Riesgos:** Si el backend no retorna datos (sin turnos cargados), el frontend debe mostrar un mensaje "Sin disponibilidad para esta fecha" en lugar de romper. Debe manejar el caso donde el JWT no tiene rol Paciente pero el endpoint lo permite (por el atributo Authorize mixto).

**Estimación:** 30 min.

---

### T-06 — Agregar pruebas unitarias para nuevo comportamiento

**Objetivo:** Ampliar la suite de pruebas en `CapaPruebas/Servicios/TurnosServiceTests.cs` con casos de cobertura para el nuevo método `ObtenerHorariosDisponiblesAsync` y el nuevo endpoint, incluyendo casos borde: agenda vacía, turno que ocupa bloque completo, turno que ocupa parcialmente un bloque, fecha pasada (hoy), y día sin disponibilidad completa.

**Dependencias:** T-02 (el método de servicio estará implementado)

**Archivos a tocar:** `CapaPruebas/Servicios/TurnosServiceTests.cs` (después de la línea 793)

**Cambios concretos:** Agregar nuevos tests (usando patrón AAA) después del test existente `ConsultarHuecosDisponiblesAsync_AgendaVacia_RetornaJornadaLaboralCompleta`:

1. **ObtenerHorariosDisponiblesAsync_AgendaVacia_RetornaBloquesDobles:** Arrancar con agenda vacía, verificar que devuelve bloques de 08:00-12:00 y 16:00-20:00 combinados en una lista plana.

2. **ObtenerHorariosDisponiblesAsync_ConTurnoMatutino_OmiteBloqueSolapado:** Un turno de 09:00-09:30 debe hacer que los huecos de la mañana sean 08:00-09:00 y 09:30-12:00 (excluyendo 09:00-09:30).

3. **ObtenerHorariosDisponiblesAsync_ConTurnoVespertino_OmiteBloqueSolapado:** Un turno de 17:00-17:30 debe hacer que los huecos de la tarde sean 16:00-17:00 y 17:30-20:00.

4. **ObtenerHorariosDisponiblesAsync_FechaHoy_FiltraHorasPasadas:** Si es fecha de hoy y la hora actual es 10:00, los bloques 08:00-09:00 y 09:00-10:00 deben excluirse (quedando 10:00-12:00 y 16:00-20:00).

5. **ObtenerHorariosDisponiblesAsync_SinDisponibilidadTotal:** Si hay turnos que ocupan toda la jornada (08:00-12:00 y 16:00-20:00), la lista debe estar vacía o solo retornar huecos que queden.

**Criterio de aceptación verificable:** 
- `dotnet test` en `CapaPruebas` pasa con todos los tests incluidos, incluyendo los nuevos de disponibilidad.

**Riesgos:** Los tests deben estar aislados (usar mocks del repositorio) y no depender de datos reales de SQLite.

**Estimación:** 25 min.

---

## 4. Checklist de verificación final

- [ ] `dotnet build ProyectoOdontologia.slnx` sin errores
- [ ] `dotnet test CapaPruebas/ProyectoOdontologia.Tests.csproj` en verde (todos los tests, incluidos los nuevos de T-06)
- [ ] Prueba manual en navegador:
  - [ ] Usuario con rol Paciente accede al portal
  - [ ] Abre el modal "Solicitar turno"
  - [ ] Selecciona un odontólogo de la lista
  - [ ] La fecha por defecto es hoy con formato `datetime-local`
  - [ ] Se muestra la grilla de horarios disponibles (botones o select)
  - [ ] Al hacer clic en un horario libre, los campos de fecha/hora se llenan automáticamente
  - [ ] Los bloques cuya hora de inicio ya pasó (porque es hoy) están ocultos o deshabilitados
  - [ ] El endpoint `GET /api/turnos/disponibles?odontologoId={id}&fecha={yyyy-MM-dd}` retorna `200 OK` con lista de horarios
  - [ ] El endpoint retorna `400 Bad Request` con `odontologoId=0` o fecha con formato inválido
- [ ] Revisión de seguridad: el endpoint respeta el atributo `[Authorize(Roles = "Admin,Odontologo,Recepcionista,Paciente")]` y no expone secretos ni datos clínicos reales

## 5. Fuera de alcance

- No se crearán nuevas tablas en SQLite ni se modificarán esquemas de base de datos.
- No se agregarán paquetes NuGet ni librerías JS externas nuevas.
- No se modificarán los endpoints existentes `GET /api/turnos/huecos` ni su contrato de respuesta.
- No se cambiará la entidad `Turno` ni sus invariantes de dominio.
- No se implementará notificación en tiempo real ni websockets para actualizaciones de disponibilidad.
- No se agregará parametrización de la grilla horaria por odontólogo ni por configuración externa; la grilla (08:00-12:00 / 16:00-20:00, 30 min) quedará codificada en la lógica de `TurnosService`.
- No se modificará la vista `Api.html` más allá de lo necesario en `app.js`; el HTML del modal ya existente será suficiente.