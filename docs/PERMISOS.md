# Permisos para publicar la web

Revisado el 30/12/2026. No es asesoramiento legal. No se envió ningún mensaje.

## Qué hace falta

| Datos | Situación | Qué hacer |
|---|---|---|
| Red Hidrológica Nacional (sensores y lluvia) | El [SNIH publica sus términos](https://snih.hidricosargentina.gob.ar/Terminos.aspx): permite cualquier uso, incluso comercial | Citar la fuente, mostrar la fecha de actualización y no alterar el sentido. Confirmar en la consulta al INA que rige también al leerlos desde su API |
| Alturas de Prefectura e histórico, vía API del INA | No se encontró licencia | Consultar al INA |
| Dirección de Hidráulica de Entre Ríos | No se encontró licencia | Pedir autorización, o quitar esa fuente |
| Mapa Argenmap (IGN) | Se muestra la atribución | Revisar las condiciones de uso del IGN antes de publicar |

## Pasos

1. Enviar las dos cartas de abajo desde tu correo, con tu nombre.
2. Guardar la respuesta, con fecha y alcance, y anotarla en [fuentes](../DATA-SOURCES.md).
3. Sin respuesta del INA en unas dos semanas, presentar un pedido de acceso a la información pública (Ley 27.275) por [Trámites a Distancia](https://tramitesadistancia.gob.ar).
4. Mientras falte un permiso, no publicar esa fuente.

## Carta al INA

Para: `alerta@ina.gob.ar` (Sistema de Información y Alerta Hidrológico, (011) 4480-4500 int. 1608). Copia: `ina@ina.gob.ar`.

> **Asunto:** Condiciones de uso de datos de la API A5 para una web gratuita
>
> Hola. Estoy desarrollando AlertaRío Argentina, una web gratuita para consultar la altura de los ríos. Todavía no está publicada.
>
> Uso la API A5: series de Prefectura Naval (`alturas_prefe`), sensores y lluvia de la Red Hidrológica Nacional (`sat2`). Consulto los niveles como máximo una vez por hora, muestro la fuente y la fecha de cada dato, aclaro que no están validados y que no es un aviso oficial.
>
> Quisiera saber:
> 1. ¿Puedo almacenar, mostrar y redistribuir estos datos? ¿Con qué condiciones y atribución?
> 2. ¿Corresponde pedir permiso también a Prefectura Naval?
> 3. ¿Hay límites de consulta que deba respetar?
> 4. ¿Dónde se documentan los ceros de escala, los niveles de alerta y evacuación y las revisiones?
>
> Gracias. [Nombre, teléfono]

## Carta a la Dirección de Hidráulica de Entre Ríos

Para: `hidraulica@hidraulica.gob.ar`. Teléfono (0343) 4207809, Racedo 233, Paraná.

> **Asunto:** Autorización para mostrar los niveles del río Gualeguay
>
> Hola. Estoy desarrollando AlertaRío Argentina, una web gratuita para consultar la altura de los ríos. Todavía no está publicada.
>
> Quisiera mostrar las alturas diarias de Puerto Ruiz y Rosario del Tala que publican en <https://hidraulica.gob.ar/gualeguay_nivhidr.php>, citándolos como fuente, con la fecha y un enlace a su página, consultando como máximo una vez por hora.
>
> ¿Me autorizan? ¿Con qué condiciones? Además, para Rosario del Tala su valor difiere del sensor de la Red Hidrológica Nacional: ¿se miden en la misma escala y con el mismo cero?
>
> Gracias. [Nombre, teléfono]
