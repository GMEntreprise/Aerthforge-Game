using System;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Aetherforge.EditorTools
{
    /// <summary>Assigns serialized fields by name and fails loudly when a field has been renamed.</summary>
    internal static class Wiring
    {
        public static T Wire<T>(T target, params (string field, object value)[] fields) where T : Object
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, object value) in fields)
            {
                SerializedProperty property = serialized.FindProperty(field) ?? throw new InvalidOperationException(target.GetType().Name + " has no field " + field);
                Assign(property, value);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return target;
        }

        private static void Assign(SerializedProperty property, object value)
        {
            switch (value)
            {
                case null: throw new ArgumentNullException(property.propertyPath);
                case Array items:
                    property.arraySize = items.Length;
                    for (int i = 0; i < items.Length; i++) Assign(property.GetArrayElementAtIndex(i), items.GetValue(i));
                    break;
                case Object reference: property.objectReferenceValue = reference; break;
                case string text: property.stringValue = text; break;
                case bool flag: property.boolValue = flag; break;
                case int number when property.propertyType == SerializedPropertyType.Boolean: property.boolValue = number != 0; break;
                case int number: property.intValue = number; break;
                case float number: property.floatValue = number; break;
                case UnityEngine.Vector3 vector: property.vector3Value = vector; break;
                case UnityEngine.Quaternion rotation: property.quaternionValue = rotation; break;
                default: throw new NotSupportedException(value.GetType().Name);
            }
        }
    }
}
