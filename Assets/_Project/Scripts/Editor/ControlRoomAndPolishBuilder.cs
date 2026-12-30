#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Aftertone.Environment;
using Aftertone.Rendering;

namespace Aftertone.EditorTools
{
    public static class ControlRoomAndPolishBuilder
    {
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";
        private const string RenderTexFolder = "Assets/_Project/Art/RenderTextures";
        private const string CctvRtPath = RenderTexFolder + "/RT_CctvFeed.renderTexture";

        [MenuItem("Aftertone/Build/Setup Control Room CCTV & Polish 1F")]
        public static void BuildControlRoomAndPolish()
        {
            Transform interactablesParent = FindByPath("02_WORLD/Interactables");
            Transform controlRoomParent = FindByPath("02_WORLD/Building/1F_ControlRoom");

            if (interactablesParent == null || controlRoomParent == null)
            {
                EditorUtility.DisplayDialog(
                    "표준 하이라키 필요",
                    "현재 씬에 표준 하이라키(02_WORLD/Interactables 등)가 없습니다.",
                    "확인");
                return;
            }

            bool proceed = EditorUtility.DisplayDialog(
                "관리실 CCTV 구축 & 1차 비주얼 정리",
                "다음 3가지를 현재 씬에 적용합니다:\n\n" +
                "1. 중앙 관리실 CCTV 콘솔 + 공유 RT_CctvFeed + 카메라 3대\n" +
                "2. 일시정지 메뉴(Canvas_Pause) 다크 공포 테마 통일\n" +
                "3. 프런트 Test_LampSwitch를 3파츠 스탠드 램프로 교체\n\n진행할까요?",
                "적용",
                "취소");

            if (!proceed) return;

            TMP_FontAsset pretendardFont = FindPretendardFont();
            if (pretendardFont == null || pretendardFont.name.Contains("LiberationSans"))
            {
                EditorUtility.DisplayDialog("Pretendard SDF 필요", "Pretendard SDF 폰트 에셋을 찾지 못했습니다.", "확인");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Setup Control Room CCTV & Polish 1F");

            BuildCctvSystem(interactablesParent, controlRoomParent, pretendardFont);
            PolishPauseMenuDarkTheme();
            UpgradeFrontDeskLamp(interactablesParent);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=#6EE7B7>[Aftertone] 중앙 관리실 CCTV 콘솔 + 일시정지 다크 테마 + 프런트 스탠드 정리 완료!</color>");
        }

        private static void BuildCctvSystem(Transform interactablesParent, Transform controlRoomParent, TMP_FontAsset font)
        {
            int interactableLayer = LayerMask.NameToLayer("Interactable");
            int playerLayer = LayerMask.NameToLayer("Player");
            int lensOnlyLayer = LayerMask.NameToLayer("LensOnly");
            if (interactableLayer < 0) interactableLayer = 0;

            RenderTexture cctvRt = EnsureRenderTexture(CctvRtPath, 640, 360);
            Material matChassis = EnsureLitMaterial("M_CctvChassis", new Color(0.09f, 0.10f, 0.12f), 0.35f, 0.30f);
            Material matAccent = EnsureLitMaterial("M_CctvAccent", new Color(0.18f, 0.20f, 0.24f), 0.55f, 0.45f);
            Material matLedGreen = EnsureLitMaterial("M_Led_Green", new Color(0.2f, 0.9f, 0.4f), 0f, 0.5f, new Color(0.2f, 1.0f, 0.45f) * 1.8f);
            Material matCctvScreen = EnsureCctvScreenMaterial("M_CctvScreen_Live", cctvRt);

            DestroyChildIfExists(interactablesParent, "CCTV_Console");
            DestroyChildIfExists(controlRoomParent, "CCTV_Cameras");

            // 1. CCTV 카메라 3대 배치 (단일 RT_CctvFeed 공유)
            GameObject camContainer = new GameObject("CCTV_Cameras");
            Undo.RegisterCreatedObjectUndo(camContainer, "Create CCTV_Cameras");
            camContainer.transform.SetParent(controlRoomParent, false);

            ManualRenderCamera cam1 = CreateCctvCamera(camContainer.transform, "CCTV_Cam01_Lobby",
                new Vector3(-4.6f, 3.25f, -1.6f), new Vector3(-0.5f, 1.1f, 5.5f),
                cctvRt, playerLayer, lensOnlyLayer, matChassis);

            ManualRenderCamera cam2 = CreateCctvCamera(camContainer.transform, "CCTV_Cam02_Corridor",
                new Vector3(1.85f, 3.25f, 8.6f), new Vector3(3.2f, 1.2f, 15.0f),
                cctvRt, playerLayer, lensOnlyLayer, matChassis);

            ManualRenderCamera cam3 = CreateCctvCamera(camContainer.transform, "CCTV_Cam03_CorridorEnd",
                new Vector3(4.65f, 3.25f, 19.4f), new Vector3(2.8f, 1.2f, 10.5f),
                cctvRt, playerLayer, lensOnlyLayer, matChassis);

            // 2. 중앙 관리실 데스크(Y=0.80) 위 CCTV 모니터 콘솔 조립 (플레이어가 서는 북쪽 +Z 방향을 바라봄)
            GameObject console = new GameObject("CCTV_Console");
            Undo.RegisterCreatedObjectUndo(console, "Create CCTV_Console");
            console.transform.SetParent(interactablesParent, false);
            console.transform.position = new Vector3(-2.0f, 0.80f, 9.15f);
            console.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            console.layer = interactableLayer;

            BoxCollider col = console.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.30f, -0.02f);
            col.size = new Vector3(0.78f, 0.56f, 0.36f);

            // 모니터 받침대 + 기둥 + 본체 + 녹색 전원 LED + 키보드 패널
            CreateNoColPrimitive(PrimitiveType.Cube, console.transform, "Mesh_StandBase",
                new Vector3(0f, 0.015f, 0f), Vector3.zero, new Vector3(0.32f, 0.03f, 0.22f), matChassis);
            CreateNoColPrimitive(PrimitiveType.Cube, console.transform, "Mesh_StandNeck",
                new Vector3(0f, 0.11f, 0.04f), Vector3.zero, new Vector3(0.08f, 0.18f, 0.06f), matAccent);
            CreateNoColPrimitive(PrimitiveType.Cube, console.transform, "Mesh_MonitorFrame",
                new Vector3(0f, 0.36f, 0f), Vector3.zero, new Vector3(0.74f, 0.44f, 0.07f), matChassis);
            CreateNoColPrimitive(PrimitiveType.Cube, console.transform, "Mesh_PowerLED",
                new Vector3(0.32f, 0.165f, -0.037f), Vector3.zero, new Vector3(0.016f, 0.008f, 0.004f), matLedGreen);
            CreateNoColPrimitive(PrimitiveType.Cube, console.transform, "Mesh_ControlDeck",
                new Vector3(0f, 0.025f, -0.24f), new Vector3(8f, 0f, 0f), new Vector3(0.46f, 0.035f, 0.16f), matAccent);

            // 모니터 스크린 Quad (16:9, 본체 앞면 -0.035보다 앞인 -0.038에 배치)
            CreateNoColPrimitive(PrimitiveType.Quad, console.transform, "Mesh_MonitorScreen",
                new Vector3(0f, 0.365f, -0.038f), Vector3.zero, new Vector3(0.66f, 0.371f, 1f), matCctvScreen);

            // 모니터 정면 시점 고정용 ViewAnchor
            GameObject anchor = new GameObject("ViewAnchor");
            anchor.transform.SetParent(console.transform, false);
            anchor.transform.localPosition = new Vector3(0f, 0.365f, -0.50f);
            anchor.transform.localRotation = Quaternion.identity;

            // 모니터 World-Space OSD 캔버스 (640 x 360)
            GameObject osdCanvasObj = new GameObject("Canvas_CctvOSD", typeof(RectTransform), typeof(Canvas));
            osdCanvasObj.transform.SetParent(console.transform, false);
            RectTransform osdRt = osdCanvasObj.GetComponent<RectTransform>();
            osdRt.sizeDelta = new Vector2(640f, 360f);
            osdRt.localPosition = new Vector3(0f, 0.365f, -0.041f);
            osdRt.localRotation = Quaternion.identity;
            osdRt.localScale = new Vector3(0.66f / 640f, 0.371f / 360f, 1f);
            osdCanvasObj.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            RectTransform topBar = CreateUiPanel(osdRt, "TopBar",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(640f, 38f), new Color(0.02f, 0.04f, 0.03f, 0.72f));

            TMP_Text txtHeader = CreateUiText(topBar, "Txt_ChannelHeader", font, "● REC  CAM-01  ·  1층 로비  (1/3)", 17,
                TextAlignmentOptions.MidlineLeft, new Color(0.84f, 0.96f, 0.88f, 1f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(400f, 32f));

            TMP_Text txtTime = CreateUiText(topBar, "Txt_Timestamp", font, "2024-11-03  02:14:00", 15,
                TextAlignmentOptions.MidlineRight, new Color(0.75f, 0.88f, 0.80f, 0.92f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-14f, 0f), new Vector2(210f, 32f));

            RectTransform bottomBar = CreateUiPanel(osdRt, "BottomBar",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(640f, 34f), new Color(0.02f, 0.04f, 0.03f, 0.72f));

            TMP_Text txtHint = CreateUiText(bottomBar, "Txt_ControlHint", font, "보안 관제 시스템 대기 중", 15,
                TextAlignmentOptions.Center, new Color(0.80f, 0.90f, 0.84f, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(600f, 28f));

            // CCTVConsoleInteractable 컴포넌트 연결
            CCTVConsoleInteractable controller = console.AddComponent<CCTVConsoleInteractable>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("sharedCctvTexture").objectReferenceValue = cctvRt;
            so.FindProperty("cctvScreenMaterial").objectReferenceValue = matCctvScreen;
            so.FindProperty("viewAnchor").objectReferenceValue = anchor.transform;
            so.FindProperty("channelHeaderText").objectReferenceValue = txtHeader;
            so.FindProperty("timestampText").objectReferenceValue = txtTime;
            so.FindProperty("controlHintText").objectReferenceValue = txtHint;

            SerializedProperty chProp = so.FindProperty("channels");
            chProp.arraySize = 3;
            SetChannelElement(chProp.GetArrayElementAtIndex(0), "CAM-01", "1층 로비", cam1);
            SetChannelElement(chProp.GetArrayElementAtIndex(1), "CAM-02", "1층 주 복도", cam2);
            SetChannelElement(chProp.GetArrayElementAtIndex(2), "CAM-03", "복도 끝 비상구", cam3);
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursive(console, interactableLayer);
        }

        private static ManualRenderCamera CreateCctvCamera(
            Transform parent, string name, Vector3 pos, Vector3 lookTarget,
            RenderTexture rt, int playerLayer, int lensOnlyLayer, Material matHousing)
        {
            GameObject camObj = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(camObj, $"Create {name}");
            camObj.transform.SetParent(parent, false);
            camObj.transform.position = pos;
            camObj.transform.LookAt(lookTarget);

            // 눈에 보이는 소형 CCTV 하우징 (플레이어가 천장을 보면 실제 카메라가 달려 있음)
            CreateNoColPrimitive(PrimitiveType.Cube, camObj.transform, "Mesh_Housing",
                new Vector3(0f, 0f, -0.14f), Vector3.zero, new Vector3(0.11f, 0.09f, 0.22f), matHousing);

            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 30f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.03f, 0.04f);
            cam.targetTexture = rt;
            cam.cullingMask = ~0;
            if (lensOnlyLayer >= 0) cam.cullingMask |= (1 << lensOnlyLayer);

            UniversalAdditionalCameraData urp = camObj.GetComponent<UniversalAdditionalCameraData>();
            if (urp == null) urp = camObj.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = false;

            ManualRenderCamera manual = camObj.AddComponent<ManualRenderCamera>();
            SerializedObject mSo = new SerializedObject(manual);
            mSo.FindProperty("sharedTargetTexture").objectReferenceValue = rt;
            mSo.FindProperty("targetFps").floatValue = 14f;
            mSo.FindProperty("renderOnStart").boolValue = false;
            mSo.ApplyModifiedPropertiesWithoutUndo();
            return manual;
        }

        private static void PolishPauseMenuDarkTheme()
        {
            Transform pauseCanvas = FindByPath("06_UI/Menus/Canvas_Pause");
            if (pauseCanvas == null) return;

            Color normalCol = new Color(0.086f, 0.102f, 0.125f, 0.94f);
            Color hoverCol = new Color(0.165f, 0.192f, 0.235f, 1.0f);
            Color pressedCol = new Color(0.055f, 0.067f, 0.082f, 1.0f);
            Color textLight = new Color(0.93f, 0.95f, 0.97f, 1.0f);

            foreach (Button btn in pauseCanvas.GetComponentsInChildren<Button>(true))
            {
                Undo.RecordObject(btn, "Style Pause Button");
                ColorBlock cb = btn.colors;
                cb.normalColor = normalCol;
                cb.highlightedColor = hoverCol;
                cb.selectedColor = hoverCol;
                cb.pressedColor = pressedCol;
                cb.colorMultiplier = 1f;
                btn.colors = cb;

                if (btn.targetGraphic is Image img)
                {
                    Undo.RecordObject(img, "Style Button Image");
                    img.color = Color.white;
                }

                TMP_Text label = btn.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    Undo.RecordObject(label, "Style Button Text");
                    label.color = textLight;
                }
            }

            foreach (Slider slider in pauseCanvas.GetComponentsInChildren<Slider>(true))
            {
                Transform bg = slider.transform.Find("Background");
                if (bg != null && bg.TryGetComponent(out Image bgImg))
                {
                    Undo.RecordObject(bgImg, "Style Slider BG");
                    bgImg.color = new Color(0.15f, 0.17f, 0.22f, 1f);
                }

                if (slider.fillRect != null && slider.fillRect.TryGetComponent(out Image fillImg))
                {
                    Undo.RecordObject(fillImg, "Style Slider Fill");
                    fillImg.color = new Color(0.42f, 0.58f, 0.76f, 1f);
                }

                if (slider.handleRect != null && slider.handleRect.TryGetComponent(out Image handleImg))
                {
                    Undo.RecordObject(handleImg, "Style Slider Handle");
                    handleImg.color = new Color(0.90f, 0.93f, 0.97f, 1f);
                }
            }
        }

