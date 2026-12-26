using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CatalogoDificultades))]
public sealed class CatalogoDificultadesEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            Campo("facil", "Fácil");
            Campo("normal", "Normal");
            Campo("dificil", "Difícil");
            Campo("anomaliaZero", "Anomalía Zero");
        }
        serializedObject.ApplyModifiedProperties();
        var catalogo = (CatalogoDificultades)target;
        string error = catalogo.Validar();
        if (error != null)
        {
            EditorGUILayout.HelpBox(error, MessageType.Error);
            return;
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Estimaciones por temporizador", EditorStyles.boldLabel);
        Fila("Perfil", "1 min", "2 min", "3 min", "Final/min");
        foreach (Dificultad id in System.Enum.GetValues(typeof(Dificultad)))
        {
            var perfil = catalogo.Obtener(id);
            Fila(perfil.name, $"{perfil.EstimarDiscos(60):F0}", $"{perfil.EstimarDiscos(120):F0}",
                $"{perfil.EstimarDiscos(180):F0}", $"{perfil.Etapa(PerfilDificultad.CantidadEtapas - 1).DiscosPorMinuto:F1}");
            EditorGUI.DrawRect(EditorGUILayout.GetControlRect(false, 2), perfil.Color);
        }
        EditorGUILayout.HelpBox("Los primeros tres valores son acumulados. La última columna muestra el ritmo de la quinta etapa. Cada temporizador independiente suma su propia generación.", MessageType.Info);
    }

    private void Campo(string nombre, string etiqueta)
    {
        EditorGUILayout.PropertyField(serializedObject.FindProperty(nombre), new GUIContent(etiqueta));
    }

    private static void Fila(string nombre, string uno, string dos, string tres, string final)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label(nombre, EditorStyles.boldLabel, GUILayout.MinWidth(85), GUILayout.ExpandWidth(true));
            GUILayout.Label(uno, GUILayout.Width(38));
            GUILayout.Label(dos, GUILayout.Width(38));
            GUILayout.Label(tres, GUILayout.Width(38));
            GUILayout.Label(final, GUILayout.Width(58));
        }
    }
}
