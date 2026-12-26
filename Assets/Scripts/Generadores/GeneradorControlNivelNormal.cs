using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GeneradorControlNivelNormal : GeneradorControlBase
{
    public const int Maximo = 5;
    [SerializeField] private NivelBase nivel;
    [SerializeField] private ModoGeneracion modo;
    [SerializeField, Range(1, Maximo)] private int cantidad = 1;
    [SerializeField] private GeneradorNivelNormal[] generadores = new GeneradorNivelNormal[Maximo];

    private readonly Dictionary<Discos.TipoDisco, GameObject> catalogo =
        new Dictionary<Discos.TipoDisco, GameObject>();
    private bool preparado;
    internal float Tiempo => nivel.ObtenerTiempo();
    internal GameObject Prefab(Discos.TipoDisco tipo) => catalogo[tipo];

    public string Validar()
    {
        if (nivel == null) return "Asigna el componente del nivel.";
        if (cantidad < 1 || cantidad > Maximo || generadores == null || generadores.Length < cantidad)
            return "Asigna entre uno y cinco generadores.";

        var tipos = new Dictionary<Discos.TipoDisco, GameObject>();
        for (int i = 0; i < cantidad; i++)
        {
            var punto = generadores[i];
            if (punto == null) return $"Falta el generador {i + 1}.";
            if (!punto.isActiveAndEnabled) return $"{punto.name} está desactivado.";
            if (punto.Control != null && punto.Control != this)
                return $"{punto.name} ya pertenece a otro controlador.";
            for (int j = 0; j < i; j++)
                if (generadores[j] == punto) return $"Generador repetido: {punto.name}.";
            string error = punto.Validar(tipos);
            if (error != null) return $"{punto.name}: {error}";
        }
        return null;
    }

    protected override GeneradorDiscosBase PrepararInventario()
    {
        if (preparado) return generadores[0];
        string error = Validar();
        if (error != null)
        {
            Debug.LogError(error, this);
            return null;
        }

        for (int i = 0; i < cantidad; i++)
        {
            generadores[i].Preparar(this, catalogo);
            AgregarPunto(generadores[i], nivel.PrefijoDiscos);
        }
        preparado = true;
        return generadores[0];
    }

    public override void IniciarGeneracion()
    {
        if (PrepararInventario() == null) return;
        IniciarRelojes(modo == ModoGeneracion.Distribuida, nivel.DificultadActual);
    }

    internal GeneradorNivelNormal ElegirOrigen(GeneradorNivelNormal actual)
    {
        if (modo == ModoGeneracion.Independiente || cantidad == 1) return actual;
        return generadores[Random.Range(0, cantidad)];
    }
}
