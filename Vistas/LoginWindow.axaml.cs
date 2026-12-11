using Avalonia.Controls;
using Avalonia.Input;

namespace TiendaCliente.Vistas;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        BtnEntrar.Click += async (_, _) => await Entrar();
        TxtPassword.KeyDown += async (_, e) => { if (e.Key == Key.Enter) await Entrar(); };
    }

    private async Task Entrar()
    {
        LblError.Text = "";
        BtnEntrar.IsEnabled = false;
        try
        {
            var usuario = await Sesion.Api.LoginAsync(TxtUsuario.Text?.Trim() ?? "", TxtPassword.Text ?? "");
            if (usuario == null)
            {
                LblError.Text = "Usuario o contraseña incorrectos";
                return;
            }

            Sesion.Usuario = usuario;
            Sesion.Socket.Iniciar();          // arranca el hilo que escucha el socket
            new PrincipalWindow().Show();
            Close();
        }
        catch (Exception ex)
        {
            LblError.Text = "No se pudo conectar con el servidor: " + ex.Message;
        }
        finally
        {
            BtnEntrar.IsEnabled = true;
        }
    }
}
