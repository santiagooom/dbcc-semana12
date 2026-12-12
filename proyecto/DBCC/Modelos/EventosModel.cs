using SQLite;
namespace DBCC.Modelos;
// Modelo de datos sin lógica de pantalla.
public class EventosModel
{
 [PrimaryKey, AutoIncrement] public int Id { get; set; }
 public string Nombre { get; set; } = "";
 public string Descripcion { get; set; } = "";
 public DateTime Fecha { get; set; }
 public string Hora { get; set; } = "";
 public string Lugar { get; set; } = "";
 public string Responsable { get; set; } = "";
 public string Tipo { get; set; } = "";
}
