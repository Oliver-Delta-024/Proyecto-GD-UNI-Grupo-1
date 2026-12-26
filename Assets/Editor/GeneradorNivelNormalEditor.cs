using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GeneradorNivelNormal))]
public sealed class GeneradorNivelNormalEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("radioGeneracion"),
                new GUIContent("Radio de generación"));
            var modo = serializedObject.FindProperty("distribucion");
            EditorGUILayout.PropertyField(modo, new GUIContent("Distribución"));
            bool ponderada = modo.enumValueIndex == (int)DistribucionDiscos.Ponderada;
            var lista = serializedObject.FindProperty("tipos");
            int cantidad = Mathf.Clamp(EditorGUILayout.DelayedIntField("Cantidad de tipos", lista.arraySize),
                1, System.Enum.GetValues(typeof(Discos.TipoDisco)).Length);
            int anterior = lista.arraySize;
            if (anterior != cantidad) lista.arraySize = cantidad;
            for (int i = anterior; i < cantidad; i++)
            {
                var nuevo = lista.GetArrayElementAtIndex(i);
                nuevo.FindPropertyRelative("prefab").objectReferenceValue = null;
                nuevo.FindPropertyRelative("peso").intValue = 1;
            }

            long total = 0;
            for (int i = 0; i < cantidad; i++)
            {
                var opcion = lista.GetArrayElementAtIndex(i);
                var prefab = opcion.FindPropertyRelative("prefab");
                var peso = opcion.FindPropertyRelative("peso");
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    prefab.objectReferenceValue = EditorGUILayout.ObjectField($"Disco {i + 1}",
                        prefab.objectReferenceValue, typeof(GameObject), false);
                    if (ponderada) EditorGUILayout.PropertyField(peso);
                }
                total += ponderada ? peso.intValue : 1;
            }

            if (total > 0)
            {
                EditorGUILayout.LabelField("Probabilidad por disco", EditorStyles.boldLabel);
                for (int i = 0; i < cantidad; i++)
                {
                    var opcion = lista.GetArrayElementAtIndex(i);
                    var prefab = opcion.FindPropertyRelative("prefab").objectReferenceValue;
                    int peso = ponderada ? opcion.FindPropertyRelative("peso").intValue : 1;
                    float fraccion = (float)peso / total;
                    string nombre = prefab != null ? prefab.name : $"Disco {i + 1}";
                    EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), fraccion,
                        $"{nombre}   {fraccion * 100f:0.##} %");
                }
            }
        }
        serializedObject.ApplyModifiedProperties();
        string error = ((GeneradorNivelNormal)target).Validar();
        if (error != null) EditorGUILayout.HelpBox(error, MessageType.Warning);
    }
}
