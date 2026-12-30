#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aftertone.AI;
using Aftertone.Core;
using Aftertone.Environment;
using Aftertone.Player;
using Aftertone.Tools;

namespace Aftertone.EditorTools
{
    public static class VerticalSliceAudioSetup
    {
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string AmbienceDir = "Assets/_Project/Audio/Ambience";
        private const string SfxDir = "Assets/_Project/Audio/SFX";
        private const int SampleRate = 22050;

        [MenuItem("Aftertone/Build/Generate & Wire Vertical Slice Audio")]
        public static void GenerateAndWireAudio()
        {
            Transform ambienceParent = FindByPath("05_AUDIO/Ambience");
            Transform sfx3DParent = FindByPath("05_AUDIO/SFX_3D");

            if (ambienceParent == null || sfx3DParent == null)
            {
                EditorUtility.DisplayDialog(
                    "표준 하이라키 필요",
                    "현재 씬에 05_AUDIO/Ambience 및 05_AUDIO/SFX_3D 컨테이너가 없습니다.",
                    "확인");
                return;
            }

            bool proceed = EditorUtility.DisplayDialog(
                "버티컬 슬라이스 사운드 생성 및 연결",
                "임시 프로시저럴 WAV 6종을 생성하고 아래 대상에 자동 연결합니다:\n\n" +
                "- 05_AUDIO/Ambience (야간 빗소리·공조음 루프)\n" +
                "- 05_AUDIO/SFX_3D (복도 형광등 3D 윙 소리 + 동적 차음)\n" +
                "- Player.prefab (발소리 컨트롤러 + 손전등·스마트폰 클릭음)\n" +
                "- CCTV 채널 전환음 · 픽업음 · 렌즈 귀신 소멸음\n\n계속할까요?",
                "생성 및 연결",
                "취소");

            if (!proceed) return;

            Directory.CreateDirectory(AmbienceDir);
            Directory.CreateDirectory(SfxDir);

            // 1. 경량 WAV 6종 생성 (이미 실제 사운드로 교체하지 않았을 때 생성)
            string rainPath = $"{AmbienceDir}/Amb_RainNight_Loop.wav";
            string humPath = $"{SfxDir}/SFX_FluorescentHum_Loop.wav";
            string stepPath = $"{SfxDir}/SFX_Footstep_Tile.wav";
            string clickPath = $"{SfxDir}/SFX_Click_Tool.wav";
            string cctvPath = $"{SfxDir}/SFX_Cctv_Switch.wav";
            string vanishPath = $"{SfxDir}/SFX_Ghost_Vanish.wav";

            WriteWav(rainPath, GenerateRainLoop(4.0f));
            WriteWav(humPath, GenerateFluorescentHumLoop(2.0f));
            WriteWav(stepPath, GenerateFootstepTile(0.16f));
            WriteWav(clickPath, GenerateToolClick(0.08f));
            WriteWav(cctvPath, GenerateCctvSwitch(0.14f));
            WriteWav(vanishPath, GenerateGhostVanish(1.35f));

            AssetDatabase.Refresh();

            AudioClip clipRain = AssetDatabase.LoadAssetAtPath<AudioClip>(rainPath);
            AudioClip clipHum = AssetDatabase.LoadAssetAtPath<AudioClip>(humPath);
            AudioClip clipStep = AssetDatabase.LoadAssetAtPath<AudioClip>(stepPath);
            AudioClip clipClick = AssetDatabase.LoadAssetAtPath<AudioClip>(clickPath);
            AudioClip clipCctv = AssetDatabase.LoadAssetAtPath<AudioClip>(cctvPath);
            AudioClip clipVanish = AssetDatabase.LoadAssetAtPath<AudioClip>(vanishPath);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Wire Vertical Slice Audio");

            // 2. 05_AUDIO/Ambience 배치
            DestroyChildIfExists(ambienceParent, "Ambience_RainNight");
            GameObject rainObj = new GameObject("Ambience_RainNight");
            Undo.RegisterCreatedObjectUndo(rainObj, "Create Ambience_RainNight");
            rainObj.transform.SetParent(ambienceParent, false);
            SceneAmbienceStarter starter = rainObj.AddComponent<SceneAmbienceStarter>();
            SerializedObject starterSo = new SerializedObject(starter);
            starterSo.FindProperty("ambienceClip").objectReferenceValue = clipRain;
            starterSo.FindProperty("volume").floatValue = 0.36f;
            starterSo.ApplyModifiedPropertiesWithoutUndo();

            // 3. 05_AUDIO/SFX_3D 복도 형광등 3D 음원 + 동적 차음 배치
            DestroyChildIfExists(sfx3DParent, "SFX3D_Corridor_FluorescentHum");
            GameObject humObj = new GameObject("SFX3D_Corridor_FluorescentHum");
            Undo.RegisterCreatedObjectUndo(humObj, "Create SFX3D_Corridor_FluorescentHum");
            humObj.transform.SetParent(sfx3DParent, false);
            humObj.transform.position = new Vector3(3.2f, 3.45f, 13.5f);

            AudioSource humSrc = humObj.AddComponent<AudioSource>();
            humSrc.clip = clipHum;
            humSrc.loop = true;
            humSrc.playOnAwake = true;
            humSrc.volume = 0.28f;
            humSrc.spatialBlend = 1f;
            humSrc.rolloffMode = AudioRolloffMode.Logarithmic;
            humSrc.minDistance = 1.2f;
            humSrc.maxDistance = 11.5f;

            humObj.AddComponent<AudioLowPassFilter>();
            humObj.AddComponent<SpatialAudioOcclusion>();

            // 4. 씬 내 상호작용/귀신 사운드 연결
            CCTVConsoleInteractable cctv = UnityEngine.Object.FindFirstObjectByType<CCTVConsoleInteractable>();
            if (cctv != null)
            {
                SerializedObject so = new SerializedObject(cctv);
                so.FindProperty("switchChannelClip").objectReferenceValue = clipCctv;
                so.ApplyModifiedProperties();
            }

            foreach (ToolPickupInteractable pickup in UnityEngine.Object.FindObjectsByType<ToolPickupInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SerializedObject so = new SerializedObject(pickup);
                so.FindProperty("pickupClip").objectReferenceValue = clipClick;
                so.ApplyModifiedProperties();
            }

            foreach (LensOnlyEntity ghost in UnityEngine.Object.FindObjectsByType<LensOnlyEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SerializedObject so = new SerializedObject(ghost);
                so.FindProperty("vanishClip").objectReferenceValue = clipVanish;
                so.ApplyModifiedProperties();
            }

            // 5. Player.prefab 발소리 & 장비 클릭음 연결
            WirePlayerPrefabAudio(clipStep, clipClick);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("<color=#6EE7B7>[Aftertone] Phase 2 임시 WAV 6종 생성 및 3D 사운드·동적 차음 연결 완료!</color>");
        }

