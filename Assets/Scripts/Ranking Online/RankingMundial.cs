using System;
using System.Collections.Generic;

using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RankingMundial : MonoBehaviour
{

    //==================================================
    // CONFIGURACI�N
    //==================================================


    // Cantidad de resultados mostrados por p�gina.
    private const int ResultadosPorPagina = 5;

    [Header("Leaderboard")]
    [SerializeField]
    private AudioMixer masterMixer;


    //==================================================
    // FILTRO DE NIVEL
    //==================================================

    [Header("Filtro de Nivel")]

    [SerializeField]
    private TMP_Dropdown filtroNivel;


    //==================================================
    // FILTRO DE TIEMPO
    //==================================================

    [Header("Filtro de Tiempo")]

    [SerializeField]
    private TMP_InputField inputMinutos;

    [SerializeField]
    private TMP_InputField inputSegundos;

    // Aviso cuando los segundos son inv�lidos.
    [SerializeField]
    private GameObject avisoTiempoInvalido;


    //==================================================
    // BOT�N ACTUALIZAR
    //==================================================

    [Header("Botones")]

    // Bot�n que aplica los filtros sobre los datos actuales.
    [SerializeField]
    private Button botonFiltrar;

    // Bot�n que vuelve a consultar Supabase.
    [SerializeField]
    private Button botonActualizar;


    //==================================================
    // NAVEGACI�N
    //==================================================

    [Header("Navegaci�n")]

    [SerializeField]
    private Button botonAnterior;

    [SerializeField]
    private Button botonSiguiente;

    [SerializeField]
    private TextMeshProUGUI textoPagina;


    //==================================================
    // FILAS DEL RANKING
    //==================================================

    [Header("Fila 1")]

    [SerializeField]
    private TextMeshProUGUI puesto1;

    [SerializeField]
    private TextMeshProUGUI nombre1;

    [SerializeField]
    private TextMeshProUGUI tiempo1;

    [SerializeField]
    private TextMeshProUGUI nivel1;


    [Header("Fila 2")]

    [SerializeField]
    private TextMeshProUGUI puesto2;

    [SerializeField]
    private TextMeshProUGUI nombre2;

    [SerializeField]
    private TextMeshProUGUI tiempo2;

    [SerializeField]
    private TextMeshProUGUI nivel2;


    [Header("Fila 3")]

    [SerializeField]
    private TextMeshProUGUI puesto3;

    [SerializeField]
    private TextMeshProUGUI nombre3;

    [SerializeField]
    private TextMeshProUGUI tiempo3;

    [SerializeField]
    private TextMeshProUGUI nivel3;


    [Header("Fila 4")]

    [SerializeField]
    private TextMeshProUGUI puesto4;

    [SerializeField]
    private TextMeshProUGUI nombre4;

    [SerializeField]
    private TextMeshProUGUI tiempo4;

    [SerializeField]
    private TextMeshProUGUI nivel4;


    [Header("Fila 5")]

    [SerializeField]
    private TextMeshProUGUI puesto5;

    [SerializeField]
    private TextMeshProUGUI nombre5;

    [SerializeField]
    private TextMeshProUGUI tiempo5;

    [SerializeField]
    private TextMeshProUGUI nivel5;


    //==================================================
    // DATOS
    //==================================================

    // Datos recibidos desde Supabase.

    // Datos despu�s de aplicar filtros.

    // P�gina actual.
    private int paginaActual = 0;
    private int cantidadPaginas = 0;
    [Header("Pestañas V3")]
    [SerializeField] private Button filtroNormal;
    [SerializeField] private Button filtroEspecial;
    [SerializeField] private Button botonFiltrosAvanzadosPersonalizado;
    [SerializeField] private GameObject filtrosAvanzadosPersonalizado;
    [SerializeField] private TMP_Text estadoRanking;
    [Header("Apariencia de las dos categorias")]
    [SerializeField] private TMP_Text textoNormal;
    [SerializeField] private TMP_Text textoEspecial;
    [SerializeField] private Color colorTextoActivo = Color.black;
    [SerializeField] private Color colorTextoInactivo = Color.white;
    [SerializeField, Min(0f)] private float duracionTransicion = 0.1f;

    [Header("Coincidencia exacta por grupo (opcional)")]
    [SerializeField] private Toggle filtrarDiscos;
    [SerializeField] private Toggle[] discos = new Toggle[5];
    [SerializeField] private Toggle filtrarEventos;
    [SerializeField] private Toggle[] eventos = new Toggle[2];
    [SerializeField] private Toggle filtrarGeneradores;
    [SerializeField] private Toggle[] generadores = new Toggle[5];

    private readonly List<RankingOnline.ResultadoRanking> snapshot = new List<RankingOnline.ResultadoRanking>();
    private bool actualizacionEnCurso, especiales;
    private int consulta;
    private ColorBlock coloresNormal, coloresEspecial;

    [Header("Dificultades de niveles normales")]
    [SerializeField] private GameObject barraDificultades;
    [SerializeField] private Button[] botonesDificultad;
    private ColorBlock[] coloresDificultad;
    private const int Normal = 2;
    private const int AnomaliaZero = 4;
    private int dificultadSeleccionada = Normal;

    private void SeleccionarDificultad(int dificultad)
    {
        if (dificultad == AnomaliaZero && !MainMenu.ZeroDesbloqueado) return;
        dificultadSeleccionada = dificultad;
        for (int i = 0; i < botonesDificultad.Length; i++)
            Pintar(botonesDificultad[i], coloresDificultad[i], i + 1 == dificultad);
    }

    private void Start()
    {
        coloresDificultad = Array.ConvertAll(botonesDificultad, boton => boton.colors);
        for (int i = 0; i < botonesDificultad.Length; i++)
        {
            int dificultad = i + 1;
            botonesDificultad[i].onClick.AddListener(() => SeleccionarDificultad(dificultad));
        }

        // ---------------------------------------------
        // BOT�N FILTRAR
        // ---------------------------------------------

        if (botonFiltrar != null)
        {
            botonFiltrar.onClick.AddListener(
                FiltrarRanking
            );
        }


        // ---------------------------------------------
        // BOT�N ACTUALIZAR
        // ---------------------------------------------

        if (botonActualizar != null)
        {
            botonActualizar.onClick.AddListener(
                ActualizarRanking
            );
        }

        // ---------------------------------------------
        // NAVEGACI�N
        // ---------------------------------------------

        if (botonAnterior != null)
        {
            botonAnterior.onClick.AddListener(
                PaginaAnterior
            );
        }

        if (botonSiguiente != null)
        {
            botonSiguiente.onClick.AddListener(
                PaginaSiguiente
            );
        }


        // ---------------------------------------------
        // CARGAR RANKING INICIAL
        // ---------------------------------------------

        if (filtroNormal != null)
        {
            coloresNormal = filtroNormal.colors;
            textoNormal = PrepararTexto(filtroNormal, textoNormal);
            filtroNormal.onClick.AddListener(() => Seleccionar(false));
        }
        if (filtroEspecial != null)
        {
            coloresEspecial = filtroEspecial.colors;
            textoEspecial = PrepararTexto(filtroEspecial, textoEspecial);
            filtroEspecial.onClick.AddListener(() => Seleccionar(true));
        }
        if (botonFiltrosAvanzadosPersonalizado != null)
            botonFiltrosAvanzadosPersonalizado.onClick.AddListener(AlternarFiltrosAvanzados);
        if (filtroNivel != null) filtroNivel.onValueChanged.AddListener(_ => CambiarNivel());
        Seleccionar(false);

        float volumenGuardado = PlayerPrefs.GetFloat("VolumenDelJuego", 1f);

        float decibelios = Mathf.Log10(volumenGuardado) * 20;

        masterMixer.SetFloat(
            "MasterVolume",
            decibelios
        );
    }


    //==================================================
    // ACTUALIZAR RANKING
    //==================================================

    private Button bajoCursor, pulsado;

    private TMP_Text PrepararTexto(Button boton, TMP_Text texto)
    {
        if (texto == null) texto = boton.GetComponentInChildren<TMP_Text>(true);
        if (texto == null) return null;

        // El color final se aplica como tinte sobre una base blanca.
        texto.color = Color.white;
        var eventos = boton.GetComponent<EventTrigger>();
        if (eventos == null) eventos = boton.gameObject.AddComponent<EventTrigger>();

        void Escuchar(EventTriggerType tipo, Action cambio)
        {
            var entrada = new EventTrigger.Entry { eventID = tipo };
            entrada.callback.AddListener(_ =>
            {
                cambio();
                ActualizarTextos();
            });
            eventos.triggers.Add(entrada);
        }

        Escuchar(EventTriggerType.PointerEnter, () => bajoCursor = boton);
        Escuchar(EventTriggerType.PointerExit, () => { if (bajoCursor == boton) bajoCursor = null; });
        Escuchar(EventTriggerType.PointerDown, () => pulsado = boton);
        Escuchar(EventTriggerType.PointerUp, () => pulsado = null);
        return texto;
    }

    private void ActualizarTextos()
    {
        PintarTexto(filtroNormal, textoNormal, !especiales);
        PintarTexto(filtroEspecial, textoEspecial, especiales);
    }

    private void PintarTexto(Button boton, TMP_Text texto, bool activo)
    {
        if (boton == null || texto == null) return;
        bool resaltado = activo || bajoCursor == boton || pulsado == boton;
        texto.CrossFadeColor(resaltado ? colorTextoActivo : colorTextoInactivo,
            duracionTransicion, true, true);
    }

    private void Pintar(Button boton, ColorBlock colores, bool activo)
    {
        if (boton == null) return;
        colores.fadeDuration = duracionTransicion;
        if (activo)
            colores.normalColor = colores.highlightedColor = colores.pressedColor = colores.selectedColor;
        else
            colores.selectedColor = colores.normalColor;
        boton.colors = colores;
    }

    private void Seleccionar(bool especial)
    {
        if (filtrosAplicados.nivel != null && especiales == especial) return;

        especiales = especial;
        botonesDificultad[AnomaliaZero - 1].gameObject.SetActive(MainMenu.ZeroDesbloqueado);
        barraDificultades.SetActive(!especial);
        SeleccionarDificultad(Normal);
        if (inputMinutos != null) inputMinutos.SetTextWithoutNotify("00");
        if (inputSegundos != null) inputSegundos.SetTextWithoutNotify("00");
        if (avisoTiempoInvalido != null) avisoTiempoInvalido.SetActive(false);
        Pintar(filtroNormal, coloresNormal, !especial);
        Pintar(filtroEspecial, coloresEspecial, especial);
        ActualizarTextos();
        if (filtroNivel != null)
        {
            filtroNivel.ClearOptions();
            filtroNivel.AddOptions(especial ? new List<string> { "Personalizado" } :
                new List<string> { "Todos", "Nivel 1", "Nivel 2", "Nivel 3" });
            filtroNivel.SetValueWithoutNotify(0);
            filtroNivel.RefreshShownValue();
        }
        CambiarNivel();
        FiltrarRanking();
    }

    private bool EsPersonalizado => especiales && ObtenerNivelSeleccionado() == "Personalizado";

    private void CambiarNivel()
    {
        CerrarFiltrosAvanzados();
        if (botonFiltrosAvanzadosPersonalizado != null)
            botonFiltrosAvanzadosPersonalizado.gameObject.SetActive(EsPersonalizado && filtrosAvanzadosPersonalizado != null);
    }

    private void AlternarFiltrosAvanzados()
    {
        if (EsPersonalizado && filtrosAvanzadosPersonalizado != null)
            filtrosAvanzadosPersonalizado.SetActive(!filtrosAvanzadosPersonalizado.activeSelf);
    }

    public void CerrarFiltrosAvanzados()
    {
        if (filtrosAvanzadosPersonalizado != null)
            filtrosAvanzadosPersonalizado.SetActive(false);
    }

    private static bool LeerGrupo(Toggle aplicar, Toggle[] opciones, int longitud, out int? valor)
    {
        valor = null;
        if (aplicar == null || !aplicar.isOn) return true;
        if (opciones == null || opciones.Length != longitud || Array.Exists(opciones, t => t == null))
            return false;
        valor = ConfiguracionRankingPersonalizado.Mascara(Array.ConvertAll(opciones, t => t.isOn));
        return true;
    }

    private void Estado(string mensaje)
    {
        if (estadoRanking != null) estadoRanking.text = mensaje;
        else if (textoPagina != null && mensaje.Length > 0) textoPagina.text = mensaje;
    }

    private (string nivel, int minimo, int? discos, int? eventos, int? generadores, int dificultad) filtrosAplicados;

    public void FiltrarRanking()
    {
        if (!ValidarFiltroTiempo()) return;
        string nivel = ObtenerNivelSeleccionado();
        int? d = null, e = null, g = null;
        if (especiales && nivel != "Personalizado")
        {
            Estado("Especial no disponible");
            return;
        }
        if (nivel == "Personalizado" &&
            (!LeerGrupo(filtrarDiscos, discos, 5, out d) || d == 0 ||
             !LeerGrupo(filtrarEventos, eventos, 2, out e) ||
             !LeerGrupo(filtrarGeneradores, generadores, 5, out g) ||
             (g.HasValue && !ConfiguracionRankingPersonalizado.GeneradoresValidos(g.Value))))
        {
            Estado("Revisa los filtros de Personalizado");
            return;
        }

        // Upd reutiliza estos valores aunque cambie la seleccion en pantalla.
        filtrosAplicados = (nivel, ObtenerTiempoMinimo(), d, e, g, dificultadSeleccionada);
        ActualizarRanking();
    }

    public async void ActualizarRanking()
    {
        var filtro = filtrosAplicados;
        if (filtro.nivel == null) return;
        int solicitud = ++consulta;
        snapshot.Clear();
        paginaActual = 0;
        MostrarPagina();
        actualizacionEnCurso = true;
        EstablecerControlesDuranteCarga(true);
        Estado("Cargando...");
        try
        {
            var respuesta = await RankingV3Cliente.Consultar(filtro.nivel, filtro.minimo,
                filtro.discos, filtro.eventos, filtro.generadores, filtro.dificultad);
            if (this == null || solicitud != consulta) return;
            if (respuesta?.resultados == null)
            {
                Estado("Sin conexión al ranking");
                return;
            }
            snapshot.AddRange(respuesta.resultados);
            MostrarPagina();
            Estado(snapshot.Count == 0 ? "Sin resultados" : "");
        }
        catch (Exception)
        {
            if (this != null && solicitud == consulta) Estado("Error al cargar el ranking");
        }
        finally
        {
            if (this != null && solicitud == consulta)
            {
                actualizacionEnCurso = false;
                EstablecerControlesDuranteCarga(false);
            }
        }
    }

    private string ObtenerNivelSeleccionado()
    {
        if (filtroNivel == null)
        {
            return "Todos";
        }

        if (filtroNivel.options == null)
        {
            return "Todos";
        }

        if (filtroNivel.options.Count == 0)
        {
            return "Todos";
        }


        int indice =
            filtroNivel.value;


        if (
            indice < 0 ||
            indice >= filtroNivel.options.Count
        )
        {
            return "Todos";
        }


        return filtroNivel.options[
            indice
        ].text.Trim();
    }


    //==================================================
    // PAGINACI�N
    //==================================================

    private void EstablecerControlesDuranteCarga(bool cargando)
    {
        if (botonFiltrar != null) botonFiltrar.interactable = !cargando;
        if (botonActualizar != null) botonActualizar.interactable = !cargando;
        if (botonAnterior != null) botonAnterior.interactable = !cargando;
        if (botonSiguiente != null) botonSiguiente.interactable = !cargando;
    }

    private void MostrarPagina()
    {
        cantidadPaginas = Mathf.CeilToInt(
            (float)snapshot.Count / ResultadosPorPagina);
        LimpiarRanking();

        if (cantidadPaginas == 0)
        {
            paginaActual = 0;
            if (textoPagina != null) textoPagina.text = "0/0";
            if (botonAnterior != null) botonAnterior.gameObject.SetActive(false);
            if (botonSiguiente != null) botonSiguiente.gameObject.SetActive(false);
            return;
        }

        paginaActual = Mathf.Clamp(paginaActual, 0, cantidadPaginas - 1);
        if (textoPagina != null)
            textoPagina.text = (paginaActual + 1) + "/" + cantidadPaginas;

        if (botonAnterior != null)
            botonAnterior.gameObject.SetActive(paginaActual > 0);
        if (botonSiguiente != null)
            botonSiguiente.gameObject.SetActive(paginaActual < cantidadPaginas - 1);

        int inicio = paginaActual * ResultadosPorPagina;
        int cantidadVisible = Mathf.Min(
            ResultadosPorPagina,
            snapshot.Count - inicio);
        for (int i = 0; i < cantidadVisible; i++)
        {
            RankingOnline.ResultadoRanking resultado = snapshot[inicio + i];
            MostrarEntrada(i, resultado, resultado.posicion);
        }
    }

    private void MostrarEntrada(
        int fila,
        RankingOnline.ResultadoRanking entrada,
        int puesto)
    {
        string nombre =
            entrada.nombre;


        if (string.IsNullOrEmpty(nombre))
        {
            nombre = "Jugador";
        }


        string tiempo =
            FormatearTiempo(
                entrada.tiempo
            );


        string nivel =
            entrada.nivel;


        switch (fila)
        {
            case 0:

                if (puesto1 != null)
                    puesto1.text =
                        puesto.ToString();

                if (nombre1 != null)
                    nombre1.text =
                        nombre;

                if (tiempo1 != null)
                    tiempo1.text =
                        tiempo;

                if (nivel1 != null)
                    nivel1.text =
                        nivel;

                break;


            case 1:

                if (puesto2 != null)
                    puesto2.text =
                        puesto.ToString();

                if (nombre2 != null)
                    nombre2.text =
                        nombre;

                if (tiempo2 != null)
                    tiempo2.text =
                        tiempo;

                if (nivel2 != null)
                    nivel2.text =
                        nivel;

                break;


            case 2:

                if (puesto3 != null)
                    puesto3.text =
                        puesto.ToString();

                if (nombre3 != null)
                    nombre3.text =
                        nombre;

                if (tiempo3 != null)
                    tiempo3.text =
                        tiempo;

                if (nivel3 != null)
                    nivel3.text =
                        nivel;

                break;


            case 3:

                if (puesto4 != null)
                    puesto4.text =
                        puesto.ToString();

                if (nombre4 != null)
                    nombre4.text =
                        nombre;

                if (tiempo4 != null)
                    tiempo4.text =
                        tiempo;

                if (nivel4 != null)
                    nivel4.text =
                        nivel;

                break;


            case 4:

                if (puesto5 != null)
                    puesto5.text =
                        puesto.ToString();

                if (nombre5 != null)
                    nombre5.text =
                        nombre;

                if (tiempo5 != null)
                    tiempo5.text =
                        tiempo;

                if (nivel5 != null)
                    nivel5.text =
                        nivel;

                break;
        }
    }


    //==================================================
    // P�GINA ANTERIOR
    //==================================================

    public void PaginaAnterior()
    {
        if (actualizacionEnCurso || paginaActual <= 0) return;

        paginaActual--;
        MostrarPagina();
    }

    public void PaginaSiguiente()
    {
        if (actualizacionEnCurso || paginaActual >= cantidadPaginas - 1) return;

        paginaActual++;
        MostrarPagina();
    }
    // VALIDAR TIEMPO
    //==================================================

    private bool ValidarFiltroTiempo()
    {
        if (
            inputMinutos == null ||
            inputSegundos == null
        )
        {
            return true;
        }


        int minutos = 0;
        int segundos = 0;


        // ---------------------------------------------
        // MINUTOS
        // ---------------------------------------------

        if (
            !string.IsNullOrEmpty(
                inputMinutos.text
            )
        )
        {
            if (
                !int.TryParse(
                    inputMinutos.text,
                    out minutos
                )
            )
            {
                MostrarErrorTiempo();
                return false;
            }
        }


        // ---------------------------------------------
        // SEGUNDOS
        // ---------------------------------------------

        if (
            !string.IsNullOrEmpty(
                inputSegundos.text
            )
        )
        {
            if (
                !int.TryParse(
                    inputSegundos.text,
                    out segundos
                )
            )
            {
                MostrarErrorTiempo();
                return false;
            }
        }


        // ---------------------------------------------
        // VALORES NEGATIVOS
        // ---------------------------------------------

        if (
            minutos < 0 ||
            segundos < 0
        )
        {
            MostrarErrorTiempo();
            return false;
        }


        // ---------------------------------------------
        // SEGUNDOS 00 - 59
        // ---------------------------------------------

        if (segundos > 59 || minutos > (int.MaxValue - segundos) / 60)
        {
            MostrarErrorTiempo();
            return false;
        }


        // ---------------------------------------------
        // OCULTAR AVISO
        // ---------------------------------------------

        if (avisoTiempoInvalido != null)
        {
            avisoTiempoInvalido.SetActive(false);
        }


        return true;
    }


    private void MostrarErrorTiempo()
    {
        if (avisoTiempoInvalido != null)
        {
            avisoTiempoInvalido.SetActive(true);
        }


        Debug.LogWarning(
            "RankingMundial -> Los segundos deben estar entre 00 y 59."
        );
    }


    //==================================================
    // OBTENER TIEMPO M�NIMO
    //==================================================

    private int ObtenerTiempoMinimo()
    {
        int minutos = 0;
        int segundos = 0;


        if (inputMinutos != null)
        {
            int.TryParse(
                inputMinutos.text,
                out minutos
            );
        }


        if (inputSegundos != null)
        {
            int.TryParse(
                inputSegundos.text,
                out segundos
            );
        }


        return
            minutos * 60 +
            segundos;
    }


    //==================================================
    // FORMATEAR TIEMPO
    //==================================================

    private string FormatearTiempo(
        int segundosTotales)
    {
        int segundos =
            Mathf.Max(
                0,
                segundosTotales
            );


        int minutos =
            segundos / 60;


        int segundosRestantes =
            segundos % 60;


        return string.Format(
            "{0:00}:{1:00}",
            minutos,
            segundosRestantes
        );
    }


    //==================================================
    // LIMPIAR RANKING
    //==================================================

    private void LimpiarRanking()
    {
        LimpiarFila(
            puesto1,
            nombre1,
            tiempo1,
            nivel1
        );


        LimpiarFila(
            puesto2,
            nombre2,
            tiempo2,
            nivel2
        );


        LimpiarFila(
            puesto3,
            nombre3,
            tiempo3,
            nivel3
        );


        LimpiarFila(
            puesto4,
            nombre4,
            tiempo4,
            nivel4
        );


        LimpiarFila(
            puesto5,
            nombre5,
            tiempo5,
            nivel5
        );
    }


    private void LimpiarFila(
        TextMeshProUGUI puesto,
        TextMeshProUGUI nombre,
        TextMeshProUGUI tiempo,
        TextMeshProUGUI nivel)
    {
        if (puesto != null)
            puesto.text = "";

        if (nombre != null)
            nombre.text = "";

        if (tiempo != null)
            tiempo.text = "";

        if (nivel != null)
            nivel.text = "";
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            VolverMenu();
    }

    public void VolverMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

}

