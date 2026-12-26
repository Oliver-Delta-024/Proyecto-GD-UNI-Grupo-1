using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using TMPro;
using Unity.VisualScripting;
using System.Collections;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

public abstract class NivelBase : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public GameObject Menupanel;
    public GameObject BotonMenu;
    private AudioSource audioMusica;

    // Tema de Tiempo
    public TextMeshProUGUI tiempoTexto;
    private float tiempo = 0f;
    [SerializeField] private IndicadorEstrellas estrellasTemporizador;
    private int estrellasPartida = -1;

    private void ActualizarEstrellas()
    {
        if (estrellasTemporizador == null) return;
        int cantidad = SistemaEstrellas.Calcular(tiempo);
        if (cantidad == estrellasPartida) return;
        estrellasPartida = cantidad;
        estrellasTemporizador.Mostrar(cantidad, DificultadActual);
        SistemaEstrellas.Registrar(NivelActual, DificultadActual, cantidad);
    }

    //Tema de Eventos
    public SpriteRenderer panelOverdrive;
    private float SiguienteEvento = 45f;
    [Header("Overdrive")]
    public float multiplicadorOverdrive = 2f;

    //Variables de Opciones
    public Slider soundSlider;
    public AudioMixer masterMixer;
    public Toggle pantallaCompletaToggle;

    //Variables para Guardar Partida;
    protected abstract int NivelActual { get; }
    protected abstract string NombreNivel { get; }
    protected abstract string PrefijoGuardadoDiscos { get; }
    internal string PrefijoDiscos => PrefijoGuardadoDiscos;
    public Dificultad DificultadActual { get; private set; } = Dificultad.Normal;
    private string ClaveDificultad => PrefijoGuardadoDiscos + "Dificultad";
    private static (int nivel, Dificultad dificultad)? reintento;

    private Dificultad ResolverDificultad(bool continuar)
    {
        var pendiente = reintento;
        reintento = null;
        if (continuar)
        {
            // Las partidas de la version 1.2 no guardaban la dificultad.
            int valor = PlayerPrefs.GetInt(ClaveDificultad, (int)Dificultad.Normal);
            return System.Enum.IsDefined(typeof(Dificultad), valor) ? (Dificultad)valor : Dificultad.Normal;
        }
        return pendiente.HasValue && pendiente.Value.nivel == NivelActual
            ? pendiente.Value.dificultad : MainMenu.DificultadSeleccionada;
    }

    public GameObject panelContinuar;
    bool juegoPausado = false;
    [SerializeField] private GeneradorBase generadorDiscos;
    private IGeneradorNivel Generacion => (IGeneradorNivel)generadorDiscos;
    public SistemaEventosBase sistemaEventos;
    IEnumerator RestaurarEvento()
    {
        yield return null;

        sistemaEventos.RestaurarEstadoEvento();

        if (sistemaEventos.OverdriveActivo())
        {
            Generacion.MostrarOverdriveVisual();
        }
    }

    [Header("Player")]
    public Player player;

    [Header("Game Over")]
    public GameObject panelGameOver;

    public TextMeshProUGUI textoTiempoFinal;
    public TextMeshProUGUI textoNivelFinal;

    private bool finalizacionIniciada = false;

    [SerializeField] private SecuenciaMensaje secuenciaMensajes;

    //Metodo para Contar el Tiempo
    protected virtual void Start() 
    {
        GameObject musicManager = GameObject.Find("MusicManager");
        if (musicManager != null)
            audioMusica = musicManager.GetComponent<AudioSource>();

        if (secuenciaMensajes != null)
            secuenciaMensajes.ConfigurarPrefijoRutaZero(PrefijoGuardadoDiscos);

        bool continuar =
        PlayerPrefs.GetInt("ContinuarPartida", 0) == 1 &&
        PlayerPrefs.GetInt("PartidaGuardada" + NivelActual, 0) == 1;

        DificultadActual = ResolverDificultad(continuar);

        if (RankingOnline.Instancia != null)
        {
            RankingOnline.Instancia.PrepararRunIdV2(continuar, NombreNivel);
        }

        if (continuar)
        {
            // Recuperar el tiempo inmediatamente
            tiempo = PlayerPrefs.GetFloat("TiempoGuardado" + NivelActual);

            Generacion.RestaurarDiscos();
            player.ConfigurarGuardado(NivelActual);
            player.RestaurarJugador();
            player.PausarJugador();
            StartCoroutine(RestaurarEvento());

            // Mostrar panel
            // Previsualizar el guardado sin otorgar progreso hasta que se continue.
            if (estrellasTemporizador != null)
                estrellasTemporizador.Mostrar(SistemaEstrellas.Calcular(tiempo), DificultadActual);
            panelContinuar.SetActive(true);
            DetenerMusica();

            // Calcular el siguiente evento
            SiguienteEvento = Mathf.Floor(tiempo / 45f) * 45f + 45f;

            // Congelar el juego
            juegoPausado = true;
            BotonMenu.SetActive(false);
        }
        else
        {
            panelContinuar.SetActive(false);
            player.ConfigurarGuardado(NivelActual);
            player.InicializarJugador();
            ActualizarEstrellas();
            if (secuenciaMensajes != null)
                secuenciaMensajes.IniciarIntroduccion();
            // Partida nueva: comenzar a generar discos
            Generacion.IniciarGeneracion();
        }

        Time.timeScale = 1f;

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

        //==========================================
        // EVENTO DE MUERTE DEL PLAYER
        //==========================================

        player.OnPlayerMuerto += GameOver;
    }
    
    protected virtual void Update() 
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (secuenciaMensajes != null && secuenciaMensajes.IntroduccionActiva)
                return;

            if (panelContinuar != null && panelContinuar.activeInHierarchy)
                return;

            if (panelGameOver != null && panelGameOver.activeInHierarchy)
                VolverMenuGameOver();
            else if (Menupanel != null && Menupanel.activeInHierarchy)
                VolverAlNivel();
            else
                OpenMenuPanel();

            return;
        }

        if (!juegoPausado)
        {
            tiempo += Time.deltaTime;
            ActualizarEstrellas();
        }

        int minutos = Mathf.FloorToInt(tiempo / 60);
        int segundos = Mathf.FloorToInt(tiempo % 60);
        tiempoTexto.text = string.Format("{0:00}:{1:00}", minutos, segundos);

        if (tiempo >= SiguienteEvento)
        {
            int evento = Random.Range(0, 2);
            Debug.Log("Evento elegido = " + evento);

            if (evento == 0)
            {
                Debug.Log("Voy a ejecutar Overdrive");
                sistemaEventos.EjecutarOverdrive();
            }
            else
            {
                Debug.Log("Voy a ejecutar Blackout");
                sistemaEventos.EjecutarBlackout();
            }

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

    public void CambiarPantallaCompleta(bool activado)
    {
        Screen.fullScreen = activado;

        PlayerPrefs.SetInt("PantallaGuardada", activado ? 1 : 0);
        PlayerPrefs.Save();

        Debug.Log("Guardado en memoria. �Pantalla completa?: " + activado);
    }


    private void DetenerMusica()
    {
        if (audioMusica != null)
            audioMusica.Stop();
    }

    private void PausarMusica()
    {
        if (audioMusica != null && audioMusica.isPlaying)
            audioMusica.Pause();
    }

    private void ReanudarMusica()
    {
        if (audioMusica != null && !audioMusica.isPlaying)
            audioMusica.UnPause();
    }

    private void ReproducirMusica()
    {
        if (audioMusica != null && !audioMusica.isPlaying)
            audioMusica.Play();
    }

    //Boton para abrir el panel
    public void OpenMenuPanel()
    {
        Generacion.ActualizarListaDiscos();

        BotonMenu.SetActive(false);
        Time.timeScale = 0f;
        PausarMusica();
        Menupanel.SetActive(true);
    }

    //Botones de Panel Menu
    public void VolverAlNivel()
    {
        Menupanel.SetActive(false);
        Time.timeScale = 1f;
        BotonMenu.SetActive(true);
        ReanudarMusica();
    }

    public void TerminarPartida()
    {
        if (finalizacionIniciada) return;

        Menupanel.SetActive(false);
        GameOver();
    }

    public void GuardarPartida()
    {
        // Indicar que existe una partida guardada
        PlayerPrefs.SetInt("PartidaGuardada" + NivelActual, 1);

        PlayerPrefs.SetInt(ClaveDificultad, (int)DificultadActual);
        PlayerPrefs.SetFloat("TiempoGuardado" + NivelActual, tiempo);

        Generacion.GuardarDiscos();
        player.GuardarJugador();
        sistemaEventos.GuardarEstadoEvento();

        if (secuenciaMensajes != null)
            secuenciaMensajes.GuardarRutaZero();

        // Regresar al men� de niveles
        MainMenu.PrepararRegreso(MainMenu.Destino.Normales);

        SceneManager.LoadScene("MainMenu");
    }

    //Botones para Guardar Partida

    public void NoContinuar()
    {
        DificultadActual = MainMenu.DificultadSeleccionada;
        PlayerPrefs.DeleteKey(
        "PartidaGuardada" + NivelActual);

        PlayerPrefs.DeleteKey(
            "TiempoGuardado" + NivelActual);
        if (RankingOnline.Instancia != null)
        {
            RankingOnline.Instancia.PrepararRunIdV2(false, NombreNivel);
        }
        PlayerPrefs.DeleteKey(ClaveDificultad);
        PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "CantidadDiscos");
        for (int i = 0; i < 200; i++)
        {
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "Tipo_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "PosX_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "PosY_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "DirX_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "DirY_" + i);
        }
        Generacion.LimpiarDiscos();

        juegoPausado = false;
        panelContinuar.SetActive(false);
        ReproducirMusica();

        sistemaEventos.ReiniciarEvento();
        tiempo = 0f;
        ActualizarEstrellas();
        SiguienteEvento = 45f;
        player.InicializarJugador();
        player.RestaurarPosicionInicial();
        player.ReanudarJugador();
        Generacion.IniciarGeneracion();
        BotonMenu.SetActive(true);

        if (secuenciaMensajes != null)
            secuenciaMensajes.IniciarIntroduccion();
    }

    public void SeguirPartida()
    {
        ActualizarEstrellas();
        if (sistemaEventos.OverdriveActivo())
        {
            Generacion.OcultarOverdriveVisual();
        }

        Generacion.IniciarGeneracion();
        Generacion.ReanudarDiscos();

        sistemaEventos.ContinuarEvento();

        player.ReanudarJugador();

        panelContinuar.SetActive(false);
        juegoPausado = false;
        BotonMenu.SetActive(true);
        ReproducirMusica();
    }

    public void VolveryGuardar() 
    {
        MainMenu.PrepararRegreso(MainMenu.Destino.Normales);
        SceneManager.LoadScene("MainMenu");
    }

    public async void GameOver()
    {
        if (finalizacionIniciada) return;
        finalizacionIniciada = true;

        juegoPausado = true;
        Generacion.DetenerGeneracion();
        sistemaEventos.ReiniciarEvento();
        player.PausarJugador();
        Time.timeScale = 0f;
        DetenerMusica();

        string nombreJugador = PlayerPrefs.GetString("NombreJugador");
        int tiempoFinal = Mathf.FloorToInt(tiempo);
        PlayerPrefs.SetString("UltimoNombre", nombreJugador);
        PlayerPrefs.SetFloat("UltimoTiempo", tiempo);
        PlayerPrefs.SetInt("UltimoNivel", NivelActual);
        PlayerPrefs.DeleteKey("PartidaGuardada" + NivelActual);
        PlayerPrefs.DeleteKey("TiempoGuardado" + NivelActual);
        PlayerPrefs.DeleteKey(ClaveDificultad);
        PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "CantidadDiscos");
        for (int i = 0; i < 200; i++)
        {
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "Tipo_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "PosX_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "PosY_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "DirX_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "DirY_" + i);
        }
        PlayerPrefs.Save();
        panelGameOver.SetActive(true);
        Menupanel.SetActive(false);
        BotonMenu.SetActive(false);
        textoTiempoFinal.text = tiempoTexto.text;
        textoNivelFinal.text = NivelActual.ToString();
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
            NombreNivel,
            DificultadActual);
        cronometro.Stop();

        if (resultadoRegistro == RankingV3Cliente.ResultadoRegistro.Procesado)
            Debug.Log("Game Over -> Registro V3 terminado en " + cronometro.ElapsedMilliseconds + " ms.");
        else
            Debug.LogWarning("Game Over -> No se pudo registrar la partida. El resultado local se conserva.");
    }

    //Pantalla Game Over

    public void ReintentarNivel()
    {
        if (!finalizacionIniciada) return;

        // Eliminar partida guardada
        //------------------------------------------

        PlayerPrefs.DeleteKey("PartidaGuardada" + NivelActual);
        PlayerPrefs.DeleteKey("TiempoGuardado" + NivelActual);

        PlayerPrefs.DeleteKey(ClaveDificultad);
        PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "CantidadDiscos");

        for (int i = 0; i < 200; i++)
        {
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "Tipo_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "PosX_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "PosY_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "DirX_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "DirY_" + i);
        }

        PlayerPrefs.Save();

        //------------------------------------------
        // Reanudar tiempo
        //------------------------------------------

        Time.timeScale = 1f;

        //------------------------------------------
        // Reiniciar nivel
        //------------------------------------------

        reintento = (NivelActual, DificultadActual);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void VolverMenuGameOver()
    {
        if (!finalizacionIniciada) return;

        // Eliminar partida guardada
        //------------------------------------------

        PlayerPrefs.DeleteKey("PartidaGuardada" + NivelActual);
        PlayerPrefs.DeleteKey("TiempoGuardado" + NivelActual);

        PlayerPrefs.DeleteKey(ClaveDificultad);
        PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "CantidadDiscos");

        for (int i = 0; i < 200; i++)
        {
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "Tipo_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "PosX_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "PosY_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "DirX_" + i);
            PlayerPrefs.DeleteKey(PrefijoGuardadoDiscos + "DirY_" + i);
        }

        //------------------------------------------
        // Abrir men� de niveles
        //------------------------------------------

        MainMenu.PrepararRegreso(MainMenu.Destino.Normales);

        PlayerPrefs.Save();

        //------------------------------------------
        // Reanudar tiempo
        //------------------------------------------

        Time.timeScale = 1f;

        //------------------------------------------
        // Ir al men�
        //------------------------------------------

        SceneManager.LoadScene("MainMenu");
    }

    //-----
    public float ObtenerTiempo()
    {
        return tiempo;
    }
}
