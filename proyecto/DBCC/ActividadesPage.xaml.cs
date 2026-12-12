using DBCC.Datos;
using DBCC.Modelos;
using System.Globalization;
namespace DBCC;
public partial class ActividadesPage : ContentPage
{
 int id;
 bool ocupada;
 List<ActividadesModel> registros=new();
 public ActividadesPage() { InitializeComponent(); Limpiar(); }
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
   int? miembroSeleccionado=(FMiembroId.SelectedItem as MiembrosModel)?.Id;
   var miembros = await db.Table<MiembrosModel>().ToListAsync(); FMiembroId.ItemsSource=miembros;
   FMiembroId.SelectedItem=miembros.FirstOrDefault(x=>x.Id==miembroSeleccionado);
   registros=await db.Table<ActividadesModel>().ToListAsync(); Filtrar();
  } catch(Exception ex) { Error("No se pudo cargar: "+ex.Message); }
 }
 void OnBuscar(object? s,TextChangedEventArgs e) { if(Lista!=null) Filtrar(); }
 void Filtrar()
 {
  string q=Buscar.Text?.Trim() ?? "";
  var lista=registros.Where(x=>q.Length==0 || x.Titulo.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Descripcion.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Categoria.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Equipo.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Estado.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Prioridad.Contains(q,StringComparison.OrdinalIgnoreCase) || x.EnlaceRecurso.Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
  // Al ocultar una selección se limpia también su Id: evita editar o borrar a ciegas.
  bool oculta=id!=0 && !lista.Any(x=>x.Id==id);
  Lista.ItemsSource=lista;
  if(oculta) Limpiar();
  else if(id!=0) Lista.SelectedItem=lista.FirstOrDefault(x=>x.Id==id);
  Conteo.Text=$"{lista.Count} registros · selecciona para editar";
 }
 void OnSeleccionar(object? s,SelectionChangedEventArgs e)
 {
  if(e.CurrentSelection.FirstOrDefault() is not ActividadesModel x) return;
  id=x.Id;TituloFormulario.Text=$"Editar registro #{id}";
  FTitulo.Text=x.Titulo;FDescripcion.Text=x.Descripcion;FCategoria.SelectedItem=x.Categoria;FMiembroId.SelectedItem=((IEnumerable<MiembrosModel>?)FMiembroId.ItemsSource)?.FirstOrDefault(v=>v.Id==x.MiembroId);FEquipo.Text=x.Equipo;FEstado.SelectedItem=x.Estado;FPrioridad.SelectedItem=x.Prioridad;FFechaLimite.Date=x.FechaLimite;FProgreso.Text=x.Progreso.ToString(CultureInfo.CurrentCulture);FEnlaceRecurso.Text=x.EnlaceRecurso;FFijada.IsToggled=x.Fijada;
  Mensaje.Text="";
 }
 void Limpiar() { id=0; if(Lista!=null) Lista.SelectedItem=null; FTitulo.Text="";FDescripcion.Text="";FCategoria.SelectedIndex=0;FMiembroId.SelectedIndex=-1;FEquipo.Text="";FEstado.SelectedIndex=0;FPrioridad.SelectedIndex=0;FFechaLimite.Date=DateTime.Today;FProgreso.Text="0";FEnlaceRecurso.Text="";FFijada.IsToggled=false; TituloFormulario.Text="Nuevo registro";Mensaje.Text=""; }
 void OnNuevo(object? s,EventArgs e)=>Limpiar();
 bool Error(string texto) { Mensaje.Text=texto;return false; }
 async void OnGuardar(object? s,EventArgs e)=>await GuardarAsync();
 internal async Task<bool> GuardarAsync()
 {
  if(ocupada) return false;ocupada=true;
  try {
   var db=await BaseDatos.AbrirAsync();
   if(!int.TryParse(FProgreso.Text,NumberStyles.Integer,CultureInfo.CurrentCulture,out int progreso)) return Error("Escribe un progreso entero entre 0 y 100.");
   if(FFechaLimite.Date is null || FCategoria.SelectedIndex<0 || FEstado.SelectedIndex<0 || FPrioridad.SelectedIndex<0) return Error("Selecciona fecha, categoría, estado y prioridad.");
   var x=new ActividadesModel { Id=id, Titulo=FTitulo.Text?.Trim() ?? "", Descripcion=FDescripcion.Text?.Trim() ?? "", Categoria=FCategoria.SelectedItem as string ?? "", MiembroId=(FMiembroId.SelectedItem as MiembrosModel)?.Id ?? 0, Equipo=FEquipo.Text?.Trim() ?? "", Estado=FEstado.SelectedItem as string ?? "", Prioridad=FPrioridad.SelectedItem as string ?? "", FechaLimite=FFechaLimite.Date ?? DateTime.Today, Progreso=progreso, EnlaceRecurso=FEnlaceRecurso.Text?.Trim() ?? "", Fijada=FFijada.IsToggled };
   if(string.IsNullOrWhiteSpace(x.Titulo) || x.MiembroId==0) return Error("Escribe el título y selecciona un responsable.");
 if(await db.FindAsync<MiembrosModel>(x.MiembroId)==null) return Error("El responsable ya no existe. Actualiza la página.");
 if(x.Progreso<0 || x.Progreso>100) return Error("El progreso debe estar entre 0 y 100.");
 if(x.Estado=="Completada" && x.Progreso!=100) return Error("Una actividad completada debe tener 100% de progreso.");
 if(x.EnlaceRecurso.Length>0 && (!Uri.TryCreate(x.EnlaceRecurso,UriKind.Absolute,out var uri) || uri.Scheme!="https")) return Error("El recurso debe ser un enlace HTTPS válido.");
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
  try { var db=await BaseDatos.AbrirAsync();if(await db.Table<ParticipacionModel>().Where(x=>x.ActividadId==id).CountAsync()>0) return Error("No se puede eliminar: la actividad tiene participación asociada.");
   if(await db.DeleteAsync<ActividadesModel>(id)!=1) return Error("El registro ya no existe.");
   await CargarAsync();Limpiar();Mensaje.Text="Registro eliminado.";return true;
  } catch(Exception ex) { return Error("No se pudo eliminar: "+ex.Message); }
  finally { ocupada=false; }
 }
#if DEBUG
 // Este recorrido usa los controles reales y los mismos manejadores del usuario.
 internal async Task ProbarAsync()
 {
  await CargarAsync();Limpiar();await MainPage.CapturarAsync("07_actividades_lista");
  var db=await BaseDatos.AbrirAsync();int antes=await db.Table<ActividadesModel>().CountAsync();
  FTitulo.Text="Actividad de prueba CRUD";FDescripcion.Text="Creada por prueba sobre la interfaz";FCategoria.SelectedIndex=0;FMiembroId.SelectedIndex=0;FEstado.SelectedIndex=0;FPrioridad.SelectedIndex=1;FProgreso.Text="20";
  if(!await GuardarAsync()) throw new Exception("Crear Actividades: "+Mensaje.Text);
  if(await db.Table<ActividadesModel>().CountAsync()!=antes+1) throw new Exception("Insert no persistió Actividades");
  var creado=await db.Table<ActividadesModel>().OrderByDescending(v=>v.Id).FirstAsync();
  Lista.SelectedItem=registros.Single(v=>v.Id==creado.Id);
  FTitulo.Text="Actividad CRUD editada";
  await MainPage.CapturarAsync("08_actividades_edicion");
  if(!await GuardarAsync()) throw new Exception("Editar Actividades: "+Mensaje.Text);
  if((await db.FindAsync<ActividadesModel>(creado.Id)).Titulo!="Actividad CRUD editada") throw new Exception("La edición no persistió en Actividades");
  Lista.SelectedItem=registros.Single(v=>v.Id==creado.Id);
  FProgreso.Text="101";
  if(await GuardarAsync()) throw new Exception("Validación ausente en Actividades");
  await FormularioPanel.ScrollToAsync(Mensaje,ScrollToPosition.Center,false);
  await MainPage.CapturarAsync("09_actividades_validacion");
  await FormularioPanel.ScrollToAsync(0,0,false);
  FProgreso.Text="20";
  Buscar.Text="Actividad CRUD editada";
  if(((IEnumerable<ActividadesModel>)Lista.ItemsSource).Count()==0) throw new Exception("Buscar no devolvió resultados en Actividades");
  Buscar.Text="sin-coincidencias-XYZ";
  if(((System.Collections.IEnumerable)Lista.ItemsSource).Cast<object>().Any() || id!=0) throw new Exception("El filtro oculto conserva un Id seleccionado");
  Buscar.Text="";
  Lista.SelectedItem=registros.Single(v=>v.Id==creado.Id);
  if(!await EliminarAsync()) throw new Exception("Eliminar Actividades: "+Mensaje.Text);
  if(await db.Table<ActividadesModel>().CountAsync()!=antes) throw new Exception("Delete no persistió Actividades");
  MainPage.RegistrarPaso("Actividades: alta, listado, edición, búsqueda con y sin coincidencias, validación y eliminación comprobadas");
 }
#endif
}
