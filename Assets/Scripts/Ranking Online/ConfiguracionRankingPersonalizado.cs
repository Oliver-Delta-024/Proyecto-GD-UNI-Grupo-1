using UnityEngine;

public readonly struct ConfiguracionRankingPersonalizado
{
    public readonly int Discos, Eventos, Generadores;
    private const string Clave = "RankingOnline.V3.Personalizado.Inicio";

    public ConfiguracionRankingPersonalizado(int discos, int eventos, int generadores)
    {
        Discos = discos;
        Eventos = eventos;
        Generadores = generadores;
    }

    public static int Mascara(params bool[] activos)
    {
        int valor = 0;
        foreach (bool activo in activos) valor = valor * 2 + (activo ? 1 : 0);
        return valor;
    }

    public static bool GeneradoresValidos(int valor)
    {
        if (valor < 1 || valor > 31) return false;
        int cantidad = 0;
        for (; valor > 0; valor >>= 1) cantidad += valor & 1;
        return cantidad <= 3;
    }

    public static ConfiguracionRankingPersonalizado Actual()
    {
        bool Activo(string clave) => PlayerPrefs.GetInt(clave, 0) == 1;
        return new ConfiguracionRankingPersonalizado(
            Mascara(Activo("Disco1"), Activo("Disco2"), Activo("Disco3"), Activo("Disco4"), Activo("Disco5")),
            Mascara(Activo("EvOverdrive"), Activo("EvBlackout")),
            Mascara(Activo("GenCentro"), Activo("GenIzqArr"), Activo("GenIzqAba"), Activo("GenDerArr"), Activo("GenDerAba")));
    }

    private string Firma(string id) => $"{id}:{Discos}:{Eventos}:{Generadores}";

    public bool Elegible(string id) => !string.IsNullOrEmpty(id) && Discos > 0 &&
        GeneradoresValidos(Generadores) && PlayerPrefs.GetString(Clave, "") == Firma(id);

    public void Preparar(string id, bool continuar)
    {
        if (!continuar) PlayerPrefs.SetString(Clave, Firma(id));
        else if (!Elegible(id)) Invalidar();
    }

    public static void Invalidar() => PlayerPrefs.DeleteKey(Clave);
}
