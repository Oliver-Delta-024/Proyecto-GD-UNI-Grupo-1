using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PerfilDificultad))]
public sealed class PerfilDificultadEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var perfil = (PerfilDificultad)target;
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            Campo("dificultad", "Dificultad");
            Campo("color", "Color");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Preparación inicial", EditorStyles.boldLabel);
            Campo("preparacionMinima", "Mínimo (s)");
            Campo("preparacionMaxima", "Máximo (s)");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Etapas de generación", EditorStyles.boldLabel);
            var etapas = serializedObject.FindProperty("etapas");
            if (etapas.arraySize != PerfilDificultad.CantidadEtapas &&
                GUILayout.Button("Restablecer cantidad de etapas a cinco"))
            {
                etapas.arraySize = PerfilDificultad.CantidadEtapas;
                serializedObject.ApplyModifiedProperties();
                return;
            }

            for (int i = 0; i < etapas.arraySize; i++)
            {
                var etapa = etapas.GetArrayElementAtIndex(i);
                int inicio = etapa.FindPropertyRelative("inicio").intValue;
                var datos = perfil.Etapa(i);
                string ritmo = datos != null && datos.EsValida ? $"{datos.DiscosPorMinuto:F2} discos/min" : "Revisar";
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    etapa.isExpanded = EditorGUILayout.Foldout(etapa.isExpanded,
                        $"Etapa {i + 1}    {inicio / 60:00}:{inicio % 60:00}    {ritmo}", true);
                    if (!etapa.isExpanded) continue;
                    using (new EditorGUI.IndentLevelScope())
                    {
                        Campo("inicio", "Inicio (s)", etapa);
                        Campo("intervaloMinimo", "Intervalo mínimo (s)", etapa);
                        Campo("intervaloMaximo", "Intervalo máximo (s)", etapa);
                        Campo("segundoDisco", "Segundo disco (%)", etapa);
                        Campo("tercerDisco", "Tercer disco (%)", etapa);
                    }
                }
            }
        }
        serializedObject.ApplyModifiedProperties();
        string error = perfil.Validar();
        if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
        else
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Discos generados por temporizador", EditorStyles.boldLabel);
            for (int minuto = 1; minuto <= 3; minuto++)
                EditorGUILayout.LabelField($"Hasta 0{minuto}:00", $"≈ {perfil.EstimarDiscos(minuto * 60):F0}");
            EditorGUILayout.HelpBox("Estimación acumulada con intervalos medios y dos tiradas independientes. Incluye el primer disco al terminar la preparación.", MessageType.Info);
        }
    }

    private void Campo(string nombre, string etiqueta, SerializedProperty grupo = null)
    {
        var propiedad = grupo == null ? serializedObject.FindProperty(nombre) : grupo.FindPropertyRelative(nombre);
        EditorGUILayout.PropertyField(propiedad, new GUIContent(etiqueta));
    }
}
