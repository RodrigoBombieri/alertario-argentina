<p align="center"><img src="docs/images/logo.svg" width="80" alt="Logo de AlertaRío"></p>

<h1 align="center">AlertaRío Argentina</h1>

**El estado de los ríos, con contexto y datos trazables.**

Web para ver la altura de los ríos argentinos, las crecidas más pronunciadas de la semana, un mapa de estaciones y favoritos. Cada lectura conserva su fuente y hora.

**Svelte · TypeScript · .NET 10 · PostgreSQL/PostGIS**

[Ejecutar](#ejecutar) · [Documentación](docs/README.md)

## Así se ve

Capturas reales con datos sin validar del 31/12/2026.

<p align="center">
  <img src="docs/images/web-inicio.png" width="520" alt="Inicio con el resumen por estado y las crecidas de la semana">
  <img src="docs/images/web-estacion.png" width="440" alt="Ficha de una estación con sus niveles y el gráfico">
</p>

## Qué incluye

- Resumen de estaciones sobre alerta y evacuación, con filtro de un toque.
- Ranking de las crecidas de la semana, recalculado cada día.
- Búsqueda por estación, río, provincia o localidad (con las estaciones más cercanas), y orden por urgencia o subida.
- Ficha con nivel, cuánto subió o bajó en 24 h, cuánto falta para alerta o evacuación, historial y fuente.
- Una dirección propia por estación (`/rio/uruguay/colon`), con título y descripción para buscadores y WhatsApp.
- Aviso cuando los datos tienen más de 3 horas.
- El río de arriba hacia abajo, comparación con crecidas anteriores y lluvias aguas arriba.
- Teléfonos de emergencia en estaciones en alerta, y botón para compartir.
- Última copia disponible sin señal, con su fecha.
- Mapa de estaciones y favoritos guardados en el navegador, sin cuenta.
- Modo claro y oscuro según el sistema.

**Estado:** el dominio es [alertario.com.ar](https://alertario.com.ar); ver [cómo desplegar](DEPLOYMENT.md#vercel). Los [permisos de las fuentes](docs/PERMISOS.md) no están confirmados.

## Ejecutar

Desde la raíz, `npm start`. Requisitos y detalles en la [guía](docs/EJECUTAR.md).

## Dentro del repositorio

| Carpeta | Contenido |
|---|---|
| [apps/web](apps/web) | Interfaz web (Svelte) |
| [backend](backend) | API, worker, dominio y pruebas |
| [contracts/openapi](contracts/openapi/v1.json) | Contrato HTTP |
| [infrastructure](infrastructure) | PostgreSQL, migraciones y despliegue |
| [docs](docs/README.md) | Guías, decisiones y evidencia |

Para desarrollar: [arquitectura](ARCHITECTURE.md) · [pruebas](TESTING.md). Para operar: [despliegue](DEPLOYMENT.md) · [fuentes](DATA-SOURCES.md).
