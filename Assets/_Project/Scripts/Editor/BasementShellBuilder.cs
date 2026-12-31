#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aftertone.EditorTools
{
    public static class BasementShellBuilder
    {
        private const string MatFolder = "Assets/_Project/Art/Materials";

        [MenuItem("Aftertone/Layout/Build B1 Basement Utility Shell")]
        public static void BuildBasementShell()
        {
            Transform b1Parent = FindByPath("02_WORLD/Building/B1_Utility");
            Transform stairsParent = FindByPath("02_WORLD/Building/Stairs_And_Doors");

            if (b1Parent == null || stairsParent == null)
            {
                EditorUtility.DisplayDialog(
                    "표준 하이라키 필요",
                    "02_WORLD/Building 아래에 B1_Utility 및 Stairs_And_Doors 컨테이너가 필요합니다.",
                    "확인");
                return;
            }

            bool proceed = EditorUtility.DisplayDialog(
                "B1 지하 기계실 건축 뼈대 생성",
                "1층 서쪽 라운지에서 내려가는 계단과 B1 지하 기계실(천장고 2.9m)\n" +
                "[자재 창고 · 중앙 보일러실 · 발전기실 · 정비 통로 · 직원 탈의실]을 생성합니다.\n\n진행할까요?",
                "건축 실행",
                "취소");

            if (!proceed) return;

            Material matConcrete = EnsureLitMat("M_B1_ConcreteFloor", new Color(0.16f, 0.18f, 0.18f), 0.05f, 0.32f);
            Material matB1Wall = EnsureLitMat("M_B1_DampWall", new Color(0.20f, 0.23f, 0.22f), 0.04f, 0.22f);
            Material matCeiling = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_Ceiling.mat");
            Material matWall1F = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_WallPlaster.mat");
            Material matMetal = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_HotelMetal.mat");
            Material matWood = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_DarkWood.mat");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Build B1 Basement Utility Shell");

            // 1F 서쪽 라운지 서쪽 외벽과 임시 철문 마커 비활성화 (지하 계단실 개방)
            DisableIfExists("02_WORLD/Building/1F_Lobby/VS_1F_HotelExpansion/1F_Lounge_Wall_West");
            DisableIfExists("02_WORLD/Building/1F_Lobby/VS_1F_HotelExpansion/Prop_B1_IronDoorMarker");

            DestroyChildIfExists(stairsParent, "VS_Stairwell_1F_B1");
            DestroyChildIfExists(b1Parent, "VS_B1_UtilityShell");

            Transform stairShell = CreateContainer(stairsParent, "VS_Stairwell_1F_B1");
            Transform b1Shell = CreateContainer(b1Parent, "VS_B1_UtilityShell");

            // 1. 1F 서쪽 라운지 서쪽 벽 대체 (지하 철문 입구 Z: 1.3 ~ 2.7 개방)
            CreateBox(stairShell, "1F_LoungeWest_South", new Vector3(-12.7f, 1.8f, -0.35f), new Vector3(0.2f, 3.6f, 3.3f), matWall1F, true, true);
            CreateBox(stairShell, "1F_LoungeWest_B1Header", new Vector3(-12.7f, 3.0f, 2.0f), new Vector3(0.2f, 1.2f, 1.4f), matWall1F, true, true);
            CreateBox(stairShell, "1F_LoungeWest_North", new Vector3(-12.7f, 1.8f, 5.35f), new Vector3(0.2f, 3.6f, 5.3f), matWall1F, true, true);

            // 2. 1F → B1 하강 계단실 (X: -19.6 ~ -12.6, Z: 0.6 ~ 3.4, Y: 0.0 → -3.4)
            CreateBox(stairShell, "B1Stair_UpperLanding", new Vector3(-13.3f, -0.1f, 2.0f), new Vector3(1.4f, 0.2f, 2.8f), matConcrete, true, true);
            CreateBox(stairShell, "B1Stair_SubFloor", new Vector3(-16.1f, -3.5f, 2.0f), new Vector3(7.0f, 0.2f, 2.8f), matConcrete, true, true);
            CreateBox(stairShell, "B1Stair_Ceiling", new Vector3(-16.1f, 3.7f, 2.0f), new Vector3(7.0f, 0.2f, 2.8f), matCeiling, true, true);
            CreateBox(stairShell, "B1Stair_Wall_South", new Vector3(-16.1f, 0.1f, 0.5f), new Vector3(7.2f, 7.2f, 0.2f), matB1Wall, true, true);
            CreateBox(stairShell, "B1Stair_Wall_North", new Vector3(-16.1f, 0.1f, 3.5f), new Vector3(7.2f, 7.2f, 0.2f), matB1Wall, true, true);
            CreateBox(stairShell, "B1Stair_Wall_WestUpper", new Vector3(-19.7f, 1.65f, 2.0f), new Vector3(0.2f, 4.1f, 3.2f), matB1Wall, true, true);

            const int stepCount = 16;
            const float totalRun = 5.6f;
            const float totalDrop = 3.4f;
            float run = totalRun / stepCount;
            float drop = totalDrop / stepCount;

            for (int i = 0; i < stepCount; i++)
            {
                float topY = -(i + 1) * drop;
                float h = Mathf.Max(0.12f, topY - (-3.5f));
                float x = -14.0f - (i + 0.5f) * run;
                CreateBox(stairShell, $"B1Step_{i + 1:00}", new Vector3(x, -3.5f + h * 0.5f, 2.0f), new Vector3(run, h, 2.78f), matConcrete, true, false);
            }

            // 부드러운 하강용 Ramp 콜라이더 (NavMesh Physics Colliders 호환)
            GameObject ramp = new GameObject("B1Stair_SmoothRampCollider");
            Undo.RegisterCreatedObjectUndo(ramp, "Create B1 Stair Ramp Collider");
            ramp.transform.SetParent(stairShell, false);
            Vector3 rampDir = new Vector3(-totalRun, -totalDrop, 0f);
            float rampLen = rampDir.magnitude;
            ramp.transform.localRotation = Quaternion.LookRotation(rampDir.normalized, Vector3.up);
            ramp.transform.localPosition = new Vector3(-14.0f - totalRun * 0.5f, -totalDrop * 0.5f, 2.0f) - ramp.transform.up * 0.1f;
            BoxCollider rampCol = ramp.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(2.8f, 0.2f, rampLen);

            // 3. B1 바닥(top Y=-3.4) & 천장(bottom Y=-0.5, 천장고 2.9m) 4개 구역 (겹침 0)
            CreateSlabPair(b1Shell, "B1_WestHall", new Vector3(-21.2f, 0f, 3.3f), new Vector3(3.2f, 0.2f, 5.4f), matConcrete, matCeiling);
            CreateSlabPair(b1Shell, "B1_PipeCorridor", new Vector3(-11.7f, 0f, 4.8f), new Vector3(15.8f, 0.2f, 2.4f), matConcrete, matCeiling);
            CreateSlabPair(b1Shell, "B1_NorthWing", new Vector3(-13.3f, 0f, 10.0f), new Vector3(19.0f, 0.2f, 8.0f), matConcrete, matCeiling);
            CreateSlabPair(b1Shell, "B1_LockerRoom", new Vector3(-9.6f, 0f, 1.6f), new Vector3(5.6f, 0.2f, 4.0f), matConcrete, matCeiling);

            // 4. B1 외벽 (Y=-1.95, Height=3.1)
            CreateBox(b1Shell, "B1_OuterWall_West", new Vector3(-22.9f, -1.95f, 7.3f), new Vector3(0.2f, 3.1f, 13.6f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_OuterWall_North", new Vector3(-13.3f, -1.95f, 14.1f), new Vector3(19.2f, 3.1f, 0.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_OuterWall_East", new Vector3(-3.7f, -1.95f, 8.8f), new Vector3(0.2f, 3.1f, 10.6f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_WestHall_South", new Vector3(-21.2f, -1.95f, 0.5f), new Vector3(3.4f, 3.1f, 0.2f), matB1Wall, true, true);

            // 파이프 정비 통로 남쪽 벽 (직원 탈의실 입구 X: -10.3 ~ -8.9 개방)
            CreateBox(b1Shell, "B1_CorrSouth_West", new Vector3(-11.45f, -1.95f, 3.5f), new Vector3(2.3f, 3.1f, 0.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_Header_Locker", new Vector3(-9.6f, -0.75f, 3.5f), new Vector3(1.4f, 0.7f, 0.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_CorrSouth_East", new Vector3(-6.35f, -1.95f, 3.5f), new Vector3(5.1f, 3.1f, 0.2f), matB1Wall, true, true);

            // 직원 탈의실 3면 벽
            CreateBox(b1Shell, "B1_Locker_West", new Vector3(-12.5f, -1.95f, 1.6f), new Vector3(0.2f, 3.1f, 4.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_Locker_East", new Vector3(-6.7f, -1.95f, 1.6f), new Vector3(0.2f, 3.1f, 4.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_Locker_South", new Vector3(-9.6f, -1.95f, -0.5f), new Vector3(6.0f, 3.1f, 0.2f), matB1Wall, true, true);

            // 5. B1 북쪽 구역 칸막이 (Z=6.0: 창고·보일러실·발전기실 입구 개방)
            CreateBox(b1Shell, "B1_MidWall_Seg1", new Vector3(-22.35f, -1.95f, 6.0f), new Vector3(0.9f, 3.1f, 0.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_Header_Storage", new Vector3(-21.2f, -0.75f, 6.0f), new Vector3(1.4f, 0.7f, 0.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_MidWall_Seg2", new Vector3(-17.25f, -1.95f, 6.0f), new Vector3(6.5f, 3.1f, 0.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_Header_Boiler", new Vector3(-12.8f, -0.75f, 6.0f), new Vector3(2.4f, 0.7f, 0.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_MidWall_Seg3", new Vector3(-9.3f, -1.95f, 6.0f), new Vector3(4.6f, 3.1f, 0.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_Header_Generator", new Vector3(-6.3f, -0.75f, 6.0f), new Vector3(1.4f, 0.7f, 0.2f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_MidWall_Seg4", new Vector3(-4.7f, -1.95f, 6.0f), new Vector3(1.8f, 3.1f, 0.2f), matB1Wall, true, true);

            // 창고↔보일러실 (X=-16.8), 보일러실↔발전기실 (X=-8.8) 내부 연결 통로 (Z: 9.3~10.7 개방)
            CreateRoomDividerWithDoor(b1Shell, "B1_Div_StorageBoiler", -16.8f, matB1Wall);
            CreateRoomDividerWithDoor(b1Shell, "B1_Div_BoilerGen", -8.8f, matB1Wall);

            // 6. B1 핵심 건축 구조물 & 가구 (엄폐·아이템 거치용)
            // 보일러실 콘크리트 기둥 4개 + 중앙 대형 보일러 탱크
            CreateBox(b1Shell, "B1_Boiler_Pillar1", new Vector3(-14.8f, -1.95f, 8.1f), new Vector3(0.55f, 3.1f, 0.55f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_Boiler_Pillar2", new Vector3(-10.8f, -1.95f, 8.1f), new Vector3(0.55f, 3.1f, 0.55f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_Boiler_Pillar3", new Vector3(-14.8f, -1.95f, 11.9f), new Vector3(0.55f, 3.1f, 0.55f), matB1Wall, true, true);
            CreateBox(b1Shell, "B1_Boiler_Pillar4", new Vector3(-10.8f, -1.95f, 11.9f), new Vector3(0.55f, 3.1f, 0.55f), matB1Wall, true, true);
            CreateBox(b1Shell, "Prop_B1_BoilerTank", new Vector3(-12.8f, -2.35f, 10.0f), new Vector3(1.8f, 1.9f, 2.8f), matMetal, true, true);

            // 자재 창고 작업대 (윗면 Y = -2.60) & 선반
            CreateBox(b1Shell, "Prop_B1_StorageTable", new Vector3(-21.6f, -3.0f, 11.5f), new Vector3(1.4f, 0.8f, 2.2f), matWood, true, true);
            CreateBox(b1Shell, "Prop_B1_StorageShelf", new Vector3(-19.5f, -2.4f, 13.4f), new Vector3(3.2f, 2.0f, 0.7f), matMetal, true, true);

            // 직원 탈의실 벤치 (윗면 Y = -2.90) & 철제 락커 열
            CreateBox(b1Shell, "Prop_B1_LockerBench", new Vector3(-9.6f, -3.15f, 1.2f), new Vector3(2.2f, 0.5f, 0.7f), matWood, true, true);
            CreateBox(b1Shell, "Prop_B1_LockerRow", new Vector3(-9.6f, -2.35f, 0.0f), new Vector3(3.6f, 2.1f, 0.65f), matMetal, true, true);

            // 발전기실 콘크리트 받침대 (윗면 Y = -3.20)
            CreateBox(b1Shell, "Prop_B1_GeneratorPlinth", new Vector3(-5.2f, -3.3f, 11.0f), new Vector3(2.0f, 0.2f, 3.0f), matConcrete, true, true);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("<color=#6EE7B7>[Aftertone] B1 지하 기계실 & 1F→B1 계단 건축 뼈대 생성 완료! Building의 NavMeshSurface를 Bake하세요.</color>");
        }

        private static void CreateSlabPair(Transform parent, string prefix, Vector3 xzCenter, Vector3 scale, Material floorMat, Material ceilMat)
        {
            CreateBox(parent, prefix + "_Floor", new Vector3(xzCenter.x, -3.5f, xzCenter.z), scale, floorMat, true, true);
            CreateBox(parent, prefix + "_Ceiling", new Vector3(xzCenter.x, -0.4f, xzCenter.z), scale, ceilMat, true, true);
        }

        private static void CreateRoomDividerWithDoor(Transform parent, string prefix, float xPos, Material mat)
        {
            CreateBox(parent, prefix + "_South", new Vector3(xPos, -1.95f, 7.65f), new Vector3(0.2f, 3.1f, 3.3f), mat, true, true);
            CreateBox(parent, prefix + "_Header", new Vector3(xPos, -0.75f, 10.0f), new Vector3(0.2f, 0.7f, 1.4f), mat, true, true);
            CreateBox(parent, prefix + "_North", new Vector3(xPos, -1.95f, 12.35f), new Vector3(0.2f, 3.1f, 3.3f), mat, true, true);
        }

        private static Material EnsureLitMat(string name, Color col, float metallic, float smoothness)
        {
            if (!Directory.Exists(MatFolder)) { Directory.CreateDirectory(MatFolder); AssetDatabase.Refresh(); }
            string path = $"{MatFolder}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void DisableIfExists(string path)
        {
            Transform t = FindByPath(path);
            if (t != null && t.gameObject.activeSelf)
            {
                Undo.RecordObject(t.gameObject, $"Disable {t.name}");
                t.gameObject.SetActive(false);
            }
        }

        private static Transform FindByPath(string path)
        {
            string[] parts = path.Split('/');
            Scene scene = SceneManager.GetActiveScene();
            Transform current = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == parts[0]) { current = root.transform; break; }
            }
            if (current == null) return null;
            for (int i = 1; i < parts.Length; i++)
            {
                current = current.Find(parts[i]);
                if (current == null) return null;
            }
            return current;
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Undo.DestroyObjectImmediate(child.gameObject);
        }

        private static Transform CreateContainer(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool isStatic, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;

            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }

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
    }
}
#endif