        private static void UpgradeFrontDeskLamp(Transform interactablesParent)
        {
            Transform lamp = interactablesParent.Find("Test_LampSwitch");
            if (lamp == null) return;

            Material matBrass = EnsureLitMaterial("M_LampBrass", new Color(0.32f, 0.26f, 0.17f), 0.75f, 0.55f);
            Material matShade = EnsureLitMaterial("M_LampShade", new Color(0.14f, 0.24f, 0.18f), 0.05f, 0.25f);

            Undo.RecordObject(lamp, "Upgrade Desk Lamp");
            lamp.position = new Vector3(-0.4f, 1.10f, 5.2f);
            lamp.rotation = Quaternion.identity;
            lamp.localScale = Vector3.one;

            MeshRenderer oldMr = lamp.GetComponent<MeshRenderer>();
            if (oldMr != null) Undo.DestroyObjectImmediate(oldMr);
            MeshFilter oldMf = lamp.GetComponent<MeshFilter>();
            if (oldMf != null) Undo.DestroyObjectImmediate(oldMf);

            BoxCollider col = lamp.GetComponent<BoxCollider>();
            if (col == null) col = Undo.AddComponent<BoxCollider>(lamp.gameObject);
            col.center = new Vector3(0f, 0.22f, 0f);
            col.size = new Vector3(0.28f, 0.44f, 0.28f);

            DestroyChildIfExists(lamp, "Lamp_Base");
            DestroyChildIfExists(lamp, "Lamp_Stem");
            DestroyChildIfExists(lamp, "Lamp_Shade");

            CreateNoColPrimitive(PrimitiveType.Cylinder, lamp, "Lamp_Base",
                new Vector3(0f, 0.015f, 0f), Vector3.zero, new Vector3(0.16f, 0.015f, 0.16f), matBrass);
            CreateNoColPrimitive(PrimitiveType.Cylinder, lamp, "Lamp_Stem",
                new Vector3(0f, 0.16f, 0f), Vector3.zero, new Vector3(0.025f, 0.14f, 0.025f), matBrass);
            CreateNoColPrimitive(PrimitiveType.Cylinder, lamp, "Lamp_Shade",
                new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(0.24f, 0.08f, 0.24f), matShade);

            Light lampLight = lamp.GetComponentInChildren<Light>(true);
            if (lampLight != null)
            {
                Undo.RecordObject(lampLight.transform, "Adjust Lamp Light Pos");
                lampLight.transform.localPosition = new Vector3(0f, 0.26f, 0f);
            }

            SetLayerRecursive(lamp.gameObject, lamp.gameObject.layer);
        }

