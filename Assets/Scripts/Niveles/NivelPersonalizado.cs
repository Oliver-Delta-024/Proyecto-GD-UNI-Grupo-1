using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

public class NivelPersonalizado : MonoBehaviour
{
    //Tema de Menu de Nivel
    public GameObject Menupanel;
    public GameObject MenuEditar;
    public GameObject BotonMenu;
    public GameObject BotonEditar;

    //==========================================
    // RESUMEN DE CONFIGURACI�N - MEN�
    //==========================================

    [Header("Resumen Configuraci�n - Men�")]

    public TextMeshProUGUI textoResumenDiscosMenu;
    public TextMeshProUGUI textoResumenMusicaMenu;
    public TextMeshProUGUI textoResumenEventosMenu;
    public TextMeshProUGUI textoResumenGeneradoresMenu;


    //==========================================
    // RESUMEN DE CONFIGURACI�N - GAME OVER
    //==========================================

    [Header("Resumen Configuraci�n - Game Over")]

    public TextMeshProUGUI textoResumenDiscosGameOver;
    public TextMeshProUGUI textoResumenMusicaGameOver;
    public TextMeshProUGUI textoResumenEventosGameOver;
    public TextMeshProUGUI textoResumenGeneradoresGameOver;

    // Tema de Tiempo
    public TextMeshProUGUI tiempoTexto;
    private float tiempo = 0f;

    //Variables de Opciones
    public Slider soundSlider;
    public AudioMixer masterMixer;
    public Toggle pantallaCompletaToggle;

    [Header("Player")]
    public Player player;

    //M�sica
    public AudioSource audioSource;

    [Header("M�sica")]
    public AudioClip musicaMenuPrincipal;
    public AudioClip musicaNivel1;
    public AudioClip musicaNivel2;
    public AudioClip musicaNivel3;


    //Eventos
    private bool ovActivado;
    private bool blActivado;
    public SistemaEventosBase sistemaEventos;
    public SpriteRenderer panelOverdrive;
    public float multiplicadorOverdrive = 2f;

    private int ConfigEventos;
    // Tiempo del pr�ximo evento
    private float SiguienteEvento = 45f;

    //Generador
    public GeneradorControlNivelPersonalizado generadorDiscos;

    //Variables para Guardar Partida;
    private int nivelActual = 4;
    private string nivelPers = "Personalizado";
    public GameObject panelContinuar;
    private bool juegoPausado = false;

    [Header("Game Over")]
    public GameObject panelGameOver;

    public TextMeshProUGUI textoTiempoFinal;
    public TextMeshProUGUI textoNivelFinal;

    IEnumerator IniciarNivel()
    {
        yield return null;

        player.ConfigurarGuardado(nivelActual);
        player.InicializarJugador();
        EstablecerConfiguracionEventos();
        if (secuenciaMensajes != null)
            secuenciaMensajes.IniciarIntroduccion();
        generadorDiscos.IniciarGeneracion();
    }

    IEnumerator RestaurarEvento()
    {
        yield return null;

        sistemaEventos.RestaurarEstadoEvento();

        if (sistemaEventos.OverdriveActivo())
        {
            generadorDiscos.MostrarOverdriveVisual();
        }

        //EstablecerConfiguracionEventos();
    }

    private bool finalizacionIniciada = false;

    [SerializeField] private SecuenciaMensaje secuenciaMensajes;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (secuenciaMensajes != null)
            secuenciaMensajes.ConfigurarPrefijoRutaZero("NivelPersonalizado_");

        //------------------------------------------
        // COMPROBAR PARTIDA GUARDADA
        //------------------------------------------

        bool continuar =
            PlayerPrefs.GetInt("ContinuarPartida", 0) == 1 &&
            PlayerPrefs.GetInt("PartidaGuardada" + nivelActual, 0) == 1;

        if (RankingOnline.Instancia != null)
        {
            RankingOnline.Instancia.PrepararRunIdV2(continuar, "Personalizado");
        }

        //------------------------------------------
        // PARTIDA GUARDADA
        //------------------------------------------

