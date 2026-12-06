using UnityEngine;
using TMPro;

public class ControlesHabilidades : MonoBehaviour
{
    private const string ClaveTeletransporte = "TeclaHabilidadTeletransporte";
    private const string ClaveFreeze = "TeclaHabilidadFreeze";
    private const string ClaveMuro = "TeclaHabilidadMuro";

    private static readonly KeyCode[] TeclasBase =
    {
        KeyCode.Alpha1,
        KeyCode.Alpha2,
        KeyCode.Alpha3
    };

    [Header("Textos de teclas en Opciones")]
    [SerializeField] private TMP_Text textoTeclaTeletransporte;
    [SerializeField] private TMP_Text textoTeclaFreeze;
    [SerializeField] private TMP_Text textoTeclaMuro;

    [Header("Textos de teclas en Instrucciones")]
    [SerializeField] private TMP_Text textoInstruccionesTeletransporte;
    [SerializeField] private TMP_Text textoInstruccionesFreeze;
    [SerializeField] private TMP_Text textoInstruccionesMuro;

    private int habilidadEsperandoTecla = -1;
    private int frameEscapeConsumido = -1;

    public bool EsperandoAsignacion => habilidadEsperandoTecla >= 0;
    public bool EscapeConsumidoEsteFrame => frameEscapeConsumido == Time.frameCount;

    public static KeyCode TeclaTeletransporte => LeerTecla(ClaveTeletransporte, TeclasBase[0]);
    public static KeyCode TeclaFreeze => LeerTecla(ClaveFreeze, TeclasBase[1]);
    public static KeyCode TeclaMuro => LeerTecla(ClaveMuro, TeclasBase[2]);

    private void Start()
    {
        ActualizarTextos();
    }

    private void Update()
    {
        if (habilidadEsperandoTecla < 0)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelarAsignacionPorEscape();
            return;
        }

        foreach (KeyCode tecla in System.Enum.GetValues(typeof(KeyCode)))
        {
            if (!EsTeclaDeTeclado(tecla) || !Input.GetKeyDown(tecla))
                continue;

            if (EsTeclaDeMovimiento(tecla) || YaEstaAsignada(tecla, habilidadEsperandoTecla))
            {
                ActualizarTextos();
                return;
            }

            PlayerPrefs.SetInt(ObtenerClave(habilidadEsperandoTecla), (int)tecla);
            PlayerPrefs.Save();
            habilidadEsperandoTecla = -1;
            ActualizarTextos();
            return;
        }
    }

    // Asignar estos tres métodos a los botones "Asignar tecla" en el Inspector.
    public void AsignarTeclaTeletransporte() => IniciarAsignacion(0);
    public void AsignarTeclaFreeze() => IniciarAsignacion(1);
    public void AsignarTeclaMuro() => IniciarAsignacion(2);

    public void CancelarAsignacionPorEscape()
    {
        if (!EsperandoAsignacion)
            return;

        habilidadEsperandoTecla = -1;
        frameEscapeConsumido = Time.frameCount;
        ActualizarTextos();
    }

    public void RestablecerTeclas()
    {
        PlayerPrefs.DeleteKey(ClaveTeletransporte);
        PlayerPrefs.DeleteKey(ClaveFreeze);
        PlayerPrefs.DeleteKey(ClaveMuro);
        PlayerPrefs.Save();
        habilidadEsperandoTecla = -1;
        ActualizarTextos();
    }

    private void IniciarAsignacion(int indiceHabilidad)
    {
        habilidadEsperandoTecla = indiceHabilidad;
        ActualizarTextos();
    }

    private void ActualizarTextos()
    {
        string[] nombres =
        {
            NombreTecla(TeclaTeletransporte),
            NombreTecla(TeclaFreeze),
            NombreTecla(TeclaMuro)
        };

        TMP_Text[] textosOpciones =
        {
            textoTeclaTeletransporte,
            textoTeclaFreeze,
            textoTeclaMuro
        };
        TMP_Text[] textosInstrucciones =
        {
            textoInstruccionesTeletransporte,
            textoInstruccionesFreeze,
            textoInstruccionesMuro
        };

        for (int i = 0; i < nombres.Length; i++)
        {
            string texto = habilidadEsperandoTecla == i ? "Presiona una tecla..." : nombres[i];

            if (textosOpciones[i] != null)
                textosOpciones[i].text = texto;

            if (textosInstrucciones[i] != null)
                textosInstrucciones[i].text = "(Tecla " + nombres[i] + ")";
        }
    }

    private bool YaEstaAsignada(KeyCode tecla, int habilidadActual)
    {
        for (int i = 0; i < 3; i++)
        {
            if (i != habilidadActual && LeerTecla(ObtenerClave(i), TeclasBase[i]) == tecla)
                return true;
        }

        return false;
    }

    private static bool EsTeclaDeMovimiento(KeyCode tecla)
    {
        return tecla == KeyCode.W || tecla == KeyCode.A || tecla == KeyCode.S || tecla == KeyCode.D ||
               tecla == KeyCode.UpArrow || tecla == KeyCode.DownArrow ||
               tecla == KeyCode.LeftArrow || tecla == KeyCode.RightArrow;
    }

    private static bool EsTeclaDeTeclado(KeyCode tecla)
    {
        // Acepta teclas alfanuméricas, signos y teclas de función; excluye mouse y joystick.
        int valor = (int)tecla;
        return (valor >= (int)KeyCode.Space && valor <= (int)KeyCode.RightCommand) ||
               (valor >= (int)KeyCode.Backspace && valor <= (int)KeyCode.Help);
    }

    private static KeyCode LeerTecla(string clave, KeyCode predeterminada)
    {
        int valorGuardado = PlayerPrefs.GetInt(clave, (int)predeterminada);
        return System.Enum.IsDefined(typeof(KeyCode), valorGuardado)
            ? (KeyCode)valorGuardado
            : predeterminada;
    }

    private static string ObtenerClave(int indice)
    {
        switch (indice)
        {
            case 0: return ClaveTeletransporte;
            case 1: return ClaveFreeze;
            default: return ClaveMuro;
        }
    }

    private static string NombreTecla(KeyCode tecla)
    {
        switch (tecla)
        {
            case KeyCode.Alpha0: return "0";
            case KeyCode.Alpha1: return "1";
            case KeyCode.Alpha2: return "2";
            case KeyCode.Alpha3: return "3";
            case KeyCode.Alpha4: return "4";
            case KeyCode.Alpha5: return "5";
            case KeyCode.Alpha6: return "6";
            case KeyCode.Alpha7: return "7";
            case KeyCode.Alpha8: return "8";
            case KeyCode.Alpha9: return "9";
            case KeyCode.LeftShift: return "Shift izq.";
            case KeyCode.RightShift: return "Shift der.";
            case KeyCode.LeftControl: return "Ctrl izq.";
            case KeyCode.RightControl: return "Ctrl der.";
            case KeyCode.LeftAlt: return "Alt izq.";
            case KeyCode.RightAlt: return "Alt der.";
            case KeyCode.Return: return "Enter";
            case KeyCode.KeypadEnter: return "Enter num.";
            default: return tecla.ToString();
        }
    }
}
