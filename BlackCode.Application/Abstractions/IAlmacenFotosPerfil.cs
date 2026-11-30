namespace BlackCode.Application.Abstractions;

public interface IAlmacenFotosPerfil
{
    Task<bool> ExisteAsync(int usuarioId, CancellationToken ct = default);
    Task<byte[]?> LeerAsync(int usuarioId, CancellationToken ct = default);
    Task GuardarAsync(int usuarioId, byte[] contenido, CancellationToken ct = default);
    Task EliminarAsync(int usuarioId, CancellationToken ct = default);
}
