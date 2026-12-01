using System.IO;
using UnityEditor;
using UnityEngine;

namespace Vessels.Editor
{
    /// <summary>Small helpers shared by the prototype builders.</summary>
    internal static class PrototypeAssetUtility
    {
        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private const string BaseColorProperty = "_BaseColor";
        private const string SmoothnessProperty = "_Smoothness";

        public static void EnsureFolder(string assetFolder)
        {
            Directory.CreateDirectory(assetFolder);
            AssetDatabase.Refresh();
        }

        /// <summary>Loads the asset at the path, or creates it with default values if missing.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            EnsureFolder(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Creates or updates a URP Lit material with the given colour.</summary>
        public static Material LitMaterial(string folder, string name, Color color, float smoothness)
        {
            var path = $"{folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                EnsureFolder(folder);
                material = new Material(Shader.Find(LitShaderName));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor(BaseColorProperty, color);
            material.SetFloat(SmoothnessProperty, smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new System.ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetReferences(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null || !property.isArray)
            {
                throw new System.ArgumentException($"{target.GetType().Name} has no serialized array '{field}'");
            }

            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static GameObject Child(string name, Transform parent, Vector3 localPosition)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, worldPositionStays: false);
            child.transform.localPosition = localPosition;
            return child;
        }

        /// <summary>A cube spanning <paramref name="min"/> to <paramref name="max"/> in the parent's space.</summary>
        public static GameObject Box(string name, Transform parent, Vector3 min, Vector3 max, Material material,
            bool collider = true)
        {
            var center = (min + max) * 0.5f;
            var size = max - min;
            return Box(name, parent, center, size, Quaternion.identity, material, collider);
        }

        public static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Quaternion rotation,
            Material material, bool collider = true)
        {
            return Primitive(PrimitiveType.Cube, name, parent, center, size, rotation, material, collider);
        }

        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 center,
            Vector3 scale, Quaternion rotation, Material material, bool collider = true)
        {
            var box = GameObject.CreatePrimitive(type);
            box.name = name;
            box.transform.SetParent(parent, worldPositionStays: false);
            box.transform.localPosition = center;
            box.transform.localRotation = rotation;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
            {
                Object.DestroyImmediate(box.GetComponent<Collider>());
            }

            return box;
        }

        public static Light PointLight(string name, Transform parent, Vector3 position, Color color, float range,
            float intensity)
        {
            var light = Child(name, parent, position).AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }
    }
}
