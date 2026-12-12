using DBCC.Datos;
using DBCC.Modelos;
using System.Globalization;
namespace DBCC;
public partial class MiembrosPage : ContentPage
{
 int id;
 bool ocupada;
 List<MiembrosModel> registros=new();
 public MiembrosPage() { InitializeComponent(); Limpiar(); }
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

   registros=await db.Table<MiembrosModel>().ToListAsync(); Filtrar();
  } catch(Exception ex) { Error("No se pudo cargar: "+ex.Message); }
 }
 void OnBuscar(object? s,TextChangedEventArgs e) { if(Lista!=null) Filtrar(); }
 void Filtrar()
 {
  string q=Buscar.Text?.Trim() ?? "";
  var lista=registros.Where(x=>q.Length==0 || x.Nombre.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Correo.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Rol.Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
  // Al ocultar una selección se limpia también su Id: evita editar o borrar a ciegas.
  bool oculta=id!=0 && !lista.Any(x=>x.Id==id);
  Lista.ItemsSource=lista;
  if(oculta) Limpiar();
  else if(id!=0) Lista.SelectedItem=lista.FirstOrDefault(x=>x.Id==id);
  Conteo.Text=$"{lista.Count} registros · selecciona para editar";
 }
 void OnSeleccionar(object? s,SelectionChangedEventArgs e)
 {
  if(e.CurrentSelection.FirstOrDefault() is not MiembrosModel x) return;
  id=x.Id;TituloFormulario.Text=$"Editar registro #{id}";
  FNombre.Text=x.Nombre;FCorreo.Text=x.Correo;FRol.SelectedItem=x.Rol;FActivo.IsToggled=x.Activo;
  Mensaje.Text="";
 }
 void Limpiar() { id=0; if(Lista!=null) Lista.SelectedItem=null; FNombre.Text="";FCorreo.Text="";FRol.SelectedIndex=0;FActivo.IsToggled=false; TituloFormulario.Text="Nuevo registro";Mensaje.Text=""; }
 void OnNuevo(object? s,EventArgs e)=>Limpiar();
 bool Error(string texto) { Mensaje.Text=texto;return false; }
 async void OnGuardar(object? s,EventArgs e)=>await GuardarAsync();
 internal async Task<bool> GuardarAsync()
 {
  if(ocupada) return false;ocupada=true;
  try {
   var db=await BaseDatos.AbrirAsync();
   var x=new MiembrosModel { Id=id, Nombre=FNombre.Text?.Trim() ?? "", Correo=FCorreo.Text?.Trim() ?? "", Rol=FRol.SelectedItem as string ?? "", Activo=FActivo.IsToggled };
   if(string.IsNullOrWhiteSpace(x.Nombre)) return Error("Escribe el nombre del miembro.");
 if(!System.Text.RegularExpressions.Regex.IsMatch(x.Correo,@"^[^@\s]+@udla\.edu\.ec$",System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return Error("Usa un correo válido @udla.edu.ec.");
 if(string.IsNullOrWhiteSpace(x.Rol)) return Error("Selecciona el rol.");
 var existentes=await db.Table<MiembrosModel>().ToListAsync();
 if(existentes.Any(v=>v.Id!=x.Id && v.Correo.Equals(x.Correo,StringComparison.OrdinalIgnoreCase))) return Error("Ese correo ya está registrado.");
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
  try { var db=await BaseDatos.AbrirAsync();if(await db.Table<ActividadesModel>().Where(x=>x.MiembroId==id).CountAsync()>0 || await db.Table<ParticipacionModel>().Where(x=>x.MiembroId==id).CountAsync()>0) return Error("No se puede eliminar: el miembro tiene actividades o participación asociada.");
   if(await db.DeleteAsync<MiembrosModel>(id)!=1) return Error("El registro ya no existe.");
   await CargarAsync();Limpiar();Mensaje.Text="Registro eliminado.";return true;
  } catch(Exception ex) { return Error("No se pudo eliminar: "+ex.Message); }
  finally { ocupada=false; }
 }
#if DEBUG
 // Este recorrido usa los controles reales y los mismos manejadores del usuario.
 internal async Task ProbarAsync()
 {
  await CargarAsync();Limpiar();await MainPage.CapturarAsync("04_miembros_lista");
  var db=await BaseDatos.AbrirAsync();int antes=await db.Table<MiembrosModel>().CountAsync();
  FNombre.Text="Miembro de prueba CRUD"; FCorreo.Text="crud@udla.edu.ec"; FRol.SelectedIndex=2; FActivo.IsToggled=true;
  if(!await GuardarAsync()) throw new Exception("Crear Miembros: "+Mensaje.Text);
  if(await db.Table<MiembrosModel>().CountAsync()!=antes+1) throw new Exception("Insert no persistió Miembros");
  var creado=await db.Table<MiembrosModel>().OrderByDescending(v=>v.Id).FirstAsync();
  Lista.SelectedItem=registros.Single(v=>v.Id==creado.Id);
  FNombre.Text="Miembro CRUD editado";
  await MainPage.CapturarAsync("05_miembros_edicion");
  if(!await GuardarAsync()) throw new Exception("Editar Miembros: "+Mensaje.Text);
  if((await db.FindAsync<MiembrosModel>(creado.Id)).Nombre!="Miembro CRUD editado") throw new Exception("La edición no persistió en Miembros");
  Lista.SelectedItem=registros.Single(v=>v.Id==creado.Id);
  FNombre.Text="";
  if(await GuardarAsync()) throw new Exception("Validación ausente en Miembros");
  await FormularioPanel.ScrollToAsync(Mensaje,ScrollToPosition.Center,false);
  await MainPage.CapturarAsync("06_miembros_validacion");
  await FormularioPanel.ScrollToAsync(0,0,false);
  FNombre.Text="Miembro CRUD editado";
  Buscar.Text="Miembro CRUD editado";
  if(((IEnumerable<MiembrosModel>)Lista.ItemsSource).Count()==0) throw new Exception("Buscar no devolvió resultados en Miembros");
  Buscar.Text="sin-coincidencias-XYZ";
  if(((System.Collections.IEnumerable)Lista.ItemsSource).Cast<object>().Any() || id!=0) throw new Exception("El filtro oculto conserva un Id seleccionado");
  Buscar.Text="";
  Lista.SelectedItem=registros.Single(v=>v.Id==creado.Id);
  if(!await EliminarAsync()) throw new Exception("Eliminar Miembros: "+Mensaje.Text);
  if(await db.Table<MiembrosModel>().CountAsync()!=antes) throw new Exception("Delete no persistió Miembros");
  MainPage.RegistrarPaso("Miembros: alta, listado, edición, búsqueda con y sin coincidencias, validación y eliminación comprobadas");
 }
#endif
}
