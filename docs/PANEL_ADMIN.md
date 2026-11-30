# Panel administrativo

## Acceso y revisión local

Abre `BlackCode.slnx`, establece `BlackCode.Web` como proyecto de inicio y ejecuta
el perfil HTTPS con F5. Entra a `/Admin/Login` con una cuenta administradora ya
configurada. El acceso sin URL de retorno abre `/Admin` (Resumen).

El panel utiliza los mismos servicios y la misma base MySQL que la tienda.
No requiere nuevas migraciones. Las migraciones incluidas previamente en
develop siguen aplicándose según el arranque habitual de Development.

## Comportamiento

| Pantalla | Comprobación |
|---|---|
| Resumen | Ventas con pago aprobado, excluyendo cancelaciones; mes y fechas en hora de Lima. Pedidos por atender: pendientes de pago, pagados y en preparación. Stock bajo: variantes activas con cinco unidades o menos. |
| Productos | La publicación y el stock se muestran por separado. Retirar conserva el registro, sus variantes y las referencias históricas. |
| Producto | De una a seis fotos JPG, PNG o WebP, de hasta 5 MB cada una. La primera es la portada. Se pueden agregar tallas; las existentes se desactivan para conservar el historial. |
| Categorías | Pestañas para categorías, materiales y colores. Edición modal. No elimina registros asociados a productos. Una categoría inactiva deja de ofrecerse en la lista de categorías; los productos conservan su publicación individual. |
| Pedidos | Filtro por estado y búsqueda. El detalle muestra pago, referencia, dirección, productos e historial. Confirmar pago exige verificar el abono recibido. Cancelar exige motivo. |
| Clientes | Conserva el módulo y los modales existentes, con la navegación común del panel. |
| Reportes | Rango inclusivo de fechas de Lima, hasta un año. Incluye solamente pagos aprobados de pedidos no cancelados. El CSV usa el mismo conjunto y protege los valores de texto frente a fórmulas de hoja de cálculo. |
| Configuración | Tarifas de envío, umbral gratuito, plazos, tres mensajes de barra, WhatsApp y redes HTTPS. No expone credenciales ni ajustes de infraestructura. |

## Fotografías

Las fotos nuevas conservan el almacenamiento local existente:
`BlackCode.Web/wwwroot/img/productos/cargas`. La base guarda sus rutas web,
no rutas absolutas del equipo. Esta carpeta continúa excluida de Git: para
trasladar una instalación con fotos subidas hay que copiar tanto la base como
los archivos de cargas. Las fotos iniciales del catálogo sí están versionadas.

Si una carga múltiple falla, se eliminan únicamente los archivos nuevos de ese
intento; se conservan los anteriores. Quitar una foto de la galería cambia su
asociación al producto, sin borrar archivos que pudieran tener otras referencias.

## Diseño

Referencia: segunda fila de **03 - Administrador** en Figma y **V3** para la
portada. Las referencias finales son imágenes planas, no componentes con fotos
separadas. Se implementan sus composiciones con Razor, Bootstrap y CSS,
utilizando las fotografías existentes del proyecto y datos reales del catálogo.
Se omiten Promociones, Roles y campana conforme al alcance del panel.

## Validación

- Compilación Release de la solución y pruebas automatizadas de negocio.
- Pruebas de motivo obligatorio, estados esperados de una segunda pestaña,
  restitución única de stock, galerías, compensación de cargas, conservación de
  variantes, configuración y fechas de reportes.
- Recorrido de navegador con login y cookies reales sobre un host temporal
  HTTPS, SQLite y usuarios ficticios: módulos, modales, galería, filtros,
  exportación, permisos y formularios a 390 y 1440 píxeles.
- El test de modelo MySQL comprueba compatibilidad con las migraciones existentes.
  Estas comprobaciones no sustituyen la validación final de F5 contra la base
  MySQL de cada equipo; no se utilizaron secretos ni se modificaron datos reales.
