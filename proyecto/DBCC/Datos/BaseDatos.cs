using SQLite;
using DBCC.Modelos;
namespace DBCC.Datos;
// Esta clase solo abre SQLite y crea las tablas. El CRUD está en cada página.
public static class BaseDatos
{
 public static async Task<SQLiteAsyncConnection> AbrirAsync()
 {
  string nombre="dbcc_semana12.db3";
#if DEBUG
  // El recorrido automatizado nunca usa la base normal del usuario.
  if(!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DBCC_EVIDENCE_DIR"))) nombre="dbcc_semana12_pruebas.db3";
#endif
  var db = new SQLiteAsyncConnection(Path.Combine(FileSystem.AppDataDirectory, nombre));
  await db.CreateTableAsync<Usuario>();
  await db.CreateTableAsync<MiembrosModel>();
  await db.CreateTableAsync<ActividadesModel>();
  await db.CreateTableAsync<EventosModel>();
  await db.CreateTableAsync<ParticipacionModel>();
  return db;
 }
}
