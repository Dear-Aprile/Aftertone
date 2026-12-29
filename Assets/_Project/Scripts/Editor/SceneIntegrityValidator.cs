#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using Aftertone.Core;

namespace Aftertone.EditorTools
{
    public static class SceneIntegrityValidator
    {
        [MenuItem("Aftertone/Validate/Run Scene Integrity Check")]
        public static void RunCheck()
        {
            int warningCount = 0;

            // 1. TMP 폰트 체크 (LiberationSans 혼입 금지)
            TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (TMP_Text txt in texts)
            {
                if (txt.font == null)
                {
                    Debug.LogWarning($"[Validator] 폰트가 비어있는 TMP 텍스트: {GetHierarchyPath(txt.transform)}", txt);
                    warningCount++;
                }
                else if (txt.font.name.Contains("LiberationSans"))
                {
                    Debug.LogWarning($"[Validator] 기본 LiberationSans SDF가 남아있습니다 (Pretendard 교체 필요): {GetHierarchyPath(txt.transform)}", txt);
                    warningCount++;
                }

                RectTransform rt = txt.rectTransform;
                if (rt != null && (rt.rect.height <= 0.1f || rt.rect.width <= 0.1f))
                {
                    Debug.LogWarning($"[Validator] UI 텍스트 크기가 0입니다: {GetHierarchyPath(txt.transform)} ({rt.rect.width:F1} x {rt.rect.height:F1})", txt);
                    warningCount++;
                }
            }

            // 2. 3D 오디오 소스 spatialBlend 체크
            AudioSource[] audioSources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (AudioSource src in audioSources)
            {
                string path = GetHierarchyPath(src.transform);
                bool isUnder3DFolder = path.Contains("SFX_3D");
                if (isUnder3DFolder && src.spatialBlend < 0.99f)
                {
                    Debug.LogWarning($"[Validator] SFX_3D 하위 AudioSource의 spatialBlend가 1이 아닙니다 ({src.spatialBlend:F2}): {path}", src);
                    warningCount++;
                }
            }

            // 3. 상호작용 오브젝트 콜라이더 & 레이어 점검
            int playerLayer = LayerMask.NameToLayer("Player");
            MonoBehaviour[] behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (MonoBehaviour mb in behaviours)
            {
                if (mb is IInteractable)
                {
                    Collider col = mb.GetComponentInChildren<Collider>(true);
                    if (col == null)
                    {
                        Debug.LogWarning($"[Validator] IInteractable 오브젝트에 Collider가 없습니다: {GetHierarchyPath(mb.transform)}", mb);
                        warningCount++;
                    }
                    else if (playerLayer >= 0 && col.gameObject.layer == playerLayer)
                    {
                        Debug.LogWarning($"[Validator] IInteractable 콜라이더가 Player 레이어로 되어 있어 감지되지 않습니다: {GetHierarchyPath(col.transform)}", col);
                        warningCount++;
                    }
                }
            }

            if (warningCount == 0)
            {
                Debug.Log("<color=#6EE7B7>[Validator] 통과! 현재 씬의 폰트·UI·3D오디오·상호작용 무결성에 문제가 없습니다.</color>");
            }
            else
            {
                Debug.LogWarning($"[Validator] 총 {warningCount}개의 점검 항목이 발견되었습니다. 위 경고를 확인하세요.");
            }
        }

        private static string GetHierarchyPath(Transform target)
        {
            string path = target.name;
            while (target.parent != null)
            {
                target = target.parent;
                path = target.name + "/" + path;
            }
            return path;
        }
    }
}
#endif