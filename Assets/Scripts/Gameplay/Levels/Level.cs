using UnityEngine;

namespace BlindDelivery.Gameplay.Levels
{
    /// <summary>
    /// Root component of a level prefab. Every level has a Start point (A) and an End point (B);
    /// the deliveryman is spawned on A when the level starts.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class Level : MonoBehaviour
    {
        [SerializeField] Transform startPoint;
        [SerializeField] Transform endPoint;
        [SerializeField] GameObject doorPrefab;
        [SerializeField] GameObject deliverymanPrefab;
        [SerializeField] LevelData data;

        GameObject deliveryman;
        GameObject door;

        public Transform StartPoint => startPoint;

        public Transform EndPoint => endPoint;

        public GameObject Deliveryman => deliveryman;

        public GameObject Door => door;

        /// <summary>Per-level tuning asset; may be absent on legacy scenes (code defaults apply).</summary>
        public LevelData Data => data;

        void Awake()
        {
            SpawnDeliveryman();
            SpawnDoor();
        }

        /// <summary>Instantiates the exit door at point B. The marker itself is positional only.</summary>
        public GameObject SpawnDoor()
        {
            if (door != null)
            {
                if (Application.isPlaying) Destroy(door);
                else DestroyImmediate(door);
                door = null;
            }

            if (endPoint == null || doorPrefab == null)
            {
                Debug.LogWarning("[Level] No door prefab or EndPoint, so the exit door is not shown.", this);
                return null;
            }

            door = Instantiate(doorPrefab, endPoint.position, endPoint.rotation, transform);
            door.name = "ExitDoor";
            return door;
        }

        /// <summary>Spawns (or respawns) the deliveryman at point A. Public so tests and retry can call it.</summary>
        public GameObject SpawnDeliveryman()
        {
            if (deliveryman != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(deliveryman);
                }
                else
                {
                    DestroyImmediate(deliveryman);
                }
            }

            if (startPoint == null || endPoint == null)
            {
                Debug.LogError("[Level] A level needs both a StartPoint and an EndPoint marker.", this);
                return null;
            }

            if (deliverymanPrefab == null)
            {
                Debug.LogError("[Level] No Deliveryman prefab assigned, so the character cannot spawn.", this);
                return null;
            }

            deliveryman = Instantiate(deliverymanPrefab, startPoint.position, startPoint.rotation, transform);
            deliveryman.name = "Deliveryman";
            return deliveryman;
        }

        void OnValidate()
        {
            // The markers are plain GameObjects named StartPoint / EndPoint, kept as positional
            // references only. Re-wire them by name if a designer duplicates the prefab.
            if (startPoint == null)
            {
                Transform found = transform.Find("StartPoint");
                if (found != null) startPoint = found;
            }

            if (endPoint == null)
            {
                Transform found = transform.Find("EndPoint");
                if (found != null) endPoint = found;
            }
        }
    }
}
