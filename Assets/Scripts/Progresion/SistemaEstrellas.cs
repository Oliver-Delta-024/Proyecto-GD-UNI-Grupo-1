using UnityEngine;

public static class SistemaEstrellas
{
    public const int Maximo = 3;

    public static int Calcular(float segundos)
    {
        if (segundos >= 180f) return Maximo;
        if (segundos >= 120f) return 2;
        return segundos >= 60f ? 1 : 0;
    }

    private static string Clave(int nivel, Dificultad dificultad) =>
        $"Nivel{nivel}_Estrellas_{(int)dificultad}";

    public static int Obtener(int nivel, Dificultad dificultad) =>
        Mathf.Clamp(PlayerPrefs.GetInt(Clave(nivel, dificultad), 0), 0, Maximo);

    public static void Registrar(int nivel, Dificultad dificultad, int estrellas)
    {
        if (estrellas <= 0 || estrellas > Maximo || estrellas <= Obtener(nivel, dificultad)) return;
        PlayerPrefs.SetInt(Clave(nivel, dificultad), estrellas);
        PlayerPrefs.Save();
    }

    public static bool CumpleRequisitosZero() =>
        Obtener(1, Dificultad.Dificil) == Maximo &&
        Obtener(2, Dificultad.Dificil) == Maximo &&
        Obtener(3, Dificultad.Dificil) == Maximo;
}
