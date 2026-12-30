#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Aftertone.Core;
using Aftertone.Environment;
using Aftertone.Rendering;
using Aftertone.Tools;
using Aftertone.UI;

namespace Aftertone.EditorTools
{
    public static class Phase3SurvivalSetup
    {
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";
        private const string SfxDir = "Assets/_Project/Audio/SFX";
        private const int SampleRate = 22050;

        [MenuItem("Aftertone/Build/Setup Phase 3 Sanity & Consumables")]
        public static void SetupSurvivalSystems()
        {
            Transform hudCanvas = FindByPath("06_UI/HUD/Canvas_HUD");
            Transform interactablesParent = FindByPath("02_WORLD/Interactables");
            Transform globalVolumeTf = FindByPath("01_LIGHTING_AND_VOLUMES/Volumes_And_Probes/GlobalVolume_Base");

            if (hudCanvas == null || interactablesParent == null || globalVolumeTf == null)
            {
                EditorUtility.DisplayDialog(
                    "필수 씬 오브젝트 없음",
                    "Canvas_HUD, 02_WORLD/Interactables, GlobalVolume_Base가 현재 씬에 모두 있어야 합니다.",
                    "확인");
                return;
            }

            bool proceed = EditorUtility.DisplayDialog(
                "Phase 3-1 생존 시스템 구축",
                "다음 항목을 프로젝트와 현재 씬에 자동 구성합니다:\n\n" +
                "1. Player.prefab에 SanitySystem + ConsumableInventory 부착\n" +
                "2. GlobalVolume_Base에 SanityPostProcessController 연결\n" +
                "3. 심박음 / 소모품 사용 임시 WAV 2종 생성 및 연결\n" +
                "4. Canvas_HUD에 좌측 하단 최소 생존 상태 & 알림 토스트 추가\n" +
                "5. 프런트(배터리) · 관리실 데스크(진정제) 3D 픽업 배치\n\n진행할까요?",
                "적용",
                "취소");

            if (!proceed) return;

            TMP_FontAsset font = FindPretendardFont();
            if (font == null || font.name.Contains("LiberationSans"))
            {
                EditorUtility.DisplayDialog("Pretendard SDF 필요", "Pretendard SDF 폰트 에셋을 찾지 못했습니다.", "확인");
                return;
            }

            Directory.CreateDirectory(SfxDir);
            string heartbeatPath = $"{SfxDir}/SFX_Heartbeat_Loop.wav";
            string consumePath = $"{SfxDir}/SFX_Consume_Item.wav";
            WriteWav(heartbeatPath, GenerateHeartbeatLoop(1.1f));
            WriteWav(consumePath, GenerateConsumeSound(0.24f));
            AssetDatabase.Refresh();

            AudioClip clipHeartbeat = AssetDatabase.LoadAssetAtPath<AudioClip>(heartbeatPath);
            AudioClip clipConsume = AssetDatabase.LoadAssetAtPath<AudioClip>(consumePath);
            AudioClip clipPickup = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxDir}/SFX_Click_Tool.wav");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Setup Phase 3 Sanity & Consumables");

            // 1. Player.prefab 업데이트
            WirePlayerPrefab(clipHeartbeat, clipConsume);

            // 2. GlobalVolume_Base에 SanityPostProcessController 부착
            if (globalVolumeTf.GetComponent<SanityPostProcessController>() == null)
            {
                Undo.AddComponent<SanityPostProcessController>(globalVolumeTf.gameObject);
            }

            // 3. Canvas_HUD에 생존 상태 UI 구성
            BuildSurvivalHud(hudCanvas, font);

