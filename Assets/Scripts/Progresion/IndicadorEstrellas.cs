using UnityEngine;
using UnityEngine.UI;

public sealed class IndicadorEstrellas : MonoBehaviour
{
    [SerializeField] private CatalogoDificultades catalogo;
    [SerializeField] private Image[] rellenos = new Image[SistemaEstrellas.Maximo];

    public void Mostrar(int cantidad, Dificultad dificultad)
    {
        Color color = catalogo.Obtener(dificultad).Color;
        for (int i = 0; i < rellenos.Length; i++)
        {
            rellenos[i].color = color;
            rellenos[i].enabled = i < cantidad;
        }
    }
}
