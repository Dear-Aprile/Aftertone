#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aftertone.EditorTools
{
    public static class SecondFloorShellBuilder
    {
        private const string MatFolder = "Assets/_Project/Art/Materials";

        [MenuItem("Aftertone/Layout/Build 2F Rooms & Stairwell Shell")]
        public static void BuildSecondFloorShell()
        {
            Transform stairsParent = FindByPath("02_WORLD/Building/Stairs_And_Doors");
            Transform rooms2FParent = FindByPath("02_WORLD/Building/2F_Rooms");

            if (stairsParent == null || rooms2FParent == null)
            {
                EditorUtility.DisplayDialog(
                    "표준 하이라키 필요",
                    "02_WORLD/Building/Stairs_And_Doors 또는 2F_Rooms 컨테이너가 없습니다.",
                    "확인");
                return;
            }

            bool hasExisting = stairsParent.Find("VS_Stairwell_1F_2F") != null ||
                               rooms2FParent.Find("VS_2F_GuestWing") != null;

            if (hasExisting)
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "2층 순환 루프 뼈대 업데이트",
                    "기존 2층/계단 뼈대만 삭제하고 넓은 ㅁ자 순환 복도로 다시 생성합니다.\n(문·옷장·아이템·조명은 유지됩니다)\n계속할까요?",
                    "업데이트",
                    "취소");
                if (!overwrite) return;
            }

            Material matFloor = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_LobbyTile.mat");
            Material matWall = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_WallPlaster.mat");
            Material matCeiling = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_Ceiling.mat");
            Material matWood = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_DarkWood.mat");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Build 2F Loop Wing & Stairwell Shell");

            Transform oldNorthWall = FindByPath("02_WORLD/Building/1F_Lobby/VS_Lobby_Shell/Corridor_Wall_North_End");
            if (oldNorthWall != null)
            {
                Undo.RecordObject(oldNorthWall.gameObject, "Open 1F Corridor North End");
                oldNorthWall.gameObject.SetActive(false);
            }

            DestroyChildIfExists(stairsParent, "VS_Stairwell_1F_2F");
            DestroyChildIfExists(rooms2FParent, "VS_2F_GuestWing");

            Transform stairShell = CreateContainer(stairsParent, "VS_Stairwell_1F_2F");
            Transform wingShell = CreateContainer(rooms2FParent, "VS_2F_GuestWing");

            // 1. 1층→2층 계단실 (동쪽 2층 계단 참 개방 → 동쪽 순환 복도 연결)
            CreateBox(stairShell, "Stair_SubFloor", new Vector3(3.2f, -0.1f, 24.8f), new Vector3(3.6f, 0.2f, 9.6f), matFloor, true, true);
            CreateBox(stairShell, "Stair_Ceiling", new Vector3(3.2f, 7.5f, 24.8f), new Vector3(3.6f, 0.2f, 9.6f), matCeiling, true, true);
            CreateBox(stairShell, "Stair_Wall_East_Lower", new Vector3(5.1f, 1.9f, 24.8f), new Vector3(0.2f, 3.8f, 9.6f), matWall, true, true);
            CreateBox(stairShell, "Stair_Wall_East_Upper", new Vector3(5.1f, 5.6f, 23.0f), new Vector3(0.2f, 3.6f, 6.0f), matWall, true, true);
            CreateBox(stairShell, "Stair_Wall_West", new Vector3(1.3f, 3.8f, 23.0f), new Vector3(0.2f, 7.6f, 6.0f), matWall, true, true);
            CreateBox(stairShell, "Stair_Wall_North", new Vector3(3.2f, 3.8f, 29.7f), new Vector3(4.0f, 7.6f, 0.2f), matWall, true, true);
            CreateBox(stairShell, "Stair_Landing_2F", new Vector3(3.2f, 3.7f, 27.8f), new Vector3(3.6f, 0.2f, 3.6f), matFloor, true, true);

            const int stepCount = 16;
            const float totalRise = 3.8f;
            const float totalRun = 6.0f;
            float rise = totalRise / stepCount;
            float run = totalRun / stepCount;

            for (int i = 0; i < stepCount; i++)
            {
                float h = (i + 1) * rise;
                float z = 20.0f + (i + 0.5f) * run;
                CreateBox(stairShell, $"Step_{i + 1:00}", new Vector3(3.2f, h * 0.5f, z), new Vector3(3.58f, h, run), matFloor, true, false);
            }

            GameObject ramp = new GameObject("Stair_SmoothRampCollider");
            Undo.RegisterCreatedObjectUndo(ramp, "Create Stair Ramp Collider");
            ramp.transform.SetParent(stairShell, false);
            float rampLen = Mathf.Sqrt(totalRun * totalRun + totalRise * totalRise);
            float pitchDeg = -Mathf.Atan2(totalRise, totalRun) * Mathf.Rad2Deg;
            ramp.transform.localRotation = Quaternion.Euler(pitchDeg, 0f, 0f);
            ramp.transform.localPosition = new Vector3(3.2f, totalRise * 0.5f, 20.0f + totalRun * 0.5f) + ramp.transform.up * -0.1f;
            BoxCollider rampCol = ramp.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(3.6f, 0.2f, rampLen);

            // 2. 2층 ㅁ자 순환 복도 바닥 & 천장 (폭 3.6m, 둘레 약 61m, 겹침 0)
            // 북쪽 복도 서편 (X: -12.6 ~ +1.4) + 동편 (X: +5.0 ~ +8.6)
            CreateBox(wingShell, "2F_NorthWest_Floor", new Vector3(-5.6f, 3.7f, 27.8f), new Vector3(14.0f, 0.2f, 3.6f), matFloor, true, true);
            CreateBox(wingShell, "2F_NorthWest_Ceiling", new Vector3(-5.6f, 7.5f, 27.8f), new Vector3(14.0f, 0.2f, 3.6f), matCeiling, true, true);
            CreateBox(wingShell, "2F_NorthEast_Floor", new Vector3(6.8f, 3.7f, 27.8f), new Vector3(3.6f, 0.2f, 3.6f), matFloor, true, true);
            CreateBox(wingShell, "2F_NorthEast_Ceiling", new Vector3(6.8f, 7.5f, 27.8f), new Vector3(3.6f, 0.2f, 3.6f), matCeiling, true, true);

            // 서쪽 연결 복도 (X: -12.6 ~ -9.0, Z: 20.0 ~ 26.0)
            CreateBox(wingShell, "2F_WestCorridor_Floor", new Vector3(-10.8f, 3.7f, 23.0f), new Vector3(3.6f, 0.2f, 6.0f), matFloor, true, true);
            CreateBox(wingShell, "2F_WestCorridor_Ceiling", new Vector3(-10.8f, 7.5f, 23.0f), new Vector3(3.6f, 0.2f, 6.0f), matCeiling, true, true);

            // 동쪽 연결 복도 (X: +5.0 ~ +8.6, Z: 20.0 ~ 26.0)
            CreateBox(wingShell, "2F_EastCorridor_Floor", new Vector3(6.8f, 3.7f, 23.0f), new Vector3(3.6f, 0.2f, 6.0f), matFloor, true, true);
            CreateBox(wingShell, "2F_EastCorridor_Ceiling", new Vector3(6.8f, 7.5f, 23.0f), new Vector3(3.6f, 0.2f, 6.0f), matCeiling, true, true);

            // 남쪽 순환 복도 (X: -12.6 ~ +8.6, Z: 16.4 ~ 20.0)
            CreateBox(wingShell, "2F_SouthCorridor_Floor", new Vector3(-2.0f, 3.7f, 18.2f), new Vector3(21.2f, 0.2f, 3.6f), matFloor, true, true);
            CreateBox(wingShell, "2F_SouthCorridor_Ceiling", new Vector3(-2.0f, 7.5f, 18.2f), new Vector3(21.2f, 0.2f, 3.6f), matCeiling, true, true);

            // 3. 2층 외벽 4면
            CreateBox(wingShell, "2F_OuterWall_NorthWest", new Vector3(-5.7f, 5.6f, 29.7f), new Vector3(14.0f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterWall_NorthEast", new Vector3(6.9f, 5.6f, 29.7f), new Vector3(3.6f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterWall_West", new Vector3(-12.7f, 5.6f, 23.0f), new Vector3(0.2f, 3.6f, 13.4f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterWall_East", new Vector3(8.7f, 5.6f, 23.0f), new Vector3(0.2f, 3.6f, 13.4f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterWall_South", new Vector3(-2.0f, 5.6f, 16.3f), new Vector3(21.4f, 3.6f, 0.2f), matWall, true, true);

            // 4. 중앙 코어 내벽 (201·202호 기존 좌표 100% 보존 + 남쪽 복도 분리)
            CreateBox(wingShell, "2F_CoreWall_South", new Vector3(-2.0f, 5.6f, 20.1f), new Vector3(14.2f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_CoreWall_West", new Vector3(-9.1f, 5.6f, 23.0f), new Vector3(0.2f, 3.6f, 6.0f), matWall, true, true);

            CreateBox(wingShell, "2F_SouthWall_East", new Vector3(0.6f, 5.6f, 25.9f), new Vector3(1.6f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_Header_201", new Vector3(-0.9f, 6.8f, 25.9f), new Vector3(1.4f, 1.2f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_SouthWall_Mid", new Vector3(-3.4f, 5.6f, 25.9f), new Vector3(3.6f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_Header_202", new Vector3(-5.9f, 6.8f, 25.9f), new Vector3(1.4f, 1.2f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_SouthWall_West", new Vector3(-7.8f, 5.6f, 25.9f), new Vector3(2.4f, 3.6f, 0.2f), matWall, true, true);

            // 201호 & 202호 내부 (기존과 동일)
            CreateBox(wingShell, "2F_Rooms_Floor", new Vector3(-3.9f, 3.7f, 23.5f), new Vector3(10.4f, 0.2f, 4.8f), matFloor, true, true);
            CreateBox(wingShell, "2F_Rooms_Ceiling", new Vector3(-3.9f, 7.5f, 23.5f), new Vector3(10.4f, 0.2f, 4.8f), matCeiling, true, true);
            CreateBox(wingShell, "2F_Rooms_Wall_South", new Vector3(-3.9f, 5.6f, 21.1f), new Vector3(10.4f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_Rooms_Divider_201_202", new Vector3(-3.3f, 5.6f, 23.5f), new Vector3(0.2f, 3.6f, 4.8f), matWall, true, true);

            // 객실 가구 & 남쪽 복도 휴게 테이블 (시선 엄폐용)
            CreateBox(wingShell, "Room201_Desk", new Vector3(-0.5f, 4.2f, 22.0f), new Vector3(1.6f, 0.8f, 0.75f), matWood, true, true);
            CreateBox(wingShell, "Room202_Table", new Vector3(-7.4f, 4.2f, 22.2f), new Vector3(1.5f, 0.8f, 0.9f), matWood, true, true);
            CreateBox(wingShell, "2F_SouthLounge_Table", new Vector3(-2.0f, 4.2f, 17.2f), new Vector3(1.8f, 0.8f, 0.8f), matWood, true, true);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[Aftertone] 2층 ㅁ자 순환 루프(둘레 ~61m) 건축 뼈대 업데이트 완료!");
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