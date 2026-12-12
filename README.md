# DBCC · Taller Semana 12

Aplicación académica de VA Digital Solutions para organizar miembros, actividades, eventos y participación del Club de Negocios Digitales de la UDLA. Usa .NET 10 MAUI, C#, XAML y SQLite local. Microsoft Teams puede alojar los recursos enlazados desde una actividad. Este proyecto no sincroniza datos entre dispositivos ni se conecta a Teams o Telegram.

## Compilar y ejecutar

Instala el SDK de .NET 10 compatible con `global.json` y ejecuta los comandos desde la raíz del repositorio. En Windows, instala las cargas `maui-windows` y `maui-android` con `dotnet workload restore proyecto/DBCC/DBCC.csproj` o con el instalador de Visual Studio. Para Android se requieren además el SDK de Android y un JDK compatible.

```powershell
dotnet build proyecto/DBCC/DBCC.csproj -f net10.0-windows10.0.19041.0 -p:TargetFrameworks=net10.0-windows10.0.19041.0 -p:WindowsAppSDKSelfContained=true -p:RuntimeIdentifier=win-x64 -p:SelfContained=true -c Debug
dotnet build proyecto/DBCC/DBCC.csproj -f net10.0-android -p:TargetFrameworks=net10.0-android -c Debug
```

En Windows, abre `DBCC.exe` desde `proyecto/DBCC/bin/Debug/net10.0-windows10.0.19041.0/win-x64/`. Si el empaquetado falla por la longitud de la ruta, clona el repositorio cerca de la raíz de la unidad. En Visual Studio puedes abrir `proyecto/DBCC/DBCC.csproj` y seleccionar Windows Machine o un dispositivo Android.

## Prueba de demostración

1. Intenta iniciar sesión con una clave incorrecta y comprueba el mensaje. Después usa `admin` / `Admin123`.
2. Abre los cuatro módulos. En cada uno crea un registro de prueba, búscalo, edítalo, cancela el borrado y luego confírmalo. Participación necesita un miembro y una actividad existentes.
3. Crea un evento, cierra la aplicación y vuelve a abrirla. Comprueba que se conserva el evento y que los registros de demostración no se repiten. Luego elimina el evento y cierra sesión.

La cuenta de demostración se crea en SQLite con una sal aleatoria y una clave derivada con PBKDF2. Todos los registros de demostración son ficticios.

En Windows, la compilación Debug admite `DBCC_EVIDENCE_DIR` para ejecutar el recorrido por los controles y guardar capturas y resultados en esa carpeta. El recorrido usa una base SQLite de pruebas independiente.
