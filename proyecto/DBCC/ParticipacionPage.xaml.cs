using DBCC.Datos;
using DBCC.Modelos;
using System.Globalization;
namespace DBCC;
public partial class ParticipacionPage : ContentPage
{
 int id;
 bool ocupada;
 List<ParticipacionModel> registros=new();
 // Cada fila muestra los nombres relacionados y mantiene el Id para editar el registro.
 sealed record Fila(ParticipacionModel Registro, string Miembro, string Actividad)
 {
  public decimal Horas => Registro.Horas;
  public int Xp => Registro.Xp;
 }
 public ParticipacionPage() { InitializeComponent(); Limpiar(); }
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
   int? actividadSeleccionada=(FActividadId.SelectedItem as ActividadesModel)?.Id;
   var miembros = await db.Table<MiembrosModel>().ToListAsync(); FMiembroId.ItemsSource=miembros;
   var actividades = await db.Table<ActividadesModel>().ToListAsync(); FActividadId.ItemsSource=actividades;
   FMiembroId.SelectedItem=miembros.FirstOrDefault(x=>x.Id==miembroSeleccionado);
   FActividadId.SelectedItem=actividades.FirstOrDefault(x=>x.Id==actividadSeleccionada);
   registros=await db.Table<ParticipacionModel>().ToListAsync(); Filtrar();
  } catch(Exception ex) { Error("No se pudo cargar: "+ex.Message); }
 }
 void OnBuscar(object? s,TextChangedEventArgs e) { if(Lista!=null) Filtrar(); }
 void Filtrar()
 {
  string q=Buscar.Text?.Trim() ?? "";
  var miembros=(FMiembroId?.ItemsSource as IEnumerable<MiembrosModel>)?.ToDictionary(x=>x.Id,x=>x.Nombre) ?? new();
  var actividades=(FActividadId?.ItemsSource as IEnumerable<ActividadesModel>)?.ToDictionary(x=>x.Id,x=>x.Titulo) ?? new();
  var lista=registros.Select(x=>new Fila(x,miembros.GetValueOrDefault(x.MiembroId,$"Miembro #{x.MiembroId}"),actividades.GetValueOrDefault(x.ActividadId,$"Actividad #{x.ActividadId}")))
      .Where(x=>q.Length==0 || x.Miembro.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Actividad.Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
  // Al ocultar una selección se limpia también su Id: evita editar o borrar a ciegas.
  bool oculta=id!=0 && !lista.Any(x=>x.Registro.Id==id);
  Lista.ItemsSource=lista;
  if(oculta) Limpiar();
  else if(id!=0) Lista.SelectedItem=lista.FirstOrDefault(x=>x.Registro.Id==id);
  Conteo.Text=$"{lista.Count} registros · selecciona para editar";
 }
 void OnSeleccionar(object? s,SelectionChangedEventArgs e)
 {
  if(e.CurrentSelection.FirstOrDefault() is not Fila fila) return;
  var x=fila.Registro;
  id=x.Id;TituloFormulario.Text=$"Editar registro #{id}";
  FMiembroId.SelectedItem=((IEnumerable<MiembrosModel>?)FMiembroId.ItemsSource)?.FirstOrDefault(v=>v.Id==x.MiembroId);FActividadId.SelectedItem=((IEnumerable<ActividadesModel>?)FActividadId.ItemsSource)?.FirstOrDefault(v=>v.Id==x.ActividadId);FFecha.Date=x.Fecha;FHoras.Text=x.Horas.ToString(CultureInfo.CurrentCulture);FXp.Text=x.Xp.ToString(CultureInfo.CurrentCulture);FAprobada.IsToggled=x.Aprobada;
  Mensaje.Text="";
 }
 void Limpiar() { id=0; if(Lista!=null) Lista.SelectedItem=null; FMiembroId.SelectedIndex=-1;FActividadId.SelectedIndex=-1;FFecha.Date=DateTime.Today;FHoras.Text="0";FXp.Text="0";FAprobada.IsToggled=false; TituloFormulario.Text="Nuevo registro";Mensaje.Text=""; }
 void OnNuevo(object? s,EventArgs e)=>Limpiar();
 bool Error(string texto) { Mensaje.Text=texto;return false; }
 async void OnGuardar(object? s,EventArgs e)=>await GuardarAsync();
 internal async Task<bool> GuardarAsync()
 {
  if(ocupada) return false;ocupada=true;
  try {
   var db=await BaseDatos.AbrirAsync();
   if(!decimal.TryParse(FHoras.Text,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.CurrentCulture,out decimal horas) || !int.TryParse(FXp.Text,NumberStyles.Integer,CultureInfo.CurrentCulture,out int xp)) return Error("Escribe horas válidas y XP enteros; no dejes estos campos vacíos.");
   if(FFecha.Date is null) return Error("Selecciona una fecha.");
   var x=new ParticipacionModel { Id=id, MiembroId=(FMiembroId.SelectedItem as MiembrosModel)?.Id ?? 0, ActividadId=(FActividadId.SelectedItem as ActividadesModel)?.Id ?? 0, Fecha=FFecha.Date ?? DateTime.Today, Horas=horas, Xp=xp, Aprobada=FAprobada.IsToggled };
   if(x.MiembroId==0 || x.ActividadId==0) return Error("Selecciona un miembro y una actividad.");
 if(x.Horas<=0 || x.Xp<0) return Error("Las horas deben ser positivas y los XP no negativos.");
 if(await db.FindAsync<MiembrosModel>(x.MiembroId)==null || await db.FindAsync<ActividadesModel>(x.ActividadId)==null) return Error("La actividad o el miembro ya no existe.");
 if(await db.Table<ParticipacionModel>().Where(v=>v.MiembroId==x.MiembroId && v.ActividadId==x.ActividadId && v.Id!=x.Id).CountAsync()>0) return Error("Ya existe participación para este miembro y esta actividad.");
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
   if(await db.DeleteAsync<ParticipacionModel>(id)!=1) return Error("El registro ya no existe.");
   await CargarAsync();Limpiar();Mensaje.Text="Registro eliminado.";return true;
  } catch(Exception ex) { return Error("No se pudo eliminar: "+ex.Message); }
  finally { ocupada=false; }
 }
#if DEBUG
 // Este recorrido usa los controles reales y los mismos manejadores del usuario.
 internal async Task ProbarAsync()
 {
  await CargarAsync();Limpiar();await MainPage.CapturarAsync("13_participacion_lista");
  var db=await BaseDatos.AbrirAsync();int antes=await db.Table<ParticipacionModel>().CountAsync();
  FMiembroId.SelectedIndex=0;FActividadId.SelectedIndex=1;FHoras.Text="2";FXp.Text="20";FAprobada.IsToggled=true;
  if(!await GuardarAsync()) throw new Exception("Crear Participacion: "+Mensaje.Text);
  if(await db.Table<ParticipacionModel>().CountAsync()!=antes+1) throw new Exception("Insert no persistió Participacion");
  var creado=await db.Table<ParticipacionModel>().OrderByDescending(v=>v.Id).FirstAsync();
  Lista.SelectedItem=((IEnumerable<Fila>)Lista.ItemsSource).Single(v=>v.Registro.Id==creado.Id);
  FHoras.Text="3";
  await MainPage.CapturarAsync("14_participacion_edicion");
  if(!await GuardarAsync()) throw new Exception("Editar Participacion: "+Mensaje.Text);
  if((await db.FindAsync<ParticipacionModel>(creado.Id)).Horas!=3) throw new Exception("La edición no persistió en Participacion");
  Lista.SelectedItem=((IEnumerable<Fila>)Lista.ItemsSource).Single(v=>v.Registro.Id==creado.Id);
  FHoras.Text="-1";
  if(await GuardarAsync()) throw new Exception("Validación ausente en Participacion");
  await FormularioPanel.ScrollToAsync(Mensaje,ScrollToPosition.Center,false);
  await MainPage.CapturarAsync("15_participacion_validacion");
  await FormularioPanel.ScrollToAsync(0,0,false);
  FHoras.Text="3";
  Buscar.Text=((MiembrosModel)FMiembroId.SelectedItem).Nombre;
  if(!((IEnumerable<Fila>)Lista.ItemsSource).Any(v=>v.Registro.Id==creado.Id)) throw new Exception("Buscar por nombre no devolvió el registro en Participacion");
  Buscar.Text="sin-coincidencias-XYZ";
  if(((System.Collections.IEnumerable)Lista.ItemsSource).Cast<object>().Any() || id!=0) throw new Exception("El filtro oculto conserva un Id seleccionado");
  Buscar.Text="";
  Lista.SelectedItem=((IEnumerable<Fila>)Lista.ItemsSource).Single(v=>v.Registro.Id==creado.Id);
  if(!await EliminarAsync()) throw new Exception("Eliminar Participacion: "+Mensaje.Text);
  if(await db.Table<ParticipacionModel>().CountAsync()!=antes) throw new Exception("Delete no persistió Participacion");
  MainPage.RegistrarPaso("Participacion: alta, listado, edición, búsqueda con y sin coincidencias, validación y eliminación comprobadas");
 }
#endif
}
