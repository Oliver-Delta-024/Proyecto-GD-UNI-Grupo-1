using UnityEngine;

public class GeneradorControlNivelPersonalizado : GeneradorControlBase
{
    //==================================================
    // PREFABS DE DISCOS
    //==================================================

    [Header("Prefabs de discos")]

    public GameObject discoNormalPrefab;
    public GameObject discoRapidoPrefab;
    public GameObject discoPesadoPrefab;
    public GameObject discoVenenosoPrefab;
    public GameObject discoExplosivoPrefab;

    //==================================================
    // GENERADORES
    //==================================================

    [Header("Generadores")]

    public GeneradorNivelPersonalizado generadorCentro;

    public GeneradorNivelPersonalizado generadorIzquierdaArriba;

    public GeneradorNivelPersonalizado generadorIzquierdaAbajo;

    public GeneradorNivelPersonalizado generadorDerechaArriba;

    public GeneradorNivelPersonalizado generadorDerechaAbajo;

    public NivelPersonalizado nivel;

    private const string prefijoGuardado = "NivelPersonalizado_";
    private GeneradorNivelPersonalizado inventario;

    private void Awake()
    {
        ConfigurarPunto(generadorCentro, "GenCentro");
        ConfigurarPunto(generadorIzquierdaArriba, "GenIzqArr");
        ConfigurarPunto(generadorIzquierdaAbajo, "GenIzqAba");
        ConfigurarPunto(generadorDerechaArriba, "GenDerArr");
        ConfigurarPunto(generadorDerechaAbajo, "GenDerAba");
    }

    private void ConfigurarPunto(GeneradorNivelPersonalizado punto, string clave)
    {
        if (punto == null) return;
        bool activo = PlayerPrefs.GetInt(clave, 0) == 1;
        punto.ConfigurarProteccion(activo);
        string prefijo = prefijoGuardado + clave + "_";
        if (!activo)
        {
            // La limpieza de guardados anteriores incluye los puntos inactivos.
            punto.ConfigurarPrefijoGuardado(prefijo);
            return;
        }

        punto.Control = this;
        AgregarPunto(punto, prefijo);
        if (inventario == null) inventario = punto;
    }

    protected override GeneradorDiscosBase PrepararInventario() => inventario;
    public override void IniciarGeneracion() => IniciarRelojes(false, Dificultad.Normal);

    // Personalizado conserva un guardado global independiente de los puntos elegidos.
    public override void GuardarDiscos()
    {
        Debug.Log(
        "===== GUARDANDO DISCOS NIVEL PERSONALIZADO ====="
    );

        // Recopilar todos los discos existentes
        ActualizarListaDiscos();

        // Marcar que existe un guardado
        PlayerPrefs.SetInt(
            prefijoGuardado + "DiscosActivos",
            1
        );

        // Cantidad total de discos
        PlayerPrefs.SetInt(
            prefijoGuardado + "CantidadDiscos",
            discos.Count
        );

        // Guardar cada disco
        for (int i = 0; i < discos.Count; i++)
        {
            GameObject objetoDisco = discos[i];

            if (objetoDisco == null)
                continue;

            Discos disco = objetoDisco.GetComponent<Discos>();

            if (disco == null)
                continue;

            // Tipo
            PlayerPrefs.SetInt(
                prefijoGuardado + "Tipo_" + i,
                (int)disco.ObtenerTipo()
            );

            // Posición
            PlayerPrefs.SetFloat(
                prefijoGuardado + "PosX_" + i,
                disco.ObtenerPosicion().x
            );

            PlayerPrefs.SetFloat(
                prefijoGuardado + "PosY_" + i,
                disco.ObtenerPosicion().y
            );

            // Dirección
            PlayerPrefs.SetFloat(
                prefijoGuardado + "DirX_" + i,
                disco.ObtenerDireccion().x
            );

            PlayerPrefs.SetFloat(
                prefijoGuardado + "DirY_" + i,
                disco.ObtenerDireccion().y
            );

            // Datos especiales del explosivo
            GuardarDatosExplosivo(disco, i);
        }

        PlayerPrefs.Save();

        Debug.Log(
            "GeneradorControl -> "
            + discos.Count
            + " discos guardados correctamente."
        );
    }

    void GuardarDatosExplosivo(Discos disco, int indice)
    {
        if (disco.ObtenerTipo() != Discos.TipoDisco.Explosivo)
            return;

        PlayerPrefs.SetInt(
            prefijoGuardado + "EstadoExplosion_" + indice,
            (int)disco.ObtenerEstadoExplosivo()
        );

        PlayerPrefs.SetFloat(
            prefijoGuardado + "TemporizadorExplosion_" + indice,
            disco.ObtenerTemporizadorExplosion()
        );

        PlayerPrefs.SetFloat(
            prefijoGuardado + "TiempoEstado_" + indice,
            disco.ObtenerTiempoEstado()
        );

        PlayerPrefs.SetInt(
            prefijoGuardado + "DanioExplosion_" + indice,
            disco.ObtenerDanioExplosionAplicado() ? 1 : 0
        );
    }

