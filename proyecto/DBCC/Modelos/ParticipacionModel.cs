using SQLite;
namespace DBCC.Modelos;
// Modelo de datos sin lógica de pantalla.
public class ParticipacionModel
{
 [PrimaryKey, AutoIncrement] public int Id { get; set; }
 public int MiembroId { get; set; }
 public int ActividadId { get; set; }
 public DateTime Fecha { get; set; }
 public decimal Horas { get; set; }
 public int Xp { get; set; }
 public bool Aprobada { get; set; }
}