        if (continuar)
        {
            // Recuperar tiempo
            tiempo = PlayerPrefs.GetFloat("TiempoGuardado" + nivelActual);

            // RESTAURAR GENERADORES

            generadorDiscos.RestaurarDiscos();

            // RESTAURAR PLAYER

            player.ConfigurarGuardado(nivelActual);
            player.RestaurarJugador();
            player.PausarJugador();

            // RESTAURAR EVENTO

            StartCoroutine(RestaurarEvento());

            // MOSTRAR PANEL CONTINUAR

            panelContinuar.SetActive(true);

            // CALCULAR SIGUIENTE EVENTO

            SiguienteEvento = Mathf.Floor(tiempo / 45f) * 45f + 45f;

            // PAUSAR PARTIDA

            juegoPausado = true;
            BotonMenu.SetActive(false);
            BotonEditar.SetActive(false);

        }


        //------------------------------------------
        // PARTIDA NUEVA
        //------------------------------------------

        else
        {
            panelContinuar.SetActive(false);

            StartCoroutine(IniciarNivel());
        }

        Time.timeScale = 1f;

        //Buscamos si hay volumen guardado
        float volumenGuardado = PlayerPrefs.GetFloat("VolumenDelJuego", 1f);

        //Movemos el slider al volumen guardado
        if (soundSlider != null)
        {
            soundSlider.value = volumenGuardado;
        }

        int musicaGuardada = PlayerPrefs.GetInt("MusicaElegida", 1);
        PonerMusica(musicaGuardada);
        if (continuar)
            DetenerMusica();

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

        //==========================================
        // EVENTO DE MUERTE DEL PLAYER
        //==========================================

        player.OnPlayerMuerto += GameOver;
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (secuenciaMensajes != null && secuenciaMensajes.IntroduccionActiva)
                return;

            if (panelContinuar != null && panelContinuar.activeInHierarchy)
                return;

            if (panelGameOver != null && panelGameOver.activeInHierarchy)
                VolverMenuGameOver();
            else if (MenuEditar != null && MenuEditar.activeInHierarchy)
                VolverAlNivelDesdeEditar();
            else if (Menupanel != null && Menupanel.activeInHierarchy)
                VolverAlNivel();
            else
                OpenMenuPanel();

