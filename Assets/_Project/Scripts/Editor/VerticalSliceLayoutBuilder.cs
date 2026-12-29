#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Aftertone.EditorTools
{
    public static class VerticalSliceLayoutBuilder
    {
        private const string MatFolder = "Assets/_Project/Art/Materials";

        [MenuItem("Aftertone/Layout/Build 1F Lobby & Control Room Shell")]
        public static void BuildFirstFloorShell()
        {
            Transform lobbyParent = FindByPath("02_WORLD/Building/1F_Lobby");
            Transform controlParent = FindByPath("02_WORLD/Building/1F_ControlRoom");

            if (lobbyParent == null || controlParent == null)
            {
                EditorUtility.DisplayDialog(
                    "표준 하이라키 필요",
                    "먼저 'Aftertone > Structure > Create Standard Hierarchy'를 실행해 주세요.",
                    "확인");
                return;
            }

            bool hasExisting = lobbyParent.Find("VS_Lobby_Shell") != null ||
                               controlParent.Find("VS_ControlRoom_Shell") != null;

            if (hasExisting)
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "기존 1층 구조 덮어쓰기 경고",
                    "이미 생성된 1층 로비/관리실 뼈대(VS_*_Shell)가 있습니다.\n기존 뼈대를 삭제하고 초기 수치로 다시 생성할까요?",
                    "덮어쓰기",
                    "취소");
                if (!overwrite) return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Build 1F Vertical Slice Shell");

            // 기본 PBR 베이스 머티리얼 확보 (이미 존재하면 사용자 수정본 유지)
            Material matFloor = EnsureUrpMaterial("M_Base_LobbyTile", new Color(0.16f, 0.17f, 0.19f), 0.72f, 0.05f, false);
            Material matWall = EnsureUrpMaterial("M_Base_WallPlaster", new Color(0.24f, 0.23f, 0.22f), 0.15f, 0.0f, false);
            Material matCeiling = EnsureUrpMaterial("M_Base_Ceiling", new Color(0.15f, 0.15f, 0.16f), 0.10f, 0.0f, false);
            Material matWood = EnsureUrpMaterial("M_Base_DarkWood", new Color(0.20f, 0.13f, 0.09f), 0.35f, 0.0f, false);
            Material matGlass = EnsureUrpMaterial("M_Base_ControlGlass", new Color(0.60f, 0.78f, 0.85f, 0.22f), 0.92f, 0.05f, true);

            // 기존 생성본 제거
            DestroyChildIfExists(lobbyParent, "VS_Lobby_Shell");
            DestroyChildIfExists(controlParent, "VS_ControlRoom_Shell");

            Transform lobbyShell = CreateContainer(lobbyParent, "VS_Lobby_Shell");
            Transform crShell = CreateContainer(controlParent, "VS_ControlRoom_Shell");

            // 1. 1층 로비 (10m x 10m, 천장고 3.6m)
            CreateBox(lobbyShell, "Lobby_Floor", new Vector3(0f, -0.1f, 3f), new Vector3(10f, 0.2f, 10f), matFloor, true);
            CreateBox(lobbyShell, "Lobby_Ceiling", new Vector3(0f, 3.7f, 3f), new Vector3(10f, 0.2f, 10f), matCeiling, true);
            CreateBox(lobbyShell, "Lobby_Wall_South_Shutter", new Vector3(0f, 1.8f, -2.1f), new Vector3(10.4f, 3.6f, 0.2f), matWall, true);
            CreateBox(lobbyShell, "Lobby_Wall_West", new Vector3(-5.1f, 1.8f, 3f), new Vector3(0.2f, 3.6f, 10f), matWall, true);
            CreateBox(lobbyShell, "Lobby_Wall_East", new Vector3(5.1f, 1.8f, 3f), new Vector3(0.2f, 3.6f, 10f), matWall, true);
            CreateBox(lobbyShell, "Lobby_FrontDesk", new Vector3(-2.0f, 0.55f, 5.2f), new Vector3(4.0f, 1.1f, 0.8f), matWood, true);

            // 2. 1층 주 복도 (폭 3.6m x 길이 12m, 천장고 3.6m)
            CreateBox(lobbyShell, "Corridor_Floor", new Vector3(3.2f, -0.1f, 14.0f), new Vector3(3.6f, 0.2f, 12.0f), matFloor, true);
            CreateBox(lobbyShell, "Corridor_Ceiling", new Vector3(3.2f, 3.7f, 14.0f), new Vector3(3.6f, 0.2f, 12.0f), matCeiling, true);
            CreateBox(lobbyShell, "Corridor_Wall_East", new Vector3(5.1f, 1.8f, 14.0f), new Vector3(0.2f, 3.6f, 12.0f), matWall, true);
            CreateBox(lobbyShell, "Corridor_Wall_West", new Vector3(1.3f, 1.8f, 16.5f), new Vector3(0.2f, 3.6f, 7.0f), matWall, true);
            CreateBox(lobbyShell, "Corridor_Wall_North_End", new Vector3(3.2f, 1.8f, 20.1f), new Vector3(4.0f, 3.6f, 0.2f), matWall, true);

            // 3. 중앙 관리실 (6.2m x 5.0m, 로비를 내려다보는 강화유리 + 복도 출입구 폭 1.4m)
            CreateBox(crShell, "CR_Floor", new Vector3(-1.8f, -0.1f, 10.5f), new Vector3(6.4f, 0.2f, 5.0f), matFloor, true);
            CreateBox(crShell, "CR_Ceiling", new Vector3(-1.8f, 3.7f, 10.5f), new Vector3(6.4f, 0.2f, 5.0f), matCeiling, true);
            CreateBox(crShell, "CR_Wall_West", new Vector3(-5.1f, 1.8f, 10.5f), new Vector3(0.2f, 3.6f, 5.0f), matWall, true);
            CreateBox(crShell, "CR_Wall_North", new Vector3(-1.8f, 1.8f, 13.1f), new Vector3(6.8f, 3.6f, 0.2f), matWall, true);

            // 남쪽 로비 관측 유리벽
            CreateBox(crShell, "CR_Wall_South_Bottom", new Vector3(-1.9f, 0.55f, 8.0f), new Vector3(6.2f, 1.1f, 0.2f), matWall, true);
            CreateBox(crShell, "CR_Wall_South_Top", new Vector3(-1.9f, 3.05f, 8.0f), new Vector3(6.2f, 1.1f, 0.2f), matWall, true);
            CreateBox(crShell, "CR_Glass_South", new Vector3(-1.9f, 1.8f, 8.0f), new Vector3(6.2f, 1.4f, 0.05f), matGlass, false);

            // 동쪽 복도 연결 출입구 (Z: 9.0 ~ 10.4, 폭 1.4m, 높이 2.4m)
            CreateBox(crShell, "CR_Wall_East_South", new Vector3(1.3f, 1.8f, 8.5f), new Vector3(0.2f, 3.6f, 1.0f), matWall, true);
            CreateBox(crShell, "CR_Wall_East_Header", new Vector3(1.3f, 3.0f, 9.7f), new Vector3(0.2f, 1.2f, 1.4f), matWall, true);
            CreateBox(crShell, "CR_Wall_East_North", new Vector3(1.3f, 1.8f, 11.7f), new Vector3(0.2f, 3.6f, 2.6f), matWall, true);

            // CCTV 콘솔 데스크 (유리창을 통해 로비를 바라보는 방향)
            CreateBox(crShell, "CR_CCTVDesk", new Vector3(-2.0f, 0.4f, 9.2f), new Vector3(2.6f, 0.8f, 0.85f), matWood, true);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[Aftertone] 1층 로비·복도·중앙 관리실 뼈대 및 베이스 머티리얼 생성 완료.");
        }

        private static Transform FindByPath(string path)
        {
            string[] parts = path.Split('/');
            Scene scene = SceneManager.GetActiveScene();
            Transform current = null;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == parts[0])
                {
                    current = root.transform;
                    break;
                }
            }
            if (current == null) return null;

            for (int i = 1; i < parts.Length; i++)
            {
                current = current.Find(parts[i]);
                if (current == null) return null;
            }
            return current;
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);
        }

        private static Transform CreateContainer(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool isStatic)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;

            if (mat != null)
            {
                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = mat;
            }

            if (isStatic)
            {
                GameObjectUtility.SetStaticEditorFlags(
                    go,
                    StaticEditorFlags.ContributeGI |
                    StaticEditorFlags.ReflectionProbeStatic |
                    StaticEditorFlags.OccluderStatic |
                    StaticEditorFlags.OccludeeStatic);
            }
        }

        private static Material EnsureUrpMaterial(string matName, Color baseColor, float smoothness, float metallic, bool transparent)
        {
            if (!Directory.Exists(MatFolder))
            {
                Directory.CreateDirectory(MatFolder);
                AssetDatabase.Refresh();
            }

            string assetPath = $"{MatFolder}/{matName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null) return existing;

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return null;

            Material mat = new Material(urpLit);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }

            AssetDatabase.CreateAsset(mat, assetPath);
            AssetDatabase.SaveAssets();
            return mat;
        }
    }
}
#endif