        private static void WirePlayerPrefabAudio(AudioClip stepClip, AudioClip clickClip)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) == null) return;

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                FootstepController foot = root.GetComponent<FootstepController>();
                if (foot == null) foot = root.AddComponent<FootstepController>();

                SerializedObject footSo = new SerializedObject(foot);
                SerializedProperty arr = footSo.FindProperty("footstepClips");
                arr.arraySize = 1;
                arr.GetArrayElementAtIndex(0).objectReferenceValue = stepClip;
                footSo.ApplyModifiedPropertiesWithoutUndo();

                FlashlightTool flash = root.GetComponentInChildren<FlashlightTool>(true);
                if (flash != null)
                {
                    SerializedObject so = new SerializedObject(flash);
                    so.FindProperty("toggleClip").objectReferenceValue = clickClip;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PhoneTool phone = root.GetComponentInChildren<PhoneTool>(true);
                if (phone != null)
                {
                    SerializedObject so = new SerializedObject(phone);
                    so.FindProperty("toggleClip").objectReferenceValue = clickClip;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // =============== 프로시저럴 임시 사운드 파형 생성기 ===============
        private static float[] GenerateRainLoop(float seconds)
        {
            int count = Mathf.RoundToInt(SampleRate * seconds);
            float[] raw = new float[count];
            System.Random rng = new System.Random(101);

            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 = Mathf.Lerp(lp1, white, 0.14f);
                lp2 = Mathf.Lerp(lp2, lp1, 0.08f);
                float rumble = Mathf.Sin(2f * Mathf.PI * 52f * i / SampleRate) * 0.08f;
                raw[i] = Mathf.Clamp((lp1 * 0.45f + lp2 * 0.55f + rumble) * 0.55f, -0.95f, 0.95f);
            }

            // 루프 경계 클릭음 제거용 크로스페이드
            int fade = Mathf.Min(SampleRate / 4, count / 8);
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                raw[count - fade + i] = Mathf.Lerp(raw[count - fade + i], raw[i], t);
            }
            return raw;
        }

        private static float[] GenerateFluorescentHumLoop(float seconds)
        {
            int count = Mathf.RoundToInt(SampleRate * seconds);
            float[] data = new float[count];
            System.Random rng = new System.Random(202);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float s = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.25f
                        + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.45f
                        + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.16f
                        + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.04f;
                data[i] = Mathf.Clamp(s * 0.45f, -0.95f, 0.95f);
            }
            return data;
        }

        private static float[] GenerateFootstepTile(float seconds)
        {
            int count = Mathf.RoundToInt(SampleRate * seconds);
            float[] data = new float[count];
            System.Random rng = new System.Random(303);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 28f);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 55f, t / seconds) * t) * 0.7f;
                float tap = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 85f) * 0.55f;
                lp = Mathf.Lerp(lp, thud + tap, 0.35f);
                data[i] = Mathf.Clamp(lp * env * 0.95f, -0.95f, 0.95f);
            }
            return data;
        }

        private static float[] GenerateToolClick(float seconds)
        {
            int count = Mathf.RoundToInt(SampleRate * seconds);
            float[] data = new float[count];
            System.Random rng = new System.Random(404);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 95f);
                float tone = Mathf.Sin(2f * Mathf.PI * 1650f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 820f * t) * 0.35f;
                float snap = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.45f;
                data[i] = Mathf.Clamp((tone + snap) * env * 0.85f, -0.95f, 0.95f);
            }
            return data;
        }

        private static float[] GenerateCctvSwitch(float seconds)
        {
            int count = Mathf.RoundToInt(SampleRate * seconds);
            float[] data = new float[count];
            System.Random rng = new System.Random(505);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 22f);
                float beep = Mathf.Sin(2f * Mathf.PI * 980f * t) * (t < 0.055f ? 0.5f : 0f);
                float staticBurst = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.32f;
                data[i] = Mathf.Clamp((beep + staticBurst) * env * 0.75f, -0.95f, 0.95f);
            }
            return data;
        }

        private static float[] GenerateGhostVanish(float seconds)
        {
            int count = Mathf.RoundToInt(SampleRate * seconds);
            float[] data = new float[count];
            System.Random rng = new System.Random(606);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float progress = t / seconds;
                float env = Mathf.Sin(Mathf.Min(1f, progress * 6f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 2.4f);
                float subFreq = Mathf.Lerp(115f, 36f, progress);
                float sub = Mathf.Sin(2f * Mathf.PI * subFreq * t) * 0.65f;
                float eerie = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 180f, progress) * t) * 0.25f;
                float breath = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
                lp = Mathf.Lerp(lp, sub + eerie + breath, 0.18f);
                data[i] = Mathf.Clamp(lp * env * 1.1f, -0.95f, 0.95f);
            }
            return data;
        }

        private static void WriteWav(string filePath, float[] samples)
        {
            int byteCount = samples.Length * 2;
            using FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write);
            using BinaryWriter bw = new BinaryWriter(fs);

            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + byteCount);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(SampleRate);
            bw.Write(SampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(byteCount);

            for (int i = 0; i < samples.Length; i++)
            {
                short val = (short)Mathf.Clamp(samples[i] * 32767f, -32768f, 32767f);
                bw.Write(val);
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
    }
}
#endif