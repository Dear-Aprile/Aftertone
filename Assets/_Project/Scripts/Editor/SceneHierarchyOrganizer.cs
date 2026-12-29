#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aftertone.EditorTools
{
    public static class SceneHierarchyOrganizer
    {
        [MenuItem("Aftertone/Structure/Create Standard Hierarchy")]
        public static void CreateStandardHierarchy()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid()) return;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Create Standard Hierarchy");

            EnsureRoot("00_MANAGERS");

            Transform lighting = EnsureRoot("01_LIGHTING_AND_VOLUMES");
            EnsureChild(lighting, "Global_Lights");
            EnsureChild(lighting, "Local_Lights");
            EnsureChild(lighting, "Volumes_And_Probes");

            Transform world = EnsureRoot("02_WORLD");
            Transform building = EnsureChild(world, "Building");
            EnsureChild(building, "1F_Lobby");
            EnsureChild(building, "1F_ControlRoom");
            EnsureChild(building, "2F_Rooms");
            EnsureChild(building, "B1_Utility");
            EnsureChild(building, "3F_Office");
            EnsureChild(building, "Stairs_And_Doors");
            EnsureChild(world, "Props_Static");
            EnsureChild(world, "Interactables");

            Transform entities = EnsureRoot("03_ENTITIES");
            EnsureChild(entities, "Ghosts");
            EnsureChild(entities, "Triggers_And_Events");

            EnsureRoot("04_PLAYER");

            Transform audio = EnsureRoot("05_AUDIO");
            EnsureChild(audio, "Ambience");
            EnsureChild(audio, "SFX_3D");

            Transform ui = EnsureRoot("06_UI");
            EnsureChild(ui, "HUD");
            EnsureChild(ui, "Menus");

            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log("[Aftertone] 표준 하이라키 구조 생성 완료.");
        }

        private static Transform EnsureRoot(string rootName)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            foreach (GameObject rootObj in activeScene.GetRootGameObjects())
            {
                if (rootObj.name == rootName)
                {
                    ResetTransform(rootObj.transform);
                    return rootObj.transform;
                }
            }

            GameObject go = new GameObject(rootName);
            Undo.RegisterCreatedObjectUndo(go, $"Create {rootName}");
            ResetTransform(go.transform);
            return go.transform;
        }

        private static Transform EnsureChild(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
            {
                ResetTransform(existing);
                return existing;
            }

            GameObject go = new GameObject(childName);
            Undo.RegisterCreatedObjectUndo(go, $"Create {childName}");
            go.transform.SetParent(parent, false);
            ResetTransform(go.transform);
            return go.transform;
        }

        private static void ResetTransform(Transform target)
        {
            target.localPosition = Vector3.zero;
            target.localRotation = Quaternion.identity;
            target.localScale = Vector3.one;
        }
    }
}
#endif