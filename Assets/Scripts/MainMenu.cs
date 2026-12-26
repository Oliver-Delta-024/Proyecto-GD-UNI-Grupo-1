using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using TMPro;

public class MainMenu : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public GameObject opcionesMenu;
    public GameObject mainMenu;
    public GameObject rankingmenu;
    public GameObject Menuniveles;
    public GameObject MenuInstrucciones;

    [Header("Paneles de niveles")]
    [SerializeField] private GameObject tipoNiveles;
    [SerializeField] private GameObject nivelesNormales;
    [SerializeField] private GameObject nivelesEspeciales;
    [SerializeField] private GameObject avisoProximamente;

    [SerializeField] private GameObject dificultades;
    [SerializeField] private GameObject filaAnomaliaZero;

    [SerializeField] private Button[] botonesDificultad;
    private ColorBlock[] coloresDificultad;
    private readonly System.Collections.Generic.List<ProgresoNivelMenu> progresoNiveles = new();
    private const string ClaveDificultad = "DificultadSeleccionada";

    private const string ClaveDesbloqueoZero = "DesbloqueoZero";
    public static bool ZeroDesbloqueado => PlayerPrefs.GetInt(ClaveDesbloqueoZero, 0) == 1;

#if UNITY_EDITOR
    [ContextMenu("Pruebas/Desbloquear Anomalia Zero")]
    private void DesbloquearZeroParaPruebas() => ProbarDesbloqueoZero(true);

    [ContextMenu("Pruebas/Bloquear Anomalia Zero")]
    private void BloquearZeroParaPruebas() => ProbarDesbloqueoZero(false);

    private void ProbarDesbloqueoZero(bool activo)
    {
        PlayerPrefs.SetInt(ClaveDesbloqueoZero, activo ? 1 : 0);
        PlayerPrefs.Save();
        if (Application.isPlaying) ActualizarDificultades();
    }
