using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
#if UNITY_EDITOR
using System.Net.Http;
#else
using UnityEngine.Networking;
#endif

public static class RankingV3Cliente
{
#if UNITY_EDITOR && OVERDISC_LAB
    // Solo pruebas explícitas en Editor. Ninguna credencial real en el laboratorio.
    private const string Base = "http://127.0.0.1:18763/";
    public static bool Laboratorio => true;
#else
    public static bool Laboratorio => false;
    private const string Base = "https://rtngwptcrecttvbluhgv.supabase.co/functions/v1/";
#endif

#if OVERDISC_V3_REGISTRO
    public static bool RegistroHabilitado => true;
#else
    public static bool RegistroHabilitado => Laboratorio;
#endif

    [Serializable]
    private class Normal
    {
        public string modo = "normal", nombre, run_id;
        public int tiempo, nivel, dificultad;
    }

    [Serializable]
    private class Personalizado
    {
        public string modo = "personalizado", nombre, run_id;
        public int tiempo, discos, eventos, generadores;
    }

    [Serializable]
    private class Recibo
    {
        public bool success;
        public int resultado;
    }

    public static int NumeroNivel(string nombre) => nombre switch
    {
        "Nivel 1" => 1, "Nivel 2" => 2, "Nivel 3" => 3, _ => 0
    };

    public enum ResultadoRegistro { Error, Procesado, SoloLocal }

    public static async Task<ResultadoRegistro> Registrar(string nombre, int tiempo, string nivel, string id,
        Dificultad dificultad = Dificultad.Normal)
    {
        if (!RegistroHabilitado || tiempo <= 0 || string.IsNullOrWhiteSpace(nombre) ||
            !Guid.TryParseExact(id, "D", out _) || id[14] != '4' || "89abAB".IndexOf(id[19]) < 0)
            return ResultadoRegistro.Error;
        string cuerpo;
        if (nivel == "Personalizado")
        {
            var config = ConfiguracionRankingPersonalizado.Actual();
            if (!config.Elegible(id))
                return ResultadoRegistro.SoloLocal;
            cuerpo = JsonUtility.ToJson(new Personalizado {
                nombre = nombre, tiempo = tiempo, run_id = id, discos = config.Discos,
                eventos = config.Eventos, generadores = config.Generadores
            });
        }
        else
        {
            int numero = NumeroNivel(nivel);
            if (numero == 0 || (int)dificultad < 1 || (int)dificultad > 4) return ResultadoRegistro.Error;
            cuerpo = JsonUtility.ToJson(new Normal {
                nombre = nombre, tiempo = tiempo, run_id = id, nivel = numero,
                dificultad = (int)dificultad,
            });
        }

        try
        {
#if UNITY_EDITOR && OVERDISC_LAB
            string clave = null;
            string token = "lab";
#else
            var sistema = RankingOnline.Instancia;
            var sesion = SistemaAutenticacion.Instancia;
            if (sistema == null || sesion == null) return ResultadoRegistro.Error;
            string clave = sistema.ClavePublicable;
            if (!clave.StartsWith("sb_publishable_", StringComparison.Ordinal)) return ResultadoRegistro.Error;
            await sesion.Inicializacion;
            if (sesion == null || !sesion.Autenticado) return ResultadoRegistro.Error;
            var auth = Unity.Services.Authentication.AuthenticationService.Instance;
            if (!auth.IsAuthorized || string.IsNullOrWhiteSpace(auth.PlayerId)) return ResultadoRegistro.Error;
            string token = auth.AccessToken;
            if (string.IsNullOrWhiteSpace(token)) return ResultadoRegistro.Error;
#endif
            var recibo = await Enviar<Recibo>("registrar-partida-v3", cuerpo, clave, token);
            return recibo != null && recibo.success && recibo.resultado >= 0 && recibo.resultado <= 4
                ? ResultadoRegistro.Procesado : ResultadoRegistro.Error;
        }
        catch (Exception error)
        {
            Debug.LogWarning("Registro V3: " + error.GetType().Name);
            return ResultadoRegistro.Error;
        }
    }

