using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Unity.VisualScripting;

#if UNITY_ADS
using UnityEngine.Advertisements;
#endif

public class D3ADSManager : MonoBehaviour
#if UNITY_ADS
    , IUnityAdsInitializationListener, IUnityAdsLoadListener, IUnityAdsShowListener
#endif
{
    public static D3ADSManager D3AdsManager;

    [Header("Unity Ads Game Ids")]
    public string UNITY_ADSID_ANDROID = "5574755";
    public string UNITY_ADSID_IOS = "5574754";

#if UNITY_ADS
    [Header("Unity Ads Placements")]
    public string _adVideoUnitId = null;      
    public string _AdVideoUnitName = "Rewarded_Android";

    public string _adInterstitialUnitId = null;
    public string _AdInterstitiaUnitName = "Interstitial_Android";

    public string _adBannerUnitId = null;
    public string _AdBannerUnitName = "Banner_Android";

    [Header("Runtime State")]
    public string _gameId;
    public BannerPosition _bannerPosition;
#endif

    [Header("Feature Flags")]
    public bool EnableUnityADS = true;
    public bool EnableTESTMODE = true;

    [Header("Events")]
    public UnityEvent ShowCompleteUnityBanner;
    public UnityEvent BannerDestroyOrHide;
    public UnityEvent ShowCompleteUnityRewardedVideo;
    public UnityEvent SkippedUnityRewardedVideo;
    public UnityEvent ShowCompleteUnityInterstitial;
    public UnityEvent SkippedUnityinterstitial;

    [Header("Scene References (auto-link if null)")]
    public D3TitleCharacter TitleScene;
    public D3GameController GameScene;

    [Header("State")]
    public int IDButton = 0;
    public bool ADSReady = false;
    public bool ADSInsterstitialReady = false;
    public bool ADSRewardReady = false;

    public int Unlocked = 0; 

    public enum D3TypeADS { Interstitial, VideoRewarded }

    void Start()
    {
        if (D3AdsManager == null)
        {
            D3AdsManager = this;
            transform.parent = null;
            DontDestroyOnLoad(gameObject);
            InitializeAds();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        AutoLinkSceneRefs();
        EnforceAdsFlagsOnScenes();
    }

    public void InitializeAds()
    {
#if UNITY_ADS
        Unlocked = PlayerPrefs.GetInt("EnableUnityADS");
        EnableUnityADS = (Unlocked == 0);

        _gameId = (Application.platform == RuntimePlatform.IPhonePlayer)
            ? UNITY_ADSID_IOS
            : UNITY_ADSID_ANDROID;

        Advertisement.Initialize(_gameId, EnableTESTMODE, this);
        ADSReady = false;
        ADSRewardReady = false;
#endif
    }

    private void AutoLinkSceneRefs()
    {
        if (GameScene == null)
        {
            var found = FindObjectsByType<D3GameController>(FindObjectsSortMode.None);
            if (found != null && found.Length > 0) GameScene = found[0];
        }
        if (TitleScene == null)
        {
            var found = FindObjectsByType<D3TitleCharacter>(FindObjectsSortMode.None);
            if (found != null && found.Length > 0) TitleScene = found[0];
        }
    }

    private void EnforceAdsFlagsOnScenes()
    {
        // If globally disabled, ensure scene-level flags are off and banners hidden
        if (GameScene != null && GameScene.EnableADSOnScene && !EnableUnityADS)
        {
            GameScene.EnableADSOnScene = false;
#if UNITY_ADS
            if (GameScene.UseBanner) { DestroyBanner(); }
#endif
        }
        if (TitleScene != null && TitleScene.EnableADSOnScene && !EnableUnityADS)
        {
            TitleScene.EnableADSOnScene = false;
#if UNITY_ADS
            if (TitleScene.UseBanner) { DestroyBanner(); }
#endif
        }
    }

    // =============================
    // Reward helpers (Title & Game scenes)
    // =============================
    #region Rewards Helpers

    public void AddLife(int cant)
    {
        if (D3SoundManager.instance != null) D3SoundManager.instance.PlayingSound("Button");

        if (TitleScene)
        {
            int lifesave = PlayerPrefs.GetInt("Life") + cant;
            D3GameData.SaveLife(lifesave);
            if (D3TitleCharacter.instance != null) D3TitleCharacter.instance.UpdateText();
        }
        if (GameScene)
        {
            int LifeT = D3GameAttribute.gameAttribute.lifeSave + cant;
            D3GameData.SaveLife(LifeT);
            D3GameAttribute.gameAttribute.lifeSave = D3GameData.LoadLife();
        }
    }

    public void ADDCoin(int cant)
    {
        if (D3SoundManager.instance != null) D3SoundManager.instance.PlayingSound("Button");

        if (TitleScene)
        {
            int Coinsave = PlayerPrefs.GetInt("Coin") + cant;
            D3GameData.SaveCoin(Coinsave);
            if (D3TitleCharacter.instance != null) D3TitleCharacter.instance.UpdateText();
        }
        if (GameScene)
        {
            D3GameAttribute.gameAttribute.coin += cant;
        }
    }

    public void AddHoverBoard(int cant)
    {
        if (D3SoundManager.instance != null) D3SoundManager.instance.PlayingSound("Button");

        if (TitleScene)
        {
            int Hoversave = PlayerPrefs.GetInt("HoveBoard") + cant;
            D3GameData.SaveHoveBoard(Hoversave);
            if (D3TitleCharacter.instance != null) D3TitleCharacter.instance.UpdateText();
        }
        if (GameScene)
        {
            int Hoversave = PlayerPrefs.GetInt("HoveBoard") + cant;
            D3GameData.SaveHoveBoard(Hoversave);
            D3GameAttribute.gameAttribute.HoveBoard = D3GameData.LoadHoveBoard();
        }
    }

    private static void SetRewardWindowTextImage(D3RewardWindow win, string text, Sprite sprite)
    {
        if (win == null) return;
        if (win.TextReward != null) win.TextReward.text = text ?? string.Empty;
        if (win.ImageReward != null) win.ImageReward.sprite = sprite;
    }

    private void TryOpenTitleRewardWindow(string text, Sprite sprite)
    {
        if (TitleScene != null && TitleScene.EnableRewardedWindow && TitleScene.RewardWindow != null)
        {
            var rw = TitleScene.RewardWindow.GetComponent<D3RewardWindow>();
            if (rw)
            {
                SetRewardWindowTextImage(rw, text, sprite);
                TitleScene.OpenRewardWindow();
            }
        }
    }

    private void TryOpenGameRewardWindow(string text, Sprite sprite)
    {
        if (D3GUIManager.instance != null && D3GUIManager.instance.RewardWindow != null)
        {
            var rw = D3GUIManager.instance.RewardWindow.GetComponent<D3RewardWindow>();
            if (rw)
            {
                SetRewardWindowTextImage(rw, text, sprite);
                rw.AutoClose = true;
                D3GUIManager.instance.OpenRewardWindow();
            }
        }
    }

    private static void SetButtonsInteractable_Title(D3TitleCharacter title, bool interactable)
    {
        if (title == null || title.ListRewardedADButtons == null) return;
        for (int i = 0; i < title.ListRewardedADButtons.Count; i++)
        {
            var b = title.ListRewardedADButtons[i].showAdButton;
            if (b != null) b.interactable = interactable;
        }
    }

    private static void SetRewardButtonInteractable_Game(bool interactable)
    {
        if (D3PanelRewardADS.instance && D3PanelRewardADS.instance.EnabledPanelRewardADS && D3PanelRewardADS.instance.RewardButton != null)
        {
            if (D3GameController.instace != null && D3GameController.instace.ListRandomRewardedAD.Count > 0)
            {
                D3PanelRewardADS.instance.RewardButton.interactable = interactable;
            }
        }
    }
    #endregion

    // =============================
    // Offline fallback (no ads) 
    // =============================
    public void OnUnityNoADS(int Id)
    {
        IDButton = Id;
        // -------- TITLE --------
        if (TitleScene != null && TitleScene.ListRewardedADButtons.Count > 0)
        {
            SetButtonsInteractable_Title(TitleScene, false);

            for (int i = 0; i < TitleScene.ListRewardedADButtons.Count; i++)
            {
                if (i != IDButton) continue;

                var btn = TitleScene.ListRewardedADButtons[i];
                if (btn.TypeReward == D3ADSTypeReward.D3TypeReward.None)
                {
                    Debug.Log("Unity Ads Rewarded NONE");
                    break;
                }

                if (btn.TypeReward == D3ADSTypeReward.D3TypeReward.Life)
                {
                    TryOpenTitleRewardWindow($"Life + {btn.CantReward}", btn.ImgReward);
                    AddLife(btn.CantReward);
                    Debug.Log($"Unity Ads Rewarded: {btn.TypeReward} Cant: {btn.CantReward}");
                }
                else if (btn.TypeReward == D3ADSTypeReward.D3TypeReward.HoverboardKeyUse)
                {
                    TryOpenTitleRewardWindow($"Hoverboard Key Use + {btn.CantReward}", btn.ImgReward);
                    AddHoverBoard(btn.CantReward);
                    Debug.Log($"Unity Ads Rewarded: {btn.TypeReward} Cant: {btn.CantReward}");
                }
                else if (btn.TypeReward == D3ADSTypeReward.D3TypeReward.Coin)
                {
                    TryOpenTitleRewardWindow($"Coin + {btn.CantReward}", btn.ImgReward);
                    ADDCoin(btn.CantReward);
                    Debug.Log($"Unity Ads Rewarded: {btn.TypeReward} Cant: {btn.CantReward}");
                }
            }
        }

        // -------- GAME --------
        if (GameScene != null && D3PanelRewardADS.instance && D3PanelRewardADS.instance.EnabledPanelRewardADS && D3PanelRewardADS.instance.RewardButton != null)
        {
            if (D3GameController.instace != null && D3GameController.instace.ListRandomRewardedAD.Count > 0)
            {
                SetRewardButtonInteractable_Game(false);

                for (int i = 0; i < D3GameController.instace.ListRandomRewardedAD.Count; i++)
                {
                    if (i != D3GameController.instace.RewardSelect) continue;

                    var rw = D3GameController.instace.ListRandomRewardedAD[i];
                    if (D3GUIManager.instance != null && D3GUIManager.instance.RewardWindow.GetComponent<D3RewardWindow>())
                    {
                        if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.Null)
                        {
                            Debug.Log("Unity Ads Rewarded NONE");
                        }
                        else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.Life)
                        {
                            TryOpenGameRewardWindow($"Life + {rw.CantReward}", rw.ImgReward);
                            AddLife(rw.CantReward);
                        }
                        else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.HoverboardKeyUse)
                        {
                            TryOpenGameRewardWindow($"Hoverboard Key Use + {rw.CantReward}", rw.ImgReward);
                            AddHoverBoard(rw.CantReward);
                        }
                        else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.Coin)
                        {
                            TryOpenGameRewardWindow($"Coin + {rw.CantReward}", rw.ImgReward);
                            ADDCoin(rw.CantReward);
                        }
                        else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.ItemJump)
                        {
                            TryOpenGameRewardWindow($"Item Jump Duration {rw.duration}", rw.ImgReward);
                            D3Controller.instace.JumpDouble(rw.duration);
                        }
                        else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.ItemMagnet)
                        {
                            TryOpenGameRewardWindow($"Item Magnet Duration {rw.duration}", rw.ImgReward);
                            D3Controller.instace.Magnet(rw.duration);
                        }
                        else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.ItemMultiply)
                        {
                            TryOpenGameRewardWindow($"Item Multiply Duration {rw.duration}", rw.ImgReward);
                            D3Controller.instace.Multiply(rw.duration);
                            D3GameAttribute.gameAttribute.multiplyValue = 2;
                        }
                        else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.ItemShield)
                        {
                            TryOpenGameRewardWindow($"Item Shield Duration {rw.duration}", rw.ImgReward);
                            D3Controller.instace.ItemImmortality(rw.duration);
                        }
                    }
                }

                D3Controller.instace.PauseOff();
                if (D3PanelRewardADS.instance) D3PanelRewardADS.instance.EnabledPanel();
                D3GameAttribute.gameAttribute.Pause(false);
            }
        }
    }

