#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Aftertone.Rendering;
using Aftertone.Tools;

namespace Aftertone.EditorTools
{
    public static class PlayerToolsVisualBuilder
    {
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";
        private const string RenderTexFolder = "Assets/_Project/Art/RenderTextures";
        private const string LensRtPath = RenderTexFolder + "/RT_LensFeed.renderTexture";

        [MenuItem("Aftertone/Build/Rebuild Player Tools (Phone & Flashlight)")]
        public static void RebuildPlayerTools()
        {
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (prefabAsset == null)
            {
                EditorUtility.DisplayDialog(
                    "Player 프리팹 없음",
                    $"경로에 Player 프리팹이 없습니다:\n{PlayerPrefabPath}",
                    "확인");
                return;
            }

            bool proceed = EditorUtility.DisplayDialog(
                "장비(스마트폰 & 손전등) 재조립 확인",
                "Player.prefab 내부의 Tool_Phone과 Tool_Flashlight를\n새 오른손 다층 디자인 + 다이제틱 UI 구조로 덮어씁니다.\n계속할까요?",
                "재조립 실행",
                "취소");

            if (!proceed) return;

            TMP_FontAsset pretendardFont = FindPretendardFont();
            if (pretendardFont == null || pretendardFont.name.Contains("LiberationSans"))
            {
                EditorUtility.DisplayDialog(
                    "Pretendard SDF 필요",
                    "Pretendard SDF 폰트 에셋을 찾지 못했습니다.\nAssets/_Project/Fonts/에 Pretendard SDF가 있는지 확인해 주세요.",
                    "확인");
                return;
            }

            int playerLayer = LayerMask.NameToLayer("Player");
            int lensOnlyLayer = LayerMask.NameToLayer("LensOnly");
            if (playerLayer < 0) playerLayer = 0;

            RenderTexture lensRt = EnsurePortraitRenderTexture(LensRtPath, 360, 640);

            Material matPhoneBody = EnsureLitMaterial("M_PhoneBody", new Color(0.075f, 0.085f, 0.105f), 0.25f, 0.28f);
            Material matPhoneAccent = EnsureLitMaterial("M_PhoneAccent", new Color(0.15f, 0.17f, 0.21f), 0.55f, 0.45f);
            Material matScreenLive = EnsureUnlitMaterial("M_PhoneScreen_Live", Color.white, lensRt);
            Material matScreenAppBg = EnsureUnlitMaterial("M_PhoneScreen_AppBg", new Color(0.055f, 0.068f, 0.090f), null);
            Material matScreenStandby = EnsureUnlitMaterial("M_PhoneScreen_Standby", new Color(0.03f, 0.035f, 0.045f), null);
            Material matFlashBody = EnsureLitMaterial("M_FlashlightBody", new Color(0.11f, 0.12f, 0.14f), 0.40f, 0.35f);
            Material matFlashLens = EnsureLitMaterial("M_FlashlightLens", new Color(1f, 0.96f, 0.85f), 0.05f, 0.85f, new Color(1f, 0.90f, 0.70f) * 1.4f);

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Transform cameraRoot = prefabRoot.transform.Find("CameraRoot");
                if (cameraRoot == null)
                {
                    Debug.LogError("[ToolsBuilder] Player.prefab 안에 CameraRoot가 없습니다.");
                    return;
                }

                // Main Camera 근접 클리핑 & 레이어 안전 점검
                Camera mainCam = cameraRoot.GetComponentInChildren<Camera>(true);
                if (mainCam != null)
                {
                    mainCam.nearClipPlane = 0.05f;
                    mainCam.cullingMask |= (1 << playerLayer);
                    if (lensOnlyLayer >= 0) mainCam.cullingMask &= ~(1 << lensOnlyLayer);
                }

                Transform toolHolder = cameraRoot.Find("ToolHolder");
                if (toolHolder == null)
                {
                    GameObject holderObj = new GameObject("ToolHolder");
                    holderObj.transform.SetParent(cameraRoot, false);
                    toolHolder = holderObj.transform;
                }
                toolHolder.localPosition = Vector3.zero;
                toolHolder.localRotation = Quaternion.identity;
                toolHolder.localScale = Vector3.one;

                // 기존 사운드 클립 보존
                AudioClip prevFlashClip = GetExistingClip(toolHolder.Find("Tool_Flashlight"), "toggleClip");
                AudioClip prevPhoneClip = GetExistingClip(toolHolder.Find("Tool_Phone"), "toggleClip");

                DestroyChildImmediate(toolHolder, "Tool_Flashlight");
                DestroyChildImmediate(toolHolder, "Tool_Phone");

                BuildFlashlight(toolHolder, playerLayer, matFlashBody, matPhoneAccent, matFlashLens, prevFlashClip);
                BuildPhone(toolHolder, playerLayer, lensOnlyLayer, lensRt, pretendardFont,
                    matPhoneBody, matPhoneAccent, matScreenLive, matScreenAppBg, matScreenStandby, prevPhoneClip);

                // ToolManager 참조 및 초기 보유("phone") 보장
                ToolManager tm = prefabRoot.GetComponent<ToolManager>();
                if (tm == null) tm = prefabRoot.AddComponent<ToolManager>();
                SerializedObject tmSo = new SerializedObject(tm);
                tmSo.FindProperty("toolHolder").objectReferenceValue = toolHolder;
                SerializedProperty startIds = tmSo.FindProperty("startingToolIds");
                bool hasPhone = false;
                for (int i = 0; i < startIds.arraySize; i++)
                {
                    if (startIds.GetArrayElementAtIndex(i).stringValue == "phone") hasPhone = true;
                }
                if (!hasPhone)
                {
                    startIds.InsertArrayElementAtIndex(startIds.arraySize);
                    startIds.GetArrayElementAtIndex(startIds.arraySize - 1).stringValue = "phone";
                }
                tmSo.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, PlayerPrefabPath);
                Debug.Log("<color=#6EE7B7>[Aftertone] Player.prefab 장비(스마트폰 + 3파츠 손전등) 재조립 완료!</color>");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }

        private static void BuildFlashlight(
            Transform holder, int playerLayer,
            Material matBody, Material matHead, Material matLens, AudioClip prevClip)
        {
            GameObject root = new GameObject("Tool_Flashlight");
            root.transform.SetParent(holder, false);
            root.transform.localPosition = new Vector3(0.24f, -0.19f, 0.40f);
            root.transform.localRotation = Quaternion.Euler(2f, -4f, 0f);

            ToolSwayMotion sway = root.AddComponent<ToolSwayMotion>();
            SerializedObject swaySo = new SerializedObject(sway);
            swaySo.FindProperty("hipLocalPosition").vector3Value = new Vector3(0.24f, -0.19f, 0.40f);
            swaySo.FindProperty("hipLocalEuler").vector3Value = new Vector3(2f, -4f, 0f);
            swaySo.ApplyModifiedPropertiesWithoutUndo();

            CreateNoColliderPrimitive(PrimitiveType.Cylinder, root.transform, "Mesh_Handle",
                new Vector3(0f, 0f, -0.02f), new Vector3(90f, 0f, 0f), new Vector3(0.036f, 0.105f, 0.036f), matBody);
            CreateNoColliderPrimitive(PrimitiveType.Cylinder, root.transform, "Mesh_Head",
                new Vector3(0f, 0f, 0.102f), new Vector3(90f, 0f, 0f), new Vector3(0.056f, 0.032f, 0.056f), matHead);
            CreateNoColliderPrimitive(PrimitiveType.Cylinder, root.transform, "Mesh_Lens",
                new Vector3(0f, 0f, 0.135f), new Vector3(90f, 0f, 0f), new Vector3(0.048f, 0.003f, 0.048f), matLens);

            GameObject spotObj = new GameObject("Spot_Flashlight");
            spotObj.transform.SetParent(root.transform, false);
            spotObj.transform.localPosition = new Vector3(0f, 0f, 0.155f);
            Light spot = spotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.957f, 0.871f);
            spot.intensity = 18f;
            spot.range = 18f;
            spot.spotAngle = 52f;
            spot.innerSpotAngle = 22f;
            spot.shadows = LightShadows.Soft;
            spot.shadowNearPlane = 0.15f;
            spot.cullingMask = ~(1 << playerLayer);