    public static async Task<RankingOnline.RespuestaRanking> Consultar(string nivel, int minimo,
        int? discos, int? eventos, int? generadores, int dificultad = 2)
    {
        bool personalizado = nivel == "Personalizado";
        string ruta = personalizado ? "mostrar-ranking-especiales-v3" : "mostrar-ranking-normales-v3";
        string query = $"?pagina=1&cantidad=50&tiempo_min={minimo}";
        if (personalizado)
        {
            query += "&nivel=Personalizado";
            if (discos.HasValue) query += "&discos=" + discos.Value;
            if (eventos.HasValue) query += "&eventos=" + eventos.Value;
            if (generadores.HasValue) query += "&generadores=" + generadores.Value;
        }
        else
        {
            if (dificultad < 1 || dificultad > 4) return null;
            query += "&dificultad=" + dificultad;
            if (nivel != "Todos")
            {
                int numero = NumeroNivel(nivel);
                if (numero == 0) return null;
                query += "&nivel=" + numero;
            }
        }
#if UNITY_EDITOR && OVERDISC_LAB
        return await Enviar<RankingOnline.RespuestaRanking>(ruta + query);
#else
        var sistema = RankingOnline.Instancia;
        string clave = sistema == null ? null : sistema.ClavePublicable;
        if (string.IsNullOrEmpty(clave) || !clave.StartsWith("sb_publishable_", StringComparison.Ordinal))
        {
            Debug.LogWarning("Ranking V3: inicia desde MainMenu y verifica la clave publicable.");
            return null;
        }
        try
        {
#if UNITY_EDITOR
            using var peticion = new HttpRequestMessage(HttpMethod.Get, Base + ruta + query);
            peticion.Headers.Add("apikey", clave);
            using var respuesta = await Cliente.SendAsync(peticion);
            int codigo = (int)respuesta.StatusCode;
            string json = codigo == 200 ? await respuesta.Content.ReadAsStringAsync() : null;
#else
            using var peticion = UnityWebRequest.Get(Base + ruta + query);
            peticion.SetRequestHeader("apikey", clave);
            peticion.timeout = 12;
            peticion.redirectLimit = 0;
            await peticion.SendWebRequest();
            int codigo = (int)peticion.responseCode;
            string json = peticion.result == UnityWebRequest.Result.Success ? peticion.downloadHandler.text : null;
#endif
            if (codigo != 200 || string.IsNullOrEmpty(json))
            {
                Debug.LogWarning($"Ranking V3: consulta fallida (HTTP {codigo}).");
                return null;
            }
            var datos = JsonUtility.FromJson<RankingOnline.RespuestaRanking>(json);
            if (datos?.resultados == null || datos.total != datos.resultados.Length || datos.total > 50)
                return null;
#if UNITY_EDITOR
            Debug.Log($"Ranking V3 Supabase | {nivel} | {datos.total} resultados");
#endif
            return datos;
        }
        catch (Exception error)
        {
            Debug.LogWarning("Ranking V3: " + error.GetType().Name);
            return null;
        }
#endif
    }

#if UNITY_EDITOR
    private static readonly HttpClient Cliente = new HttpClient(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseProxy = false
    }) { Timeout = TimeSpan.FromSeconds(8) };
#endif

    // Un solo reintento transitorio, con el mismo UUID, cuerpo e identidad.
    private static async Task<T> Enviar<T>(string ruta, string cuerpo = null,
        string clave = null, string token = null) where T : class
    {
        for (int intento = 0; intento < (cuerpo == null ? 1 : 2); intento++)
        {
            int codigo = 0;
            try
            {
#if UNITY_EDITOR
                using var peticion = new HttpRequestMessage(cuerpo == null ? HttpMethod.Get : HttpMethod.Post, Base + ruta);
                if (clave != null) peticion.Headers.Add("apikey", clave);
                if (cuerpo != null)
                {
                    peticion.Content = new StringContent(cuerpo, Encoding.UTF8, "application/json");
                    peticion.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }
                using var respuesta = await Cliente.SendAsync(peticion);
                codigo = (int)respuesta.StatusCode;
                string json = codigo == 200 ? await respuesta.Content.ReadAsStringAsync() : null;
#else
                using var peticion = new UnityWebRequest(Base + ruta, "POST")
                {
                    uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpo)),
                    downloadHandler = new DownloadHandlerBuffer(),
                    timeout = 12,
                    redirectLimit = 0
                };
                peticion.SetRequestHeader("Content-Type", "application/json");
                peticion.SetRequestHeader("apikey", clave);
                peticion.SetRequestHeader("Authorization", "Bearer " + token);
                await peticion.SendWebRequest();
                codigo = (int)peticion.responseCode;
                string json = peticion.result == UnityWebRequest.Result.Success ? peticion.downloadHandler.text : null;
#endif
                if (codigo == 200)
                {
                    if (string.IsNullOrEmpty(json) || (cuerpo != null && !json.Contains("\"resultado\"")))
                        return null;
                    return JsonUtility.FromJson<T>(json);
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning("Ranking V3: " + error.GetType().Name);
            }
            if (codigo != 0 && codigo != 408 && codigo != 500 && codigo != 502 && codigo != 504)
                break;
        }
        return null;
    }
}
