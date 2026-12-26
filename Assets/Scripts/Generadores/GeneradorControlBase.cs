using System.Collections.Generic;
using UnityEngine;

public abstract class GeneradorControlBase : GeneradorBase, IGeneradorNivel
{
    [SerializeField] private CatalogoDificultades catalogoDificultades;

    protected readonly List<GameObject> discos = new List<GameObject>();
    private readonly List<GeneradorDiscosBase> puntos = new List<GeneradorDiscosBase>();

    public IReadOnlyList<GameObject> DiscosActivos => discos;
    protected override IEnumerable<GameObject> ObtenerDiscosAfectados() => discos;

    // Los puntos del mismo nivel comparten el inventario y el formato de guardado.
    protected void AgregarPunto(GeneradorDiscosBase punto, string prefijo)
    {
        punto.ConfigurarPrefijoGuardado(prefijo);
        punto.discosActivos = discos;
        puntos.Add(punto);
    }

    internal void RegistrarDisco(Discos disco)
    {
        AplicarEfectosActivos(disco);
        discos.Add(disco.gameObject);
    }

    protected void IniciarRelojes(bool distribuida, Dificultad dificultad)
    {
        var perfil = catalogoDificultades != null ? catalogoDificultades.Obtener(dificultad) : null;
        if (perfil == null || perfil.Dificultad != dificultad)
        {
            Debug.LogError($"Falta el perfil correcto para {dificultad}. Revisa el catalogo.", this);
            return;
        }
        string error = perfil.Validar();
        if (error != null)
        {
            Debug.LogError(error, this);
            return;
        }

        foreach (var punto in puntos)
        {
            punto.ConfigurarPerfil(perfil);
            punto.IniciarGeneracion();
            if (distribuida) break;
        }
    }

    public abstract void IniciarGeneracion();

    public void DetenerGeneracion()
    {
        foreach (var punto in puntos)
            if (punto != null) punto.DetenerGeneracion();
    }

    protected virtual void OnDisable() => DetenerGeneracion();

    // Una sola pasada sobre la lista común, también al restaurar explosivos.
    protected abstract GeneradorDiscosBase PrepararInventario();
    public virtual void GuardarDiscos() => PrepararInventario()?.GuardarDiscos();
    public virtual void RestaurarDiscos() => PrepararInventario()?.RestaurarDiscos();
    public void ReanudarDiscos() => PrepararInventario()?.ReanudarDiscos();
    public void LimpiarDiscos() => PrepararInventario()?.LimpiarDiscos();
    public void ActualizarListaDiscos() => PrepararInventario()?.ActualizarListaDiscos();
    public void MostrarOverdriveVisual() => PrepararInventario()?.MostrarOverdriveVisual();
    public void OcultarOverdriveVisual() => PrepararInventario()?.OcultarOverdriveVisual();
}
