# Decisiones vigentes

Revisión documental: 30/12/2026. Los ADR explican las razones.

| ID | Decisión y estado |
|---|---|
| D01–03 | Implementado: API propia, monolito modular .NET 10, hosts API y worker separados |
| D04 | Implementado: PostgreSQL/PostGIS con Npgsql y SQL; sin Redis ni TimescaleDB |
| D05 | Sustituida por D20 |
| D06 | Vigente: medición, cálculo, umbral y aviso oficial son conceptos distintos |
| D07 | Consulta sin cuenta; sin instalación ni token push |
| D08 | Mapa web con Leaflet y Argenmap (IGN) |
| D09 | SMN: no inventar feed ni cobertura; consulta manual hasta verificar integración |
| D10 | Producto gratuito, sin IA, predicción, monetización ni multiempresa |
| D11–12 | Hosting sin contratar; piloto hidrológico y cobertura por aprobar |
| D13 | Titular confirmó tope de referencia US$100/mes (4/10/2026); no autoriza gastos |
| D14–15 | Demo inmediata con 14 días ficticios, separados de datos reales; sin espera previa para abrirla |
| D16 | Recolección INA y publicación separadas: derechos permiten recopilar; revisión hidrológica permite publicar/calcular |
| D17 | DigitalOcean: primera opción provisional a cotizar; [ADR-008](docs/adr/008-hosting-beta.md) |
| D18 | Cierre técnico separado de activación de fuentes y operación pública |
| D19 | Sustituida por D20 |

## D20: solo web (30/12/2026)

- Pedido del titular: se elimina la app móvil; la única interfaz es la web (Svelte), servida por la API.
- Sin avisos al usuario. El motor y el outbox del servidor se conservan inactivos.
- Modo `LiveData` para uso local, con los [límites de fuentes](DATA-SOURCES.md) sin resolver.

Para cambiar una decisión: registrar fecha, motivo, impacto, evidencia y ADR afectado. No sustituir derechos o revisión hidrológica por un cambio de alcance.
