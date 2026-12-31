# Arquitectura

## Flujo

```mermaid
flowchart LR
    INA[INA y GeoRef] -->|Activación explícita| W[Worker .NET]
    W --> DB[(PostgreSQL / PostGIS)]
    DB --> API[API .NET]
    DEMO[Muestra sintética] --> API
    FUENTES[INA y Hidráulica ER] -->|Modo LiveData, caché de 1 h| API
    API --> WEB[Web Svelte]
    WEB --> LOCAL[(Favoritos en el navegador)]
```

La API selecciona un modo: demo, datos aprobados o `LiveData` (datos sin validar, el que usa la web) y sirve la web desde el mismo origen. El mapa pide las imágenes al Instituto Geográfico Nacional.

## Componentes implementados

| Componente | Tecnología y responsabilidad |
|---|---|
| API / worker | ASP.NET Core y Worker Service .NET 10; procesos separados |
| Core / Application | Reglas determinísticas y puertos |
| Infrastructure | HTTP de proveedores, normalización, persistencia e ingesta |
| Base | PostgreSQL 17 + PostGIS 3.5; Npgsql y SQL directo; 12 migraciones |
| Web | Svelte 5, TypeScript y Vite; código en `apps/web/src` |
| Gráficos / mapa | SVG propio; Leaflet con Argenmap |
| Operación | Docker Compose, health, logs JSON, scripts de monitor y respaldo |

No hay EF Core, push ni dispatcher activo. El motor/outbox del servidor se conserva inactivo.

## Reglas de diseño

- La ingesta guarda antes de publicar; reintentos y revisiones no duplican mediciones.
- Derechos, aprobación hidrológica y activación de publicación son controles separados.
- Los cálculos dependen de políticas por serie; ausencia de datos nunca significa cero o ausencia de alertas.
- Las fuentes adicionales nunca ocultan a las demás si fallan. Ampliar componentes solo con necesidad medida.

[Dominio](DOMAIN.md) · [Contrato API](docs/design/OWN-API.md) · [Decisiones](DECISIONS.md)
