using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class GeneradorNivelNormal : GeneradorDiscosBase
{
    [SerializeField] private DistribucionDiscos distribucion;
    [SerializeField] private OpcionDisco[] tipos = { new OpcionDisco() };

    private long pesoTotal;
    internal GeneradorControlNivelNormal Control { get; private set; }

    public string Validar(Dictionary<Discos.TipoDisco, GameObject> catalogo = null)
    {
        if (radioGeneracion < 0f) return "El radio no puede ser negativo.";
        if (tipos == null || tipos.Length == 0) return "Asigna al menos un disco.";
        var vistos = new HashSet<Discos.TipoDisco>();
        long suma = 0;
        for (int i = 0; i < tipos.Length; i++)
        {
            var opcion = tipos[i];
            if (opcion == null || opcion.prefab == null) return $"Falta el prefab {i + 1}.";
            if (!opcion.prefab.TryGetComponent(out Discos disco))
                return $"El prefab {i + 1} necesita el componente Discos.";
            var tipo = disco.ObtenerTipo();
            if (!vistos.Add(tipo)) return $"Tipo repetido: {tipo}.";
            if (catalogo != null)
            {
                if (catalogo.TryGetValue(tipo, out var previo) && previo != opcion.prefab)
                    return $"Usa el mismo prefab de {tipo} en todos los puntos para poder restaurarlo.";
                catalogo[tipo] = opcion.prefab;
            }
            if (opcion.peso < 0) return "Los pesos deben ser positivos o cero.";
            suma += opcion.peso;
        }
        return distribucion == DistribucionDiscos.Ponderada && suma == 0
            ? "Al menos un peso debe ser positivo." : null;
    }

    internal void Preparar(GeneradorControlNivelNormal control,
        Dictionary<Discos.TipoDisco, GameObject> catalogo)
    {
        Control = control;
        pesoTotal = 0;
        foreach (var opcion in tipos)
        {
            pesoTotal += opcion.peso;
            catalogo[opcion.prefab.GetComponent<Discos>().ObtenerTipo()] = opcion.prefab;
        }
    }

    protected override float ObtenerTiempoNivel() => Control.Tiempo;

    protected override void GenerarDisco()
    {
        // La corrutina llama aquí por separado para cada disco adicional.
        var origen = Control.ElegirOrigen(this);
        Control.RegistrarDisco(origen.CrearDisco());
    }

    protected override GameObject SeleccionarPrefabParaGenerar()
    {
        if (tipos.Length == 1) return tipos[0].prefab;
        if (distribucion == DistribucionDiscos.Uniforme)
            return tipos[Random.Range(0, tipos.Length)].prefab;

        // Random.value incluye 1. El extremo superior corresponde al último peso positivo.
        double objetivo = (double)Random.value * pesoTotal;
        GameObject ultimo = null;
        foreach (var opcion in tipos)
        {
            if (opcion.peso == 0) continue;
            ultimo = opcion.prefab;
            objetivo -= opcion.peso;
            if (objetivo < 0) return ultimo;
        }
        return ultimo;
    }

    protected override GameObject ObtenerPrefabPorTipo(Discos.TipoDisco tipo) => Control.Prefab(tipo);

    protected override void GuardarDatosEspecificos(Discos disco, int indice)
    {
        if (disco.ObtenerTipo() != Discos.TipoDisco.Explosivo) return;
        PlayerPrefs.SetInt(PrefijoGuardado + "EstadoExplosion_" + indice,
            (int)disco.ObtenerEstadoExplosivo());
        PlayerPrefs.SetFloat(PrefijoGuardado + "TemporizadorExplosion_" + indice,
            disco.ObtenerTemporizadorExplosion());
        PlayerPrefs.SetFloat(PrefijoGuardado + "TiempoEstado_" + indice,
            disco.ObtenerTiempoEstado());
        PlayerPrefs.SetInt(PrefijoGuardado + "DanioExplosion_" + indice,
            disco.ObtenerDanioExplosionAplicado() ? 1 : 0);
    }

    protected override void RestaurarDatosEspecificos(Discos disco, int indice)
    {
        if (disco.ObtenerTipo() == Discos.TipoDisco.Explosivo)
        {
            Discos.EstadoExplosivo estado = (Discos.EstadoExplosivo)PlayerPrefs.GetInt(
                PrefijoGuardado + "EstadoExplosion_" + indice);
            float temporizador = PlayerPrefs.GetFloat(
                PrefijoGuardado + "TemporizadorExplosion_" + indice);
            float tiempoEstado = PlayerPrefs.GetFloat(
                PrefijoGuardado + "TiempoEstado_" + indice);
            bool danioAplicado = PlayerPrefs.GetInt(
                PrefijoGuardado + "DanioExplosion_" + indice) == 1;
            disco.RestaurarEstadoExplosivo(estado, temporizador, tiempoEstado, danioAplicado);
            disco.PausarExplosivo();
        }
    }

    protected override void ReanudarDatosEspecificos(Discos disco)
    {
        if (disco.ObtenerTipo() == Discos.TipoDisco.Explosivo) disco.ReanudarExplosivo();
    }
}
