using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Valida el nombre antes de continuar con su guardado.
/// El guardado existente se conecta a onNombreValido desde el Inspector.
/// </summary>
public class FiltroNombreJugador : MonoBehaviour
{
    private static readonly string[] PalabrasBloqueadas =
    {
        "puta", "puto", "putas", "putos", "putamadre",
        "mierda", "mierdas", "joder", "jodido", "jodida", "jodete",
        "cono", "pene", "polla", "verga", "pichula", "chucha",
        "cabron", "cabrona", "maricon", "zorra", "gilipollas",
        "fuck", "fucker", "shit", "bitch", "dick", "penis", "pussy",
        "asshole", "cunt"
    };

    [Header("Campo de nombre")]
    [SerializeField] private TMP_InputField campoNombre;

    [Header("Aviso de nombre no permitido")]
    [SerializeField] private GameObject panelAviso;
    [SerializeField] private TMP_Text textoAviso;
    [SerializeField] private string mensajeNombreVacio = "Ingresa un nombre.";
    [SerializeField] private string mensajeNombreNoPermitido = "Nombre no permitido.";
    [SerializeField, Min(0f)] private float tiempoVisibleAviso = 1.5f;
    [SerializeField, Min(0f)] private float duracionDesvanecimientoAviso = 1.5f;

    [Header("Accion cuando el nombre es valido")]
    [SerializeField] private UnityEvent onNombreValido = new UnityEvent();

    private Coroutine corrutinaAviso;
    private Graphic[] graficosAviso = new Graphic[0];
    private Color[] coloresOriginalesAviso = new Color[0];

    private void OnEnable()
    {
        if (campoNombre != null)
            campoNombre.onValueChanged.AddListener(AlCambiarNombre);
    }

    private void OnDisable()
    {
        if (campoNombre != null)
            campoNombre.onValueChanged.RemoveListener(AlCambiarNombre);

        DetenerAviso();
    }

    private void Start()
    {
        OcultarAviso();
    }

    /// <summary>
    /// Conectar este método al botón en vez de llamar directamente al guardado.
    /// Solo invoca onNombreValido si el nombre pasa la revisión.
    /// </summary>
    public void ValidarYContinuar()
    {
        if (ValidarNombre())
            onNombreValido?.Invoke();
    }

    public bool ValidarNombre()
    {
        if (campoNombre == null)
        {
            Debug.LogError("FiltroNombreJugador: falta asignar el campo de nombre.", this);
            return false;
        }

        string nombre = campoNombre.text.Trim();
        campoNombre.text = nombre;

        if (string.IsNullOrWhiteSpace(nombre))
        {
            MostrarAviso(mensajeNombreVacio);
            return false;
        }

        if (ContienePalabraBloqueada(nombre))
        {
            MostrarAviso(mensajeNombreNoPermitido);
            return false;
        }

        OcultarAviso();
        return true;
    }

    private void AlCambiarNombre(string _)
    {
        OcultarAviso();
    }

    private void MostrarAviso(string mensaje)
    {
        DetenerAviso();

        if (textoAviso != null)
            textoAviso.text = mensaje;

        if (panelAviso != null)
        {
            panelAviso.SetActive(true);

            CapturarGraficosAviso();
            CambiarAlphaAviso(1f);
            corrutinaAviso = StartCoroutine(DesvanecerAviso());
        }
    }

    private void OcultarAviso()
    {
        DetenerAviso();

        if (panelAviso != null)
            panelAviso.SetActive(false);
    }

    private void DetenerAviso()
    {
        if (corrutinaAviso != null)
        {
            StopCoroutine(corrutinaAviso);
            corrutinaAviso = null;
        }

        CambiarAlphaAviso(1f);

        if (panelAviso != null)
            panelAviso.SetActive(false);
    }

    private IEnumerator DesvanecerAviso()
    {
        yield return new WaitForSecondsRealtime(tiempoVisibleAviso);

        float tiempoTranscurrido = 0f;
        while (tiempoTranscurrido < duracionDesvanecimientoAviso)
        {
            tiempoTranscurrido += Time.unscaledDeltaTime;
            float alpha = 1f - Mathf.Clamp01(tiempoTranscurrido / duracionDesvanecimientoAviso);
            CambiarAlphaAviso(alpha);
            yield return null;
        }

        CambiarAlphaAviso(0f);
        if (panelAviso != null)
            panelAviso.SetActive(false);

        CambiarAlphaAviso(1f);
        corrutinaAviso = null;
    }

    private void CapturarGraficosAviso()
    {
        if (panelAviso == null)
        {
            graficosAviso = new Graphic[0];
            coloresOriginalesAviso = new Color[0];
            return;
        }

        graficosAviso = panelAviso.GetComponentsInChildren<Graphic>(true);

        bool textoIncluido = false;
        if (textoAviso != null)
        {
            for (int i = 0; i < graficosAviso.Length; i++)
            {
                if (graficosAviso[i] == textoAviso)
                {
                    textoIncluido = true;
                    break;
                }
            }

            if (!textoIncluido)
            {
                Graphic[] graficosAmpliados = new Graphic[graficosAviso.Length + 1];
                graficosAviso.CopyTo(graficosAmpliados, 0);
                graficosAmpliados[graficosAviso.Length] = textoAviso;
                graficosAviso = graficosAmpliados;
            }
        }

        coloresOriginalesAviso = new Color[graficosAviso.Length];
        for (int i = 0; i < graficosAviso.Length; i++)
            coloresOriginalesAviso[i] = graficosAviso[i].color;
    }

    private void CambiarAlphaAviso(float alpha)
    {
        int cantidad = Mathf.Min(graficosAviso.Length, coloresOriginalesAviso.Length);
        for (int i = 0; i < cantidad; i++)
        {
            if (graficosAviso[i] == null)
                continue;

            Color color = coloresOriginalesAviso[i];
            color.a *= alpha;
            graficosAviso[i].color = color;
        }
    }

    private static bool ContienePalabraBloqueada(string nombre)
    {
        string normalizado = NormalizarNombre(nombre);

        for (int i = 0; i < PalabrasBloqueadas.Length; i++)
        {
            if (CoincideComoPalabra(normalizado, PalabrasBloqueadas[i]))
                return true;
        }

        return false;
    }

    private static string NormalizarNombre(string nombre)
    {
        string descompuesto = nombre.Normalize(NormalizationForm.FormD).ToLowerInvariant();
        StringBuilder resultado = new StringBuilder(descompuesto.Length);

        foreach (char caracter in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) == UnicodeCategory.NonSpacingMark)
                continue;

            switch (caracter)
            {
                case '0': resultado.Append('o'); break;
                case '1': resultado.Append('i'); break;
                case '3': resultado.Append('e'); break;
                case '4': resultado.Append('a'); break;
                case '5': resultado.Append('s'); break;
                case '7': resultado.Append('t'); break;
                case '@': resultado.Append('a'); break;
                case '$': resultado.Append('s'); break;
                default: resultado.Append(caracter); break;
            }
        }

        return resultado.ToString();
    }

    private static bool CoincideComoPalabra(string texto, string palabra)
    {
        StringBuilder patron = new StringBuilder("(?<![a-z])");

        for (int i = 0; i < palabra.Length; i++)
        {
            patron.Append(Regex.Escape(palabra[i].ToString())).Append('+');

            if (i < palabra.Length - 1)
                patron.Append("[^a-z]*");
        }

        patron.Append("(?![a-z])");
        return Regex.IsMatch(texto, patron.ToString(), RegexOptions.CultureInvariant);
    }
}
