using DBCC.Datos;
using DBCC.Modelos;
using System.Globalization;
namespace DBCC;
public partial class EventosPage : ContentPage
{
 int id;
 bool ocupada;
 List<EventosModel> registros=new();
 public EventosPage() { InitializeComponent(); Limpiar(); }
 protected override async void OnAppearing() { base.OnAppearing(); await CargarAsync(); }
 // Cambia de dos columnas a dos filas en pantallas pequeñas.
 void OnSizeChanged(object? s,EventArgs e)
 {
  bool movil=Width<720;
  Paneles.ColumnDefinitions.Clear(); Paneles.RowDefinitions.Clear();
  Paneles.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
  if(!movil) Paneles.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
  Paneles.RowDefinitions.Add(new RowDefinition(movil ? new GridLength(190) : GridLength.Star));
  if(movil) Paneles.RowDefinitions.Add(new RowDefinition(GridLength.Star));
  Grid.SetColumn(FormularioPanel,movil?0:1);Grid.SetRow(FormularioPanel,movil?1:0);
 }
 internal async Task CargarAsync()
 {
  try {
   var db=await BaseDatos.AbrirAsync();

   registros=await db.Table<EventosModel>().ToListAsync(); Filtrar();
  } catch(Exception ex) { Error("No se pudo cargar: "+ex.Message); }
 }
 void OnBuscar(object? s,TextChangedEventArgs e) { if(Lista!=null) Filtrar(); }
 void Filtrar()
 {
  string q=Buscar.Text?.Trim() ?? "";
  var lista=registros.Where(x=>q.Length==0 || x.Nombre.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Descripcion.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Hora.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Lugar.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Responsable.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Tipo.Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
  // Al ocultar una selección se limpia también su Id: evita editar o borrar a ciegas.
  bool oculta=id!=0 && !lista.Any(x=>x.Id==id);
  Lista.ItemsSource=lista;
  if(oculta) Limpiar();
  else if(id!=0) Lista.SelectedItem=lista.FirstOrDefault(x=>x.Id==id);
  Conteo.Text=$"{lista.Count} registros · selecciona para editar";
 }
 void OnSeleccionar(object? s,SelectionChangedEventArgs e)
 {
  if(e.CurrentSelection.FirstOrDefault() is not EventosModel x) return;
  id=x.Id;TituloFormulario.Text=$"Editar registro #{id}";
  FNombre.Text=x.Nombre;FDescripcion.Text=x.Descripcion;FFecha.Date=x.Fecha;FHora.Text=x.Hora;FLugar.Text=x.Lugar;FResponsable.Text=x.Responsable;FTipo.SelectedItem=x.Tipo;
  Mensaje.Text="";
 }
 void Limpiar() { id=0; if(Lista!=null) Lista.SelectedItem=null; FNombre.Text="";FDescripcion.Text="";FFecha.Date=DateTime.Today;FHora.Text="";FLugar.Text="";FResponsable.Text="";FTipo.SelectedIndex=0; TituloFormulario.Text="Nuevo registro";Mensaje.Text=""; }
 void OnNuevo(object? s,EventArgs e)=>Limpiar();
 bool Error(string texto) { Mensaje.Text=texto;return false; }
 async void OnGuardar(object? s,EventArgs e)=>await GuardarAsync();
 internal async Task<bool> GuardarAsync()
 {
  if(ocupada) return false;ocupada=true;
  try {
   var db=await BaseDatos.AbrirAsync();
   if(FFecha.Date is null || FTipo.SelectedIndex<0) return Error("Selecciona fecha y tipo de evento.");
   var x=new EventosModel { Id=id, Nombre=FNombre.Text?.Trim() ?? "", Descripcion=FDescripcion.Text?.Trim() ?? "", Fecha=FFecha.Date ?? DateTime.Today, Hora=FHora.Text?.Trim() ?? "", Lugar=FLugar.Text?.Trim() ?? "", Responsable=FResponsable.Text?.Trim() ?? "", Tipo=FTipo.SelectedItem as string ?? "" };
   if(string.IsNullOrWhiteSpace(x.Nombre) || string.IsNullOrWhiteSpace(x.Lugar) || string.IsNullOrWhiteSpace(x.Responsable)) return Error("Completa el nombre, lugar y responsable.");
 if(!TimeOnly.TryParseExact(x.Hora,"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out _)) return Error("Escribe la hora como HH:mm, por ejemplo 15:30.");
   // Id cero inserta; un Id existente actualiza el registro seleccionado.
   if(x.Id==0) await db.InsertAsync(x); else { if(await db.UpdateAsync(x)!=1) return Error("El registro ya no existe."); }
   await CargarAsync();Limpiar();Mensaje.Text="Registro guardado correctamente.";return true;
  } catch(FormatException) { return Error("Revisa los campos numéricos."); }
  catch(OverflowException) { return Error("El número ingresado es demasiado grande."); }
  catch(Exception ex) { return Error("No se pudo guardar: "+ex.Message); }
  finally { ocupada=false; }
 }
 async void OnEliminar(object? s,EventArgs e)
 {
  if(ocupada) return;
  if(id==0) { Error("Selecciona un registro primero.");return; }
  int confirmado=id;
  if(await DisplayAlertAsync("Eliminar registro","¿Deseas eliminar el registro seleccionado?","Eliminar","Cancelar") && id==confirmado) await EliminarAsync();
 }
 internal async Task<bool> EliminarAsync()
 {
  if(ocupada || id==0) return false;ocupada=true;
  try { var db=await BaseDatos.AbrirAsync();
   if(await db.DeleteAsync<EventosModel>(id)!=1) return Error("El registro ya no existe.");
   await CargarAsync();Limpiar();Mensaje.Text="Registro eliminado.";return true;
  } catch(Exception ex) { return Error("No se pudo eliminar: "+ex.Message); }
  finally { ocupada=false; }
 }
#if DEBUG
 // Las dos fases se ejecutan en procesos distintos y usan la misma base de pruebas.
 internal async Task ProbarReinicioAsync(string fase)
 {
  const string nombre="DBCC QAREINICIO";
  await CargarAsync();
  var db=await BaseDatos.AbrirAsync();
  if(fase=="crear")
  {
   Limpiar();
   FNombre.Text=nombre;
   FDescripcion.Text="Evento temporal para verificar el reinicio de DBCC.";
   FHora.Text="17:45";
   FLugar.Text="Aula QA";
   FResponsable.Text="Miembro Demo Uno";
   if(!await GuardarAsync()) throw new Exception(Mensaje.Text);
  }
  var evento=await db.Table<EventosModel>().Where(x=>x.Nombre==nombre).ToListAsync();
  if(evento.Count != 1 || evento[0].Hora != "17:45" || evento[0].Lugar != "Aula QA") throw new Exception("No se encontró el evento de reinicio con sus valores esperados.");
  if(await db.Table<EventosModel>().CountAsync()!=4 || await db.Table<MiembrosModel>().CountAsync()!=3 || await db.Table<ActividadesModel>().CountAsync()!=3 || await db.Table<ParticipacionModel>().CountAsync()!=3 || await db.Table<Usuario>().CountAsync()!=1)
   throw new Exception("El conteo no coincide con el conjunto de prueba sin duplicados.");
  Buscar.Text=nombre;
  Lista.SelectedItem=registros.Single(x=>x.Id==evento[0].Id);
  await FormularioPanel.ScrollToAsync(Mensaje,ScrollToPosition.Center,false);
  await MainPage.CapturarAsync(fase=="crear" ? "17_persistencia_crear" : "18_persistencia_reabrir");
  MainPage.GuardarResultado($"OK: {fase}; proceso {Environment.ProcessId}; evento #{evento[0].Id}, hora 17:45, Aula QA; conteos 4/3/3/3 y 1 cuenta.");
 }
 // Este recorrido usa los controles reales y los mismos manejadores del usuario.
 internal async Task ProbarAsync()
 {
  await CargarAsync();Limpiar();await MainPage.CapturarAsync("10_eventos_lista");
  var db=await BaseDatos.AbrirAsync();int antes=await db.Table<EventosModel>().CountAsync();
  FNombre.Text="Evento de prueba CRUD";FDescripcion.Text="Registro temporal de prueba";FHora.Text="16:00";FLugar.Text="Aula de demostración";FResponsable.Text="Miembro Demo Uno";FTipo.SelectedIndex=0;
  if(!await GuardarAsync()) throw new Exception("Crear Eventos: "+Mensaje.Text);
  if(await db.Table<EventosModel>().CountAsync()!=antes+1) throw new Exception("Insert no persistió Eventos");
  var creado=await db.Table<EventosModel>().OrderByDescending(v=>v.Id).FirstAsync();
  Lista.SelectedItem=registros.Single(v=>v.Id==creado.Id);
  FNombre.Text="Evento CRUD editado";
  await MainPage.CapturarAsync("11_eventos_edicion");
  if(!await GuardarAsync()) throw new Exception("Editar Eventos: "+Mensaje.Text);
  if((await db.FindAsync<EventosModel>(creado.Id)).Nombre!="Evento CRUD editado") throw new Exception("La edición no persistió en Eventos");
  Lista.SelectedItem=registros.Single(v=>v.Id==creado.Id);
  FHora.Text="25:99";
  if(await GuardarAsync()) throw new Exception("Validación ausente en Eventos");
  await FormularioPanel.ScrollToAsync(Mensaje,ScrollToPosition.Center,false);
  await MainPage.CapturarAsync("12_eventos_validacion");
  await FormularioPanel.ScrollToAsync(0,0,false);
  FHora.Text="16:00";
  Buscar.Text="Evento CRUD editado";
  if(((IEnumerable<EventosModel>)Lista.ItemsSource).Count()==0) throw new Exception("Buscar no devolvió resultados en Eventos");
  Buscar.Text="sin-coincidencias-XYZ";
  if(((System.Collections.IEnumerable)Lista.ItemsSource).Cast<object>().Any() || id!=0) throw new Exception("El filtro oculto conserva un Id seleccionado");
  Buscar.Text="";
  Lista.SelectedItem=registros.Single(v=>v.Id==creado.Id);
  if(!await EliminarAsync()) throw new Exception("Eliminar Eventos: "+Mensaje.Text);
  if(await db.Table<EventosModel>().CountAsync()!=antes) throw new Exception("Delete no persistió Eventos");
  MainPage.RegistrarPaso("Eventos: alta, listado, edición, búsqueda con y sin coincidencias, validación y eliminación comprobadas");
 }
#endif
}
