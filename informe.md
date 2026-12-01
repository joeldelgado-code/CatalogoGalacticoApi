# Informe EC 4 — Catálogo Galáctico API

**Fecha:** 1 de diciembre de 2026 · **Tecnología:** ASP.NET Core 10, EF Core y MySQL

## 1. Riesgos identificados y correcciones

| Riesgo | Consecuencia | Corrección y estado |
|---|---|---|
| **1. Exposición de información sensible.** `CardPersonajeService` descifraba la debilidad secreta y la devolvía mediante `CardPersonajeDto`. | Cualquier consumidor de los GET de cartas podía obtener el secreto en texto legible. | **Corregido:** se eliminó `DebilidadSecreta` del DTO y se modificaron `ListarAsync()` y `ObtenerPorIdAsync()` para no descifrar ni devolver ese dato. Se verificó `GET /api/CardsPersonaje`: `200 OK` y el JSON ya no contiene `debilidadSecreta`. El dato continúa cifrado en MySQL. |
| **2. Modificación y consulta no autorizadas.** Los endpoints originales no exigían autenticación y los eventos no estaban restringidos por propietario. | Usuarios no identificados podían modificar información o acceder a eventos ajenos. | **Corregido:** se implementó login JWT y hash de contraseñas; se protegieron los controladores con `[Authorize]` y `POST /api/Usuarios` exige el rol `Administrador`. Cada evento guarda `UsuarioId`: los usuarios normales acceden a sus propios eventos y el administrador puede acceder a todos. |
| **3. Consultas sin paginación.** Los listados de personajes, cartas, eventos y estadísticas recuperan todos los registros mediante `ToListAsync()`. | El crecimiento de datos puede aumentar el consumo de memoria y los tiempos de respuesta. | **Pendiente:** se identificó la necesidad de agregar paginación y un tamaño máximo, pero no se alcanzó a implementar. |

## 2. Autenticación, autorización y respuestas HTTP

El login está en `POST /api/Auth/login`. El JWT contiene identificador y rol. Se configuró un límite de cinco intentos por IP cada minuto; el sexto intento dentro de la ventana devolvió `429`. CORS está registrado mediante `Cors:Origins` y puede configurarse por variables de entorno; no se hizo una prueba desde navegador porque el proyecto no tiene frontend.

| Prueba | Credencial | Respuesta observada |
|---|---|---:|
| `GET /api/CardsPersonaje` | Token válido | `200 OK` |
| `GET /api/CardsPersonaje` | Sin token | `401 Unauthorized` |
| `POST /api/Usuarios` | Sin token | `401 Unauthorized` |
| `POST /api/Usuarios` | Token de usuario normal | `403 Forbidden` |
| `POST /api/Usuarios` con usuario duplicado | Token administrador | `409 Conflict` — pasó la autorización y el servicio detectó el duplicado |
| Sexto intento de `POST /api/Auth/login` en un minuto | Credenciales incorrectas | `429 Too Many Requests` |

## 3. Logs y manejo de errores

Serilog registra en consola y en archivos diarios en `logs/` (retención de 14 archivos). `.gitignore` excluye `logs/`, `.env`, `bin/` y `obj/`. `ContextoPeticionMiddleware` genera `X-Correlation-Id` y registra IP, agente de usuario, huella y duración; los `403` se registran como `Warning`. Se implementó y registró `ManejadorGlobalExcepciones` con respuestas `ProblemDetails`, sin exponer el detalle interno en la respuesta y registrando la excepción en los logs.

**Fragmento comprobado para una respuesta 403:**

```text
2026-12-01 09:35:22.954 WRN cid=743affe5 ip=::1 ua=[PostmanRuntime/7.56.1] huella=a4b54ece0137 Acceso prohibido: POST /api/Usuarios respondió 403 en 21 ms (usuario 2)
```

`WRN`: nivel Warning; `cid`: identificador de correlación; `ip`: dirección IP; `ua`: cliente Postman; `huella`: hash de IP y agente; `403`: acceso prohibido; `21 ms`: duración; `usuario 2`: usuario autenticado. Se comprobó que `X-Correlation-Id` también aparece en la cabecera HTTP. **Pendiente de verificar en ejecución:** provocar una excepción no controlada y comprobar la respuesta `ProblemDetails`.

## 4. Docker, publicación y despliegue

Se crearon `Dockerfile` de dos etapas, `.dockerignore`, `docker-compose.yml` y `.env.example`. Los secretos reales están en `.env`, ignorado por Git. Docker Compose levantó la API y MySQL; las migraciones se aplican al iniciar la API. `GET http://localhost:8080/health` respondió `200 OK` y `Healthy`.

**Imagen pública:** `joeldelgado22/catalogo-galactico-api:1.0`. Se verificó su acceso público con `docker logout` seguido de `docker pull` exitoso.

**Render:** no se alcanzó a desplegar el servicio; no hay URL pública que informar. Falta crear los servicios en Render y configurar la conexión a MySQL en la nube.

**Pendiente:** paginación, prueba de ejecución del manejador global y despliegue en Render. Docker sí funcionó localmente; no hubo error de instalación o ejecución que reportar.
