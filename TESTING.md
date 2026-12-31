# Pruebas

Las pruebas ordinarias usan datos sintéticos o fuentes simuladas y no consultan organismos.

## Backend

Desde la raíz:

```powershell
dotnet restore backend/AlertaRio.sln --locked-mode
dotnet test backend/tests/AlertaRio.ContractTests --configuration Release
docker compose -f infrastructure/compose.yaml up -d
./infrastructure/db/apply-local-migrations.ps1
dotnet test backend/tests/AlertaRio.DbIntegrationTests --configuration Release
./infrastructure/db/verify-local-restore.ps1
```

Los scripts locales requieren PowerShell 7 y el comando `docker-compose`. Usar la base local de pruebas; nunca ejecutar fixtures/smokes sobre producción. La integración necesita PostgreSQL/PostGIS real.

## Web

Desde `apps/web`:

```powershell
npm ci
npm run check
npm test
npm run build
```

Las migraciones desde cero y smokes están en el [workflow backend](.github/workflows/backend.yml); la compilación de la web, en el [workflow web](.github/workflows/web.yml).

## Qué debe conservarse

- Reintentos idempotentes, revisiones trazables y revocación efectiva.
- Calidad, frescura y umbrales independientes; una estación sin umbrales no se muestra como normal.
- La caída de una fuente adicional no oculta a las demás.
- Estados legibles sin depender del color, en claro y oscuro.
- «Estable» solo con menos de 3 cm de cambio en 24 h.
- Una copia de más de 3 horas se anuncia; una lectura de más de 36 horas es «sin datos recientes».
- Si falla el ranking o la búsqueda de localidades, las alturas se ven igual.

La publicación agrega pruebas con lectores de pantalla y en navegadores de teléfono.
