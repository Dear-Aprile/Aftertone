#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aftertone.EditorTools
{
    public static class HotelExpansionShellBuilder
    {
        private const string MatFolder = "Assets/_Project/Art/Materials";

        [MenuItem("Aftertone/Layout/Build 1F & 2F Full Residence Hotel Shell")]
        public static void BuildFullHotelShell()
        {
            Transform lobbyParent = FindByPath("02_WORLD/Building/1F_Lobby");
            Transform stairsParent = FindByPath("02_WORLD/Building/Stairs_And_Doors");
            Transform rooms2FParent = FindByPath("02_WORLD/Building/2F_Rooms");

            if (lobbyParent == null || stairsParent == null || rooms2FParent == null)
            {
                EditorUtility.DisplayDialog(
                    "표준 하이라키 필요",
                    "02_WORLD/Building 아래 1F_Lobby, Stairs_And_Doors, 2F_Rooms가 필요합니다.",
                    "확인");
                return;
            }

            bool proceed = EditorUtility.DisplayDialog(
                "세화관 1·2층 레지던스 호텔 확장",
                "기존 프런트·관리실·201/202호 아이템은 유지한 채 다음 공간을 생성합니다:\n\n" +
                "[1층] 서쪽 라운지·공용 화장실(칸막이 3칸)·청소도구함·엘리베이터 홀\n" +
                "[2층] 중앙 린넨실 지름길·코인 세탁실·203↔204 커넥팅 룸·공용 화장실\n\n계속할까요?",
                "건축 실행",
                "취소");

            if (!proceed) return;

            Material matFloor = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_LobbyTile.mat");
            Material matWall = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_WallPlaster.mat");
            Material matCeiling = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_Ceiling.mat");
            Material matWood = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/M_Base_DarkWood.mat");
            Material matRestroomTile = EnsureLitMat("M_Base_RestroomTile", new Color(0.20f, 0.24f, 0.25f), 0.05f, 0.65f);
            Material matMetal = EnsureLitMat("M_Base_HotelMetal", new Color(0.18f, 0.20f, 0.22f), 0.72f, 0.45f);
            Material matAppliance = EnsureLitMat("M_Base_Appliance", new Color(0.55f, 0.58f, 0.60f), 0.25f, 0.42f);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Build 1F & 2F Residence Hotel Expansion");

            // 1층 기존 외벽 중 확장에 막히는 벽 3곳만 비활성화 (비파괴)
            DisableIfExists("02_WORLD/Building/1F_Lobby/VS_Lobby_Shell/Lobby_Wall_West");
            DisableIfExists("02_WORLD/Building/1F_Lobby/VS_Lobby_Shell/Corridor_Wall_East");
            DisableIfExists("02_WORLD/Building/1F_Lobby/VS_Lobby_Shell/Corridor_Wall_North_End");

            DestroyChildIfExists(lobbyParent, "VS_1F_HotelExpansion");
            DestroyChildIfExists(stairsParent, "VS_Stairwell_1F_2F");
            DestroyChildIfExists(rooms2FParent, "VS_2F_GuestWing");

            Transform exp1F = CreateContainer(lobbyParent, "VS_1F_HotelExpansion");
            Transform stairShell = CreateContainer(stairsParent, "VS_Stairwell_1F_2F");
            Transform wing2F = CreateContainer(rooms2FParent, "VS_2F_GuestWing");

            BuildFirstFloorExpansion(exp1F, matFloor, matWall, matCeiling, matWood, matRestroomTile, matMetal, matAppliance);
            BuildStairwell(stairShell, matFloor, matWall, matCeiling);
            BuildSecondFloorFullWing(wing2F, matFloor, matWall, matCeiling, matWood, matRestroomTile, matMetal, matAppliance);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("<color=#6EE7B7>[Aftertone] 세화관 1·2층 레지던스 호텔 전체 확장 완료! Building의 NavMeshSurface를 Bake하세요.</color>");
        }

        private static void BuildFirstFloorExpansion(
            Transform parent, Material matFloor, Material matWall, Material matCeiling,
            Material matWood, Material matTile, Material matMetal, Material matApp)
        {
            // A. 로비 서쪽 벽 대체 (폭 3.2m 라운지 아치 통로 개방: Z 0.4 ~ 3.6)
            CreateBox(parent, "1F_LobbyWest_South", new Vector3(-5.1f, 1.8f, -0.8f), new Vector3(0.2f, 3.6f, 2.4f), matWall, true, true);
            CreateBox(parent, "1F_LobbyWest_Header", new Vector3(-5.1f, 3.2f, 2.0f), new Vector3(0.2f, 0.8f, 3.2f), matWall, true, true);
            CreateBox(parent, "1F_LobbyWest_North", new Vector3(-5.1f, 1.8f, 5.8f), new Vector3(0.2f, 3.6f, 4.4f), matWall, true, true);

            // B. 1층 서쪽 라운지 & 자판기 코너 (X: -12.6 ~ -5.0, Z: -2.0 ~ +8.0)
            CreateBox(parent, "1F_Lounge_Floor", new Vector3(-8.8f, -0.1f, 3.0f), new Vector3(7.6f, 0.2f, 10.0f), matFloor, true, true);
            CreateBox(parent, "1F_Lounge_Ceiling", new Vector3(-8.8f, 3.7f, 3.0f), new Vector3(7.6f, 0.2f, 10.0f), matCeiling, true, true);
            CreateBox(parent, "1F_Lounge_Wall_South", new Vector3(-8.85f, 1.8f, -2.1f), new Vector3(7.7f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(parent, "1F_Lounge_Wall_West", new Vector3(-12.7f, 1.8f, 3.0f), new Vector3(0.2f, 3.6f, 10.0f), matWall, true, true);

            // 라운지 북쪽 벽 (1층 공용 화장실 입구 X: -9.6 ~ -8.2 개방)
            CreateBox(parent, "1F_LoungeNorth_West", new Vector3(-11.1f, 1.8f, 8.0f), new Vector3(3.0f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(parent, "1F_LoungeNorth_Header", new Vector3(-8.9f, 3.0f, 8.0f), new Vector3(1.4f, 1.2f, 0.2f), matWall, true, true);
            CreateBox(parent, "1F_LoungeNorth_East", new Vector3(-6.6f, 1.8f, 8.0f), new Vector3(3.2f, 3.6f, 0.2f), matWall, true, true);

            // 라운지 소품 (소파·테이블·자판기·향후 B1 지하 계단 철문 프레임)
            CreateBox(parent, "Prop_LoungeSofa_1", new Vector3(-8.8f, 0.35f, -0.8f), new Vector3(2.8f, 0.7f, 0.9f), matWood, true, true);
            CreateBox(parent, "Prop_LoungeTable", new Vector3(-8.8f, 0.24f, 0.8f), new Vector3(1.6f, 0.48f, 0.8f), matWood, true, true);
            CreateBox(parent, "Prop_VendingMachine", new Vector3(-12.0f, 1.0f, 6.2f), new Vector3(0.95f, 2.0f, 1.1f), matMetal, true, true);
            CreateBox(parent, "Prop_B1_IronDoorMarker", new Vector3(-12.56f, 1.2f, 2.0f), new Vector3(0.10f, 2.4f, 1.4f), matMetal, true, true);

            // C. 1층 공용 화장실 (X: -12.6 ~ -5.0, Z: 8.0 ~ 13.0)
            CreateBox(parent, "1F_Restroom_Floor", new Vector3(-8.8f, -0.1f, 10.5f), new Vector3(7.6f, 0.2f, 5.0f), matTile, true, true);
            CreateBox(parent, "1F_Restroom_Ceiling", new Vector3(-8.8f, 3.7f, 10.5f), new Vector3(7.6f, 0.2f, 5.0f), matCeiling, true, true);
            CreateBox(parent, "1F_Restroom_Wall_North", new Vector3(-8.85f, 1.8f, 13.1f), new Vector3(7.7f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(parent, "1F_Restroom_Wall_West", new Vector3(-12.7f, 1.8f, 10.5f), new Vector3(0.2f, 3.6f, 5.0f), matWall, true, true);

            // 화장실 칸막이 3칸 + 세면대 카운터
            CreateBox(parent, "1F_Stall_Div1", new Vector3(-11.0f, 1.15f, 12.15f), new Vector3(0.08f, 2.1f, 1.7f), matWood, true, true);
            CreateBox(parent, "1F_Stall_Div2", new Vector3(-9.6f, 1.15f, 12.15f), new Vector3(0.08f, 2.1f, 1.7f), matWood, true, true);
            CreateBox(parent, "1F_Stall_Div3", new Vector3(-8.2f, 1.15f, 12.15f), new Vector3(0.08f, 2.1f, 1.7f), matWood, true, true);
            CreateBox(parent, "1F_Restroom_SinkCounter", new Vector3(-5.55f, 0.45f, 10.5f), new Vector3(0.75f, 0.9f, 3.2f), matApp, true, true);

            // D. 1층 주 복도 동쪽 벽 대체 (청소도구함 Z 9.2~10.6, 엘리베이터 홀 Z 14.0~16.6 개방)
            CreateBox(parent, "1F_CorridorEast_Seg1", new Vector3(5.1f, 1.8f, 8.6f), new Vector3(0.2f, 3.6f, 1.2f), matWall, true, true);
            CreateBox(parent, "1F_CorridorEast_JanitorHeader", new Vector3(5.1f, 3.0f, 9.9f), new Vector3(0.2f, 1.2f, 1.4f), matWall, true, true);
            CreateBox(parent, "1F_CorridorEast_Seg2", new Vector3(5.1f, 1.8f, 12.3f), new Vector3(0.2f, 3.6f, 3.4f), matWall, true, true);
            CreateBox(parent, "1F_CorridorEast_ElevHeader", new Vector3(5.1f, 3.1f, 15.3f), new Vector3(0.2f, 1.0f, 2.6f), matWall, true, true);
            CreateBox(parent, "1F_CorridorEast_Seg3", new Vector3(5.1f, 1.8f, 18.3f), new Vector3(0.2f, 3.6f, 3.4f), matWall, true, true);

            // E. 1층 청소도구함 (X: 5.0 ~ 8.4, Z: 8.0 ~ 12.0)
            CreateBox(parent, "1F_Janitor_Floor", new Vector3(6.7f, -0.1f, 10.0f), new Vector3(3.4f, 0.2f, 4.0f), matTile, true, true);
            CreateBox(parent, "1F_Janitor_Ceiling", new Vector3(6.7f, 3.7f, 10.0f), new Vector3(3.4f, 0.2f, 4.0f), matCeiling, true, true);
            CreateBox(parent, "1F_Janitor_Wall_South", new Vector3(6.7f, 1.8f, 7.9f), new Vector3(3.6f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(parent, "1F_Janitor_Wall_North", new Vector3(6.7f, 1.8f, 12.1f), new Vector3(3.6f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(parent, "1F_Janitor_Wall_East", new Vector3(8.5f, 1.8f, 10.0f), new Vector3(0.2f, 3.6f, 4.2f), matWall, true, true);
            CreateBox(parent, "Prop_JanitorShelf", new Vector3(8.0f, 0.9f, 10.0f), new Vector3(0.65f, 1.8f, 2.4f), matMetal, true, true);

            // F. 1층 고장 난 엘리베이터 홀 (X: 5.0 ~ 7.8, Z: 13.5 ~ 17.1, 40cm 틈새 승강로)
            CreateBox(parent, "1F_Elev_Floor", new Vector3(6.4f, -0.1f, 15.3f), new Vector3(2.8f, 0.2f, 3.6f), matFloor, true, true);
            CreateBox(parent, "1F_Elev_Ceiling", new Vector3(6.4f, 3.7f, 15.3f), new Vector3(2.8f, 0.2f, 3.6f), matCeiling, true, true);
            CreateBox(parent, "1F_Elev_Wall_South", new Vector3(6.4f, 1.8f, 13.4f), new Vector3(3.0f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(parent, "1F_Elev_Wall_North", new Vector3(6.4f, 1.8f, 17.2f), new Vector3(3.0f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(parent, "1F_Elev_ShaftBack", new Vector3(7.9f, 1.8f, 15.3f), new Vector3(0.2f, 3.6f, 3.8f), matCeiling, true, true);
            CreateBox(parent, "1F_Elev_DoorLeft", new Vector3(6.5f, 1.3f, 14.35f), new Vector3(0.08f, 2.6f, 1.5f), matMetal, true, true);
            CreateBox(parent, "1F_Elev_DoorRight", new Vector3(6.5f, 1.3f, 16.25f), new Vector3(0.08f, 2.6f, 1.5f), matMetal, true, true);
            CreateBox(parent, "1F_Elev_DoorHeader", new Vector3(6.5f, 3.1f, 15.3f), new Vector3(0.12f, 1.0f, 3.6f), matMetal, true, true);
        }

        private static void BuildStairwell(Transform stairShell, Material matFloor, Material matWall, Material matCeiling)
        {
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
        }

        private static void BuildSecondFloorFullWing(
            Transform wingShell, Material matFloor, Material matWall, Material matCeiling,
            Material matWood, Material matTile, Material matMetal, Material matApp)
        {
            // 1. 2층 ㅁ자 순환 복도 바닥 & 천장
            CreateBox(wingShell, "2F_NorthWest_Floor", new Vector3(-5.6f, 3.7f, 27.8f), new Vector3(14.0f, 0.2f, 3.6f), matFloor, true, true);
            CreateBox(wingShell, "2F_NorthWest_Ceiling", new Vector3(-5.6f, 7.5f, 27.8f), new Vector3(14.0f, 0.2f, 3.6f), matCeiling, true, true);
            CreateBox(wingShell, "2F_NorthEast_Floor", new Vector3(6.8f, 3.7f, 27.8f), new Vector3(3.6f, 0.2f, 3.6f), matFloor, true, true);
            CreateBox(wingShell, "2F_NorthEast_Ceiling", new Vector3(6.8f, 7.5f, 27.8f), new Vector3(3.6f, 0.2f, 3.6f), matCeiling, true, true);
            CreateBox(wingShell, "2F_WestCorridor_Floor", new Vector3(-10.8f, 3.7f, 23.0f), new Vector3(3.6f, 0.2f, 6.0f), matFloor, true, true);
            CreateBox(wingShell, "2F_WestCorridor_Ceiling", new Vector3(-10.8f, 7.5f, 23.0f), new Vector3(3.6f, 0.2f, 6.0f), matCeiling, true, true);
            CreateBox(wingShell, "2F_EastCorridor_Floor", new Vector3(6.8f, 3.7f, 23.0f), new Vector3(3.6f, 0.2f, 6.0f), matFloor, true, true);
            CreateBox(wingShell, "2F_EastCorridor_Ceiling", new Vector3(6.8f, 7.5f, 23.0f), new Vector3(3.6f, 0.2f, 6.0f), matCeiling, true, true);
            CreateBox(wingShell, "2F_SouthCorridor_Floor", new Vector3(-2.0f, 3.7f, 18.2f), new Vector3(21.2f, 0.2f, 3.6f), matFloor, true, true);
            CreateBox(wingShell, "2F_SouthCorridor_Ceiling", new Vector3(-2.0f, 7.5f, 18.2f), new Vector3(21.2f, 0.2f, 3.6f), matCeiling, true, true);

            // 2. 2층 외벽 (세탁실·203/204호·남쪽 공용 화장실 입구 개방)
            CreateBox(wingShell, "2F_OuterWall_NorthWest", new Vector3(-5.7f, 5.6f, 29.7f), new Vector3(14.0f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterWall_NorthEast", new Vector3(6.9f, 5.6f, 29.7f), new Vector3(3.6f, 3.6f, 0.2f), matWall, true, true);

            // 서쪽 외벽 (코인 세탁실 입구 Z 22.3 ~ 23.7 개방)
            CreateBox(wingShell, "2F_OuterWest_South", new Vector3(-12.7f, 5.6f, 19.3f), new Vector3(0.2f, 3.6f, 6.0f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterWest_LaundryHeader", new Vector3(-12.7f, 6.8f, 23.0f), new Vector3(0.2f, 1.2f, 1.4f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterWest_North", new Vector3(-12.7f, 5.6f, 26.7f), new Vector3(0.2f, 3.6f, 6.0f), matWall, true, true);

            // 동쪽 외벽 (204호 Z 19.6~21.0, 203호 Z 24.6~26.0 개방)
            CreateBox(wingShell, "2F_OuterEast_Seg1", new Vector3(8.7f, 5.6f, 17.95f), new Vector3(0.2f, 3.6f, 3.3f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterEast_Header204", new Vector3(8.7f, 6.8f, 20.3f), new Vector3(0.2f, 1.2f, 1.4f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterEast_Seg2", new Vector3(8.7f, 5.6f, 22.8f), new Vector3(0.2f, 3.6f, 3.6f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterEast_Header203", new Vector3(8.7f, 6.8f, 25.3f), new Vector3(0.2f, 1.2f, 1.4f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterEast_Seg3", new Vector3(8.7f, 5.6f, 27.85f), new Vector3(0.2f, 3.6f, 3.7f), matWall, true, true);

            // 남쪽 외벽 (2층 공용 화장실 입구 X -6.7 ~ -5.3 개방)
            CreateBox(wingShell, "2F_OuterSouth_West", new Vector3(-9.7f, 5.6f, 16.3f), new Vector3(6.0f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterSouth_RestHeader", new Vector3(-6.0f, 6.8f, 16.3f), new Vector3(1.4f, 1.2f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_OuterSouth_East", new Vector3(1.7f, 5.6f, 16.3f), new Vector3(14.0f, 3.6f, 0.2f), matWall, true, true);

            // 3. 중앙 코어 (202호 | 중앙 린넨실 지름길 | 201호)
            CreateBox(wingShell, "2F_Core_Floor", new Vector3(-3.8f, 3.7f, 23.0f), new Vector3(10.4f, 0.2f, 6.0f), matFloor, true, true);
            CreateBox(wingShell, "2F_Core_Ceiling", new Vector3(-3.8f, 7.5f, 23.0f), new Vector3(10.4f, 0.2f, 6.0f), matCeiling, true, true);
            CreateBox(wingShell, "2F_Core_Wall_West", new Vector3(-9.1f, 5.6f, 23.0f), new Vector3(0.2f, 3.6f, 6.0f), matWall, true, true);

            // 코어 북쪽 벽 (202호 X -6.6~-5.2, 린넨실 X -4.8~-3.4, 201호 X -1.6~-0.2)
            CreateBox(wingShell, "2F_CoreNorth_West", new Vector3(-7.8f, 5.6f, 25.9f), new Vector3(2.4f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_Header_202", new Vector3(-5.9f, 6.8f, 25.9f), new Vector3(1.4f, 1.2f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_CoreNorth_Pillar", new Vector3(-5.0f, 5.6f, 25.9f), new Vector3(0.4f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_Header_LinenNorth", new Vector3(-4.1f, 6.8f, 25.9f), new Vector3(1.4f, 1.2f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_CoreNorth_Mid", new Vector3(-2.5f, 5.6f, 25.9f), new Vector3(1.8f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_Header_201", new Vector3(-0.9f, 6.8f, 25.9f), new Vector3(1.4f, 1.2f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_CoreNorth_East", new Vector3(0.6f, 5.6f, 25.9f), new Vector3(1.6f, 3.6f, 0.2f), matWall, true, true);

            // 코어 남쪽 벽 (린넨실 남쪽 출구 X -4.8 ~ -3.4 개방 → 북↔남 중앙 관통!)
            CreateBox(wingShell, "2F_CoreSouth_West", new Vector3(-6.9f, 5.6f, 20.1f), new Vector3(4.2f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_Header_LinenSouth", new Vector3(-4.1f, 6.8f, 20.1f), new Vector3(1.4f, 1.2f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_CoreSouth_East", new Vector3(0.85f, 5.6f, 20.1f), new Vector3(8.5f, 3.6f, 0.2f), matWall, true, true);

            // 중앙 린넨실 양옆 칸막이 벽 (202호 / 린넨실 / 201호 분리)
            CreateBox(wingShell, "2F_Linen_WallWest", new Vector3(-4.9f, 5.6f, 23.0f), new Vector3(0.2f, 3.6f, 5.8f), matWall, true, true);
            CreateBox(wingShell, "2F_Linen_WallEast", new Vector3(-3.3f, 5.6f, 23.0f), new Vector3(0.2f, 3.6f, 5.8f), matWall, true, true);

            // 기존 201·202호 가구 (위치 보존)
            CreateBox(wingShell, "Room201_Desk", new Vector3(-0.5f, 4.2f, 22.0f), new Vector3(1.6f, 0.8f, 0.75f), matWood, true, true);
            CreateBox(wingShell, "Room202_Table", new Vector3(-7.4f, 4.2f, 22.2f), new Vector3(1.5f, 0.8f, 0.9f), matWood, true, true);
            CreateBox(wingShell, "2F_SouthLounge_Table", new Vector3(-2.0f, 4.2f, 17.2f), new Vector3(1.8f, 0.8f, 0.8f), matWood, true, true);

            // 4. 2층 서쪽 공용 코인 세탁실 (X: -17.6 ~ -12.6, Z: 20.0 ~ 26.0)
            CreateBox(wingShell, "2F_Laundry_Floor", new Vector3(-15.1f, 3.7f, 23.0f), new Vector3(5.0f, 0.2f, 6.0f), matTile, true, true);
            CreateBox(wingShell, "2F_Laundry_Ceiling", new Vector3(-15.1f, 7.5f, 23.0f), new Vector3(5.0f, 0.2f, 6.0f), matCeiling, true, true);
            CreateBox(wingShell, "2F_Laundry_WallWest", new Vector3(-17.7f, 5.6f, 23.0f), new Vector3(0.2f, 3.6f, 6.2f), matWall, true, true);
            CreateBox(wingShell, "2F_Laundry_WallNorth", new Vector3(-15.1f, 5.6f, 26.1f), new Vector3(5.2f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_Laundry_WallSouth", new Vector3(-15.1f, 5.6f, 19.9f), new Vector3(5.2f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "Prop_Washer_01", new Vector3(-17.05f, 4.35f, 21.3f), new Vector3(0.85f, 1.1f, 0.85f), matApp, true, true);
            CreateBox(wingShell, "Prop_Washer_02", new Vector3(-17.05f, 4.35f, 23.0f), new Vector3(0.85f, 1.1f, 0.85f), matApp, true, true);
            CreateBox(wingShell, "Prop_Washer_03", new Vector3(-17.05f, 4.35f, 24.7f), new Vector3(0.85f, 1.1f, 0.85f), matApp, true, true);
            CreateBox(wingShell, "Prop_LaundryTable", new Vector3(-14.7f, 4.2f, 23.0f), new Vector3(1.0f, 0.8f, 1.7f), matWood, true, true);

            // 5. 2층 동쪽 203호 ↔ 204호 커넥팅 룸 (X: 8.6 ~ 14.0, Z: 18.2 ~ 27.8)
            CreateBox(wingShell, "2F_Room203_204_Floor", new Vector3(11.3f, 3.7f, 23.0f), new Vector3(5.4f, 0.2f, 9.6f), matFloor, true, true);
            CreateBox(wingShell, "2F_Room203_204_Ceiling", new Vector3(11.3f, 7.5f, 23.0f), new Vector3(5.4f, 0.2f, 9.6f), matCeiling, true, true);
            CreateBox(wingShell, "2F_Room203_204_WallEast", new Vector3(14.1f, 5.6f, 23.0f), new Vector3(0.2f, 3.6f, 9.8f), matWall, true, true);
            CreateBox(wingShell, "2F_Room203_WallNorth", new Vector3(11.3f, 5.6f, 27.9f), new Vector3(5.6f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_Room204_WallSouth", new Vector3(11.3f, 5.6f, 18.1f), new Vector3(5.6f, 3.6f, 0.2f), matWall, true, true);

            // 203 ↔ 204 내부 연결 문 통로 (X: 11.0 ~ 12.4)
            CreateBox(wingShell, "2F_203_204_DivWest", new Vector3(9.8f, 5.6f, 23.0f), new Vector3(2.4f, 3.6f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_203_204_ConnHeader", new Vector3(11.7f, 6.8f, 23.0f), new Vector3(1.4f, 1.2f, 0.2f), matWall, true, true);
            CreateBox(wingShell, "2F_203_204_DivEast", new Vector3(13.2f, 5.6f, 23.0f), new Vector3(1.6f, 3.6f, 0.2f), matWall, true, true);

            CreateBox(wingShell, "Prop_Bed_203", new Vector3(12.6f, 4.12f, 26.5f), new Vector3(2.1f, 0.64f, 1.5f), matWood, true, true);
            CreateBox(wingShell, "Prop_Bed_204", new Vector3(12.6f, 4.12f, 19.5f), new Vector3(2.1f, 0.64f, 1.5f), matWood, true, true);

            // 6. 2층 남쪽 공용 화장실 (X: -9.0 ~ -3.0, Z: 11.6 ~ 16.4)
            CreateBox(wingShell, "2F_Restroom_Floor", new Vector3(-6.0f, 3.7f, 14.0f), new Vector3(6.0f, 0.2f, 4.8f), matTile, true, true);
            CreateBox(wingShell, "2F_Restroom_Ceiling", new Vector3(-6.0f, 7.5f, 14.0f), new Vector3(6.0f, 0.2f, 4.8f), matCeiling, true, true);
            CreateBox(wingShell, "2F_Restroom_WallWest", new Vector3(-9.1f, 5.6f, 14.0f), new Vector3(0.2f, 3.6f, 5.0f), matWall, true, true);
            CreateBox(wingShell, "2F_Restroom_WallEast", new Vector3(-2.9f, 5.6f, 14.0f), new Vector3(0.2f, 3.6f, 5.0f), matWall, true, true);
            CreateBox(wingShell, "2F_Restroom_WallSouth", new Vector3(-6.0f, 5.6f, 11.5f), new Vector3(6.2f, 3.6f, 0.2f), matWall, true, true);

            CreateBox(wingShell, "2F_Stall_Div1", new Vector3(-7.5f, 4.95f, 12.45f), new Vector3(0.08f, 2.1f, 1.6f), matWood, true, true);
            CreateBox(wingShell, "2F_Stall_Div2", new Vector3(-6.0f, 4.95f, 12.45f), new Vector3(0.08f, 2.1f, 1.6f), matWood, true, true);
            CreateBox(wingShell, "2F_Stall_Div3", new Vector3(-4.5f, 4.95f, 12.45f), new Vector3(0.08f, 2.1f, 1.6f), matWood, true, true);
            CreateBox(wingShell, "2F_Restroom_Sink", new Vector3(-3.4f, 4.25f, 14.4f), new Vector3(0.75f, 0.9f, 2.4f), matApp, true, true);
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