#endif

    public enum Destino { Principal = 0, Tipos = 1, Normales = 2, Especiales = 3 }
    private const string ClaveDestino = "AbrirMenuNiveles";
    private Destino destinoActual;

    public static void PrepararRegreso(Destino destino)
    {
        PlayerPrefs.SetInt(ClaveDestino, (int)destino);
    }

    //Variables de Opciones
    public Slider soundSlider;
    public AudioMixer masterMixer;
    public Toggle pantallaCompletaToggle;

    //Variables de Nombre
    public GameObject panelSinNombre;
    public GameObject panelNombre;

    public TMP_InputField inputNombre;
    public TMP_Text textoNombreActual;

    //Variables para Ranking
    public TMP_Text puesto1;
    public TMP_Text puesto2;
    public TMP_Text puesto3;
    public TMP_Text puesto4;
    public TMP_Text puesto5;

    string[] nombres = new string[6];
    float[] tiempos = new float[6];
    int[] niveles = new int[6];
    string[] tiposNivel = new string[6];

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        ControlesHabilidades controles = GetComponent<ControlesHabilidades>();
        if (controles != null)
        {
            if (controles.EscapeConsumidoEsteFrame)
                return;

            if (controles.EsperandoAsignacion)
            {
                controles.CancelarAsignacionPorEscape();
                return;
            }
        }

        if (EstaActivo(panelNombre))
        {
            panelNombre.SetActive(false);
            mainMenu.SetActive(true);
        }
        else if (EstaActivo(panelSinNombre))
            panelSinNombre.SetActive(false);
        else if (EstaActivo(opcionesMenu))
            VolverMenuOpciones();
        else if (EstaActivo(rankingmenu))
            VolverMenuRanking();
        else if (EstaActivo(Menuniveles))
            VolverMenuNiveles();
        else if (EstaActivo(MenuInstrucciones))
            BotonVolverMenuInstrucciones();
    }

    private static bool EstaActivo(GameObject panel)
    {
        return panel != null && panel.activeInHierarchy;
    }

    //Cuando empieza el juego:
    void Start()
    {
        Time.timeScale = 1f;

        if (!ZeroDesbloqueado && SistemaEstrellas.CumpleRequisitosZero())
        {
            PlayerPrefs.SetInt(ClaveDesbloqueoZero, 1);
            PlayerPrefs.Save();
        }

        coloresDificultad = System.Array.ConvertAll(botonesDificultad, boton => boton.colors);
        Destino destino = (Destino)PlayerPrefs.GetInt(ClaveDestino, 0);
        if (destino != Destino.Principal)
        {
            PlayerPrefs.DeleteKey(ClaveDestino);
            PlayerPrefs.Save();
        }
        if (destino == Destino.Tipos || destino == Destino.Normales || destino == Destino.Especiales)
            MostrarGrupo(destino);
        else
            MostrarGrupo(Destino.Principal);

        //Buscamos si hay volumen guardado
        float volumenGuardado = PlayerPrefs.GetFloat("VolumenDelJuego", 1f);

        //Movemos el slider al volumen guardado
        if (soundSlider != null)
        {
            soundSlider.value = volumenGuardado;
        }

        float decibelios = Mathf.Log10(volumenGuardado) * 20;
        masterMixer.SetFloat("MasterVolume", decibelios);

        //Pantalla Completa Inicial
        int pantallaGuardada = PlayerPrefs.GetInt("PantallaGuardada", 0);

        bool esCompleta = (pantallaGuardada == 1);

        if (pantallaCompletaToggle != null)
        {
            pantallaCompletaToggle.isOn = esCompleta;
        }
        Screen.fullScreen = esCompleta;

        //Nombre Inicial
        panelSinNombre.SetActive(false);
        panelNombre.SetActive(false);

        if (PlayerPrefs.HasKey("NombreJugador"))
        {
            textoNombreActual.text =
                "Nombre Actual: " +
                PlayerPrefs.GetString("NombreJugador");
        }
        else
        {
            textoNombreActual.text =
                "Nombre Actual: Sin Registrar";
        }

        //Actualizar Ranking
        ActualizarRanking();
    }

    //Funciones para Actualizar el Ranking
    public void ActualizarRanking()
    {
        // Obtener los datos de la última partida
        string nuevoNombre =
            PlayerPrefs.GetString("UltimoNombre", "");

        float nuevoTiempo =
            PlayerPrefs.GetFloat("UltimoTiempo", 0);

        int nuevoNivel =
            PlayerPrefs.GetInt("UltimoNivel", 0);

        string nuevoTipoNivel =
            PlayerPrefs.GetString("UltimoTipoNivel", "Nivel");

        // Si no hay partida nueva, simplemente mostrar el ranking actual
        if (nuevoNombre == "" || nuevoTiempo == 0)
        {
            MostrarRanking();
            return;
        }


        // Leer el Top 5 actual
        for (int i = 0; i < 5; i++)
        {
            nombres[i] =
                PlayerPrefs.GetString("Nombre" + (i + 1), "---");

            tiempos[i] =
                PlayerPrefs.GetFloat("Tiempo" + (i + 1), 0);
            niveles[i] =
                PlayerPrefs.GetInt("Nivel" + (i + 1), 0);
            tiposNivel[i] =
                PlayerPrefs.GetString("TipoNivel" + (i + 1), "Nivel");
        }


        // Agregar la nueva partida en la posición 6
        nombres[5] = nuevoNombre;
        tiempos[5] = nuevoTiempo;
        niveles[5] = nuevoNivel;
        tiposNivel[5] = nuevoTipoNivel;


        // Ordenar de mayor a menor tiempo
        for (int i = 0; i < 6; i++)
        {
            for (int j = i + 1; j < 6; j++)
            {
                if (tiempos[j] > tiempos[i])
                {
                    float auxTiempo = tiempos[i];
                    tiempos[i] = tiempos[j];
                    tiempos[j] = auxTiempo;

                    string auxNombre = nombres[i];
                    nombres[i] = nombres[j];
                    nombres[j] = auxNombre;

                    int auxNivel = niveles[i];
                    niveles[i] = niveles[j];
                    niveles[j] = auxNivel;

                    string auxTipoNivel = tiposNivel[i];
                    tiposNivel[i] = tiposNivel[j];
                    tiposNivel[j] = auxTipoNivel;
                }
            }
        }


        // Guardar nuevamente el Top 5
        for (int i = 0; i < 5; i++)
        {
            PlayerPrefs.SetString(
                "Nombre" + (i + 1),
                nombres[i]);

            PlayerPrefs.SetFloat(
                "Tiempo" + (i + 1),
                tiempos[i]);

            PlayerPrefs.SetInt(
                "Nivel" + (i + 1),
                niveles[i]);
            PlayerPrefs.SetString(
                "TipoNivel" + (i + 1),
                tiposNivel[i]);
        }


        // Eliminar la última partida para que no se vuelva a insertar
        PlayerPrefs.DeleteKey("UltimoNombre");
        PlayerPrefs.DeleteKey("UltimoTiempo");
        PlayerPrefs.DeleteKey("UltimoNivel");
        PlayerPrefs.DeleteKey("UltimoTipoNivel");


        // Mostrar el ranking actualizado
        MostrarRanking();
    }

    private string ObtenerTextoNivel(int puesto)
    {
        string tipo =
            PlayerPrefs.GetString(
                "TipoNivel" + puesto,
                "Nivel");

        if (tipo == "Personalizado")
        {
            return "Personalizado";
        }

        return "N" +
            PlayerPrefs.GetInt(
                "Nivel" + puesto,
                0);
    }

    public void MostrarRanking()
    {
        puesto1.text =
            "1. "
            + PlayerPrefs.GetString("Nombre1", "---")
            + "  "
            + ObtenerTextoNivel(1)
            + "  "
            + FormatoTiempo(PlayerPrefs.GetFloat("Tiempo1", 0));

        puesto2.text =
            "2. "
            + PlayerPrefs.GetString("Nombre2", "---")
            + "  "
            + ObtenerTextoNivel(2)
            + "  "
            + FormatoTiempo(PlayerPrefs.GetFloat("Tiempo2", 0));

        puesto3.text =
            "3. "
            + PlayerPrefs.GetString("Nombre3", "---")
            + "  "
            + ObtenerTextoNivel(3)
            + "  "
            + FormatoTiempo(PlayerPrefs.GetFloat("Tiempo3", 0));

        puesto4.text =
            "4. "
            + PlayerPrefs.GetString("Nombre4", "---")
            + "  "
            + ObtenerTextoNivel(4)
            + "  "
            + FormatoTiempo(PlayerPrefs.GetFloat("Tiempo4", 0));

        puesto5.text =
            "5. "
            + PlayerPrefs.GetString("Nombre5", "---")
            + "  "
            + ObtenerTextoNivel(5)
            + "  "
            + FormatoTiempo(PlayerPrefs.GetFloat("Tiempo5", 0));
    }

    public string FormatoTiempo(float tiempo)
    {
        int minutos = (int)(tiempo / 60);
        int segundos = (int)(tiempo % 60);

        return minutos.ToString("00")
               + ":"
               + segundos.ToString("00");
    }

    //Botones Pantalla Menu
    public void AbrirPanelOpciones()
    {
        mainMenu.SetActive(false);
        opcionesMenu.SetActive(true);
    }

    public void AbrirPanelRanking()
    {
        mainMenu.SetActive(false);
        rankingmenu.SetActive(true);
    }

    public void AbrirPanelNiveles()
    {
        if (PlayerPrefs.HasKey("NombreJugador"))
        {
            AbrirTiposNiveles();
        }
        else
        {
            panelSinNombre.SetActive(true);
        }
    }

    public void CrearNombre()
    {
        panelSinNombre.SetActive(false);
        mainMenu.SetActive(false);
        panelNombre.SetActive(true);

        inputNombre.text = "";
    }

    public void AbrirPanelEditarNombre()
    {
        panelNombre.SetActive(true);
        mainMenu.SetActive(false);

        if (PlayerPrefs.HasKey("NombreJugador"))
        {
            inputNombre.text =
                PlayerPrefs.GetString("NombreJugador");
        }
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void EliminarDatos()
    {
        // Elimina absolutamente todos los PlayerPrefs
        // (ranking, configuración, partidas, eventos y discos)

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    //Botones Pantalla Nombre

    public void GuardarNombre()
    {
        FiltroNombreJugador filtroNombre = GetComponent<FiltroNombreJugador>();
        if (filtroNombre != null && !filtroNombre.ValidarNombre())
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(inputNombre.text))
        {
            return;
        }

        PlayerPrefs.SetString(
            "NombreJugador",
            inputNombre.text
        );

        textoNombreActual.text =
            "Nombre Actual: " +
            inputNombre.text;

        panelNombre.SetActive(false);
        mainMenu.SetActive(true);
    }

    //Botones Pantalla Ranking

    public void VolverMenuRanking()
    {
        mainMenu.SetActive(true);
        rankingmenu.SetActive(false);
    }

    //Botones Pantalla Opciones

    public void VolverMenuOpciones()
    {
        mainMenu.SetActive(true);
        opcionesMenu.SetActive(false);
    }

    public void CambiarVolumen(float volumen)
    {
        float decibelios = Mathf.Log10(volumen) * 20;
        masterMixer.SetFloat("MasterVolume", decibelios);

        //Guardar Cambio
        PlayerPrefs.SetFloat("VolumenDelJuego", volumen);
        PlayerPrefs.Save();
        Debug.Log("El volumen actual en dB es: " + decibelios);
    }

    public void CambiarPantallaCompleta(bool activado)
    {
        Screen.fullScreen = activado;

        PlayerPrefs.SetInt("PantallaGuardada", activado ? 1 : 0);
        PlayerPrefs.Save();

        Debug.Log("Guardado en memoria. ¿Pantalla completa?: " + activado);
    }

    //Botones Pantalla Niveles

    public static Dificultad DificultadSeleccionada
    {
        get
        {
            int valor = PlayerPrefs.GetInt(ClaveDificultad, (int)Dificultad.Normal);
            if (valor < (int)Dificultad.Facil || valor > (int)Dificultad.AnomaliaZero ||
                (valor == (int)Dificultad.AnomaliaZero && !ZeroDesbloqueado))
                return Dificultad.Normal;
            return (Dificultad)valor;
        }
    }

    public void SeleccionarFacil() => SeleccionarDificultad(Dificultad.Facil);
    public void SeleccionarNormal() => SeleccionarDificultad(Dificultad.Normal);
    public void SeleccionarDificil() => SeleccionarDificultad(Dificultad.Dificil);
    public void SeleccionarAnomaliaZero() => SeleccionarDificultad(Dificultad.AnomaliaZero);

    private void SeleccionarDificultad(Dificultad dificultad)
    {
        if (dificultad == Dificultad.AnomaliaZero && !ZeroDesbloqueado) return;

        if (PlayerPrefs.GetInt(ClaveDificultad, 0) != (int)dificultad)
        {
            PlayerPrefs.SetInt(ClaveDificultad, (int)dificultad);
            PlayerPrefs.Save();
        }

        for (int i = 0; i < botonesDificultad.Length; i++)
        {
            ColorBlock colores = coloresDificultad[i];
            if (i + 1 == (int)dificultad)
                colores.normalColor = colores.highlightedColor = colores.pressedColor = colores.selectedColor;
            else
                colores.selectedColor = colores.normalColor;
            botonesDificultad[i].colors = colores;
        }

        // El grupo puede estar inactivo al regresar desde una partida.
        nivelesNormales.GetComponentsInChildren(true, progresoNiveles);
        foreach (var fila in progresoNiveles)
            fila.Actualizar(dificultad);
    }

    private void ActualizarDificultades()
    {
        bool mostrar = destinoActual == Destino.Normales;
        filaAnomaliaZero.SetActive(mostrar && ZeroDesbloqueado);
        if (mostrar) SeleccionarDificultad(DificultadSeleccionada);
        dificultades.SetActive(mostrar);
    }

    private void MostrarGrupo(Destino destino)
    {
        CerrarProximamente();
        if (destino != Destino.Principal &&
            (tipoNiveles == null || nivelesNormales == null || nivelesEspeciales == null))
        {
            Debug.LogError("MainMenu: asigna los tres paneles de niveles en el Inspector.", this);
            destino = Destino.Principal;
        }

        destinoActual = destino;
        ActualizarDificultades();
        bool principal = destino == Destino.Principal;
        if (tipoNiveles != null) tipoNiveles.SetActive(destino == Destino.Tipos);
        if (nivelesNormales != null) nivelesNormales.SetActive(destino == Destino.Normales);
        if (nivelesEspeciales != null) nivelesEspeciales.SetActive(destino == Destino.Especiales);
        mainMenu.SetActive(principal);
        Menuniveles.SetActive(!principal);
    }

    public void AbrirTiposNiveles() => MostrarGrupo(Destino.Tipos);
    public void AbrirNivelesNormales() => MostrarGrupo(Destino.Normales);
    public void AbrirNivelesEspeciales() => MostrarGrupo(Destino.Especiales);

    public void MostrarProximamente()
    {
        if (avisoProximamente != null)
            avisoProximamente.SetActive(true);
        else
            Debug.LogWarning("MainMenu: falta asignar el aviso Proximamente.", this);
    }

    public void CerrarProximamente()
    {
        if (avisoProximamente != null)
            avisoProximamente.SetActive(false);
    }

    public void VolverMenuNiveles()
    {
        if (EstaActivo(avisoProximamente))
            CerrarProximamente();
        else if (destinoActual == Destino.Normales || destinoActual == Destino.Especiales)
            AbrirTiposNiveles();
        else
            MostrarGrupo(Destino.Principal);
    }

    public void OpenNivelOne()
    {
        PlayerPrefs.SetInt("ContinuarPartida", 1);
        SceneManager.LoadScene("Nivel1");
    }

    public void OpenNivelTwo()
    {
        PlayerPrefs.SetInt("ContinuarPartida", 1);
        SceneManager.LoadScene("Nivel2");
    }

    public void OpenNivelThree()
    {
        PlayerPrefs.SetInt("ContinuarPartida", 1);
        SceneManager.LoadScene("Nivel3");
    }

    public void AbrirNivelPersonalizado()
    {
        bool partidaGuardada =
            PlayerPrefs.GetInt("PartidaGuardada" + 4, 0) == 1;

        if (partidaGuardada)
        {
            SceneManager.LoadScene("NivelPersonalizado");
        }
        else
        {
            SceneManager.LoadScene("CreacionNivelPersonalizado");
        }
    }

    //Botones Ranking Online

    public void BotónRankingOnline()
    {
        SceneManager.LoadScene("RankingMundial");
    }


    //Botones Menu Instrucciones

    public void BotonAbrirInstrucciones()
    {
        mainMenu.SetActive(false);
        MenuInstrucciones.SetActive(true);
    }

    public void BotonVolverMenuInstrucciones()
    {
        mainMenu.SetActive(true);
        MenuInstrucciones.SetActive(false);
    }

    //Botones Perso Player

    public void BotónPersoPlayer()
    {
        SceneManager.LoadScene("CustomPlayer");
    }

}
