using UnityEngine;

[System.Serializable]
public sealed class EtapaGeneracion
{
    [SerializeField, Min(0)] private int inicio;
    [SerializeField, Min(0.01f)] private float intervaloMinimo;
    [SerializeField, Min(0.01f)] private float intervaloMaximo;
    [SerializeField, Range(0, 100)] private int segundoDisco;
    [SerializeField, Range(0, 100)] private int tercerDisco;

    public int Inicio => inicio;
    public float IntervaloMinimo => intervaloMinimo;
    public float IntervaloMaximo => intervaloMaximo;
    public float ProbabilidadSegundoDisco => segundoDisco / 100f;
    public float ProbabilidadTercerDisco => tercerDisco / 100f;

    // Cada disco adicional tiene su propia tirada independiente.
    public float DiscosPorMinuto => 60f * (1f + ProbabilidadSegundoDisco + ProbabilidadTercerDisco)
        / ((intervaloMinimo + intervaloMaximo) * 0.5f);

    public EtapaGeneracion(int inicio, float minimo, float maximo, int segundo, int tercero)
    {
        this.inicio = inicio;
        intervaloMinimo = minimo;
        intervaloMaximo = maximo;
        segundoDisco = segundo;
        tercerDisco = tercero;
    }

    public bool EsValida => inicio >= 0 && intervaloMinimo > 0 && intervaloMaximo >= intervaloMinimo
        && float.IsFinite(intervaloMaximo) && segundoDisco >= 0 && segundoDisco <= 100
        && tercerDisco >= 0 && tercerDisco <= 100;
}