            return;
        }

        if (!juegoPausado)
        {
            tiempo += Time.deltaTime;
        }

        int minutos = Mathf.FloorToInt(tiempo / 60);
        int segundos = Mathf.FloorToInt(tiempo % 60);
        tiempoTexto.text = string.Format("{0:00}:{1:00}", minutos, segundos);

        if (tiempo >= SiguienteEvento)
        {
            GenerarEvento();

            SiguienteEvento += 45f;
        }

        //==========================================
        // PRUEBA DE HABILIDADES
        //==========================================

        if (Input.GetKeyDown(ControlesHabilidades.TeclaTeletransporte))
        {
            player.ActivarTeleport();
        }

        if (Input.GetKeyDown(ControlesHabilidades.TeclaFreeze))
        {
            player.ActivarRalentizacion();
        }

        if (Input.GetKeyDown(ControlesHabilidades.TeclaMuro))
        {
            player.ActivarMuro();
        }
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

    private void DetenerMusica()
    {
        if (audioSource != null)
            audioSource.Stop();
    }

    private void PausarMusica()
    {
        if (audioSource != null && audioSource.isPlaying)
            audioSource.Pause();
    }

    private void ReanudarMusica()
    {
        if (audioSource != null && !audioSource.isPlaying)
            audioSource.UnPause();
    }

    private void ReproducirMusica()
    {
        if (audioSource != null && !audioSource.isPlaying)
            audioSource.Play();
    }

    public void PonerMusica(int indiceMusica)
    {
        // Elige la canci�n seg�n el valor que le mand� el nivel personalizado
        switch (indiceMusica)
        {
            case 0:
                audioSource.clip = musicaMenuPrincipal;
                break;
            case 1:
                audioSource.clip = musicaNivel1;
                break;
            case 2:
                audioSource.clip = musicaNivel2;
                break;
            case 3:
                audioSource.clip = musicaNivel3;
                break;
        }

        // La reproduce
        audioSource.Play();
    }

    public void CambiarPantallaCompleta(bool activado)
    {
        Screen.fullScreen = activado;

        PlayerPrefs.SetInt("PantallaGuardada", activado ? 1 : 0);
        PlayerPrefs.Save();

        Debug.Log("Guardado en memoria. �Pantalla completa?: " + activado);
    }

    public void EstablecerConfiguracionEventos()
    {
        ovActivado = PlayerPrefs.GetInt("EvOverdrive", 0) == 1;
        blActivado = PlayerPrefs.GetInt("EvBlackout", 0) == 1;

        // 1. Ambos eventos
        if (ovActivado && blActivado)
        {
            ConfigEventos = 3;
            Debug.Log("Configuraci�n: Ambos eventos activados");
        }
        // 2. Solo Overdrive
        else if (ovActivado && !blActivado)
        {
            ConfigEventos = 1;
            Debug.Log("Configuraci�n: Solo Overdrive");
        }
        // 3. Solo Blackout
        else if (!ovActivado && blActivado)
        {
            ConfigEventos = 2;
            Debug.Log("Configuraci�n: Solo Blackout");
        }
        // 4. Ning�n evento
        else
        {
            ConfigEventos = 0;
            Debug.Log("Configuraci�n: Ning�n evento");
        }
    }

    public void GenerarEvento()
    {
        // Ning�n evento
        if (ConfigEventos == 0)
        {
            Debug.Log("No hay eventos configurados.");
            return;
        }

        // Solo Overdrive
        if (ConfigEventos == 1)
        {
            Debug.Log("Generando Overdrive.");
            sistemaEventos.EjecutarOverdrive();
            return;
        }

        // Solo Blackout
        if (ConfigEventos == 2)
        {
            Debug.Log("Generando Blackout.");
            sistemaEventos.EjecutarBlackout();
            return;
        }

        // Ambos eventos
        if (ConfigEventos == 3)
        {
            int evento = UnityEngine.Random.Range(0, 2);

            if (evento == 0)
            {
                Debug.Log("Generando Overdrive.");
                sistemaEventos.EjecutarOverdrive();
            }
            else
            {
                Debug.Log("Generando Blackout.");
                sistemaEventos.EjecutarBlackout();
            }
        }
    }

    public void MenuEditarNivel()
    {
        generadorDiscos.ActualizarListaDiscos();


        BotonMenu.SetActive(false);
        BotonEditar.SetActive(false);
        Time.timeScale = 0f;
        PausarMusica();
        // Actualizar resumen
        MostrarResumenConfiguracion();

        // Abrir men� de edici�n
        MenuEditar.SetActive(true);
    }

    public void VolverAlNivelDesdeEditar()
    {
        // Cerrar men� de edici�n
        MenuEditar.SetActive(false);

        // Reabrir bot�n de men�
        BotonMenu.SetActive(true);

        // Reabrir bot�n editar
        BotonEditar.SetActive(true);

        // Continuar juego
        Time.timeScale = 1f;
        ReanudarMusica();
    }

    //Boton para abrir el panel
    public void OpenMenuPanel()
    {
        generadorDiscos.ActualizarListaDiscos();

        BotonMenu.SetActive(false);
        BotonEditar.SetActive(false);
        Time.timeScale = 0f;
        PausarMusica();
        Menupanel.SetActive(true);
    }

    public void EditarNivel()
    {
        // Guardar estado actual
        PlayerPrefs.SetInt("PartidaGuardada" + nivelActual, 1);
        PlayerPrefs.SetFloat("TiempoGuardado" + nivelActual, tiempo);

        generadorDiscos.GuardarDiscos();
        player.GuardarJugador();
        sistemaEventos.GuardarEstadoEvento();

        if (secuenciaMensajes != null)
            secuenciaMensajes.GuardarRutaZero();

        // Avisar que vamos a editar
        PlayerPrefs.SetInt("ModoEditarNivelPersonalizado", 1);
        PlayerPrefs.Save();

        // Volver a la escena de configuraci�n
        SceneManager.LoadScene("CreacionNivelPersonalizado");
    }

    //Botones de Panel Menu
    public void VolverAlNivel()
    {
        Menupanel.SetActive(false);
        Time.timeScale = 1f;
        BotonMenu.SetActive(true);
        BotonEditar.SetActive(true);
        ReanudarMusica();
    }

    public void TerminarPartida()
    {
        if (finalizacionIniciada) return;

        Menupanel.SetActive(false);
        MenuEditar.SetActive(false);
        GameOver();
    }

    // GUARDAR PARTIDA

    public void GuardarPartida()
    {
        // INDICAR PARTIDA GUARDADA

        PlayerPrefs.SetInt("PartidaGuardada" + nivelActual, 1);

        PlayerPrefs.SetFloat("TiempoGuardado" + nivelActual, tiempo);

        // GUARDAR GENERADORES

        generadorDiscos.GuardarDiscos();

        // GUARDAR PLAYER

        player.GuardarJugador();

        // GUARDAR EVENTO

        sistemaEventos.GuardarEstadoEvento();

        if (secuenciaMensajes != null)
            secuenciaMensajes.GuardarRutaZero();

        // ABRIR MENU DE NIVELES

        MainMenu.PrepararRegreso(MainMenu.Destino.Especiales);
        PlayerPrefs.Save();

        // IR AL MENU
        SceneManager.LoadScene(
            "MainMenu");
    }

    // NO CONTINUAR PARTIDA

    public void NoContinuar()
    {
        // ELIMINAR PARTIDA GUARDADA

        PlayerPrefs.DeleteKey(
            "PartidaGuardada" + nivelActual);

        PlayerPrefs.DeleteKey(
            "TiempoGuardado" + nivelActual);
        if (RankingOnline.Instancia != null)
        {
            RankingOnline.Instancia.PrepararRunIdV2(false, "Personalizado");
        }

        generadorDiscos.LimpiarDatosGuardado();

        // LIMPIAR DISCOS ACTUALES

        generadorDiscos.LimpiarDiscos();

        // REINICIAR EVENTO

        sistemaEventos.ReiniciarEvento();

        // REINICIAR TIEMPO

        tiempo = 0f;

        SiguienteEvento = 45f;

        // REINICIAR PLAYER

        player.InicializarJugador();

        player.RestaurarPosicionInicial();

        player.ReanudarJugador();

        // NUEVA PARTIDA

        juegoPausado = false;

        panelContinuar.SetActive(false);

        generadorDiscos.IniciarGeneracion();

        BotonMenu.SetActive(true);

        PlayerPrefs.Save();

        // Ir a creaci�n de nivel personalizado
        SceneManager.LoadScene("CreacionNivelPersonalizado");
    }


    // SEGUIR PARTIDA

    public void SeguirPartida()
    {
        // OVERDRIVE VISUAL

        if (sistemaEventos.OverdriveActivo())
        {
            generadorDiscos.OcultarOverdriveVisual();
        }

        // REANUDAR GENERADORES

        EstablecerConfiguracionEventos();

        generadorDiscos.IniciarGeneracion();

        generadorDiscos.ReanudarDiscos();

        // CONTINUAR EVENTO

        sistemaEventos.ContinuarEvento();

        // REANUDAR PLAYER

        player.ReanudarJugador();

        // QUITAR PANEL

        panelContinuar.SetActive(false);

        juegoPausado = false;

        BotonMenu.SetActive(true);
        BotonEditar.SetActive(true);
        ReproducirMusica();
    }

    // VOLVER Y GUARDAR / MENU

    public void VolveryGuardar()
    {
        MainMenu.PrepararRegreso(MainMenu.Destino.Especiales);

        //PlayerPrefs.Save();

        SceneManager.LoadScene(
            "MainMenu");
    }


    //==========================================
    // GAME OVER
    //==========================================

    public async void GameOver()
    {
        if (finalizacionIniciada) return;
        finalizacionIniciada = true;

        juegoPausado = true;
        generadorDiscos.DetenerGeneracion();
        sistemaEventos.ReiniciarEvento();
        player.PausarJugador();
        Time.timeScale = 0f;
        DetenerMusica();

        string nombreJugador = PlayerPrefs.GetString("NombreJugador");
        int tiempoFinal = Mathf.FloorToInt(tiempo);
        PlayerPrefs.SetString("UltimoNombre", nombreJugador);
        PlayerPrefs.SetFloat("UltimoTiempo", tiempo);
        PlayerPrefs.SetInt("UltimoNivel", nivelActual);
        PlayerPrefs.SetString("UltimoTipoNivel", "Personalizado");
        PlayerPrefs.DeleteKey("PartidaGuardada" + nivelActual);
        PlayerPrefs.DeleteKey("TiempoGuardado" + nivelActual);
        generadorDiscos.LimpiarDatosGuardado();
        PlayerPrefs.Save();
        panelGameOver.SetActive(true);
        Menupanel.SetActive(false);
        BotonMenu.SetActive(false);
        BotonEditar.SetActive(false);
        textoTiempoFinal.text = tiempoTexto.text;
        textoNivelFinal.text = "Personalizado";
        MostrarResumenConfiguracion();

        if (secuenciaMensajes != null)
            secuenciaMensajes.MostrarMensajeFinal(tiempo);

        if (!RankingV3Cliente.RegistroHabilitado)
        {
            Debug.Log("Ranking V3 en modo lectura. Resultado local conservado, sin envío.");
            return;
        }

        if (RankingOnline.Instancia == null)
        {
            Debug.LogWarning("Game Over -> RankingOnline no encontrado. Solo se guardo el resultado local.");
            return;
        }

        Stopwatch cronometro = Stopwatch.StartNew();
        var resultadoRegistro = await RankingOnline.Instancia.RegistrarPartida(
            nombreJugador,
            tiempoFinal,
            nivelPers);
        cronometro.Stop();

        if (resultadoRegistro == RankingV3Cliente.ResultadoRegistro.SoloLocal)
            Debug.Log("Personalizado editado o anterior a V3. Solo ranking local.");
        else if (resultadoRegistro == RankingV3Cliente.ResultadoRegistro.Procesado)
            Debug.Log("Game Over -> Registro V3 terminado en " + cronometro.ElapsedMilliseconds + " ms.");
        else
            Debug.LogWarning("Game Over -> No se pudo registrar la partida. El resultado local se conserva.");
    }


    // REINTENTAR NIVEL

    public void ReintentarNivel()
    {
        if (!finalizacionIniciada) return;

        // ELIMINAR PARTIDA GUARDADA
        //--------------------------------------

        PlayerPrefs.DeleteKey(
            "PartidaGuardada" + nivelActual);

        PlayerPrefs.DeleteKey(
            "TiempoGuardado" + nivelActual);

        generadorDiscos.LimpiarDatosGuardado();

        PlayerPrefs.Save();


        //--------------------------------------
        // REANUDAR TIEMPO
        //--------------------------------------

        Time.timeScale = 1f;


        //--------------------------------------
        // REINICIAR ESCENA
        //--------------------------------------

        SceneManager.LoadScene("CreacionNivelPersonalizado");
    }


    // VOLVER AL MENU DESDE GAME OVER

    public void VolverMenuGameOver()
    {
        if (!finalizacionIniciada) return;

        // ELIMINAR PARTIDA GUARDADA
        //--------------------------------------

        PlayerPrefs.DeleteKey(
            "PartidaGuardada" + nivelActual);

        PlayerPrefs.DeleteKey(
            "TiempoGuardado" + nivelActual);

        generadorDiscos.LimpiarDatosGuardado();


        //--------------------------------------
        // ABRIR MENU DE NIVELES
        //--------------------------------------

        MainMenu.PrepararRegreso(MainMenu.Destino.Especiales);


        PlayerPrefs.Save();


        //--------------------------------------
        // REANUDAR
        //--------------------------------------

        Time.timeScale = 1f;


        //--------------------------------------
        // IR AL MENU
        //--------------------------------------

        SceneManager.LoadScene(
            "MainMenu");
    }

    public float ObtenerTiempo()
    {
        return tiempo;
    }

    //==========================================
    // RESUMEN DE CONFIGURACI�N
    //==========================================

    public void MostrarResumenConfiguracion()
    {
        //========================================
        // DISCOS
        //========================================

        string discos = "";

        if (PlayerPrefs.GetInt("Disco1", 0) == 1)
            discos += "Normal, ";

        if (PlayerPrefs.GetInt("Disco2", 0) == 1)
            discos += "R\u00E1pido, ";

        if (PlayerPrefs.GetInt("Disco3", 0) == 1)
            discos += "Pesado, ";

        if (PlayerPrefs.GetInt("Disco4", 0) == 1)
            discos += "Venenoso, ";

        if (PlayerPrefs.GetInt("Disco5", 0) == 1)
            discos += "Explosivo, ";

        // Quitar �ltima coma
        if (discos.EndsWith(", "))
            discos = discos.Substring(0, discos.Length - 2);


        //========================================
        // M�SICA
        //========================================

        string musica = "";

        int musicaElegida =
            PlayerPrefs.GetInt("MusicaElegida", 0);

        switch (musicaElegida)
        {
            case 0:
                musica = "Men\u00FA Principal";
                break;

            case 1:
                musica = "Nivel 1";
                break;

            case 2:
                musica = "Nivel 2";
                break;

            case 3:
                musica = "Nivel 3";
                break;

            default:
                musica = "Desconocida";
                break;
        }


        //========================================
        // EVENTOS
        //========================================

        string eventos = "";

        bool overdrive =
            PlayerPrefs.GetInt("EvOverdrive", 0) == 1;

        bool blackout =
            PlayerPrefs.GetInt("EvBlackout", 0) == 1;


        if (overdrive && blackout)
        {
            eventos = "Overdrive y Blackout";
        }
        else if (overdrive)
        {
            eventos = "Overdrive";
        }
        else if (blackout)
        {
            eventos = "Blackout";
        }
        else
        {
            eventos = "Ninguno";
        }


        //========================================
        // GENERADORES
        //========================================

        string generadores = "";

        if (PlayerPrefs.GetInt("GenCentro", 0) == 1)
            generadores += "Centro, ";

        if (PlayerPrefs.GetInt("GenIzqArr", 0) == 1)
            generadores += "Izquierda Arriba, ";

        if (PlayerPrefs.GetInt("GenIzqAba", 0) == 1)
            generadores += "Izquierda Abajo, ";

        if (PlayerPrefs.GetInt("GenDerArr", 0) == 1)
            generadores += "Derecha Arriba, ";

        if (PlayerPrefs.GetInt("GenDerAba", 0) == 1)
            generadores += "Derecha Abajo, ";

        // Quitar �ltima coma
        if (generadores.EndsWith(", "))
            generadores =
                generadores.Substring(
                    0,
                    generadores.Length - 2
                );


        //========================================
        // ACTUALIZAR RESUMEN DEL MEN�
        //========================================

        if (textoResumenDiscosMenu != null)
        {
            textoResumenDiscosMenu.text =
                "Discos: " + discos;
        }

        if (textoResumenMusicaMenu != null)
        {
            textoResumenMusicaMenu.text =
                "M\u00FAsica: " + musica;
        }

        if (textoResumenEventosMenu != null)
        {
            textoResumenEventosMenu.text =
                "Eventos: " + eventos;
        }

        if (textoResumenGeneradoresMenu != null)
        {
            textoResumenGeneradoresMenu.text =
                "Generadores: " + generadores;
        }


        //========================================
        // ACTUALIZAR RESUMEN DEL GAME OVER
        //========================================

        if (textoResumenDiscosGameOver != null)
        {
            textoResumenDiscosGameOver.text =
                "Discos: " + discos;
        }

        if (textoResumenMusicaGameOver != null)
        {
            textoResumenMusicaGameOver.text =
                "M\u00FAsica: " + musica;
        }

        if (textoResumenEventosGameOver != null)
        {
            textoResumenEventosGameOver.text =
                "Eventos: " + eventos;
        }

        if (textoResumenGeneradoresGameOver != null)
        {
            textoResumenGeneradoresGameOver.text =
                "Generadores: " + generadores;
        }
    }
}
