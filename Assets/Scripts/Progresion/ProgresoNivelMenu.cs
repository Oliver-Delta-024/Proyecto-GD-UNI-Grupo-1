using UnityEngine;

[DisallowMultipleComponent]
public sealed class ProgresoNivelMenu : MonoBehaviour
{
    [SerializeField, Min(1)] private int numeroNivel = 1;
    [SerializeField] private IndicadorEstrellas estrellas;

    public void Actualizar(Dificultad dificultad)
    {
        if (estrellas == null)
        {
            Debug.LogError("Falta asignar el indicador de estrellas del nivel.", this);
            return;
        }

        estrellas.Mostrar(SistemaEstrellas.Obtener(numeroNivel, dificultad), dificultad);
    }
}
