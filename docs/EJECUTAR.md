# Ejecutar la web

En Windows. No hace falta base de datos ni cuentas.

## Web, con datos reales

Necesitás .NET SDK 10, Node.js 22 o posterior e internet. Desde la raíz del repositorio, un solo comando:

```powershell
npm start
```

Instala, compila, levanta el servidor y abre el navegador en <http://127.0.0.1:51737>. La primera vez tarda más. Para detener, `Ctrl+C`.

**Son datos sin validar y no hay una licencia de redistribución confirmada** ([fuentes](../DATA-SOURCES.md)): usalo en tu PC y revisá ese punto antes de publicarlo. Se actualizan como máximo una vez por hora.

Las **crecidas de la semana** comparan la mediana diaria de cada estación en los últimos siete días (hora argentina): la mayor subida desde un día bajo hasta uno posterior.

En el **río Gualeguay**, además de Puerto Ruiz (Prefectura), aparecen sensores automáticos en Villaguay, Rosario del Tala, Paso Alonso y Paso Duarte. Puerto Ruiz y Rosario del Tala muestran aparte la lectura de la Dirección de Hidráulica de Entre Ríos, que puede no coincidir.

Para desarrollar la interfaz, dejá corriendo `npm start` y ejecutá `npm run dev` en `apps/web`.

## Demo sin internet

Para ver la API con datos ficticios, sin consultar a ningún organismo:

```powershell
dotnet run --project backend/src/AlertaRio.Api --urls http://127.0.0.1:51737
```

Este modo no alimenta la web, que necesita datos reales.

## Si la web no muestra datos

Abrí <http://127.0.0.1:51737/v1/overview>: debe responder con la lista de estaciones. `sourceUnavailable` significa que el INA no respondió; reintentá en unos minutos. Si el puerto está ocupado, cerrá la otra copia de la API.
