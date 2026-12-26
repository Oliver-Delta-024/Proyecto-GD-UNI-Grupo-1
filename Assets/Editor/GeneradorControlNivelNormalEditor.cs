using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GeneradorControlNivelNormal))]
public sealed class GeneradorControlNivelNormalEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("nivel"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("catalogoDificultades"));
            var modo = serializedObject.FindProperty("modo");
            EditorGUILayout.PropertyField(modo, new GUIContent("Modo de generación"));
            EditorGUILayout.HelpBox(modo.enumValueIndex == (int)ModoGeneracion.Distribuida
                ? "Un reloj común. Cada disco elige un punto al azar, con posibilidad de repetir."
                : "Cada punto genera a su propio ritmo con la progresión completa.", MessageType.Info);

            var cantidad = serializedObject.FindProperty("cantidad");
            var lista = serializedObject.FindProperty("generadores");
            if (lista.arraySize != GeneradorControlNivelNormal.Maximo)
                lista.arraySize = GeneradorControlNivelNormal.Maximo;
            EditorGUILayout.PropertyField(cantidad, new GUIContent("Cantidad de generadores"));
            for (int i = 0; i < cantidad.intValue; i++)
                EditorGUILayout.PropertyField(lista.GetArrayElementAtIndex(i), new GUIContent($"Generador {i + 1}"));
        }
        serializedObject.ApplyModifiedProperties();
        string error = ((GeneradorControlNivelNormal)target).Validar();
        if (error != null) EditorGUILayout.HelpBox(error, MessageType.Warning);
    }
}
