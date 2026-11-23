# Revisión V4

Se regeneraron los cuatro modelos con paletas independientes: marfil, gris azulado claro, acero oscuro y antracita. Los acentos pasan de naranja/cian vivos a tonos apagados. Se preservó una copia completa de la familia anterior en `versions/family_v3/`.

Ligera ahora tiene secciones cuadradas y punta escalonada en terrazas de dos capas. Actual utiliza secciones cuadradas con esquinas recortadas y una punta de escalones grandes. Expedición y Robusta conservan sus secciones circulares rasterizadas. Así la familia progresa de un lenguaje cúbico próximo a Minecraft a uno más técnico y sobrio.

Se revisaron los renders comparativos isométrico, frontal y superior. Los cuatro pares FBX/GLB pasaron reimportación. La escena comparativa pasó comprobaciones de piezas, escala, suelo común, no solapamiento y texturas independientes. La luminancia lineal del atlas del casco decrece aproximadamente 0.703 → 0.376 → 0.128 → 0.026.

Se actualizaron los FBX y PNG dentro del proyecto Unity. El helper asigna cuatro materiales propios por modelo para evitar que todas las variantes adopten el mismo color. Se verificó que los helpers C# compilan contra Unity 6000.6.0f1. La apariencia dentro del editor Unity queda pendiente de la actualización del editor; no se afirma validación visual dentro de Unity.
