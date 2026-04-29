using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class Manager_HpBar : MonoBehaviour
{
    private static bool isInitialized = false;
    public static bool IsInitialized => isInitialized;

    private static Manager_HpBar instance;
    public static Manager_HpBar Instance {
        get {
            if (instance == null) {
                instance = Object.FindAnyObjectByType<Manager_HpBar>();
                if (instance == null ) {
                    Debug.LogError("[Manager_HpBar] Instance not found! Make sure Manager_HpBar exists in the scene.");
                    return null;
                }
            }
            return instance;
        }
    }
   
    #region MonoBehaviour
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    private void Awake()
    {
        if (instance != null && instance != this) {
            Debug.LogWarning("[Manager_HpBar] Duplicate instance detected. Destroying duplicate.");
            Destroy(gameObject);
            return;
        }
        
        instance = this;
        DontDestroyOnLoad(gameObject);
        isInitialized = true;

        if (defaultHealthBar.healthBarPrefab == null) {
            Debug.LogError("[Manager_HpBar] Default HP Bar prefab is not assigned.");
            return;
        }
        
        SetUpHealthBar(ref defaultHealthBar);
        InitializeHealthBar(defaultHealthBar);

        SetUpHealthBar(ref bossHealthBar);
        InitializeHealthBar(bossHealthBar);

        ChangeState(HealthBarState.None);

        targetTransform = null;
        firstRequestTransform = null;

        targetTransformGhost = null;
        firstRequestTransformGhost = null;

        currentPercentage = 100;
        currentTargetHealthBarLength = 100;
        firstRequestHealthBarLength = 100;

        healthBarRequests.Clear();

        Debug.Log("[Manager_HpBar] Instance initialized successfully.");
    }

    private void OnDestroy()
    {
        if (instance == this) {
            instance = null;
            isInitialized = false;
            Debug.LogWarning("[Manager_HpBar] Instance destroyed.");
        }
    }

    private void LateUpdate()
    {
        if (!isInitialized) return;

        //Checkout healthbar requests.
        if (hasRequestThisFrame)
        {
            //CheckingTarget
            if (targetTransform != null)
            {
                if (healthBarRequests.ContainsKey(targetTransform) == false) { 
                    targetTransform = firstRequestTransform;
                    currentTargetHealthBarLength = firstRequestHealthBarLength;
                }
            }
            else //if (targetTransform == null)
            {
                targetTransform = firstRequestTransform;
                currentTargetHealthBarLength = firstRequestHealthBarLength;
            }

            //Reset AutoHide Timer
            currentTimeForHide = autoHideTime;

            //Show HealthBar
            ShowHealthBar(targetTransform, currentTargetHealthBarLength);

            firstRequestTransform = null;
            healthBarRequests.Clear();
        }
        else // Which means there's no requests from normal monsters. Then, we can check out ghost health bars.
        {
            if (firstRequestTransformGhost != null)
            {
                if (targetTransformGhost != null) {
                    if (!healthBarRequests.ContainsKey(targetTransformGhost) || 
                        healthBarRequests[targetTransformGhost].type != HealthBarType.Ghost) {
                        targetTransformGhost = firstRequestTransformGhost;
                    }
                }
                else //if targetTransformGhost is null
                {
                    targetTransformGhost = firstRequestTransformGhost;
                }

                //Set Timer to 0. Ghost health bars check the Timer to check whether there's non-ghost monster health bar is actvie.
                currentTimeForHide = 0;

                //Show Ghostly Health bar.
                ShowGhostHealthBar(targetTransformGhost);

                firstRequestTransformGhost = null;
                healthBarRequests.Clear();
            }
        }

        if (currentTimeForHide > 0)
        {
            currentTimeForHide -= Time.deltaTime;
            CheckAutoHide();
        }
    }

    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.Alpha1))
        {
            HealthBarRequest hbr = new HealthBarRequest(100, 100, 100, 100);
            RequestHealthBar(this.transform, hbr);
        }
        else if(Input.GetKeyDown(KeyCode.Alpha2))
        {
            HealthBarRequest hbr = new HealthBarRequest(100, 100, 100, 100);
            RequestHealthBar(this.transform, hbr, 50);
        }
        else if(Input.GetKeyDown(KeyCode.Alpha3))
        {
            HealthBarRequest hbr = new HealthBarRequest(100, 100, 100, 100);
            HealthBarRequestGhost(this.transform, hbr);
        }
        else if(Input.GetKeyDown(KeyCode.Alpha4))
        {
            ActivateBossHealthBar(this.transform, 1000, 1000);
            HealthBarRequest hbr = new HealthBarRequest(100, 100, 100, 100);
        }
        else if(Input.GetKeyDown(KeyCode.Alpha5))
        {
            SetBossHealthBar(950, 800);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha6))
        {
            DeactivateBossHealthBar();
        }
    }

    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    #endregion

    #region Health Bar Initialization
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    [System.Serializable] 
    private struct HealthBarObject {
        public GameObject healthBarPrefab;
        [HideInInspector] public Slider healthSlider;
        [HideInInspector] public Slider guardGaugeSlider;
        [HideInInspector] public CanvasGroup canvasGroup;
        [HideInInspector] public GameObject healthBarInstance;
        [HideInInspector] public GameObject iconObject;
        [HideInInspector] public GameObject healthBarParent;
        
        // 캐싱을 위한 추가
        [HideInInspector] public RectTransform healthBarRectTransform;
        [HideInInspector] public RectTransform iconRectTransform;
    }

    [Header("Normal Health Bar Settings"), SerializeField] private HealthBarObject defaultHealthBar;

    private void SetUpHealthBar(ref HealthBarObject _healthBarObj)
    {
        try
        {
            // 프리펩을 인스턴스화
            if (_healthBarObj.healthBarPrefab != null && _healthBarObj.healthBarInstance == null)
            {
                _healthBarObj.healthBarInstance = Instantiate(_healthBarObj.healthBarPrefab, transform);
            }
            
            if (_healthBarObj.healthBarInstance != null)
            {
                // 체력바 부모 오브젝트 찾기 (0번 인덱스 자식의 0번 인덱스 자식)
                _healthBarObj.healthBarParent = _healthBarObj.healthBarInstance.transform.GetChild(0).GetChild(0).gameObject;
                _healthBarObj.healthBarRectTransform = _healthBarObj.healthBarParent.GetComponent<RectTransform>();
                
                // 아이콘 오브젝트 찾기 (0번 인덱스 자식의 1번 인덱스 자식)
                _healthBarObj.iconObject = _healthBarObj.healthBarInstance.transform.GetChild(0).GetChild(1).gameObject;
                _healthBarObj.iconRectTransform = _healthBarObj.iconObject.GetComponent<RectTransform>();
                
                // 인스턴스화된 오브젝트에서 UI 요소 찾기
                _healthBarObj.healthSlider = _healthBarObj.healthBarInstance.transform.GetChild(0).GetChild(0).GetChild(1).GetComponent<Slider>();
                _healthBarObj.guardGaugeSlider = _healthBarObj.healthBarInstance.transform.GetChild(0).GetChild(0).GetChild(2).GetComponent<Slider>();
                
                _healthBarObj.canvasGroup = _healthBarObj.healthBarInstance.GetComponent<CanvasGroup>();
                if (_healthBarObj.canvasGroup == null) {
                    _healthBarObj.canvasGroup = _healthBarObj.healthBarInstance.AddComponent<CanvasGroup>();
                }
            }
            else
            {
                Debug.LogError("[Manager_HpBar] Failed to instantiate health bar prefab.");
            }
        }
        catch (System.Exception e) {
            Debug.LogError($"[Manager_HpBar] Failed to find UI elements: {e.Message}");
        }
    }
    
    private void InitializeHealthBar(HealthBarObject _healthBarObj)
    {
        Slider healthSlider = _healthBarObj.healthSlider;
        Slider guardGaugeSlider = _healthBarObj.guardGaugeSlider;

        if (healthSlider != null) {
            healthSlider.value = 0f;
            healthSlider.minValue = 0f;
            healthSlider.maxValue = 1f;
        }

        if (guardGaugeSlider != null)
        {
            guardGaugeSlider.value = 0f;
            guardGaugeSlider.minValue = 0f;
            guardGaugeSlider.maxValue = 1f;
        }
    }
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    #endregion

    #region Receiver Methods
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    private bool hasRequestThisFrame => (healthBarRequests.Count > 0 && firstRequestTransform != null) ? true : false;
    private Transform targetTransform;
    private Transform firstRequestTransform;
    private Dictionary<Transform, HealthBarRequestInfo> healthBarRequests = new Dictionary<Transform, HealthBarRequestInfo>();

    //In short, Monster  objects request using HealthBarRequest struct, and manager contain the request using HealthBarRequestInfo struct.

    private enum HealthBarType { Normal, Ghost } //This is used for separating Normal request from Ghost request in dictionary.
    private struct HealthBarRequestInfo
    {
        public HealthBarRequest request;
        public HealthBarType type;
        public int length;  // Special Length Pertentage. Default is 100. 

        public HealthBarRequestInfo(HealthBarRequest _request, HealthBarType _type, int _length = 100)
        {
            request = _request;
            type = _type;
            length = _length;
        }
    } 
    private void UpdateHealthBarValues(HealthBarObject _healthBar, HealthBarRequest _request)
    {
        if (_healthBar.healthSlider != null)
        {
            _healthBar.healthSlider.maxValue = _request.maxHealthValue;
            _healthBar.healthSlider.value = _request.currentHealthValue;
        }

        if (_healthBar.guardGaugeSlider != null)
        {
            _healthBar.guardGaugeSlider.maxValue = _request.maxGuardGaugeValue;
            _healthBar.guardGaugeSlider.value = _request.currentGuardGaugeValue;
        }
    }
    public struct HealthBarRequest {
        public float maxHealthValue, currentHealthValue;
        public float maxGuardGaugeValue, currentGuardGaugeValue;

        public HealthBarRequest(float _maxHp, float _currentHp, float _maxStamina, float _currentStamina) {
            maxHealthValue = _maxHp;
            currentHealthValue = _currentHp;
            maxGuardGaugeValue = _maxStamina;
            currentGuardGaugeValue = _currentStamina;
        }
    }

    private int firstRequestHealthBarLength;
    private int currentTargetHealthBarLength;

    public void RequestHealthBar(Transform _transform, HealthBarRequest _healthBarRequest, int _specialHealthBarLength = 100)
    {
        if(healthBarRequests.Count == 0) {
            firstRequestTransform = _transform;
            firstRequestHealthBarLength = _specialHealthBarLength;
        }

        var requestInfo = new HealthBarRequestInfo(_healthBarRequest, HealthBarType.Normal, _specialHealthBarLength);
        healthBarRequests.Add(_transform, requestInfo);
    }

    private void ShowHealthBar(Transform _targetTransform, int _healthBarLength)
    {
        if(currentState == HealthBarState.Boss)
        {
            return;
        }

        if(healthBarRequests.ContainsKey(_targetTransform))
        {
            // Get health bar request data
            HealthBarRequestInfo requestInfo = healthBarRequests[_targetTransform];

            // 상태 변경
            ChangeState(HealthBarState.Normal);

            SetHealthBarLength(_healthBarLength);

            // 공통 메서드를 사용하여 체력바 값 업데이트
            UpdateHealthBarValues(defaultHealthBar, requestInfo.request);

            // Show health bar
            defaultHealthBar.canvasGroup.alpha = 1f;
       }
    }
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    #endregion

    #region Hide Methods
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    [SerializeField] private float autoHideTime = 3f;
    private float currentTimeForHide = 0f;

    private void CheckAutoHide()
    {
        if(currentTimeForHide <= 0) {
            defaultHealthBar.canvasGroup.alpha = 0f;
            currentTimeForHide = 0f;
            targetTransform = null;
            if (currentState == HealthBarState.Normal)
            {
                currentState = HealthBarState.None;
            }
        }
    }

    /// <summary>
    /// Edited by Cursor -  So I'm not copletely understand this.
    /// </summary>
    private void ChangeState(HealthBarState newState)
    {
        // 이전 상태 정리
        switch (currentState)
        {
            case HealthBarState.Normal:
                defaultHealthBar.canvasGroup.alpha = 0f;
                targetTransform = null;
                break;
            case HealthBarState.Ghost:
                if (ghostFadeCoroutine != null)
                {
                    StopCoroutine(ghostFadeCoroutine);
                    ghostFadeCoroutine = null;
                }
                // 유령 체력바의 알파값은 코루틴에서 관리하므로 여기서 변경하지 않음
                targetTransformGhost = null;
                break;
            case HealthBarState.Boss:
                if (bossHealthUpdateCoroutine != null)
                {
                    StopCoroutine(bossHealthUpdateCoroutine);
                    bossHealthUpdateCoroutine = null;
                }
                bossHealthBar.canvasGroup.alpha = 0f;
                _bossTargetTransfrom = null;
                break;
        }

        currentState = newState;

        // 새로운 상태 초기화
        switch (newState)
        {
            case HealthBarState.Normal:
                currentTimeForHide = autoHideTime;
                defaultHealthBar.canvasGroup.alpha = 1f;  // 일반 체력바는 즉시 표시
                break;
            case HealthBarState.Ghost:
                currentTimeForHide = 0f;
                // 유령 체력바의 알파값은 코루틴에서 관리하므로 여기서 설정하지 않음
                break;
            case HealthBarState.Boss:
                currentTimeForHide = 0f;
                defaultHealthBar.canvasGroup.alpha = 0f;
                bossHealthBar.canvasGroup.alpha = 1f;  // 보스 체력바는 즉시 표시
                break;
            case HealthBarState.None:
                currentTimeForHide = 0f;
                defaultHealthBar.canvasGroup.alpha = 0f;
                bossHealthBar.canvasGroup.alpha = 0f;
                break;
        }
    }
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    #endregion

    #region Special HealthBar: Lengths
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    
    const float ORIGINAL_WIDTH = 751f; //These are original values of the default health bar.
    const float ORIGINAL_ICON_OFFSET = -432f;
    const float ORIGINAL_SCALE_X = 1.08f; //Original X scale of healthbar parent.
    private int currentPercentage;

    private void SetHealthBarLength(int _percentage)
    {
        //Limit the length manipulation.
        _percentage = Mathf.Clamp(_percentage, 25, 200);

        //We don't have to calculate every single time.
        if (currentPercentage == _percentage) {
            return;
        }

        //Change the length of the default health bar. Since I'm not good at geomatrical calculation, from here is edited by Cursor.
        if (defaultHealthBar.healthBarParent != null && defaultHealthBar.iconObject != null)
        {
            float scaleX = (_percentage / 100f) * ORIGINAL_SCALE_X;
            float actualWidth = ORIGINAL_WIDTH * (_percentage / 100f);

            // 체력바 부모 Scale 조정 (가로 크기만 변경)
            if (defaultHealthBar.healthBarRectTransform != null)
            {
                Vector3 newScale = defaultHealthBar.healthBarRectTransform.localScale;
                newScale.x = scaleX;
                defaultHealthBar.healthBarRectTransform.localScale = newScale;
            }

            // 아이콘 위치 자동 조정 (ORIGINAL_WIDTH 기반)
            if (defaultHealthBar.iconRectTransform != null)
            {
                // 아이콘을 체력바의 맨 왼쪽에 위치시키기
                // ORIGINAL_WIDTH 기반으로 정확한 위치 계산
                float newIconX = -(actualWidth / 2f) + (ORIGINAL_WIDTH / 2f) + ORIGINAL_ICON_OFFSET;
                Vector2 newIconPos = defaultHealthBar.iconRectTransform.anchoredPosition;
                newIconPos.x = newIconX;
                defaultHealthBar.iconRectTransform.anchoredPosition = newIconPos;
            }
            
            // 현재 퍼센트 업데이트
            currentPercentage = _percentage;
            
            //Debug.Log($"[Manager_HpBar] Health bar length set to {_percentage}% (Scale X: {scaleX}, Actual Width: {actualWidth})");
        }
        else
        {
            Debug.LogWarning("[Manager_HpBar] Cannot set health bar length: healthBarParent or iconObject is null");
        }
    }

    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    #endregion

    #region Special HealthBar : Ghost
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    private enum HealthBarState { None, Normal, Ghost, Boss }
    private HealthBarState currentState = HealthBarState.None;

    public bool isBossActive => currentState == HealthBarState.Boss;
    private bool isHealthBarActive => currentState == HealthBarState.Normal;
    private Transform firstRequestTransformGhost;
    private Transform targetTransformGhost;

    [Header("Ghost Health Bar Settings")]
    [SerializeField] private float ghostFadeInDuration = 0.3f;
    [SerializeField] private float ghostFadeOutDelay = 0.05f;
    [SerializeField] private float ghostFadeOutDuration = 0.5f;
    private Coroutine ghostFadeCoroutine;

    public void HealthBarRequestGhost(Transform _transformGhost, HealthBarRequest _healthBarRequestGhost)
    {
        if (_transformGhost == null)
        {
            Debug.LogWarning("[Manager_HpBar] Ghost health bar request received with null transform.");
            return;
        }

        //Other Monster's Healthbar hides ghost monsters' health bar.
        if(isHealthBarActive || isBossActive) {
            return;
        }

        // 기존 유령 체력바 요청이 없을 때만 첫 요청으로 설정
        if (!healthBarRequests.Any(x => x.Value.type == HealthBarType.Ghost)) {
            firstRequestTransformGhost = _transformGhost;
        }

        var requestInfo = new HealthBarRequestInfo(_healthBarRequestGhost, HealthBarType.Ghost);
        healthBarRequests[_transformGhost] = requestInfo;
    }

    private void ShowGhostHealthBar(Transform _targetTransformGhost)
    {
        if (_targetTransformGhost == null || !healthBarRequests.ContainsKey(_targetTransformGhost))
        {
            Debug.LogWarning("[Manager_HpBar] Invalid ghost health bar target.");
            return;
        }

        // Get health bar request data
        HealthBarRequestInfo requestInfo = healthBarRequests[_targetTransformGhost];
        if (requestInfo.type != HealthBarType.Ghost)
        {
            Debug.LogWarning("[Manager_HpBar] Invalid health bar type for ghost target.");
            return;
        }

        // 상태 변경
        ChangeState(HealthBarState.Ghost);

        SetHealthBarLength(100);

        // 공통 메서드를 사용하여 체력바 값 업데이트
        UpdateHealthBarValues(defaultHealthBar, requestInfo.request);

        // Start fade coroutine
        if (ghostFadeCoroutine != null)
        {
            StopCoroutine(ghostFadeCoroutine);
        }
        ghostFadeCoroutine = StartCoroutine(GhostHealthBarFadeCoroutine());
    }

    private IEnumerator GhostHealthBarFadeCoroutine()
    {
        if (defaultHealthBar.canvasGroup == null)
        {
            Debug.LogError("[Manager_HpBar] Canvas group is missing for ghost health bar.");
            yield break;
        }

        // 현재 알파값 저장 및 시작 시간 계산
        float currentAlpha = defaultHealthBar.canvasGroup.alpha;
        
        // 페이드 인 (현재 알파값에 비례하여 시작 시간 계산)
        // currentAlpha가 0이면 elapsedTime = 0, currentAlpha가 1이면 elapsedTime = ghostFadeInDuration
        float elapsedTime = currentAlpha * ghostFadeInDuration;
        
        while (elapsedTime < ghostFadeInDuration)
        {
            // 도중에 일반 체력바나 보스 체력바가 활성화되면 즉시 중단
            if (isHealthBarActive || isBossActive)
            {
                // 보스가 활성화된 경우에만 알파값을 0으로, 그 외에는 1로 설정
                defaultHealthBar.canvasGroup.alpha = isBossActive ? 0f : 1f;
                targetTransformGhost = null;
                yield break;
            }

            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Lerp(0f, 1f, elapsedTime / ghostFadeInDuration);
            defaultHealthBar.canvasGroup.alpha = alpha;
            yield return null;
        }

        // 잠시 대기
        yield return new WaitForSeconds(ghostFadeOutDelay);

        // 현재 알파값 저장 및 시작 시간 계산
        currentAlpha = defaultHealthBar.canvasGroup.alpha;
        
        // 페이드 아웃 (현재 알파값에 비례하여 시작 시간 계산)
        // currentAlpha가 1이면 elapsedTime = 0, currentAlpha가 0이면 elapsedTime = ghostFadeOutDuration
        elapsedTime = (1f - currentAlpha) * ghostFadeOutDuration;
        
        while (elapsedTime < ghostFadeOutDuration)
        {
            // 도중에 일반 체력바나 보스 체력바가 활성화되면 즉시 중단
            if (isHealthBarActive || isBossActive)
            {
                // 보스가 활성화된 경우에만 알파값을 0으로, 그 외에는 1로 설정
                defaultHealthBar.canvasGroup.alpha = isBossActive ? 0f : 1f;
                targetTransformGhost = null;
                yield break;
            }

            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsedTime / ghostFadeOutDuration);
            defaultHealthBar.canvasGroup.alpha = alpha;
            yield return null;
        }

        // 페이드 아웃 완료 후 초기화
        defaultHealthBar.canvasGroup.alpha = 0f;
        targetTransformGhost = null;
        ghostFadeCoroutine = null;
    }

    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
    #endregion

    #region Special HealthBar: Boss
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [SerializeField,Header("Boss Health Bar Settings")] private HealthBarObject bossHealthBar;
    private Transform _bossTargetTransfrom; //This thing is not actually used... It might need if there's multiple bosses in one boss battle though.
    [SerializeField, Tooltip("The smoothing scales with this number, which means the LOWER value slows the health bar decreasing speed.")] private float bossHealthSmoothing = 0.01f;
    
    private float bossTargetHealth = 0f;
    private float bossTargetStamina = 0f;
    private Coroutine bossHealthUpdateCoroutine;

    public void ActivateBossHealthBar(Transform _bossTransform, float _maxHealthValue, float _maxStaminaValue)
    {
        _bossTargetTransfrom = _bossTransform;
        
        bossTargetHealth = _maxHealthValue;
        bossTargetStamina = _maxStaminaValue;
        
        ChangeState(HealthBarState.Boss);
        
        //Activate Boss Health Bar.
        if(bossHealthBar.canvasGroup != null ) {
            bossHealthBar.canvasGroup.alpha = 1f;
        }

        //Setting Up Sliders with max values.
        if (bossHealthBar.healthSlider != null) {
            bossHealthBar.healthSlider.maxValue = _maxHealthValue;
            bossHealthBar.healthSlider.value = _maxHealthValue;
        }
        if (bossHealthBar.guardGaugeSlider != null) {
            bossHealthBar.guardGaugeSlider.maxValue = _maxStaminaValue;
            bossHealthBar.guardGaugeSlider.value = _maxStaminaValue;
        }
        
        //Start coroutine.
        bossHealthUpdateCoroutine = StartCoroutine(BossHealthUpdateCoroutine());
    }
    
    public void DeactivateBossHealthBar()
    {
        ChangeState(HealthBarState.None);
    }
    
    public void SetBossHealthBar(float currentHealth, float currentStamina)
    {
        if (currentState == HealthBarState.Boss)
        {
            bossTargetHealth = currentHealth;
            bossTargetStamina = currentStamina;
        }
    }
    
    private IEnumerator BossHealthUpdateCoroutine()
    {
        while (currentState == HealthBarState.Boss)
        {
            UpdateBossHealthBarSmooth();
            yield return null;
        }
    }
    
    private void UpdateBossHealthBarSmooth()
    {
        // 현재 값을 기반으로 임시 HealthBarRequest 생성
        var smoothedRequest = new HealthBarRequest(
            bossHealthBar.healthSlider.maxValue,
            Mathf.Lerp(bossHealthBar.healthSlider.value, bossTargetHealth, bossHealthSmoothing),
            bossHealthBar.guardGaugeSlider.maxValue,
            Mathf.Lerp(bossHealthBar.guardGaugeSlider.value, bossTargetStamina, bossHealthSmoothing)
        );

        UpdateHealthBarValues(bossHealthBar, smoothedRequest);
    }
    //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
#endregion
}

