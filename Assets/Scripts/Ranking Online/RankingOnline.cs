using System;
using System.Threading.Tasks;
using UnityEngine;

public class RankingOnline : MonoBehaviour
{
    public static RankingOnline Instancia;

    [Header("Supabase V3")]
    [SerializeField] private string supabasePublishableKey = "";
    internal string ClavePublicable => supabasePublishableKey.Trim();

    public bool Disponible { get; private set; }

    private Task<bool> tareaPreparacion;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        DontDestroyOnLoad(gameObject);
    }

    private async void Start()
    {
        if (RankingV3Cliente.Laboratorio)
        {
            Debug.Log("Ranking V3 | Laboratorio local");
            return;
        }
        bool preparado = await ObtenerTareaPreparacion();
        if (!RankingV3Cliente.RegistroHabilitado)
            Debug.LogWarning("Ranking V3 | Solo lectura. Falta OVERDISC_V3_REGISTRO en la compilación activa.");
        else if (preparado)
            Debug.Log("Ranking V3 | Registro activo en Unity | Sesión preparada");
    }

    private Task<bool> ObtenerTareaPreparacion()
    {
        if (tareaPreparacion == null)
        {
            tareaPreparacion = PrepararSistemaAsync();
        }

        return tareaPreparacion;
    }

    private async Task<bool> PrepararSistemaAsync()
    {
        SistemaAutenticacion autenticacion = SistemaAutenticacion.Instancia;
        if (autenticacion == null)
        {
            Debug.LogWarning("RankingOnline V3 -> SistemaAutenticacion no encontrado.");
            Disponible = false;
            return false;
        }

        try
        {
            if (autenticacion.Inicializacion != null)
            {
                await autenticacion.Inicializacion;
            }

            Disponible = autenticacion.Autenticado &&
                !string.IsNullOrEmpty(autenticacion.PlayerId);

            if (!Disponible)
            {
                Debug.LogWarning("RankingOnline V3 -> Unity Authentication no está disponible.");
            }

            return Disponible;
        }
        catch (Exception error)
        {
            Disponible = false;
            Debug.LogError("RankingOnline V3 -> Falló la preparación de autenticación: " + error.GetType().Name);
            return false;
        }
    }

    public Task<RankingV3Cliente.ResultadoRegistro> RegistrarPartida(string nombre, int tiempo, string nivel,
        Dificultad dificultad = Dificultad.Normal)
    {
        if (!RankingV3Cliente.RegistroHabilitado) return Task.FromResult(RankingV3Cliente.ResultadoRegistro.Error);
        return RankingV3Cliente.Registrar(nombre, tiempo, nivel, ObtenerRunIdV2(nivel), dificultad);
    }

    // Mantener las claves anteriores al continuar partidas guardadas.
    public void PrepararRunIdV2(bool continuarPartida, string identificadorModo)
    {
        string claveRunId = RunIdV2Lifecycle.PreferenceKeyForMode(identificadorModo);
        string runId = PlayerPrefs.GetString(claveRunId, "");

        runId = RunIdV2Lifecycle.Resolve(
            continuarPartida,
            runId,
            () => Guid.NewGuid().ToString("D"));

        if (identificadorModo == "Personalizado")
            ConfiguracionRankingPersonalizado.Actual().Preparar(runId, continuarPartida);
        PlayerPrefs.SetString(claveRunId, runId);
        PlayerPrefs.Save();
    }

    private static string ObtenerRunIdV2(string nivel)
    {
        string claveRunId = RunIdV2Lifecycle.PreferenceKeyForMode(nivel);
        string runId = PlayerPrefs.GetString(claveRunId, "");
        runId = RunIdV2Lifecycle.Resolve(
            true,
            runId,
            () => Guid.NewGuid().ToString("D"));
        PlayerPrefs.SetString(claveRunId, runId);
        PlayerPrefs.Save();
        return runId;
    }

    [Serializable]
    public class ResultadoRanking
    {
        public int posicion;
        public int discos, eventos, generadores;
        public string nombre;
        public string nivel;
        public int tiempo;
        public string created_at;
    }

    [Serializable]
    public class RespuestaRanking
    {
        public ResultadoRanking[] resultados;
        public int pagina;
        public int cantidad;
        public int total;
        public int total_paginas;
        public bool has_more;
    }

}
