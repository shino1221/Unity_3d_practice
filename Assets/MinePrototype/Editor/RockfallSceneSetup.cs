using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MinePrototype.Editor
{
    /// <summary>Builds the initial rockfall encounters in the main mine scene.</summary>
    public static class RockfallSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/MinePrototype.unity";
        private const string RootName = "Rockfall Encounters";
        private const string PointedMeshPath = "Assets/MinePrototype/Art/RockfallPointedMesh.asset";
        private static readonly float[] EncounterZ = { 5f, 13f, 21f };

        [MenuItem("ABYSS RESCUE/Install Rockfall Encounters")]
        public static void Install()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Stop Play Mode before installing encounters.");

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var warningMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/MinePrototype/Art/SafetyYellow.mat");
            var rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MinePrototype/Prefabs/BreakableRock.prefab");
            var sourceMesh = rockPrefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            var sourceMaterial = rockPrefab.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            var pointedMesh = GetOrCreatePointedMesh(sourceMesh);

            var root = GameObject.Find(RootName);
            if (root == null)
            {
                root = new GameObject(RootName);
                for (int i = 0; i < EncounterZ.Length; i++)
                    CreateEncounter(root.transform, warningMaterial, i + 1, EncounterZ[i]);
            }

            foreach (Transform child in root.transform)
                if (child.name.StartsWith("Falling Rock "))
                    ApplyRockAppearance(child.gameObject, pointedMesh, sourceMaterial);

            var player = Object.FindFirstObjectByType<Player>();
            if (player != null) EnsureFeedback(player);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the main mine scene.");
            Debug.Log("Installed rockfall damage feedback in the main mine scene.");
        }

        // UI와 음원은 저장된 프리팹을 연결합니다. 게임 실행 중 생성하지 않습니다.
        public static void EnsureFeedback(Player player)
        {
            var feedback = player.GetComponent<DamageFeedback>();
            if (feedback == null) feedback = player.gameObject.AddComponent<DamageFeedback>();
            var data = new SerializedObject(feedback);
            if (data.FindProperty("vignette").objectReferenceValue != null) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MinePrototype/Prefabs/DamageVignette.prefab");
            var overlay = (GameObject)PrefabUtility.InstantiatePrefab(prefab, player.gameObject.scene);
            overlay.transform.SetParent(player.transform.parent, false);
            data.FindProperty("vignette").objectReferenceValue = overlay.GetComponent<UnityEngine.UI.Image>();
            data.FindProperty("impactAudio").objectReferenceValue = overlay.GetComponent<AudioSource>();
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateEncounter(Transform parent, Material warningMaterial, int number, float z)
        {
            var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = $"Falling Rock {number}";
            rock.transform.SetParent(parent, true);
            rock.transform.position = new Vector3(0f, 3.45f, z);
            rock.transform.localScale = Vector3.one * 0.8f;
            rock.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/MinePrototype/Art/Rock.mat");
            var body = rock.AddComponent<Rigidbody>();
            body.mass = 3f;
            body.isKinematic = true;
            var hazard = rock.AddComponent<RockfallHazard>();
            var hazardData = new SerializedObject(hazard);
            hazardData.FindProperty("triggerDistance").floatValue = 3.5f;
            hazardData.FindProperty("warningSeconds").floatValue = 0.8f;
            hazardData.FindProperty("fallSpeed").floatValue = 7f;

            var warning = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            warning.name = $"Impact Warning {number}";
            warning.transform.SetParent(parent, true);
            warning.transform.position = new Vector3(0f, 0.025f, z);
            warning.transform.localScale = new Vector3(1.8f, 0.025f, 1.8f);
            warning.GetComponent<Renderer>().sharedMaterial = warningMaterial;
            Object.DestroyImmediate(warning.GetComponent<Collider>());
            warning.SetActive(false);
            hazardData.FindProperty("warningIndicator").objectReferenceValue = warning;
            hazardData.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplyRockAppearance(GameObject rock, Mesh mesh, Material material)
        {
            var filter = rock.GetComponent<MeshFilter>();
            if (filter == null) filter = rock.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = rock.GetComponent<MeshRenderer>();
            if (renderer == null) renderer = rock.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            var sphere = rock.GetComponent<SphereCollider>();
            var meshCollider = rock.GetComponent<MeshCollider>();
            if (meshCollider == null) meshCollider = rock.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = mesh;
            meshCollider.convex = true;
            if (sphere != null) Object.DestroyImmediate(sphere);

            // The model is intentionally smaller than its full-sized mining prop counterpart.
            rock.transform.localScale = Vector3.one * 0.48f;
            rock.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);

            // Match the scene encounters to the shorter, still-visible dodge window.
            var hazard = rock.GetComponent<RockfallHazard>();
            var hazardData = new SerializedObject(hazard);
            hazardData.FindProperty("warningSeconds").floatValue = 0.8f;
            hazardData.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Mesh GetOrCreatePointedMesh(Mesh source)
        {
            var pointed = AssetDatabase.LoadAssetAtPath<Mesh>(PointedMeshPath);
            if (pointed != null) return pointed;

            pointed = Object.Instantiate(source);
            pointed.name = "RockfallPointedMesh";
            var vertices = pointed.vertices;
            var bounds = pointed.bounds;
            float height = Mathf.Max(0.0001f, bounds.size.y);
            for (int i = 0; i < vertices.Length; i++)
            {
                float vertical = Mathf.Clamp01((vertices[i].y - bounds.min.y) / height);
                float taper = Mathf.Lerp(1f, 0.08f, vertical * vertical);
                vertices[i].x = bounds.center.x + (vertices[i].x - bounds.center.x) * taper;
                vertices[i].z = bounds.center.z + (vertices[i].z - bounds.center.z) * taper;
            }

            pointed.vertices = vertices;
            pointed.RecalculateBounds();
            pointed.RecalculateNormals();
            AssetDatabase.CreateAsset(pointed, PointedMeshPath);
            AssetDatabase.SaveAssets();
            return pointed;
        }
    }
}
