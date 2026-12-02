using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public class DockAnimator
{
    [MenuItem("Tools/Dock Animator Next to Scene")]
    public static void DockAnimatorWindow()
    {
        // 1. Получаем тип окна Animator через сборку UnityEditor.Graphs
        Type animatorWindowType = typeof(UnityEditor.Graphs.Graph).Assembly.GetType("UnityEditor.Graphs.AnimatorControllerTool");

        if (animatorWindowType == null)
        {
            Debug.LogError("Не удалось найти тип окна Animator (AnimatorControllerTool).");
            return;
        }

        // 2. Получаем информацию о методе CreateWindow<T>(params Type[] desiredDockNextTo)
        MethodInfo createWindowMethod = typeof(EditorWindow).GetMethod(
            "CreateWindow", 
            BindingFlags.Public | BindingFlags.Static, 
            null, 
            new Type[] { typeof(Type[]) }, 
            null
        );

        if (createWindowMethod == null)
        {
            Debug.LogError("Не удалось найти метод EditorWindow.CreateWindow.");
            return;
        }

        // 3. Делаем метод обобщённым, подставляя динамический тип окна Animator
        MethodInfo genericCreateWindow = createWindowMethod.MakeGenericMethod(animatorWindowType);

        // 4. Вызываем окно с прикреплением к вкладке Scene (SceneView)
        genericCreateWindow.Invoke(null, new object[] { new Type[] { typeof(SceneView) } });
    }
}