#if UNITY_ADS
    // =============================
    // Global Enable/Disable
    // =============================
    public void DisableADS()
    {
        EnableUnityADS = false;
        if (GameScene != null)
        {
            GameScene.EnableADSOnScene = false;
            if (GameScene.UseBanner) { DestroyBanner(); }
        }
        if (TitleScene != null)
        {
            TitleScene.EnableADSOnScene = false;
            if (TitleScene.UseBanner) { DestroyBanner(); }
        }
    }

    public void EnabledADS()
    {
        EnableUnityADS = true;
        if (GameScene != null) GameScene.EnableADSOnScene = true;
        if (TitleScene != null) TitleScene.EnableADSOnScene = true;
    }

    // =============================
    // Rewarded (request + show)
    // =============================
    public void OnUnityAdsRewarded(int Id)
    {
        IDButton = Id;
        if (TitleScene != null && TitleScene.EnableRewardedADOnScene)
        {
            SetButtonsInteractable_Title(TitleScene, false);
            ShowRewardedUnityVideo();
        }

        if (GameScene != null && GameScene.EnableRewardedADOnScene)
        {
            SetRewardButtonInteractable_Game(false);
            ShowRewardedUnityVideo();
        }
    }

    public void LoadRewardedUnityVideo()
    {
#if UNITY_IOS
        _adVideoUnitId = _AdVideoUnitName;
#elif UNITY_ANDROID
        _adVideoUnitId = _AdVideoUnitName;
#endif
        if (TitleScene != null && TitleScene.EnableRewardedADOnScene) SetButtonsInteractable_Title(TitleScene, false);
        if (GameScene != null && GameScene.EnableRewardedADOnScene) SetRewardButtonInteractable_Game(false);
        Advertisement.Load(_adVideoUnitId, this);
    }

    public void ShowRewardedUnityVideo()
    {
#if UNITY_ADS
        Advertisement.Show(_adVideoUnitId, this);
#else
        Debug.Log("Unity ADS Disable");
        OnUnityNoADS(IDButton);
#endif
    }

    // =============================
    // Interstitial (request + show)
    // =============================
    public void LoadInstertialADS()
    {
        if (!EnableUnityADS)
        {
            Debug.Log("Unity ADS Disable");
            return;
        }
#if UNITY_IOS
        _adInterstitialUnitId = _AdInterstitiaUnitName;
#elif UNITY_ANDROID
        _adInterstitialUnitId = _AdInterstitiaUnitName;
#endif
        Advertisement.Load(_adInterstitialUnitId, this);
    }

    public void ShowUnityInterstitialADS()
    {
        if (!ADSReady)
        {
            InitializeAds();
            TryProceedAfterInterstitial();
            return;
        }

        if (ADSInsterstitialReady)
        {
            Advertisement.Show(_adInterstitialUnitId, this);
            LoadInstertialADS();
        }
        else
        {
            LoadInstertialADS();
            TryProceedAfterInterstitial();
        }
    }

    private void TryProceedAfterInterstitial()
    {
        if (TitleScene == null || !TitleScene.EnableInterstitialADSOnScene) return;

        if (D3LevelSystemManager.Instance)
        {
            if (D3LevelSystemManager.Instance.EnabledLevelSystem)
            {
                TitleScene.OpenLevelSystemWindow();
                return;
            }
        }

        if (TitleScene.GameScene != null)
        {
            if (SceneUtility.GetBuildIndexByScenePath(TitleScene.GameScene) == 0)
            {
                Debug.LogError("Could not find scene name '" + TitleScene.GameScene + "'");
                return;
            }
            SceneManager.LoadScene(TitleScene.GameScene);
        }
        else
        {
            Debug.LogError("Scene Game is not assigned in Tab Level System");
        }
    }

    // =============================
    // Banner
    // =============================
    public void RequestBanner()
    {
#if UNITY_IOS
        _adBannerUnitId = _AdBannerUnitName;
#elif UNITY_ANDROID
        _adBannerUnitId = _AdBannerUnitName;
#endif
        if (!EnableUnityADS)
        {
            Debug.Log("Unity ADS Disable");
            return;
        }
#if UNITY_ADS
        Advertisement.Banner.SetPosition(_bannerPosition);
        BannerLoadOptions options = new BannerLoadOptions
        {
            loadCallback = OnBannerLoaded,
            errorCallback = OnBannerError
        };
        Advertisement.Banner.Load(_adBannerUnitId, options);
        ShowUnityBanner();
#endif
    }

    public void DestroyBanner()
    {
        if (BannerDestroyOrHide != null) BannerDestroyOrHide.Invoke();
        Advertisement.Banner.Hide();
    }

    private void ShowUnityBanner()
    {
#if UNITY_IOS
        _adBannerUnitId = _AdBannerUnitName;
#elif UNITY_ANDROID
        _adBannerUnitId = _AdBannerUnitName;
#endif
        BannerOptions options2 = new BannerOptions
        {
            clickCallback = OnBannerClicked,
            hideCallback = OnBannerHidden,
            showCallback = OnBannerShown
        };
        Advertisement.Banner.Show(_adBannerUnitId, options2);
    }

    private void OnBannerLoaded() { ShowUnityBanner(); }
    private void OnBannerError(string message) { Debug.Log($"Banner Error: {message}"); }
    private void OnBannerClicked() { }
    private void OnBannerShown() { if (ShowCompleteUnityBanner != null) ShowCompleteUnityBanner.Invoke(); }
    private void OnBannerHidden() { }

    // =============================
    // Unity Ads Callbacks
    // =============================
    public void OnInitializationComplete()
    {
        if (TitleScene != null && TitleScene.EnableADSOnScene)
        {
            if (TitleScene.UseBanner) RequestBanner();
            if (TitleScene.EnableInterstitialADSOnScene) LoadInstertialADS();
            if (TitleScene.EnableRewardedADOnScene)
            {
                LoadRewardedUnityVideo();
                
                if (TitleScene.ListRewardedADButtons.Count > 0)
                {
                    for (int i = 0; i < TitleScene.ListRewardedADButtons.Count; i++)
                    {
                        if (TitleScene.ListRewardedADButtons[i].showAdButton != null)
                        {
                            var go = TitleScene.ListRewardedADButtons[i].showAdButton.gameObject;
                            if (go.GetComponent<D3ADSVideoReward>() == null)
                            {
                                go.AddComponent<D3ADSVideoReward>();
                            }
                            var vr = TitleScene.ListRewardedADButtons[i].showAdButton.GetComponent<D3ADSVideoReward>();
                            vr.IDButton = i;
                            vr.TitleScene = TitleScene;
                        }
                    }
                }
            }
        }

        if (GameScene != null && GameScene.EnableADSOnScene)
        {
            if (GameScene.UseBanner) RequestBanner();
            if (GameScene.EnableInterstitialADSOnWim || GameScene.EnableInterstitialADSOnGameOver) LoadInstertialADS();
            if (GameScene.EnableRewardedADOnScene) LoadRewardedUnityVideo();
        }

        ADSReady = true;
    }

    public void OnInitializationFailed(UnityAdsInitializationError error, string message)
    {
        Debug.Log($"Unity Ads Initialization Failed: {error} - {message}");
    }

    public void OnUnityAdsAdLoaded(string adUnitId)
    {
        if (adUnitId.Equals(_adVideoUnitId))
        {
            if (TitleScene != null && TitleScene.EnableRewardedADOnScene) SetButtonsInteractable_Title(TitleScene, true);
            if (GameScene != null && GameScene.EnableRewardedADOnScene) SetRewardButtonInteractable_Game(true);
            ADSRewardReady = true;
        }
        if (adUnitId.Equals(_adInterstitialUnitId))
        {
            ADSInsterstitialReady = true;
        }
    }

    public void OnUnityAdsFailedToLoad(string adUnitId, UnityAdsLoadError error, string message)
    {
        if (adUnitId.Equals(_adVideoUnitId)) ADSRewardReady = false;
        Debug.Log($"Error loading Ad Unit: {adUnitId} - {error} - {message}");
    }

    public void OnUnityAdsShowFailure(string adUnitId, UnityAdsShowError error, string message)
    {
        Debug.Log($"Error showing Ad Unit {adUnitId}: {error} - {message}");
    }

    public void OnUnityAdsShowStart(string adUnitId) { }
    public void OnUnityAdsShowClick(string adUnitId) { }

    public void OnUnityAdsShowComplete(string adUnitId, UnityAdsShowCompletionState showCompletionState)
    {
        // ================= Rewarded =================
        if (adUnitId.Equals(_adVideoUnitId))
        {
            if (showCompletionState == UnityAdsShowCompletionState.COMPLETED)
            {
                // TITLE
                if (TitleScene != null && TitleScene.EnableRewardedADOnScene && TitleScene.ListRewardedADButtons.Count > 0)
                {
                    for (int i = 0; i < TitleScene.ListRewardedADButtons.Count; i++)
                    {
                        if (i != IDButton) continue;
                        var btn = TitleScene.ListRewardedADButtons[i];
                        if (btn.TypeReward == D3ADSTypeReward.D3TypeReward.None) { Debug.Log("Unity Ads Rewarded NONE"); break; }

                        if (btn.TypeReward == D3ADSTypeReward.D3TypeReward.Life)
                        {
                            TryOpenTitleRewardWindow($"Life + {btn.CantReward}", btn.ImgReward);
                            AddLife(btn.CantReward);
                        }
                        else if (btn.TypeReward == D3ADSTypeReward.D3TypeReward.HoverboardKeyUse)
                        {
                            TryOpenTitleRewardWindow($"Hoverboard Key Use + {btn.CantReward}", btn.ImgReward);
                            AddHoverBoard(btn.CantReward);
                        }
                        else if (btn.TypeReward == D3ADSTypeReward.D3TypeReward.Coin)
                        {
                            TryOpenTitleRewardWindow($"Coin + {btn.CantReward}", btn.ImgReward);
                            ADDCoin(btn.CantReward);
                        }
                    }
                }

                // GAME
                if (GameScene != null && GameScene.EnableRewardedADOnScene && GameScene.EnableRewardedWindow && D3PanelRewardADS.instance && D3PanelRewardADS.instance.EnabledPanelRewardADS)
                {
                    if (D3GameController.instace != null && D3GameController.instace.ListRandomRewardedAD.Count > 0)
                    {
                        SetRewardButtonInteractable_Game(false);
                        for (int i = 0; i < D3GameController.instace.ListRandomRewardedAD.Count; i++)
                        {
                            if (i != D3GameController.instace.RewardSelect) continue;
                            var rw = D3GameController.instace.ListRandomRewardedAD[i];

                            if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.Null)
                            {
                                Debug.Log("Unity Ads Rewarded NONE");
                            }
                            else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.Life)
                            {
                                TryOpenGameRewardWindow($"Life + {rw.CantReward}", rw.ImgReward);
                                AddLife(rw.CantReward);
                            }
                            else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.HoverboardKeyUse)
                            {
                                TryOpenGameRewardWindow($"Hoverboard Key Use + {rw.CantReward}", rw.ImgReward);
                                AddHoverBoard(rw.CantReward);
                            }
                            else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.Coin)
                            {
                                TryOpenGameRewardWindow($"Coin + {rw.CantReward}", rw.ImgReward);
                                ADDCoin(rw.CantReward);
                            }
                            else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.ItemJump)
                            {
                                TryOpenGameRewardWindow($"Item Jump Duration {rw.duration}", rw.ImgReward);
                                D3Controller.instace.JumpDouble(rw.duration);
                            }
                            else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.ItemMagnet)
                            {
                                TryOpenGameRewardWindow($"Item Magnet Duration {rw.duration}", rw.ImgReward);
                                D3Controller.instace.Magnet(rw.duration);
                            }
                            else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.ItemMultiply)
                            {
                                TryOpenGameRewardWindow($"Item Multiply Duration {rw.duration}", rw.ImgReward);
                                D3Controller.instace.Multiply(rw.duration);
                                D3GameAttribute.gameAttribute.multiplyValue = 2;
                            }
                            else if (rw.TypeReward == D3ADSRandomReward.D3TypeRandomReward.ItemShield)
                            {
                                TryOpenGameRewardWindow($"Item Shield Duration {rw.duration}", rw.ImgReward);
                                D3Controller.instace.ItemImmortality(rw.duration);
                            }
                        }

                        D3Controller.instace.PauseOff();
                        if (D3PanelRewardADS.instance) D3PanelRewardADS.instance.EnabledPanel();
                        D3GameAttribute.gameAttribute.Pause(false);
                    }
                }

                Debug.Log("Unity Ads Rewarded Ad COMPLETED");
                ShowCompleteUnityRewardedVideo?.Invoke();
                LoadRewardedUnityVideo();
            }
            else if (showCompletionState == UnityAdsShowCompletionState.SKIPPED)
            {
                Debug.Log("Unity Ads Rewarded Ad SKIPPED");
                SkippedUnityRewardedVideo?.Invoke();
                LoadRewardedUnityVideo();
                if (GameScene != null)
                {
                    D3Controller.instace.PauseOff();
                    D3GameAttribute.gameAttribute.Pause(false);
                }
            }
        }

        // ================= Interstitial =================
        if (adUnitId.Equals(_adInterstitialUnitId))
        {
            if (showCompletionState == UnityAdsShowCompletionState.COMPLETED)
            {
                Debug.Log("Unity Ads Interstitial COMPLETED");
                ShowCompleteUnityInterstitial?.Invoke();
                LoadInstertialADS();
                TryProceedAfterInterstitial();
            }
            else if (showCompletionState == UnityAdsShowCompletionState.SKIPPED)
            {
                SkippedUnityinterstitial?.Invoke();
                LoadInstertialADS();
                if (TitleScene != null && TitleScene.EnableInterstitialADSOnScene)
                {
                    TitleScene.OpenTitle();
                }
            }
        }
    }

#endif // UNITY_ADS
}
