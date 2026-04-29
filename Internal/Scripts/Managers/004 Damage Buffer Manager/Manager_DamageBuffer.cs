using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Manager_DamageBuffer : MonoBehaviour
{
    private static bool isInitialized = false;
    public static bool IsInitialized => isInitialized;

    private static Manager_DamageBuffer instance;
    public static Manager_DamageBuffer Instance
    {
        get {
            if (instance == null) {
                instance = Object.FindAnyObjectByType<Manager_DamageBuffer>();
                if (instance == null)
                {
                    Debug.LogError("[Manager_DamageBuffer] Instance not found! Make sure Manager_HpBar exists in the scene.");
                    return null;
                }
            }
            return instance;
        }
    }

    #region Inspector Area
    [SerializeField, Header("Toggle Option")] private bool showDamageText = true;
    [HideInInspector] public bool isDamageBufferActive => showDamageText;

    [SerializeField, Header("Prefabs")] private GameObject damageTextPrefab;

    [Header("Text Size Settings"), SerializeField] private float textSizeA = 15; // 0~24
    [SerializeField] private float textSizeB = 20; // 25~50
    [SerializeField] private float textSizeC = 24f; // 51~75
    [SerializeField] private float textSizeD = 28; // 76 ~ 89
    [SerializeField] private float textSizeE = 30; //90 ++

    [Header("Text Movement Settings")] public float textSpeed = 1f;
    public float timeToStartFade = 0.8f;
    public float timeToFadeOut = 0.4f;
    public bool decelerateWhenFadeOut = false;
    private  const int minSortingOrder = 100;
    private  const int maxSortingOrder = 1000;
    private int currentSortingOrder = 100;

    [SerializeField, Header("Pooling Settings")] private int poolSizeDamageText = 15;
    private int currentPoolSize;

     [Header("Debug Settings")]
     [SerializeField] private bool showDebugInfo = false;
    #endregion

    #region MonoBehaviour
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    private void Awake()
    {
        if (instance != null && instance != this) {
            Debug.LogWarning("[Manager_DamageBuffer] Duplicate instance detected. Destroying duplicate.");
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        if (damageTextPrefab != null) { 
            isInitialized = true;
        }
        else{
            Debug.LogWarning("[Manager_DamageBuffer] Damage Text Prefab is not assinged. Manager deactivated.");
        }

        currentSortingOrder = minSortingOrder;
        currentPoolSize = poolSizeDamageText;
        SetUpTextPool();

        Debug.Log("[Manager_DamageBuffer] Instance initialized successfully.");
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CleanUpThePool();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        if (!isInitialized) return;

        if (Input.GetKeyDown(KeyCode.Alpha1))
            ShowDamageText(Random.Range(0, 24), Camera.main.ScreenToWorldPoint(Input.mousePosition));
        else if (Input.GetKeyDown(KeyCode.Alpha2))
            ShowDamageText(Random.Range(25, 50), Camera.main.ScreenToWorldPoint(Input.mousePosition));
        else if (Input.GetKeyDown(KeyCode.Alpha3))
            ShowDamageText(Random.Range(51, 75), Camera.main.ScreenToWorldPoint(Input.mousePosition));
        else if (Input.GetKeyDown(KeyCode.Alpha4))
            ShowDamageText(Random.Range(76, 89), Camera.main.ScreenToWorldPoint(Input.mousePosition));
        else if (Input.GetKeyDown(KeyCode.Alpha5))
            ShowDamageText(Random.Range(90, 150), Camera.main.ScreenToWorldPoint(Input.mousePosition));

        if (Input.GetKeyDown(KeyCode.Alpha6))
        {
            Vector2 basePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            for (int i = 0; i < 10; i++)
            {
                ShowDamageText(Random.Range(1, 100), basePos + new Vector2(Random.Range(-10, 10), Random.Range(-10, 10)));
            }
        }

        // ��� �׽�Ʈ
        if (Input.GetKeyDown(KeyCode.T))
            showDamageText = !showDamageText;
    }
    private void OnDestroy()
    {
        if (instance == this) {
            instance = null;
            isInitialized = false;
            Debug.LogWarning("[Manager_DamageBuffer] Instance destroyed.");
        }
    }
    private void OnGUI()
    {
        if (!showDebugInfo) return;

        GUI.Label(new Rect(10, 10, 200, 20), $"Active Damage Texts: {currentPoolSize - damageTextControllers.Count}");
        GUI.Label(new Rect(10, 30, 200, 20), $"Pool Size: {currentPoolSize}");
        GUI.Label(new Rect(10, 50, 200, 20), $"Current Sorting Order: {currentSortingOrder}");
    }

    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    #endregion

    #region Receiver
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    public void ShowDamageText(int _damage, Vector2 _position)
    {
        if (!isInitialized || !showDamageText) { return; }

        //Add 5 more text objects in pool if there's nothing in the pool.
        if (damageTextControllers == null || damageTextControllers.Count == 0) {
            if (showDebugInfo) {
                Debug.LogWarning("[Manager_DamageBuffer] No available damage text in pool.");
            }
            for(int i = 0; i < 5; i++) {
                currentPoolSize++;
                AddTextInPool();
            }
        }

        float calculatedTextSize = (_damage <= 24) ? textSizeA :
                                              (_damage <= 50) ? textSizeB :
                                              (_damage <= 74) ? textSizeC :
                                              (_damage <= 89) ? textSizeD : textSizeE;

        //Show damage text.
        var controller = damageTextControllers.Dequeue();
        if (controller != null) {
            controller.Manager_ShowDamageText(_damage, calculatedTextSize, _position, currentSortingOrder);
        }

        currentSortingOrder++;
        if(currentSortingOrder >= maxSortingOrder) {
            if (showDebugInfo) {
                Debug.Log("[Manager_DamageBuffer] Current sorting order reached max sorting order.");
            }
            currentSortingOrder = minSortingOrder;
        }
    }
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    #endregion

    #region Object Pooling
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    private GameObject damageTextPool;
    private Queue<DamageTextController> damageTextControllers = new Queue<DamageTextController>();
    private void SetUpTextPool()
    {
        //Setting up damage text pool.
        if (damageTextPrefab == null) return;

        damageTextControllers.Clear();

        damageTextPool = new GameObject("Object Pool: Damage Text");
        damageTextPool.transform.parent = this.transform;

        for(int i = 0; i < poolSizeDamageText; i++) {
            AddTextInPool();
        }
    }
    private void AddTextInPool()
    {
        GameObject damageText = Instantiate(damageTextPrefab, damageTextPool.transform);
        DamageTextController damageTextCatch = damageText.GetComponent<DamageTextController>();
        damageTextControllers.Enqueue(damageTextCatch);
        damageTextCatch.Manager_Initialize();
    }

    public void ReturnToPool (DamageTextController _damageTextController)
    {
        damageTextControllers.Enqueue(_damageTextController);
    }
    
    public void CleanUpThePool()
    {
       if (damageTextPool != null)
        {
            while (currentPoolSize > poolSizeDamageText) {
                var damageText = damageTextControllers.Dequeue();
                Destroy(damageText.gameObject);
                currentPoolSize--;
            }
        }
    }
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    #endregion
}