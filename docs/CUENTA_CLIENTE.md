# Cuenta del cliente

Entrada: iniciar sesión como cliente y elegir **Mi cuenta** en el menú superior,
o visitar `/Cuenta`. Se conserva el flujo independiente de `/Admin/Login`.

## Pantallas

- **Resumen:** nombre y correo actuales, foto o iniciales, totales propios de
  pedidos, favoritos y direcciones, tres pedidos recientes con sus importes
  históricos y enlace al detalle.
- **Mis pedidos:** listado y detalle de las compras del cliente.
- **Favoritos:** piezas guardadas, enlace al producto y opción de quitarlo.
- **Direcciones:** alta, edición y eliminación con la validación existente.
- **Mis datos:** nombre, teléfono y correo informativo; gestión de foto de perfil.
- **Cambio de contraseña:** exige contraseña actual, nueva y confirmación.
- **Cerrar sesión:** POST protegido por antiforgery.

Las secciones comparten `_CuentaLayout` y `_NavegacionCuenta`. El resumen usa
`IResumenCuentaService`, consulta `IAppDbContext` y recibe la identidad mediante
`IUsuarioActual`. Cada consulta filtra por el cliente de la sesión, no por un ID
que llegue desde el navegador. Las vistas reciben ViewModels.

## Foto de perfil

En **Mis datos**, elegir una imagen, revisar la vista previa y pulsar **Guardar
foto**. La selección por sí sola no guarda. **Quitar foto** restaura las iniciales.
Se admiten JPG, PNG y WebP de hasta 5 MB. Se reutilizan los validadores de formato
existentes para comprobar el contenido, además de la extensión. Un archivo
rechazado conserva la foto anterior.

`FotoPerfilService` valida identidad y archivo. `IAlmacenFotosPerfil` desacopla
el servicio de `AlmacenFotosPerfil`, que guarda un archivo por usuario en
`BlackCode.Web/App_Data/perfiles`. El reemplazo se hace mediante un temporal
en la misma carpeta y movimiento final. No se usa el nombre enviado como ruta.

`/Cuenta/FotoPerfil` exige sesión y devuelve únicamente la foto de ese usuario,
con tipo MIME explícito, `nosniff` y caché deshabilitada. Los archivos están fuera
de `wwwroot` y se excluyen de Git. No se agregan tablas ni columnas.

En otra PC que clone el repositorio aparecerán las iniciales hasta cargar una
foto en ese servidor. Para trasladar perfiles existentes, respaldar y restaurar
`App_Data/perfiles` junto con la misma base de datos, conservando los IDs de los
usuarios. La carpeta necesita permisos de escritura para la aplicación y debe
persistir entre publicaciones.

## Referencia y verificación

Referencia: Figma, página **02 - Usuario registrado**, V2, nodo `15:27`.
Ese nodo es una captura completa. Se reconstruye el área personal con Razor y
CSS funcionales; el contenido, las fotos y los contadores provienen del usuario.
Se conserva el pie de página y la configuración comercial de la tienda.

- Build Release: sin errores ni advertencias del compilador.
- Suite xUnit: 122 pruebas aprobadas, incluyendo aislamiento del resumen,
  cuentas vacías/inactivas, formatos de foto, tamaño e identidad.
- Navegador HTTPS con SQLite temporal y cuentas ficticias: entrada desde el
  menú, navegación, actualización de datos y saludo, direcciones, favoritos,
  foto con vista previa/persistencia/eliminación, rechazo de archivos inválidos,
  antiforgery, cambio de contraseña y cierre/reingreso.
- Ocho vistas a 390 px sin desbordamiento horizontal de la página; las tablas
  conservan desplazamiento dentro de su contenedor.

La comprobación de estas pantallas con F5 y MySQL local corresponde al entorno
de desarrollo. Las pruebas de navegador usan una base temporal y no modifican
la base del usuario.
