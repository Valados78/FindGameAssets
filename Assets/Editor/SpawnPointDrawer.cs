using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(SpawnPoint))]
public sealed class SpawnPointDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property,GUIContent label) => EditorGUIUtility.singleLineHeight * 2 + 2;

    public override void OnGUI(Rect rect,SerializedProperty property,GUIContent label)
    {
        EditorGUI.BeginProperty(rect,label,property);
        var x=property.FindPropertyRelative("x");
        var y=property.FindPropertyRelative("y");
        rect.height=EditorGUIUtility.singleLineHeight;
        EditorGUI.BeginChangeCheck();
        var coordinates=EditorGUI.Vector2Field(rect,label,new Vector2(x.floatValue,y.floatValue));
        if(EditorGUI.EndChangeCheck()) { x.floatValue=coordinates.x; y.floatValue=coordinates.y; }
        rect.y+=EditorGUIUtility.singleLineHeight+2;
        EditorGUI.PropertyField(rect,property.FindPropertyRelative("flag"),new GUIContent("Flag"));
        EditorGUI.EndProperty();
    }
}