        private static void SetChannelElement(SerializedProperty elem, string code, string label, ManualRenderCamera cam)
        {
            elem.FindPropertyRelative("channelCode").stringValue = code;
            elem.FindPropertyRelative("locationLabel").stringValue = label;
            elem.FindPropertyRelative("cameraController").objectReferenceValue = cam;
        }

        private static GameObject CreateNoColPrimitive(
            PrimitiveType type, Transform parent, string name,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static RectTransform CreateUiPanel(
            RectTransform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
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
            Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static RenderTexture EnsureRenderTexture(string path, int width, int height)
        {
            EnsureFolder(RenderTexFolder);
            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (rt == null)
            {
                rt = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32);
                rt.filterMode = FilterMode.Bilinear;
                AssetDatabase.CreateAsset(rt, path);
            }
            return rt;
        }

        private static Material EnsureCctvScreenMaterial(string name, RenderTexture rt)
        {
            EnsureFolder(MaterialsFolder);
            string path = $"{MaterialsFolder}/{name}.mat";
            Shader shader = Shader.Find("Aftertone/URP/CCTVFeed");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetTexture("_BaseMap", rt);
            EditorUtility.SetDirty(mat);
            return mat;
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

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Undo.DestroyObjectImmediate(child.gameObject);
        }

        private static void SetLayerRecursive(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform t in obj.transform) SetLayerRecursive(t.gameObject, layer);
        }
    }
}
#endif