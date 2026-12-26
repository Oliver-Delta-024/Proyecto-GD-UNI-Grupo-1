using UnityEngine;

[CreateAssetMenu(menuName = "OverDisc/Catálogo de dificultades", fileName = "CatalogoDificultades")]
public sealed class CatalogoDificultades : ScriptableObject
{
    [SerializeField] private PerfilDificultad facil;
    [SerializeField] private PerfilDificultad normal;
    [SerializeField] private PerfilDificultad dificil;
    [SerializeField] private PerfilDificultad anomaliaZero;

    public PerfilDificultad Obtener(Dificultad dificultad) => dificultad switch
    {
        Dificultad.Facil => facil,
        Dificultad.Normal => normal,
        Dificultad.Dificil => dificil,
        Dificultad.AnomaliaZero => anomaliaZero,
        _ => null
    };

    public string Validar()
    {
        foreach (Dificultad id in System.Enum.GetValues(typeof(Dificultad)))
        {
            PerfilDificultad perfil = Obtener(id);
            if (perfil == null) return $"Falta el perfil de {id}.";
            if (perfil.Dificultad != id) return $"El perfil asignado a {id} corresponde a {perfil.Dificultad}.";
            string error = perfil.Validar();
            if (error != null) return $"{id}. {error}";
        }
        return null;
    }
}
