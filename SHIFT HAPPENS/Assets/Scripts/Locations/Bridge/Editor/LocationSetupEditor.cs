using ShiftHappens.Locations.Editor;
using ShiftHappens.Locations.Unity;
using UnityEditor;

[CustomEditor(typeof(LocationSetup))]
public class LocationSetupEditor : UnityEditor.Editor
{
    private readonly LocationBakeInspector bakeInspector = new LocationBakeInspector();

    private void OnEnable() => bakeInspector.RefreshTypes();

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        bakeInspector.Draw(target as ILocationSetupTarget);
    }
}
