using SQLite;
namespace DBCC.Modelos;
// Modelo de datos sin lógica de pantalla.
public class MiembrosModel
{
 [PrimaryKey, AutoIncrement] public int Id { get; set; }
 public string Nombre { get; set; } = "";
 public string Correo { get; set; } = "";
 public string Rol { get; set; } = "";
 public bool Activo { get; set; }
}
