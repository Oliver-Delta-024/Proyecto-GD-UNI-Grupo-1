using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Se actualiza al abrir el panel, después de restaurar la partida o elegir una nueva.
public sealed class PanelDificultad : MonoBehaviour
{
    [SerializeField] private NivelBase nivel;
    [SerializeField] private CatalogoDificultades catalogo;
    [SerializeField] private TMP_Text dificultadActual;
    [SerializeField] private Image fondoActual;
    [SerializeField] private IndicadorEstrellas estrellasActuales;

    [Header("Solo en el panel de continuación")]
    [SerializeField] private TMP_Text dificultadNueva;
    [SerializeField] private Image fondoNueva;
    [SerializeField] private IndicadorEstrellas estrellasNuevas;
    [SerializeField] private TMP_Text tiempoGuardado;
    [SerializeField] private Image vidasGuardadas;
    [SerializeField] private Image vidasNuevas;
    [SerializeField] private Sprite[] spritesVidas;

    private void OnEnable()
    {
        Mostrar(nivel.DificultadActual, dificultadActual, fondoActual);
        if (estrellasActuales != null)
            estrellasActuales.Mostrar(SistemaEstrellas.Calcular(nivel.ObtenerTiempo()), nivel.DificultadActual);
        if (dificultadNueva == null) return;

        Mostrar(MainMenu.DificultadSeleccionada, dificultadNueva, fondoNueva);
        if (estrellasNuevas != null)
            estrellasNuevas.Mostrar(0, MainMenu.DificultadSeleccionada);
        int segundos = Mathf.FloorToInt(nivel.ObtenerTiempo());
        tiempoGuardado.text = $"{segundos / 60:00}:{segundos % 60:00}";
        vidasGuardadas.sprite = spritesVidas[Mathf.Clamp(nivel.player.ObtenerVidas(), 0, spritesVidas.Length - 1)];
        vidasNuevas.sprite = spritesVidas[Mathf.Clamp(nivel.player.ObtenerVidasMaximas(), 0, spritesVidas.Length - 1)];
    }

    private void Mostrar(Dificultad id, TMP_Text texto, Image fondo)
    {
        texto.text = id switch
        {
            Dificultad.Facil => "FÁCIL",
            Dificultad.Normal => "NORMAL",
            Dificultad.Dificil => "DIFÍCIL",
            Dificultad.AnomaliaZero => "ANOMALÍA ZERO",
            _ => "—"
        };
        Color color = catalogo.Obtener(id).Color;
        fondo.color = Color.Lerp(color, Color.black, 0.52f);
        texto.color = Color.Lerp(color, Color.white, 0.78f);
    }
}
