using System.Security.Cryptography;

namespace TallerAlDia.Aplicacion;

public enum ResultadoCambio { Guardado, NoExiste, Conflicto, Prohibido, NoPermitido }

public sealed class GestionOrdenes(IRepositorioOrdenes repositorio)
{
    public Task<PaginaOrdenes> Listar(FiltroOrdenes filtro) => repositorio.Listar(filtro);
    public Task<Orden?> Consultar(int id) => repositorio.Consultar(id);
    public Task<Seguimiento?> Seguir(string codigo) => repositorio.Seguir(codigo);

    public async Task<Orden?> Crear(NuevaOrden datos, Cuenta cuenta)
    {
        if (cuenta.Rol != Roles.Tecnico) return null;
        var orden = new Orden {
            Vehiculo = datos.Vehiculo.Trim(), Trabajo = datos.Trabajo.Trim(), Responsable = cuenta.Nombre
        };
        foreach (var item in datos.Reparaciones)
            orden.Presupuestar(item.Descripcion, Catalogo.PrecioDe(item.Descripcion) ?? item.Precio!.Value);
        await repositorio.Agregar(orden, cuenta.Nombre);
        return orden;
    }

    public Task<ResultadoCambio> Autorizar(int id, Autorizacion datos, Cuenta cuenta)
    {
        if (cuenta.Rol != Roles.Encargado) return Task.FromResult(ResultadoCambio.Prohibido);
        if (!datos.Aceptado) return Task.FromResult(ResultadoCambio.NoPermitido);
        return Modificar(id, datos.Version, orden => orden.Autorizar(datos.Cliente, datos.Contacto,
            datos.FechaPrometida!.Value, datos.Medio, Convert.ToHexString(RandomNumberGenerator.GetBytes(10)), cuenta.Nombre));
    }

    public Task<ResultadoCambio> Avanzar(int id, int tarea, ConVersion datos, Cuenta cuenta)
    {
        if (cuenta.Rol != Roles.Tecnico) return Task.FromResult(ResultadoCambio.Prohibido);
        return Modificar(id, datos.Version, orden => orden.Avanzar(tarea, cuenta.Nombre));
    }

    public Task<ResultadoCambio> Entregar(int id, ConVersion datos, Cuenta cuenta)
    {
        if (cuenta.Rol != Roles.Encargado) return Task.FromResult(ResultadoCambio.Prohibido);
        return Modificar(id, datos.Version, orden => orden.Entregar(cuenta.Nombre));
    }

    private async Task<ResultadoCambio> Modificar(int id, byte[] version, Func<Orden, bool> aplicar)
    {
        var orden = await repositorio.ParaEditar(id);
        if (orden == null) return ResultadoCambio.NoExiste;
        if (!orden.Version.SequenceEqual(version)) return ResultadoCambio.Conflicto;
        if (!aplicar(orden)) return ResultadoCambio.NoPermitido;
        return await repositorio.Guardar(orden) ? ResultadoCambio.Guardado : ResultadoCambio.Conflicto;
    }
}