            FlashlightTool flash = root.AddComponent<FlashlightTool>();
            SerializedObject fSo = new SerializedObject(flash);
            fSo.FindProperty("spotLight").objectReferenceValue = spot;
            if (prevClip != null) fSo.FindProperty("toggleClip").objectReferenceValue = prevClip;
            fSo.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursive(root, playerLayer);
        }

        private static void BuildPhone(
            Transform holder, int playerLayer, int lensOnlyLayer,
            RenderTexture lensRt, TMP_FontAsset font,
            Material matBody, Material matAccent, Material matLive, Material matAppBg, Material matStandby,
            AudioClip prevClip)
        {
            GameObject root = new GameObject("Tool_Phone");
            root.transform.SetParent(holder, false);
            Vector3 hipPos = new Vector3(0.21f, -0.17f, 0.42f);
            Vector3 hipEuler = new Vector3(14f, -22f, 8f);
            Vector3 inspectPos = new Vector3(0.04f, -0.02f, 0.30f);
            Vector3 inspectEuler = new Vector3(2f, -4f, 1f);

            root.transform.localPosition = hipPos;
            root.transform.localRotation = Quaternion.Euler(hipEuler);

            ToolSwayMotion sway = root.AddComponent<ToolSwayMotion>();
            SerializedObject swaySo = new SerializedObject(sway);
            swaySo.FindProperty("hipLocalPosition").vector3Value = hipPos;
            swaySo.FindProperty("hipLocalEuler").vector3Value = hipEuler;
            swaySo.ApplyModifiedPropertiesWithoutUndo();

            // 1. 3D 다층 스마트폰 본체 파츠
            CreateNoColliderPrimitive(PrimitiveType.Cube, root.transform, "Mesh_PhoneBody",
                Vector3.zero, Vector3.zero, new Vector3(0.074f, 0.152f, 0.008f), matBody);
            CreateNoColliderPrimitive(PrimitiveType.Cube, root.transform, "Mesh_SideButton_Power",
                new Vector3(0.0378f, 0.016f, 0f), Vector3.zero, new Vector3(0.002f, 0.016f, 0.0035f), matAccent);
            CreateNoColliderPrimitive(PrimitiveType.Cube, root.transform, "Mesh_SideButton_Vol",
                new Vector3(0.0378f, 0.042f, 0f), Vector3.zero, new Vector3(0.002f, 0.024f, 0.0035f), matAccent);
            CreateNoColliderPrimitive(PrimitiveType.Cube, root.transform, "Mesh_CameraIsland",
                new Vector3(-0.018f, 0.052f, 0.0052f), Vector3.zero, new Vector3(0.026f, 0.034f, 0.003f), matAccent);
            CreateNoColliderPrimitive(PrimitiveType.Cube, root.transform, "Mesh_SpeakerSlit",
                new Vector3(0f, 0.0715f, -0.0045f), Vector3.zero, new Vector3(0.018f, 0.0022f, 0.001f), matAccent);

            // 2. 화면 Quad (본체 표면 -0.004보다 확실히 앞인 -0.0056에 배치해 파묻힘 원천 차단)
            GameObject screenObj = CreateNoColliderPrimitive(PrimitiveType.Quad, root.transform, "Mesh_PhoneScreen",
                new Vector3(0f, -0.001f, -0.0056f), Vector3.zero, new Vector3(0.068f, 0.138f, 1f), matLive);
            Renderer screenRenderer = screenObj.GetComponent<Renderer>();

            // 3. 후면 렌즈 카메라 (ManualRenderCamera, AudioListener 없음)
            GameObject camObj = new GameObject("PhoneCamera");
            camObj.transform.SetParent(root.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 0.052f, 0.018f);
            Camera phoneCam = camObj.AddComponent<Camera>();
            phoneCam.fieldOfView = 62f;
            phoneCam.nearClipPlane = 0.08f;
            phoneCam.farClipPlane = 35f;
            phoneCam.clearFlags = CameraClearFlags.SolidColor;
            phoneCam.backgroundColor = new Color(0.02f, 0.027f, 0.04f);
            phoneCam.targetTexture = lensRt;
            phoneCam.cullingMask = ~(1 << playerLayer);
            if (lensOnlyLayer >= 0) phoneCam.cullingMask |= (1 << lensOnlyLayer);

            UniversalAdditionalCameraData urpCamData = camObj.GetComponent<UniversalAdditionalCameraData>();
            if (urpCamData == null) urpCamData = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = false;

            ManualRenderCamera manualCam = camObj.AddComponent<ManualRenderCamera>();
            SerializedObject mCamSo = new SerializedObject(manualCam);
            mCamSo.FindProperty("sharedTargetTexture").objectReferenceValue = lensRt;
            mCamSo.FindProperty("targetFps").floatValue = 18f;
            mCamSo.FindProperty("renderOnStart").boolValue = false;
            mCamSo.ApplyModifiedPropertiesWithoutUndo();

            // 4. 비상 화면광 (Player 레이어 제외 → 폰 본체 자가 반사 0%!)
            GameObject glowObj = new GameObject("Light_PhoneGlow");
            glowObj.transform.SetParent(root.transform, false);
            glowObj.transform.localPosition = new Vector3(0f, 0f, 0.04f);
            Light glowLight = glowObj.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = new Color(0.72f, 0.82f, 1.0f);
            glowLight.intensity = 0.45f;
            glowLight.range = 2.8f;
            glowLight.shadows = LightShadows.None;
            glowLight.cullingMask = ~(1 << playerLayer);

            // 5. World-Space 다이제틱 액정 UI (360 x 640 픽셀 좌표계)
            GameObject canvasObj = new GameObject("Canvas_PhoneUI", typeof(RectTransform), typeof(Canvas));
            canvasObj.transform.SetParent(root.transform, false);
            RectTransform canvasRt = canvasObj.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(360f, 640f);
            canvasRt.localPosition = new Vector3(0f, -0.001f, -0.0068f);
            canvasRt.localRotation = Quaternion.identity;
            canvasRt.localScale = new Vector3(0.068f / 360f, 0.138f / 640f, 1f);

            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            // 상태바 (상단 46px)
            RectTransform statusBar = CreateUiPanel(canvasRt, "StatusBar",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(360f, 46f), new Color(0.02f, 0.03f, 0.05f, 0.72f));

            TMP_Text txtClock = CreateUiText(statusBar, "Txt_Clock", font, "02:14", 18,
                TextAlignmentOptions.MidlineLeft, new Color(0.92f, 0.94f, 0.96f, 1f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(90f, 36f));

            TMP_Text txtSignal = CreateUiText(statusBar, "Txt_Signal", font, "■■■□", 16,
                TextAlignmentOptions.MidlineRight, new Color(0.82f, 0.88f, 0.95f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-78f, 0f), new Vector2(120f, 36f));

            TMP_Text txtBattery = CreateUiText(statusBar, "Txt_Battery", font, "84%", 17,
                TextAlignmentOptions.MidlineRight, new Color(0.78f, 0.90f, 0.82f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-14f, 0f), new Vector2(60f, 36f));

            // 카메라 오버레이 그룹
            GameObject camGroup = new GameObject("CameraOverlayGroup", typeof(RectTransform));
            camGroup.transform.SetParent(canvasRt, false);
            RectTransform camGroupRt = camGroup.GetComponent<RectTransform>();
            SetFullStretch(camGroupRt);

            TMP_Text txtLive = CreateUiText(camGroupRt, "Txt_LiveBadge", font, "● LIVE   1.0x", 16,
                TextAlignmentOptions.MidlineLeft, new Color(0.94f, 0.36f, 0.36f, 0.95f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -58f), new Vector2(200f, 30f));

            // 뷰파인더 모서리 가이드 4쌍
            Color frameCol = new Color(1f, 1f, 1f, 0.42f);
            CreateCornerGuide(camGroupRt, "Corner_TL", new Vector2(-146f, 222f), 1f, -1f, frameCol);
            CreateCornerGuide(camGroupRt, "Corner_TR", new Vector2(146f, 222f), -1f, -1f, frameCol);
            CreateCornerGuide(camGroupRt, "Corner_BL", new Vector2(-146f, -210f), 1f, 1f, frameCol);
            CreateCornerGuide(camGroupRt, "Corner_BR", new Vector2(146f, -210f), -1f, 1f, frameCol);

            // 카메라 하단 조작 안내 바
            RectTransform camBottom = CreateUiPanel(camGroupRt, "CameraBottomBar",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 0f), new Vector2(360f, 84f), new Color(0.02f, 0.03f, 0.05f, 0.68f));

            CreateUiPanel(camBottom, "Icon_ShutterOuter",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 12f), new Vector2(36f, 36f), new Color(0.90f, 0.92f, 0.95f, 0.85f));
            CreateUiPanel(camBottom, "Icon_ShutterInner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 12f), new Vector2(26f, 26f), new Color(0.10f, 0.12f, 0.16f, 1f));

            CreateUiText(camBottom, "Txt_CamControls", font, "Q 문자   ·   R 줌   ·   우클릭 확대", 14,
                TextAlignmentOptions.Center, new Color(0.75f, 0.80f, 0.86f, 0.9f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 6f), new Vector2(340f, 24f));

            // 문자 앱 그룹 (현실적 세계관 텍스트 — 메타 문구 배제)
            GameObject msgGroup = new GameObject("MessagesAppGroup", typeof(RectTransform));
            msgGroup.transform.SetParent(canvasRt, false);
            RectTransform msgGroupRt = msgGroup.GetComponent<RectTransform>();
            SetFullStretch(msgGroupRt);

            RectTransform msgHeader = CreateUiPanel(msgGroupRt, "Header_Messages",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -46f), new Vector2(360f, 52f), new Color(0.09f, 0.11f, 0.15f, 0.98f));

            CreateUiText(msgHeader, "Txt_MsgHeader", font, "문자 메시지  ·  강 대리인", 18,
                TextAlignmentOptions.MidlineLeft, new Color(0.93f, 0.95f, 0.98f, 1f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(16f, 0f), new Vector2(320f, 38f));

            string initialMessages =
                "<color=#8FA6C0>[강 대리인 · 01:48]</color>\n" +
                "한 기사님, 세화 레지던스 도착하셨나요? 비가 거세서 도로가 많이 막히죠.\n\n" +
                "<color=#8FA6C0>[강 대리인 · 01:55]</color>\n" +
                "내일 모레 철거 들어가기 전에 1층 관리실 CCTV 백업 디스크랑 2층 미회수 유품만 챙겨 나오시면 됩니다.\n\n" +
                "<color=#8FA6C0>[강 대리인 · 02:09]</color>\n" +
                "배선이 오래돼서 누전될 수 있어요. 프런트 데스크 위에 비상 손전등 올려뒀으니 꼭 챙기세요.";

            TMP_Text txtMsgBody = CreateUiText(msgGroupRt, "Txt_MsgBody", font, initialMessages, 17,
                TextAlignmentOptions.TopLeft, new Color(0.86f, 0.89f, 0.93f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -112f), new Vector2(324f, 456f));
            txtMsgBody.lineSpacing = 8f;

            RectTransform msgFooter = CreateUiPanel(msgGroupRt, "Footer_Messages",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 0f), new Vector2(360f, 48f), new Color(0.08f, 0.10f, 0.14f, 0.98f));

            CreateUiText(msgFooter, "Txt_MsgFooter", font, "Q 카메라 전환   ·   우클릭 확대", 14,
                TextAlignmentOptions.Center, new Color(0.70f, 0.76f, 0.84f, 0.9f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(340f, 28f));

            msgGroup.SetActive(false);

            // 전파 간섭 오버레이 (평소 Alpha 0)
            RectTransform interRt = CreateUiPanel(canvasRt, "Img_Interference",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(360f, 640f), new Color(0.65f, 0.78f, 1.0f, 0f));
            Image interImg = interRt.GetComponent<Image>();

            // 6. PhoneTool 컴포넌트 연결
            PhoneTool phone = root.AddComponent<PhoneTool>();
            SerializedObject pSo = new SerializedObject(phone);
            pSo.FindProperty("lensCamera").objectReferenceValue = manualCam;
            pSo.FindProperty("screenRenderer").objectReferenceValue = screenRenderer;
            pSo.FindProperty("cameraFeedMaterial").objectReferenceValue = matLive;
            pSo.FindProperty("appBackgroundMaterial").objectReferenceValue = matAppBg;
            pSo.FindProperty("standbyMaterial").objectReferenceValue = matStandby;
            pSo.FindProperty("screenGlowLight").objectReferenceValue = glowLight;
            pSo.FindProperty("hipLocalPosition").vector3Value = hipPos;
            pSo.FindProperty("hipLocalEuler").vector3Value = hipEuler;
            pSo.FindProperty("inspectLocalPosition").vector3Value = inspectPos;
            pSo.FindProperty("inspectLocalEuler").vector3Value = inspectEuler;
            pSo.FindProperty("screenCanvasRoot").objectReferenceValue = canvasObj;
            pSo.FindProperty("cameraOverlayGroup").objectReferenceValue = camGroup;
            pSo.FindProperty("messagesAppGroup").objectReferenceValue = msgGroup;
            pSo.FindProperty("interferenceOverlay").objectReferenceValue = interImg;
            pSo.FindProperty("clockText").objectReferenceValue = txtClock;
            pSo.FindProperty("signalText").objectReferenceValue = txtSignal;
            pSo.FindProperty("batteryText").objectReferenceValue = txtBattery;
            pSo.FindProperty("liveBadgeText").objectReferenceValue = txtLive;
            pSo.FindProperty("messagesBodyText").objectReferenceValue = txtMsgBody;
            if (prevClip != null) pSo.FindProperty("toggleClip").objectReferenceValue = prevClip;
            pSo.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursive(root, playerLayer);
        }

        private static GameObject CreateNoColliderPrimitive(
            PrimitiveType type, Transform parent, string name,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static RectTransform CreateUiPanel(
            RectTransform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static TMP_Text CreateUiText(
            RectTransform parent, string name, TMP_FontAsset font, string text, float fontSize,
            TextAlignmentOptions align, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void CreateCornerGuide(RectTransform parent, string name, Vector2 center, float dirX, float dirY, Color col)
        {
            CreateUiPanel(parent, name + "_H", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                center + new Vector2(dirX * 10f, 0f), new Vector2(22f, 3f), col);
            CreateUiPanel(parent, name + "_V", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                center + new Vector2(0f, dirY * 10f), new Vector2(3f, 22f), col);
        }

        private static void SetFullStretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }

        private static TMP_FontAsset FindPretendardFont()
        {
            string[] guids = AssetDatabase.FindAssets("Pretendard t:TMP_FontAsset");
            foreach (string guid in guids)
            {
                TMP_FontAsset f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (f != null) return f;
            }
            return TMP_Settings.defaultFontAsset;
        }

        private static RenderTexture EnsurePortraitRenderTexture(string path, int width, int height)
        {
            if (!Directory.Exists(RenderTexFolder))
            {
                Directory.CreateDirectory(RenderTexFolder);
                AssetDatabase.Refresh();
            }

            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (rt == null)
            {
                rt = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32);
                rt.filterMode = FilterMode.Bilinear;
                AssetDatabase.CreateAsset(rt, path);
            }
            else if (rt.width != width || rt.height != height)
            {
                rt.Release();
                rt.width = width;
                rt.height = height;
                rt.Create();
                EditorUtility.SetDirty(rt);
            }
            return rt;
        }

        private static Material EnsureLitMaterial(string name, Color baseColor, float metallic, float smoothness, Color? emission = null)
        {
            EnsureFolder(MaterialsFolder);
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureUnlitMaterial(string name, Color baseColor, Texture baseMap)
        {
            EnsureFolder(MaterialsFolder);
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = Shader.Find("Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor", baseColor);
            mat.SetTexture("_BaseMap", baseMap);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
        }

        private static AudioClip GetExistingClip(Transform target, string propName)
        {
            if (target == null) return null;
            MonoBehaviour[] mbs = target.GetComponents<MonoBehaviour>();
            foreach (MonoBehaviour mb in mbs)
            {
                if (mb == null) continue;
                SerializedObject so = new SerializedObject(mb);
                SerializedProperty prop = so.FindProperty(propName);
                if (prop != null && prop.objectReferenceValue is AudioClip clip) return clip;
            }
            return null;
        }

        private static void DestroyChildImmediate(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        private static void SetLayerRecursive(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform t in obj.transform)
            {
                SetLayerRecursive(t.gameObject, layer);
            }
        }
    }
}
#endif