using UnityEngine;
public class Manager_Player : MonoBehaviour
{
    #region Singleton
    private static bool isInitialized = false;
    public static bool IsInitialized => isInitialized;

    private static Manager_Player instance;
    public static Manager_Player Instance {
        get {
            if (instance == null) {
                instance = Object.FindAnyObjectByType<Manager_Player>();
                if (instance == null ) {
                    Debug.LogError("[Manager_Player] Instance not found! Make sure Manager_Player exists in the scene.");
                    return null;
                }
            }
            return instance;
        }
    }
    #endregion

    #region Fields
    [SerializeField] private Transform playerTranfrom;
    [SerializeField] private LayerMask playerLayerMask;
    public Transform GetPlayerTransform() => playerTranfrom;
    public LayerMask GetPlayerLayerMask() => playerLayerMask;
    [field: SerializeField] public static int currentPlayerGold { get; private set; }
    public void ManipulatePlayerGold(int _value)
    {
        currentPlayerGold = Mathf.Max(0, currentPlayerGold + _value);
    }

    #endregion

    #region MonoBehaviour
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    private void Awake()
    {
        if (instance != null && instance != this) {
            Debug.LogWarning("[Manager_Player] Duplicate instance detected. Destroying duplicate.");
            Destroy(gameObject);
            return;
        }

        if (playerTranfrom == null) {
            playerTranfrom = GameObject.FindGameObjectWithTag("Player").transform;
         }

        // Layer index (0–31) must be converted to a bitmask for Physics2D/Overlap queries.
        playerLayerMask = 1 << playerTranfrom.gameObject.layer;

        instance = this;
        DontDestroyOnLoad(gameObject);
        isInitialized = true;

        Debug.Log("[Manager_Player] Instance initialized successfully.");
    }

    private void OnDestroy()
    {
        if (instance == this) {
            instance = null;
            isInitialized = false;
            Debug.LogWarning("[Manager_Player] Instance destroyed.");
        }
    }

    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    #endregion

}

