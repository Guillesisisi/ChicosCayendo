
using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public static class LevelBlockSnapTool
{
    private static bool snapEnabled = false;
    private static float snapDistance = 0.5f;

    static LevelBlockSnapTool()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    [MenuItem("Tools/Level Blocks/Snap On/On")]
    private static void ToggleSnap()
    {
        snapEnabled = !snapEnabled;
        Menu.SetChecked("Tools/Level Blocks/Snap On", snapEnabled);

        Debug.Log("Level Block Snap: " + (snapEnabled ? "ON" : "OFF"));
    }

    [MenuItem("Tools/Level Blocks/Snap On", true)]
    private static bool ValidateToggleSnap()
    {
        Menu.SetChecked("Tools/Level Blocks/Snap On", snapEnabled);
        return true;
    }

    // Distancias de Snap
    [MenuItem("Tools/Level Blocks/Snap Distance/0.25 m")]
    private static void SetSnap025() => SetSnapDistance(0.25f);

    [MenuItem("Tools/Level Blocks/Snap Distance/0.5 m")]
    private static void SetSnap05() => SetSnapDistance(0.5f);

    [MenuItem("Tools/Level Blocks/Snap Distance/1 m")]
    private static void SetSnap1() => SetSnapDistance(1f);

    [MenuItem("Tools/Level Blocks/Snap Distance/2 m")]
    private static void SetSnap2() => SetSnapDistance(2f);

    private static void SetSnapDistance(float distance)
    {
        snapDistance = distance;
        Debug.Log("Snap Distance: " + distance + " m");
    }

    private static void OnSceneGUI(SceneView sceneView)
    {
        if (!snapEnabled)
            return;

        Event e = Event.current;

        if (e.type != EventType.DragPerform)
            return;

        if (DragAndDrop.objectReferences.Length == 0)
            return;

        GameObject prefab = DragAndDrop.objectReferences[0] as GameObject;

        if (prefab == null)
            return;

        if (!PrefabUtility.IsPartOfPrefabAsset(prefab))
            return;

        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);

        // Plano XZ, con Y = 0
        Plane plane = new Plane(Vector3.up, Vector3.zero);

        if (!plane.Raycast(ray, out float distance))
            return;

        Vector3 position = ray.GetPoint(distance);

        // Snap configurable
        position.x = Mathf.Round(position.x / snapDistance) * snapDistance;
        position.y = 0;
        position.z = Mathf.Round(position.z / snapDistance) * snapDistance;

        GameObject instance =
            (GameObject)PrefabUtility.InstantiatePrefab(prefab);

        Undo.RegisterCreatedObjectUndo(instance, "Place Level Block");

        instance.transform.position = position;

        Selection.activeGameObject = instance;

        DragAndDrop.AcceptDrag();

        e.Use();
    }
}
