using System.Collections;
using UnityEngine;

namespace LudoTournament.Utils
{
    public class TokenAnimator : MonoBehaviour
    {
        public float moveDuration = 0.15f;

        public IEnumerator MoveTo(Transform target, Vector3 endPos, System.Action onComplete = null)
        {
            Vector3 start = target.position;
            float elapsed = 0f;
            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / moveDuration);
                target.position = Vector3.Lerp(start, endPos, t);
                yield return null;
            }
            target.position = endPos;
            onComplete?.Invoke();
        }
    }
}