            // 4. 배터리 & 진정제 3D 픽업 배치
            BuildConsumablePickups(interactablesParent, clipPickup);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("<color=#6EE7B7>[Aftertone] Phase 3-1 정신력·포스트 프로세싱 왜곡·소모품 시스템 구축 완료!</color>");
        }

        private static void WirePlayerPrefab(AudioClip heartbeatClip, AudioClip consumeClip)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) == null) return;

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                SanitySystem sanity = root.GetComponent<SanitySystem>();
                if (sanity == null) sanity = root.AddComponent<SanitySystem>();
                SerializedObject sSo = new SerializedObject(sanity);
                sSo.FindProperty("heartbeatLoopClip").objectReferenceValue = heartbeatClip;
                sSo.ApplyModifiedPropertiesWithoutUndo();

                ConsumableInventory inv = root.GetComponent<ConsumableInventory>();
                if (inv == null) inv = root.AddComponent<ConsumableInventory>();
                SerializedObject iSo = new SerializedObject(inv);
                iSo.FindProperty("consumeClip").objectReferenceValue = consumeClip;
                iSo.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildSurvivalHud(Transform hudCanvas, TMP_FontAsset font)
        {
            DestroyChildIfExists(hudCanvas, "SurvivalStatusPanel");
            DestroyChildIfExists(hudCanvas, "ToastRoot");

            // 좌측 하단 최소 생존 패널
            RectTransform panel = CreatePanel(hudCanvas as RectTransform, "SurvivalStatusPanel",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(28f, 24f), new Vector2(310f, 102f), new Color(0.05f, 0.06f, 0.08f, 0.62f));

            // 1행: 정신 상태
            CreateText(panel, "Label_Sanity", font, "정신 상태", 17, TextAlignmentOptions.MidlineLeft,
                new Color(0.68f, 0.74f, 0.80f, 0.9f), new Vector2(14f, 68f), new Vector2(96f, 28f));
            TMP_Text valSanity = CreateText(panel, "Val_Sanity", font, "안정 (100%)", 17, TextAlignmentOptions.MidlineRight,
                new Color(0.76f, 0.88f, 0.82f, 0.95f), new Vector2(114f, 68f), new Vector2(182f, 28f));

            // 2행: 배터리 [B]
            CreateText(panel, "Label_Battery", font, "[B] 배터리", 16, TextAlignmentOptions.MidlineLeft,
                new Color(0.68f, 0.74f, 0.80f, 0.9f), new Vector2(14f, 38f), new Vector2(140f, 26f));
            TMP_Text valBattery = CreateText(panel, "Val_Battery", font, "0", 16, TextAlignmentOptions.MidlineRight,
                new Color(0.90f, 0.93f, 0.96f, 0.95f), new Vector2(160f, 38f), new Vector2(136f, 26f));

            // 3행: 진정제 [H]
            CreateText(panel, "Label_Sedative", font, "[H] 진정제", 16, TextAlignmentOptions.MidlineLeft,
                new Color(0.68f, 0.74f, 0.80f, 0.9f), new Vector2(14f, 10f), new Vector2(140f, 26f));
            TMP_Text valSedative = CreateText(panel, "Val_Sedative", font, "0", 16, TextAlignmentOptions.MidlineRight,
                new Color(0.90f, 0.93f, 0.96f, 0.95f), new Vector2(160f, 10f), new Vector2(136f, 26f));

            // 하단 중앙 알림 토스트
            RectTransform toastRoot = CreatePanel(hudCanvas as RectTransform, "ToastRoot",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 88f), new Vector2(460f, 44f), new Color(0.06f, 0.08f, 0.11f, 0.82f));

            TMP_Text toastTxt = CreateText(toastRoot, "Txt_Toast", font, "상태 알림", 18, TextAlignmentOptions.Center,
                new Color(0.94f, 0.95f, 0.97f, 1f), new Vector2(12f, 4f), new Vector2(436f, 36f));

            SurvivalStatusHUD hud = hudCanvas.GetComponent<SurvivalStatusHUD>();
            if (hud == null) hud = Undo.AddComponent<SurvivalStatusHUD>(hudCanvas.gameObject);

            SanitySystem playerSanity = Object.FindFirstObjectByType<SanitySystem>();
            ConsumableInventory playerInv = Object.FindFirstObjectByType<ConsumableInventory>();

            SerializedObject so = new SerializedObject(hud);
            so.FindProperty("sanitySystem").objectReferenceValue = playerSanity;
            so.FindProperty("inventory").objectReferenceValue = playerInv;
            so.FindProperty("valSanityText").objectReferenceValue = valSanity;
            so.FindProperty("valBatteryCountText").objectReferenceValue = valBattery;
            so.FindProperty("valSedativeCountText").objectReferenceValue = valSedative;
            so.FindProperty("toastRoot").objectReferenceValue = toastRoot.gameObject;
            so.FindProperty("toastText").objectReferenceValue = toastTxt;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildConsumablePickups(Transform parent, AudioClip pickupClip)
        {
            int interactableLayer = LayerMask.NameToLayer("Interactable");
            if (interactableLayer < 0) interactableLayer = 0;

            Material matBatBody = EnsureLitMaterial("M_Item_BatteryBody", new Color(0.12f, 0.14f, 0.18f), 0.5f, 0.45f);
            Material matBatTop = EnsureLitMaterial("M_Item_BatteryAccent", new Color(0.76f, 0.52f, 0.14f), 0.7f, 0.55f);
            Material matMedBottle = EnsureLitMaterial("M_Item_SedativeBottle", new Color(0.86f, 0.88f, 0.90f), 0.05f, 0.40f);
            Material matMedCap = EnsureLitMaterial("M_Item_SedativeCap", new Color(0.20f, 0.48f, 0.42f), 0.1f, 0.35f);

            // 1. 프런트 데스크 위 배터리 (Y = 1.10 위 밀착)
            DestroyChildIfExists(parent, "Pickup_Battery_Lobby");
            GameObject bat = new GameObject("Pickup_Battery_Lobby");
            Undo.RegisterCreatedObjectUndo(bat, "Create Pickup_Battery_Lobby");
            bat.transform.SetParent(parent, false);
            bat.transform.position = new Vector3(-1.65f, 1.10f, 5.18f);
            bat.transform.rotation = Quaternion.Euler(0f, -15f, 0f);

            BoxCollider batCol = bat.AddComponent<BoxCollider>();
            batCol.center = new Vector3(0f, 0.05f, 0f);
            batCol.size = new Vector3(0.22f, 0.14f, 0.22f);

            CreateNoColPrim(PrimitiveType.Cylinder, bat.transform, "Visual_BatteryBody",
                new Vector3(0f, 0.045f, 0f), Vector3.zero, new Vector3(0.036f, 0.045f, 0.036f), matBatBody);
            CreateNoColPrim(PrimitiveType.Cylinder, bat.transform, "Visual_BatteryCap",
                new Vector3(0f, 0.092f, 0f), Vector3.zero, new Vector3(0.020f, 0.008f, 0.020f), matBatTop);

            ConsumablePickupInteractable batPickup = bat.AddComponent<ConsumablePickupInteractable>();
            WirePickup(batPickup, ConsumableType.Battery, 1, "배터리", pickupClip);
            SetLayerRecursive(bat, interactableLayer);

            // 2. 관리실 데스크 위 진정제 약병 (Y = 0.80 위 밀착)
            DestroyChildIfExists(parent, "Pickup_Sedative_ControlRoom");
            GameObject med = new GameObject("Pickup_Sedative_ControlRoom");
            Undo.RegisterCreatedObjectUndo(med, "Create Pickup_Sedative_ControlRoom");
            med.transform.SetParent(parent, false);
            med.transform.position = new Vector3(-1.25f, 0.80f, 9.20f);
            med.transform.rotation = Quaternion.Euler(0f, 20f, 0f);

            BoxCollider medCol = med.AddComponent<BoxCollider>();
            medCol.center = new Vector3(0f, 0.06f, 0f);
            medCol.size = new Vector3(0.22f, 0.16f, 0.22f);

            CreateNoColPrim(PrimitiveType.Cylinder, med.transform, "Visual_Bottle",
                new Vector3(0f, 0.048f, 0f), Vector3.zero, new Vector3(0.052f, 0.048f, 0.052f), matMedBottle);
            CreateNoColPrim(PrimitiveType.Cylinder, med.transform, "Visual_Cap",
                new Vector3(0f, 0.104f, 0f), Vector3.zero, new Vector3(0.042f, 0.012f, 0.042f), matMedCap);

            ConsumablePickupInteractable medPickup = med.AddComponent<ConsumablePickupInteractable>();
            WirePickup(medPickup, ConsumableType.Sedative, 1, "진정제", pickupClip);
            SetLayerRecursive(med, interactableLayer);
        }

        private static void WirePickup(ConsumablePickupInteractable p, ConsumableType type, int amount, string label, AudioClip clip)
        {
            SerializedObject so = new SerializedObject(p);
            so.FindProperty("consumableType").enumValueIndex = (int)type;
            so.FindProperty("amount").intValue = amount;
            so.FindProperty("displayName").stringValue = label;
            if (clip != null) so.FindProperty("pickupClip").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static float[] GenerateHeartbeatLoop(float seconds)
        {
            int count = Mathf.RoundToInt(SampleRate * seconds);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float lub = PulseBeat(t, 0.06f, 52f, 0.85f);
                float dub = PulseBeat(t, 0.27f, 44f, 0.62f);
                data[i] = Mathf.Clamp((lub + dub) * 0.9f, -0.95f, 0.95f);
            }
            return data;
        }

        private static float PulseBeat(float t, float start, float freq, float gain)
        {
            if (t < start) return 0f;
            float dt = t - start;
            if (dt > 0.20f) return 0f;
            float env = Mathf.Sin(Mathf.Min(1f, dt * 45f) * Mathf.PI * 0.5f) * Mathf.Exp(-dt * 24f);
            return Mathf.Sin(2f * Mathf.PI * freq * dt) * env * gain;
        }

        private static float[] GenerateConsumeSound(float seconds)
        {
            int count = Mathf.RoundToInt(SampleRate * seconds);
            float[] data = new float[count];
            System.Random rng = new System.Random(707);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float click1 = Mathf.Sin(2f * Mathf.PI * 760f * t) * Mathf.Exp(-t * 36f) * 0.45f;
                float click2 = t > 0.09f ? Mathf.Sin(2f * Mathf.PI * 1080f * (t - 0.09f)) * Mathf.Exp(-(t - 0.09f) * 32f) * 0.45f : 0f;
                float rustle = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 18f) * 0.12f;
                data[i] = Mathf.Clamp(click1 + click2 + rustle, -0.95f, 0.95f);
            }
            return data;
        }

        private static void WriteWav(string path, float[] samples)
        {
            int byteCount = samples.Length * 2;
            using FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using BinaryWriter bw = new BinaryWriter(fs);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + byteCount);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(SampleRate);
            bw.Write(SampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(byteCount);
            for (int i = 0; i < samples.Length; i++)
            {
                bw.Write((short)Mathf.Clamp(samples[i] * 32767f, -32768f, 32767f));
            }
        }

        private static RectTransform CreatePanel(
            RectTransform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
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

        private static TMP_Text CreateText(
            RectTransform parent, string name, TMP_FontAsset font, string text, float size,
            TextAlignmentOptions align, Color color, Vector2 pos, Vector2 rectSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = pos;
            rt.sizeDelta = rectSize;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void CreateNoColPrim(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
        }

        private static Material EnsureLitMaterial(string name, Color color, float metallic, float smoothness)
        {
            if (!Directory.Exists(MaterialsFolder)) { Directory.CreateDirectory(MaterialsFolder); AssetDatabase.Refresh(); }
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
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