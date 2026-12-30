namespace TallerAlDia.Aplicacion;

public enum ResultadoCambio { Guardado, NoExiste, Conflicto, Prohibido }

public sealed class GestionOrdenes(IRepositorioOrdenes repositorio)
{
    public Task<PaginaOrdenes> Listar(FiltroOrdenes filtro) => repositorio.Listar(filtro);
    public Task<Orden?> Consultar(int id) => repositorio.Consultar(id);

    public async Task<Orden> Crear(NuevaOrden datos, string autor)
    {
        var orden = new Orden
        {
            Cliente = datos.Cliente.Trim(),
            Vehiculo = datos.Vehiculo.Trim(),
            Trabajo = datos.Trabajo.Trim(),
            Responsable = datos.Responsable.Trim(),
            FechaPrometida = datos.FechaPrometida!.Value
        };
        await repositorio.Agregar(orden, autor);
        return orden;
    }

    public Task<ResultadoCambio> Autorizar(int id, Autorizacion datos, Cuenta cuenta)
    {
        if (cuenta.Rol != Roles.Encargado) return Task.FromResult(ResultadoCambio.Prohibido);
        return Modificar(id, datos.Version, orden => orden.Autorizar(datos.Medio, cuenta.Nombre));
    }

    public Task<ResultadoCambio> CambiarEstado(int id, CambioEstado datos, string autor)
        => Modificar(id, datos.Version, orden => orden.CambiarEstado(datos.Estado, autor));

    private async Task<ResultadoCambio> Modificar(int id, byte[] version, Func<Orden, bool> aplicar)
    {
        var orden = await repositorio.ParaEditar(id);
        if (orden == null) return ResultadoCambio.NoExiste;
        if (!orden.Version.SequenceEqual(version)) return ResultadoCambio.Conflicto;
        if (!aplicar(orden)) return ResultadoCambio.Guardado;
        return await repositorio.Guardar(orden) ? ResultadoCambio.Guardado : ResultadoCambio.Conflicto;
    }
}
