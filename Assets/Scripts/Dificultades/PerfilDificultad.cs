using UnityEngine;

[CreateAssetMenu(menuName = "OverDisc/Perfil de dificultad", fileName = "PerfilDificultad")]
public sealed class PerfilDificultad : ScriptableObject
{
    public const int CantidadEtapas = 5;

    [SerializeField] private Dificultad dificultad = Dificultad.Normal;
    [SerializeField] private Color color = Color.yellow;
    [SerializeField, Min(0)] private float preparacionMinima = 5f;
    [SerializeField, Min(0)] private float preparacionMaxima = 6f;
    [SerializeField] private EtapaGeneracion[] etapas =
    {
        new EtapaGeneracion(5, 2f, 3f, 0, 0),
        new EtapaGeneracion(55, 1.6f, 2.3f, 10, 0),
        new EtapaGeneracion(100, 1.2f, 1.8f, 25, 3),
        new EtapaGeneracion(145, 0.9f, 1.5f, 40, 8),
        new EtapaGeneracion(190, 0.6f, 1.1f, 60, 15)
    };

    public Dificultad Dificultad => dificultad;
    public Color Color => color;
    public float PreparacionMinima => preparacionMinima;
    public float PreparacionMaxima => preparacionMaxima;

    public string Validar()
    {
        if (!System.Enum.IsDefined(typeof(Dificultad), dificultad)) return "Dificultad desconocida.";
        if (!(preparacionMinima >= 0 && preparacionMaxima >= preparacionMinima && float.IsFinite(preparacionMaxima)))
            return "Revisa el intervalo de preparación.";
        if (etapas == null || etapas.Length != CantidadEtapas) return "Se necesitan cinco etapas.";
        for (int i = 0; i < etapas.Length; i++)
        {
            if (etapas[i] == null || !etapas[i].EsValida)
                return $"Etapa {i + 1}. Revisa los intervalos y las probabilidades.";
            if (i > 0 && etapas[i].Inicio <= etapas[i - 1].Inicio)
                return $"Etapa {i + 1}. El inicio debe ser posterior al de la etapa anterior.";
        }
        if (etapas[0].Inicio > preparacionMinima || etapas[1].Inicio <= preparacionMaxima)
            return "La primera etapa debe cubrir todo el intervalo de la primera aparición.";
        return null;
    }

    // El primer disco aparece al terminar la preparación. Los tiempos son absolutos.
    public EtapaGeneracion ObtenerEtapa(float segundos)
    {
        if (segundos < preparacionMinima) return null;
        for (int i = etapas.Length - 1; i >= 0; i--)
            if (segundos >= etapas[i].Inicio) return etapas[i];
        return null;
    }

    public EtapaGeneracion Etapa(int indice) => etapas[indice];

    public float EstimarDiscos(float segundos)
    {
        float inicio = (preparacionMinima + preparacionMaxima) * 0.5f;
        if (segundos < inicio) return 0f;
        float total = 1f;
        for (int i = 0; i < etapas.Length && inicio < segundos; i++)
        {
            float fin = i + 1 < etapas.Length ? Mathf.Min(segundos, etapas[i + 1].Inicio) : segundos;
            total += (fin - inicio) * etapas[i].DiscosPorMinuto / 60f;
            inicio = fin;
        }
        return total;
    }
}
