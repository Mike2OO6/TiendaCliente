namespace TiendaCliente.Modelos;

// POO: clase base con herencia y polimorfismo
public class Usuario
{
    public int Id { get; }
    public string Nombre { get; }
    public string Rol { get; }

    protected Usuario(int id, string nombre, string rol)
    {
        Id = id; Nombre = nombre; Rol = rol;
    }

    public virtual bool PuedeEliminar => false;
    public virtual string Descripcion => $"{Nombre} ({Rol})";

    // Fábrica: decide qué subclase crear según el rol que devuelve la API
    public static Usuario Crear(int id, string nombre, string rol) =>
        rol.Trim().ToLowerInvariant() == "admin"
            ? new Admin(id, nombre, rol)
            : new Cajero(id, nombre, rol);
}

public class Admin : Usuario
{
    public Admin(int id, string nombre, string rol) : base(id, nombre, rol) { }
    public override bool PuedeEliminar => true;
    public override string Descripcion => $"{Nombre} - Administrador";
}

public class Cajero : Usuario
{
    public Cajero(int id, string nombre, string rol) : base(id, nombre, rol) { }
    public override string Descripcion => $"{Nombre} - Cajero";
}
