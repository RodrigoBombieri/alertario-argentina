# Seguridad y privacidad

## Comportamiento actual

- Consulta sin cuenta, GPS ni identificador de instalación.
- Favoritos y última copia de los datos en el almacenamiento local del navegador; los favoritos no se envían a la API.
- Compartir abre el diálogo del sistema o WhatsApp solo cuando la persona lo pide.
- El mapa pide imágenes al Instituto Geográfico Nacional, que recibe la IP del visitante.
- Al buscar una localidad sin estación, el texto se envía a la API y de ahí a GeoRef (sin la IP del visitante).
- La [página de privacidad](apps/web/public/info/privacidad.html) tiene pendientes el responsable y el contacto.
- Fuentes y asociaciones se revisan en cada lectura publicada; revocar derechos deja de exponer esos datos. El modo `LiveData` no pasa por esas aprobaciones; es el que usa la web, también en el contenedor de Vercel.

## Operación

Guardar cadenas de conexión y `.env` fuera de Git. Restringir acceso a PostgreSQL y a backups. Conservar copias cifradas fuera del servidor y ensayar restore.

Revisar logs y retención del hosting: la ausencia de cuentas no significa ausencia de datos técnicos, como IP.

## Antes de publicar

Usar HTTPS y definir responsable, contacto y política de privacidad pública. Esta documentación técnica no sustituye esa política.

[Operación](docs/runbooks/F11-OPERATIONS.md)
