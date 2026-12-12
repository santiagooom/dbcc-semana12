namespace DBCC;
public partial class App : Application
{
 public App()
 {
  InitializeComponent();
  // Los colores del taller forman una paleta clara. Igualamos los controles nativos.
  UserAppTheme = AppTheme.Light;
 }
 protected override Window CreateWindow(IActivationState? activationState)
 {
  return new Window(new NavigationPage(new LoginPage())) { Title = "DBCC · Semana 12", Width = 1100, Height = 850 };
 }
}
