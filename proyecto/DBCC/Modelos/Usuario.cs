using SQLite;
namespace DBCC.Modelos;
public class Usuario
{
 [PrimaryKey, AutoIncrement] public int Id { get; set; }
 [Unique] public string Nombre { get; set; } = "";
 public string Hash { get; set; } = "";
 public string Sal { get; set; } = "";
}
