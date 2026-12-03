
namespace CapaDominio.Entidades;

using CapaDominio.Excepciones;

public class Paciente
{
    public int Id { get; private set; }
    public void AsignarId(int id)
    {
        if (id <= 0) throw new ArgumentException("El ID debe ser un número positivo.", nameof(id));
        if (Id > 0) throw new InvalidOperationException("El ID ya fue asignado.");

        Id = id;
    }
    public int? UsuarioId { get; private set; }
    public string Nombre { get; private set; }
    public string Apellido { get; private set; }
    public DateTime FechaNacimiento { get; private set; }
    public string Telefono { get; private set; }
    public string Email { get; private set; }

    public Paciente(int id, string nombre, string apellido, DateTime fechaNacimiento, string telefono, string email, int? usuarioId = null)
    {
        if (id < 0) throw new ArgumentException("El ID debe ser un número positivo.", nameof(id));
        if (string.IsNullOrWhiteSpace(nombre)) throw new ArgumentException("El nombre no puede estar vacío.", nameof(nombre));
        if (string.IsNullOrWhiteSpace(apellido)) throw new ArgumentException("El apellido no puede estar vacío.", nameof(apellido));
        if (fechaNacimiento > DateTime.Now) throw new ArgumentException("La fecha de nacimiento no puede ser futura.", nameof(fechaNacimiento));
        
        DateTime fechaLimiteMaxima = DateTime.Today;
        DateTime fechaLimiteMinima = new DateTime(1920, 1, 1);

        if (fechaNacimiento > fechaLimiteMaxima || fechaNacimiento < fechaLimiteMinima)
            throw new ArgumentException("El paciente debe tener una fecha válida.", nameof(fechaNacimiento));
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("El email es obligatorio.", nameof(email));
        if (string.IsNullOrWhiteSpace(telefono)) throw new ArgumentException("El teléfono es obligatorio.", nameof(telefono));

        Id = id;
        UsuarioId = usuarioId;
        Nombre = nombre;
        Apellido = apellido;
        FechaNacimiento = fechaNacimiento;
        Telefono = telefono;
        Email = email;
    }

    public void VincularUsuario(int usuarioId)
    {
        if (usuarioId <= 0)
            throw new ArgumentException("El ID de usuario debe ser un número positivo.", nameof(usuarioId));

        if (UsuarioId.HasValue)
            throw new DomainException("El paciente ya está vinculado a un usuario.");

        UsuarioId = usuarioId;
    }
}
