using DBCC.Datos;
using DBCC.Modelos;
using System.Security.Cryptography;
namespace DBCC;
public partial class LoginPage : ContentPage
{
 bool preparada;
 static bool evidenciaIniciada;
 public LoginPage() { InitializeComponent(); }
 protected override async void OnAppearing()
 {
  base.OnAppearing();
  if (preparada) return;
  EntrarButton.IsEnabled = false;
  try { await PrepararAsync(); preparada = true; }
  catch (Exception ex) { Mensaje.Text = "No se pudo preparar la base de datos: " + ex.Message; }
  finally { EntrarButton.IsEnabled = preparada; }
#if DEBUG
  if (preparada && !evidenciaIniciada && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DBCC_EVIDENCE_DIR")))
  { evidenciaIniciada=true; await EvidenciaAsync(); }
#endif
 }
 public static byte[] Derivar(string clave, byte[] sal) => Rfc2898DeriveBytes.Pbkdf2(clave, sal, 100000, HashAlgorithmName.SHA256, 32);
 internal static async Task PrepararAsync()
 {
  var db = await BaseDatos.AbrirAsync();
  // Una transacción y el usuario centinela evitan sembrar de nuevo tras borrar datos.
  await db.RunInTransactionAsync(c => {
   if (c.Table<Usuario>().Any()) return;
   byte[] sal = RandomNumberGenerator.GetBytes(16);
   c.Insert(new Usuario { Nombre = "admin", Sal = Convert.ToBase64String(sal), Hash = Convert.ToBase64String(Derivar("Admin123", sal)) });
   var nombres = new[] { "Miembro Demo Uno", "Miembro Demo Dos", "Miembro Demo Tres" };
   for (int i=0;i<3;i++) {
    var miembro = new MiembrosModel { Nombre = nombres[i], Correo = $"demo{i+1}@udla.edu.ec", Rol = i==0 ? "Directiva" : "Miembro", Activo = true };
    c.Insert(miembro);
    var actividad = new ActividadesModel { Titulo = new[]{"Preparar publicación del club", "Coordinar encuentro de miembros", "Organizar recursos compartidos"}[i], Descripcion = "Registro ficticio para practicar el taller", Categoria = i==0 ? "Marketing" : "Eventos", MiembroId = miembro.Id, Equipo = "Equipo de demostración", Estado = i==2 ? "Completada" : "Pendiente", Prioridad = "Media", FechaLimite = DateTime.Today.AddDays(i+3), Progreso = i==2 ? 100 : 0, Fijada = i==0 };
    c.Insert(actividad);
    c.Insert(new EventosModel { Nombre = $"Encuentro demo {i+1}", Descripcion = "Ejemplo ficticio; no pertenece al calendario oficial", Fecha = DateTime.Today.AddDays(i+7), Hora = "15:00", Lugar = "Por confirmar", Responsable = nombres[i], Tipo = "Club" });
    c.Insert(new ParticipacionModel { MiembroId=miembro.Id, ActividadId=actividad.Id, Fecha=DateTime.Today, Horas=i+1, Xp=(i+1)*10, Aprobada=i==2 });
   }
  });
 }
 async void OnEntrar(object? sender, EventArgs e) => await EntrarAsync();
 internal async Task<bool> EntrarAsync()
 {
  EntrarButton.IsEnabled=false;
  try {
   var db=await BaseDatos.AbrirAsync();
   string nombre=UsuarioEntry.Text?.Trim() ?? "";
   var usuario=await db.Table<Usuario>().Where(x=>x.Nombre==nombre).FirstOrDefaultAsync();
   bool valida=usuario!=null && CryptographicOperations.FixedTimeEquals(Derivar(ClaveEntry.Text ?? "",Convert.FromBase64String(usuario.Sal)),Convert.FromBase64String(usuario.Hash));
   if(!valida) { Mensaje.Text="Usuario o contraseña incorrectos."; return false; }
   if(Window==null) return false;
   // Se reemplaza la raíz: la pantalla de login desaparece de la pila.
   Window.Page=new NavigationPage(new MainPage(usuario!.Nombre));
   return true;
  } catch(Exception ex) { Mensaje.Text="No se pudo iniciar sesión: "+ex.Message; return false; }
  finally { EntrarButton.IsEnabled=true; }
 }
#if DEBUG
 async Task EvidenciaAsync()
 {
  try {
   await Task.Delay(1800); await MainPage.CapturarAsync("01_login");
   UsuarioEntry.Text="admin";ClaveEntry.Text="incorrecta";
   if(await EntrarAsync()) throw new Exception("Se aceptó una contraseña incorrecta");
   await MainPage.CapturarAsync("02_login_incorrecto");
   // La referencia de la página cambia al reemplazar la raíz. Conservamos la ventana.
   var ventana=Window ?? throw new InvalidOperationException("No se encontró la ventana de DBCC.");
   ClaveEntry.Text="Admin123";
   if(!await EntrarAsync()) throw new Exception("Falló el login válido");
   await Task.Delay(1200);
   var main=(MainPage)((NavigationPage)ventana.Page!).CurrentPage;
   var fase=Environment.GetEnvironmentVariable("DBCC_EVIDENCE_RESTART");
   if(fase is "crear" or "reabrir") await main.PrepararReinicioAsync(fase);
   else await main.EjecutarEvidenciasAsync();
  } catch(Exception ex) { MainPage.GuardarResultado("ERROR: "+ex); }
 }
#endif
}
