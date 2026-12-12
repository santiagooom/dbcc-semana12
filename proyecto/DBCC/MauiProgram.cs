namespace DBCC;
public static class MauiProgram
{
 public static MauiApp CreateMauiApp()
 {
  var builder = MauiApp.CreateBuilder();
  // El taller usa constructores normales, sin registrar servicios de aplicación.
  builder.UseMauiApp<App>();
  return builder.Build();
 }
}
