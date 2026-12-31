# Fuentes de datos

**Estado del corte:** ninguna fuente real habilitada. Hay clientes INA/GeoRef implementados y una muestra sintética independiente.

| Fuente | Evidencia disponible | Falta para habilitar |
|---|---|---|
| INA / red de procedencia PNA | Acceso público comprobado y catálogo candidato | Registrar condiciones para almacenamiento/redistribución por red; revisar cada serie |
| GeoRef | Licencia CC BY 4.0 y cuotas documentadas en F1. La web la usa para buscar localidades, con atribución y caché de un día | Activar catálogo/asociaciones |
| SMN CAP | Índice público y muestras puntuales | Verificar feed completo, ciclo Alert/Update/Cancel y términos aplicables |

**Modo `LiveData` (apagado por defecto):** la API consulta como máximo una vez por hora INA A5 (`alturas_prefe` de Prefectura y cuatro sensores del Gualeguay de la red `sat2`, RHN) y, para Puerto Ruiz y Rosario del Tala, el JSON de la [Dirección de Hidráulica de Entre Ríos](https://hidraulica.gob.ar/gualeguay_nivhidr.php) (altura diaria, sin licencia publicada). Para cada ficha pide además, al abrirla, el histórico de la serie desde 1980 (caché de un día) y la lluvia diaria de pluviómetros `sat2` (caché de tres horas). Muestra las lecturas como datos sin validar. [Cómo pedir los permisos](docs/PERMISOS.md). No pasa por las aprobaciones de publicación ni cambia el estado de permisos de esta tabla; antes de exponerlo públicamente hay que resolverlo.

Un HTTP 200 o `public=true` no prueba por sí solo derechos de redistribución. **SMN no requiere autorización individual por defecto:** una licencia abierta aplicable al recurso puede ser suficiente.

La evidencia es histórica y debe revisarse al activar: [F1 y datasets](docs/research/f1/README.md), [verificación inicial](docs/research/VERIFICATION.md), [consultas preparadas](docs/research/f1/OUTREACH.md).

La revisión hidrológica confirma unidad, datum, cadencia, retraso, umbrales y representatividad. Los 14 días simulados no sirven como evidencia de continuidad real.

[Procedimientos de activación](API-INTEGRATIONS.md) · [Pendientes](ROADMAP.md)

## Pronóstico oficial del INA

`/a5/sim/calibrados/289/corridas/last?includeProno=true` (`tabprono_central`), ocho puertos del Paraná
en la misma escala que la medición. El 312 (Paraguay) no se muestra: sus valores no coinciden con los
gráficos que publica el INA. El rango (`inferior`/`superior`) no declara probabilidad.

## Alturas medias diarias del INA

`/a5/obs/puntual/series?var_id=39&proc_id=1&estacion_id={id}` y sus observaciones: el registro largo
de cada escala (Rosario desde 1884). Se usa para comparar con otros años; solo en las estaciones
verificadas, con la escala igual a la de la medición actual en Rosario.
