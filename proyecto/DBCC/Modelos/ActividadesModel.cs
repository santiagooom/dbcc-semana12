using SQLite;
namespace DBCC.Modelos;
// Modelo de datos sin lógica de pantalla.
public class ActividadesModel
{
 [PrimaryKey, AutoIncrement] public int Id { get; set; }
 public string Titulo { get; set; } = "";
 public string Descripcion { get; set; } = "";
 public string Categoria { get; set; } = "";
 public int MiembroId { get; set; }
 public string Equipo { get; set; } = "";
 public string Estado { get; set; } = "";
 public string Prioridad { get; set; } = "";
 public DateTime FechaLimite { get; set; }
 public int Progreso { get; set; }
 public string EnlaceRecurso { get; set; } = "";
 public bool Fijada { get; set; }
}
