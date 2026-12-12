using DBCC.Datos;

using DBCC.Modelos;

namespace DBCC;

public partial class MainPage : ContentPage

{

 public MainPage(string usuario) { InitializeComponent(); Saludo.Text="Hola, "+usuario; }

 protected override async void OnAppearing()

 {

  base.OnAppearing();

  try {

   var db=await BaseDatos.AbrirAsync(); var a=await db.Table<ActividadesModel>().ToListAsync();

   Resumen.Text=$"Pendientes: {a.Count(x=>x.Estado=="Pendiente")}  ·  En progreso: {a.Count(x=>x.Estado=="En progreso")}  ·  Completadas: {a.Count(x=>x.Estado=="Completada")}";

  } catch(Exception ex) { Mensaje.Text="No se pudo cargar el resumen: "+ex.Message; }

 }

 async void OnMiembros(object? s,EventArgs e)=>await Navigation.PushAsync(new MiembrosPage());

 async void OnActividades(object? s,EventArgs e)=>await Navigation.PushAsync(new ActividadesPage());

 async void OnEventos(object? s,EventArgs e)=>await Navigation.PushAsync(new EventosPage());

 async void OnParticipacion(object? s,EventArgs e)=>await Navigation.PushAsync(new ParticipacionPage());

 void OnSalir(object? s,EventArgs e) { if(Window!=null) Window.Page=new NavigationPage(new LoginPage()); }

#if DEBUG

 internal static async Task CapturarAsync(string nombre)

 {

  var dir=Environment.GetEnvironmentVariable("DBCC_EVIDENCE_DIR"); if(string.IsNullOrEmpty(dir)) return;

  await Task.Delay(500);

  Directory.CreateDirectory(dir);

  var captura=await Microsoft.Maui.Media.Screenshot.Default.CaptureAsync();

  using var input=await captura.OpenReadAsync();

  using var output=File.Create(Path.Combine(dir,nombre+".png")); await input.CopyToAsync(output);

 }

 internal static void RegistrarPaso(string texto)

 {

  var dir=Environment.GetEnvironmentVariable("DBCC_EVIDENCE_DIR");

  if(!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); File.AppendAllText(Path.Combine(dir,"pasos.txt"), DateTimeOffset.Now.ToString("O")+" "+texto+Environment.NewLine); }

 }

 internal static void GuardarResultado(string texto)

 {

  var dir=Environment.GetEnvironmentVariable("DBCC_EVIDENCE_DIR"); if(string.IsNullOrEmpty(dir)) return;

  Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"resultado.txt"),texto);

 }

 internal async Task PrepararReinicioAsync(string fase)
 {
  var eventos=new EventosPage();
  await Navigation.PushAsync(eventos);
  await eventos.ProbarReinicioAsync(fase);
 }
 internal async Task EjecutarEvidenciasAsync()

 {

  await CapturarAsync("03_inicio");

  var inicial=await BaseDatos.AbrirAsync();

  RegistrarPaso("Base de pruebas: "+inicial.DatabasePath);

  RegistrarPaso($"Conteos iniciales: miembros={await inicial.Table<MiembrosModel>().CountAsync()}, actividades={await inicial.Table<ActividadesModel>().CountAsync()}, eventos={await inicial.Table<EventosModel>().CountAsync()}, participación={await inicial.Table<ParticipacionModel>().CountAsync()}");

  var miembros=new MiembrosPage();await Navigation.PushAsync(miembros);await Task.Delay(800);await miembros.ProbarAsync();await Navigation.PopAsync();

  var actividades=new ActividadesPage();await Navigation.PushAsync(actividades);await Task.Delay(800);await actividades.ProbarAsync();await Navigation.PopAsync();

  var eventos=new EventosPage();await Navigation.PushAsync(eventos);await Task.Delay(800);await eventos.ProbarAsync();await Navigation.PopAsync();

  var participacion=new ParticipacionPage();await Navigation.PushAsync(participacion);await Task.Delay(800);await participacion.ProbarAsync();await Navigation.PopAsync();

  // Reabrir la conexión comprueba persistencia y volver a inicializar no debe duplicar.

  var db=await BaseDatos.AbrirAsync();int n=await db.Table<MiembrosModel>().CountAsync();

  await LoginPage.PrepararAsync();if(await db.Table<MiembrosModel>().CountAsync()!=n) throw new Exception("Semillas duplicadas");

  OnSalir(null,EventArgs.Empty); await Task.Delay(500);await CapturarAsync("16_sesion_cerrada");

  GuardarResultado("OK: login válido/inválido; CRUD, búsqueda y validación en 4 módulos; semillas sin duplicar; cierre de sesión. Capturas obtenidas de la aplicación MAUI ejecutada en Windows.");

 }

#endif

}
