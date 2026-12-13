# EduAgenda

## Ejecutar

Desde Visual Studio, seleccione el perfil `http` o `https` y ejecute el proyecto.

Configure una clave JWT local para desarrollo (mínimo 32 bytes):

```powershell
dotnet user-secrets set "Jwt:Key" "reemplace-con-una-clave-local-de-32-o-mas-bytes"
```

También puede usar:

```powershell
dotnet restore
dotnet run
```

## Acceso de demostración

- Usuario: `admin`
- Contraseña: `Administrador123`

Estas credenciales corresponden al entorno de desarrollo y se configuran en `appsettings.Development.json`. En otros entornos, configure `Jwt__Key` con un secreto de al menos 32 bytes; no se proporciona una clave JWT predeterminada fuera de Development.

## Datos

La aplicación usa SQLite. La base `eventos.db` se crea automáticamente la primera vez que inicia la aplicación.