    public override void RestaurarDiscos()
    {
        Debug.Log(
        "===== RESTAURANDO DISCOS NIVEL PERSONALIZADO ====="
    );

        // Limpiar la lista general
        discos.Clear();

        // Comprobar si existe guardado de discos
        int activo = PlayerPrefs.GetInt(
            prefijoGuardado + "DiscosActivos",
            0
        );

        if (activo == 0)
        {
            Debug.Log(
                "GeneradorControl -> No existen discos guardados."
            );

            return;
        }

        int cantidad = PlayerPrefs.GetInt(
            prefijoGuardado + "CantidadDiscos",
            0
        );

        for (int i = 0; i < cantidad; i++)
        {
            //========================================
            // TIPO
            //========================================

            int tipo = PlayerPrefs.GetInt(
                prefijoGuardado + "Tipo_" + i
            );

            GameObject prefab = ObtenerPrefabDisco(tipo);

            if (prefab == null)
            {
                Debug.LogWarning(
                    "GeneradorControl -> No se encontró prefab para el disco "
                    + i
                );

                continue;
            }

            //========================================
            // POSICIÓN
            //========================================

            Vector2 posicion = new Vector2(
                PlayerPrefs.GetFloat(
                    prefijoGuardado + "PosX_" + i
                ),
                PlayerPrefs.GetFloat(
                    prefijoGuardado + "PosY_" + i
                )
            );

            //========================================
            // DIRECCIÓN
            //========================================

            Vector2 direccion = new Vector2(
                PlayerPrefs.GetFloat(
                    prefijoGuardado + "DirX_" + i
                ),
                PlayerPrefs.GetFloat(
                    prefijoGuardado + "DirY_" + i
                )
            );

            //========================================
            // CREAR DISCO
            //========================================

            GameObject nuevoDisco = Instantiate(
                prefab,
                posicion,
                Quaternion.identity
            );

            Discos script = nuevoDisco.GetComponent<Discos>();

            if (script == null)
            {
                Destroy(nuevoDisco);
                continue;
            }

            // Restaurar movimiento
            script.RestaurarDisco(
                posicion,
                direccion,
                false
            );

            // Restaurar datos del explosivo
            RestaurarDatosExplosivo(
                script,
                i
            );

            // Mantenerlo pausado hasta que la partida continúe
            script.PausarExplosivo();

            // Agregar a la lista global
            discos.Add(nuevoDisco);
        }

        Debug.Log(
            "GeneradorControl -> "
            + discos.Count
            + " discos restaurados correctamente."
        );
    }

    GameObject ObtenerPrefabDisco(int tipo)
    {
        switch ((Discos.TipoDisco)tipo)
        {
            case Discos.TipoDisco.Normal:
                return discoNormalPrefab;

            case Discos.TipoDisco.Rapido:
                return discoRapidoPrefab;

            case Discos.TipoDisco.Pesado:
                return discoPesadoPrefab;

            case Discos.TipoDisco.Venenoso:
                return discoVenenosoPrefab;

            case Discos.TipoDisco.Explosivo:
                return discoExplosivoPrefab;

            default:
                return null;
        }
    }

    void RestaurarDatosExplosivo(Discos disco, int indice)
    {
        if (disco.ObtenerTipo() != Discos.TipoDisco.Explosivo)
            return;

        Discos.EstadoExplosivo estado =
            (Discos.EstadoExplosivo)PlayerPrefs.GetInt(
                prefijoGuardado + "EstadoExplosion_" + indice
            );

        float temporizador =
            PlayerPrefs.GetFloat(
                prefijoGuardado + "TemporizadorExplosion_" + indice
            );

        float tiempoEstado =
            PlayerPrefs.GetFloat(
                prefijoGuardado + "TiempoEstado_" + indice
            );

        bool danioAplicado =
            PlayerPrefs.GetInt(
                prefijoGuardado + "DanioExplosion_" + indice,
                0
            ) == 1;

        disco.RestaurarEstadoExplosivo(
            estado,
            temporizador,
            tiempoEstado,
            danioAplicado
        );
    }

    public void LimpiarDatosGuardado()
    {
        generadorCentro.LimpiarDatosGuardado();
        generadorIzquierdaArriba.LimpiarDatosGuardado();
        generadorIzquierdaAbajo.LimpiarDatosGuardado();
        generadorDerechaArriba.LimpiarDatosGuardado();
        generadorDerechaAbajo.LimpiarDatosGuardado();

        PlayerPrefs.Save();

        Debug.Log("Datos guardados de los 5 generadores eliminados.");
    }
}
