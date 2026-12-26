using System.Collections.Generic;
using UnityEngine;

namespace HarputEscape
{
    public enum EraMode
    {
        Only1122,
        OnlyToday
    }

    public class EraObject : MonoBehaviour
    {
        public EraMode mode = EraMode.Only1122;

        private static readonly List<EraObject> All = new List<EraObject>();

        private void Awake()
        {
            if (!All.Contains(this))
                All.Add(this);
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnEraChanged += ApplyEra;
            ApplyEra();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnEraChanged -= ApplyEra;
                GameManager.Instance.OnEraChanged += ApplyEra;
            }
            ApplyEra();
        }

        private void OnDestroy()
        {
            All.Remove(this);
            if (GameManager.Instance != null)
                GameManager.Instance.OnEraChanged -= ApplyEra;
        }

        private void ApplyEra()
        {
            bool today = GameManager.Instance != null && GameManager.Instance.IsEraToday;
            bool shouldBeActive = (mode == EraMode.OnlyToday && today) || (mode == EraMode.Only1122 && !today);
            if (gameObject.activeSelf != shouldBeActive)
                gameObject.SetActive(shouldBeActive);
        }

        /// <summary>
        /// Prevents returning to 1122 if the player is standing inside an Only1122 wall collider.
        /// </summary>
        public static bool CanReturnTo1122(Vector3 playerPos, float radius = 0.42f, float height = 1.6f)
        {
            Bounds playerBounds = new Bounds(playerPos + Vector3.up * (height * 0.5f), new Vector3(radius * 2f, height, radius * 2f));
            foreach (var obj in All)
            {
                if (obj == null || obj.mode != EraMode.Only1122) continue;
                var cols = obj.GetComponentsInChildren<Collider>(true);
                foreach (var c in cols)
                {
                    if (c == null || c.isTrigger) continue;
                    if (c is BoxCollider bc)
                    {
                        Transform t = bc.transform;
                        Vector3 localPt = t.InverseTransformPoint(playerPos + Vector3.up * (height * 0.5f));
                        Vector3 half = bc.size * 0.5f;
                        Vector3 pad = new Vector3(radius / Mathf.Max(0.01f, t.lossyScale.x), 0f, radius / Mathf.Max(0.01f, t.lossyScale.z));
                        if (Mathf.Abs(localPt.x - bc.center.x) < half.x + pad.x &&
                            Mathf.Abs(localPt.z - bc.center.z) < half.z + pad.z &&
                            Mathf.Abs(localPt.y - bc.center.y) < half.y + height * 0.4f)
                        {
                            return false;
                        }
                    }
                    else if (c.bounds.Intersects(playerBounds))
                    {
                        return false;
                    }
                }
            }
            return true;
        }
    }
}
