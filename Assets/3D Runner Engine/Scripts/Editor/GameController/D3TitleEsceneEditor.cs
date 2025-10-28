using TMPro;
using UnityEditor;
using UnityEditor.PackageManager.Requests;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static D3ADSTypeReward;
using static D3ItemShop;
using static D3SoundManager;

#if UNITY_ADS
using UnityEngine.Advertisements;
#endif

[CustomEditor(typeof(D3TitleScene))]
public class D3TitleEsceneEditor : Editor
{
    private readonly string[] m_tabs = {
        "Game Config",
        "Level System + Scene Manager",
        "Audio Manager",
        "UI Manager",
        "Shop Manager + In App Purchasing",
        "ADS Manager",
        "Contact"
    };
    private int m_tabsSelected = -1;

    private D3TitleScene TitleScene;
    private D3TitleCharacter TitleSceneTC;
    private D3SoundManager GameS;
    private D3ShopCharacter GameShop;
    private D3HeroController itemTarget;
    private D3ADSManager AdsManager;
    private D3RewardWindow RewardWindow;
    private D3LevelSystem WindowLevelSystem;
    private D3LevelSystemManager LevelSystem;

    private SerializedObject SerializedTitleScene;
    private SerializedObject SerializedADSManager;
    private SerializedObject SerializedLevelSystem;
    private SerializedObject GameSS;
    private SerializedObject GameShopS;

    private Vector2 AdsScrollPos;
    private Vector2 LevelSystenScrollPos;

    private static Texture2D s_Logo;

    private int selectedWindow = 0;
    private readonly string[] uiWindows = {
        "None","Title Window","Settings Window","No Life Window","Shop Window","Hero Window","Reward Window"
    };

    private int SelectedFilter = 0;
    private readonly string[] OptionsFilter = { "All Items", "Virtual Money", "Real Money", "None" };

    private enum ShopFilter { All, VirtualMoney, RealMoney, None }

    private bool MatchesFilter(D3ItemShop item, ShopFilter filter, bool iapEnabled)
    {
        if (item == null) return false;
        switch (filter)
        {
            case ShopFilter.All: return true;
            case ShopFilter.VirtualMoney: return item.ProductType == D3ProductType.VirtualMoney;
            case ShopFilter.RealMoney:
                return item.ProductType == D3ProductType.RealMoneyConsumable
                    || item.ProductType == D3ProductType.RealMoneyNoADS;
            case ShopFilter.None: return item.TypeItem == D3ItemShop.TypeItemShop.None;
            default: return true;
        }
    }

    private void OnEnable()
    {
        if (s_Logo == null) s_Logo = Resources.Load<Texture2D>("Img/D3Icon");

        TitleScene = (D3TitleScene)target;

        if (!TitleScene)
            return;

        // TitleCharacter
        var titleChars = FindObjectsByType<D3TitleCharacter>(FindObjectsSortMode.None);
        if (titleChars.Length > 0)
        {
            TitleSceneTC = titleChars[0];
            SerializedTitleScene = new SerializedObject(TitleSceneTC);

            if (TitleSceneTC?.RewardWindow)
            {
                RewardWindow = TitleSceneTC.RewardWindow.GetComponent<D3RewardWindow>();
                if (!RewardWindow)
                    Debug.LogWarning("<b>ERROR</b> D3RewardWindow Script not found in the scene. Consider re-creating the scene or comparing with demo.");
            }

            if (TitleSceneTC?.HeroController)
            {
                itemTarget = TitleSceneTC.HeroController.GetComponent<D3HeroController>();
                if (!itemTarget)
                    Debug.LogWarning("<b>ERROR</b> D3HeroController is not installed in this scene. Check ADS manager tab of 3DRunnerEditor for more info.");
            }

            if (TitleSceneTC?.LevelSystemManager)
            {
                LevelSystem = TitleSceneTC.LevelSystemManager;
                SerializedLevelSystem = new SerializedObject(LevelSystem);
            }
            if (TitleSceneTC?.WindowLevelSystem)
            {
                WindowLevelSystem = TitleSceneTC.WindowLevelSystem;
            }
        }
        else
        {
            Debug.LogWarning("<b>ERROR</b> D3TitleCharacter not found in scene. Consider re-creating or comparing with demo.");
        }

        // Sound manager
        var sm = FindObjectsByType<D3SoundManager>(FindObjectsSortMode.None);
        if (sm.Length > 0)
        {
            GameS = sm[0];
            GameSS = new SerializedObject(GameS);
        }
        else
        {
            Debug.LogWarning("<b>ERROR</b> D3SoundManager not found in scene. Consider re-creating or comparing with demo.");
        }

        // Shop
        var shops = FindObjectsByType<D3ShopCharacter>(FindObjectsSortMode.None);
        if (shops.Length > 0)
        {
            GameShop = shops[0];
            GameShopS = new SerializedObject(GameShop);
        }
        else
        {
            Debug.LogWarning("<b>ERROR</b> D3ShopCharacter not found in scene. Consider re-creating or comparing with demo.");
        }

        // ADS
        AdsManager = FindAnyObjectByType<D3ADSManager>();
        if (AdsManager)
        {
            SerializedADSManager = new SerializedObject(AdsManager);
        }
        else
        {
            Debug.LogWarning("<b>ERROR</b> ADS manager not installed in this scene. Check ADS manager tab of 3DRunnerEditor for more info.");
        }

        ValidateSceneWiring();
    }

    public override void OnInspectorGUI()
    {
        EditorGUI.BeginChangeCheck();

        var center = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true), GUILayout.Height(170f));
        GUILayout.Label(s_Logo, center, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        GUILayout.EndVertical();

        if (TitleScene)
        {
            GUILayout.Space(10f);
            if (GUILayout.Button("Online Manual"))
                Application.OpenURL("https://denvzla-estudio.gitbook.io/infinite-runner-engine-3d/");

            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
            GUILayout.Label("Title Scene Editor", center);
            GUILayout.EndVertical();

            if (!Application.isPlaying)
            {
                TabManager();
            }
            else
            {
                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                GUILayout.Label("Not available in play mode", center);
                GUILayout.EndVertical();
            }
        }

        if (EditorGUI.EndChangeCheck() && !Application.isPlaying)
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    private void DeactivateOrAssign(ref GameObject field, string uiLabel)
    {
        if (field)
        {
            if (field.activeSelf) field.SetActive(false);
            return;
        }

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        GUILayout.Space(10f);
        GUILayout.Label("ERROR: window not found, please assign:", EditorStyles.boldLabel);
        field = EditorGUILayout.ObjectField(uiLabel, field, typeof(GameObject), true) as GameObject;
        GUILayout.Space(10f);
        GUILayout.EndVertical();
    }

    private GUIStyle BoldLabel => EditorStyles.boldLabel;

    private void Separator(float space = 10f)
    {
        GUILayout.Space(space);
    }

    private void ValidateSceneWiring()
    {
        if (!TitleSceneTC) Debug.LogWarning("TitleSceneTC (D3TitleCharacter) is null.");
        if (!GameS) Debug.LogWarning("D3SoundManager not found or not assigned.");
        if (!GameShop) Debug.LogWarning("D3ShopCharacter not found or not assigned.");
        if (TitleSceneTC && TitleSceneTC.EnabledLevelSystem)
        {
            if (!TitleSceneTC.LevelSystemManager) Debug.LogWarning("LevelSystemManager not assigned in TitleSceneTC.");
            if (!TitleSceneTC.WindowLevelSystem) Debug.LogWarning("WindowLevelSystem not assigned in TitleSceneTC.");
        }
        if (TitleSceneTC)
        {
            if (!TitleSceneTC.TitleGUI) Debug.LogWarning("TitleGUI not assigned.");
            if (!TitleSceneTC.SettingGUI) Debug.LogWarning("SettingGUI not assigned.");
            if (!TitleSceneTC.NoLifeGUI) Debug.LogWarning("NoLifeGUI not assigned.");
            if (!TitleSceneTC.TextObject) Debug.LogWarning("TextObject (texts container) not assigned.");
            if (!TitleSceneTC.HeroController) Debug.LogWarning("HeroController (Window) not assigned.");
            if (!TitleSceneTC.ShopGui) Debug.LogWarning("ShopGui not assigned.");
            if (!TitleSceneTC.RewardWindow) Debug.LogWarning("RewardWindow not assigned.");
        }
    }

    private void TabManager()
    {
        EditorGUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        m_tabsSelected = GUILayout.SelectionGrid(m_tabsSelected, m_tabs, 2);
        EditorGUILayout.EndVertical();

        if (m_tabsSelected < 0 || m_tabsSelected >= m_tabs.Length)
            return;

        ValidateSceneWiring();

        switch (m_tabs[m_tabsSelected])
        {
            case "Game Config": GameManager(); break;
            case "Level System + Scene Manager": LevelSystemManager(); break;
            case "Audio Manager": SoundManager(); break;
            case "UI Manager": UIManager(); break;
            case "Contact": Contact(); break;
            case "Shop Manager + In App Purchasing": ShopManager(); break;
            case "ADS Manager": ADSManager(); break;
        }
    }

    private void GameManager()
    {
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        EditorGUI.BeginChangeCheck();

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        Separator(5f);
        GUILayout.Label("Level System", BoldLabel);
        Separator(10f);

        EditorGUILayout.TextArea("Life when starting the application for the first time: ", GUI.skin.GetStyle("HelpBox"));
        TitleSceneTC.lifeInitial = EditorGUILayout.IntField("Life for the First Time: ", TitleSceneTC.lifeInitial);

        Separator(10f);
        GUILayout.EndVertical();

        if (EditorGUI.EndChangeCheck())
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        GUILayout.EndVertical();
    }

    private void SoundManager()
    {
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        EditorGUI.BeginChangeCheck();

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        Separator(5f);
        GUILayout.Label("Audio System", BoldLabel);
        Separator(10f);

        GameS.bgmSound = EditorGUILayout.ObjectField("Audio Source: ", GameS.bgmSound, typeof(AudioSource), true) as AudioSource;
        Separator();
        GameS.SFXSound = EditorGUILayout.ObjectField("SFX Source: ", GameS.SFXSound, typeof(AudioSource), true) as AudioSource;
        Separator();
        GameS.BGSound = EditorGUILayout.ObjectField("BG Music: ", GameS.BGSound, typeof(AudioClip), true) as AudioClip;
        Separator();
        GameS.musicVolumeSlider = EditorGUILayout.ObjectField("Music Volume Slider: ", GameS.musicVolumeSlider, typeof(Slider), true) as Slider;
        Separator();
        GameS.SFXVolumeSlider = EditorGUILayout.ObjectField("SFX Volume Slider: ", GameS.SFXVolumeSlider, typeof(Slider), true) as Slider;
        Separator();

        GameSS.Update();

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        GUILayout.Label("Sound List ", BoldLabel);
        Separator(10f);

        if (GUILayout.Button("Add New Custom Sound"))
        {
            GameS.sound_List.Add(new SoundGroup());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }
        if (GameS.sound_List.Count > 1)
        {
            Separator();
            if (GUILayout.Button("Remove Last Custom Sound"))
            {
                GameS.sound_List.RemoveAt(GameS.sound_List.Count - 1);
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
        }

        Separator();
        EditorGUILayout.TextArea("To play a custom sound you must call: D3SoundManager.instance.PlayingAudioClip(_soundName);", GUI.skin.GetStyle("HelpBox"));
        GUILayout.EndVertical();

        if (GameS.sound_List.Count > 0)
        {
            for (int i = 0; i < GameS.sound_List.Count; i++)
            {
                var sg = GameS.sound_List[i];
                if (sg == null) continue;

                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                Separator();

                if (i == 0)
                {
                    GUILayout.Label("Default Sound: ", BoldLabel);
                    Separator();
                    sg.audioClip = EditorGUILayout.ObjectField("Audio Clip: ", sg.audioClip, typeof(AudioClip), true) as AudioClip;
                    Separator();
                    GUILayout.Label("Sound Name: " + sg.soundName);
                    if (sg.soundName != "Button") sg.soundName = "Button";
                }
                else
                {
                    GUILayout.Label("Custom Sound: ", BoldLabel);
                    Separator();
                    sg.audioClip = EditorGUILayout.ObjectField("Audio Clip: ", sg.audioClip, typeof(AudioClip), true) as AudioClip;
                    Separator();
                    sg.soundName = EditorGUILayout.TextField("Sound Name: ", sg.soundName);
                }

                GUILayout.EndVertical();
            }
        }

        GameSS.ApplyModifiedProperties();
        GUILayout.EndVertical();

        if (EditorGUI.EndChangeCheck())
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        GUILayout.EndVertical();
    }

    private void UIManager()
    {
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        EditorGUI.BeginChangeCheck();

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        Separator(5f);
        GUILayout.Label("UI Manager", BoldLabel);
        Separator(10f);

        selectedWindow = EditorGUILayout.Popup("Select Window to Edit: ", selectedWindow, uiWindows);

        switch (selectedWindow)
        {
            case 0:
                WindowsValidation();
                break;

            case 1: // Title Window
                WindowsValidation();
                if (TitleSceneTC?.TitleGUI && TitleSceneTC?.TextObject)
                {
                    TitleSceneTC.TitleGUI.SetActive(true);
                    TitleSceneTC.TextObject.SetActive(true);

                    GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                    GUILayout.Label("Title Window", BoldLabel);
                    Separator(10f);

                    TitleSceneTC.GameVersionInfo = EditorGUILayout.TextField("Game Version Info: ", TitleSceneTC.GameVersionInfo);
                    Separator();

                    TitleSceneTC.coinText = EditorGUILayout.ObjectField("Coin Text Object: ", TitleSceneTC.coinText, typeof(Text), true) as Text;
                    Separator();

                    TitleSceneTC.LifeText = EditorGUILayout.ObjectField("Life Text Object: ", TitleSceneTC.LifeText, typeof(Text), true) as Text;
                    Separator();

                    TitleSceneTC.GameVersionText = EditorGUILayout.ObjectField("Game Version Text: ", TitleSceneTC.GameVersionText, typeof(Text), true) as Text;
                    Separator();

                    TitleSceneTC.HoverBoardText = EditorGUILayout.ObjectField("HoverBoard Text  Object: ", TitleSceneTC.HoverBoardText, typeof(Text), true) as Text;
                    Separator();

                    TitleSceneTC.BestScoreText = EditorGUILayout.ObjectField("Best Score Text Object: ", TitleSceneTC.BestScoreText, typeof(Text), true) as Text;
                    Separator();

                    TitleSceneTC.BtnPlay = EditorGUILayout.ObjectField("Button Play: ", TitleSceneTC.BtnPlay, typeof(Button), true) as Button;
                    Separator();

                    TitleSceneTC.BtnShop = EditorGUILayout.ObjectField("Button Shop: ", TitleSceneTC.BtnShop, typeof(Button), true) as Button;

                    GUILayout.EndVertical();
                }
                break;

            case 2: // Settings Window
                WindowsValidation();
                if (TitleSceneTC?.SettingGUI)
                {
                    TitleSceneTC.SettingGUI.SetActive(true);
                    if (GameS)
                    {
                        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                        GUILayout.Label("Settings Window", BoldLabel);
                        Separator(10f);

                        GameS.musicVolumeSlider = EditorGUILayout.ObjectField("Music Volumen Slider: ", GameS.musicVolumeSlider, typeof(Slider), true) as Slider;
                        Separator();

                        GameS.SFXVolumeSlider = EditorGUILayout.ObjectField("SFX Volumen Slider: ", GameS.SFXVolumeSlider, typeof(Slider), true) as Slider;

                        Separator();
                        GUILayout.EndVertical();
                    }
                    else
                    {
                        OnEnable();
                    }
                }
                break;

            case 3: // No Life
                WindowsValidation();
                if (TitleSceneTC?.NoLifeGUI)
                {
                    TitleSceneTC.NoLifeGUI.SetActive(true);
                    GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                    GUILayout.Label("No Life Window", BoldLabel);
                    Separator(10f);
                    EditorGUILayout.TextArea("This window contains an example script to add life or hoverboard with ads or purchase.", GUI.skin.GetStyle("HelpBox"));
                    GUILayout.EndVertical();
                }
                break;

            case 4: // Shop
                WindowsValidation();
                if (TitleSceneTC?.ShopGui)
                {
                    TitleSceneTC.ShopGui.SetActive(true);
                    if (GameShop)
                    {
                        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                        GUILayout.Label("Shop Window", BoldLabel);
                        Separator(10f);

                        GameShop.m_ContentHero = EditorGUILayout.ObjectField("Content Hero : ", GameShop.m_ContentHero, typeof(Transform), true) as Transform;
                        Separator();

                        GameShop.m_ContentHoverboard = EditorGUILayout.ObjectField("Content Hoverboard : ", GameShop.m_ContentHoverboard, typeof(Transform), true) as Transform;
                        Separator();

                        GameShop.m_ContentItems = EditorGUILayout.ObjectField("Content Items : ", GameShop.m_ContentItems, typeof(Transform), true) as Transform;
                        Separator();

                        GameShop.m_ContentNonConsumable = EditorGUILayout.ObjectField("Content Non Consumable : ", GameShop.m_ContentNonConsumable, typeof(Transform), true) as Transform;

                        GUILayout.EndVertical();
                    }
                    else
                    {
                        OnEnable();
                    }
                }
                break;

            case 5: // Hero
                WindowsValidation();
                if (TitleSceneTC?.HeroController)
                {
                    TitleSceneTC.HeroController.SetActive(true);
                    if (itemTarget)
                    {
                        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                        GUILayout.Label("Hero Upgrades Editor", BoldLabel);
                        Separator(10f);

                        GUILayout.Label("Basic", BoldLabel);
                        Separator();

                        itemTarget.ShopContoller = EditorGUILayout.ObjectField("Component Shop Contoller: ", itemTarget.ShopContoller, typeof(D3ShopCharacter), true) as D3ShopCharacter;
                        Separator();
                        itemTarget.NamePlayerText = EditorGUILayout.ObjectField("Player Name Text: ", itemTarget.NamePlayerText, typeof(Text), true) as Text;
                        Separator();
                        itemTarget.ImageButtonBuy = EditorGUILayout.ObjectField("Image Button Buy: ", itemTarget.ImageButtonBuy, typeof(Sprite), true) as Sprite;
                        Separator();
                        itemTarget.ImageButtonNoCoin = EditorGUILayout.ObjectField("Image Button No Coin: ", itemTarget.ImageButtonNoCoin, typeof(Sprite), true) as Sprite;
                        Separator();
                        itemTarget.BuyText = EditorGUILayout.TextField("Buy Text: ", itemTarget.BuyText);
                        Separator();
                        itemTarget.NOCoinText = EditorGUILayout.TextField("NO Coin Text: ", itemTarget.NOCoinText);
                        Separator();
                        itemTarget.MultiplyPriceWhenPurchasing = EditorGUILayout.IntField("Cant Multiply Price When Purchasing :", itemTarget.MultiplyPriceWhenPurchasing);
                        Separator();

                        GUILayout.Label("Upgrades", BoldLabel);
                        Separator();

                        // Sprint
                        GUILayout.Label("Sprint", BoldLabel);
                        Separator();
                        itemTarget.PriceTextSprintTime = EditorGUILayout.ObjectField("Object Text Price: ", itemTarget.PriceTextSprintTime, typeof(Text), true) as Text;
                        Separator();
                        itemTarget.ScrollbarAddTimeSprintTime = EditorGUILayout.ObjectField("Object Slider: ", itemTarget.ScrollbarAddTimeSprintTime, typeof(Slider), true) as Slider;
                        Separator();
                        itemTarget.TextAddTimeSprintTime = EditorGUILayout.ObjectField("Object Text Add Time: ", itemTarget.TextAddTimeSprintTime, typeof(TextMeshProUGUI), true) as TextMeshProUGUI;
                        Separator();
                        itemTarget.ButtonSprintTime = EditorGUILayout.ObjectField("Object Button: ", itemTarget.ButtonSprintTime, typeof(Button), true) as Button;
                        Separator();
                        itemTarget.ButtonTextSprintTime = EditorGUILayout.ObjectField("Object Text Button: ", itemTarget.ButtonTextSprintTime, typeof(Text), true) as Text;
                        Separator(10f);

                        // Special
                        GUILayout.Label("Special", BoldLabel);
                        Separator();
                        itemTarget.PriceTextSpecialTime = EditorGUILayout.ObjectField("Object Text Price: ", itemTarget.PriceTextSpecialTime, typeof(Text), true) as Text;
                        Separator();
                        itemTarget.ScrollbarAddTimeSpecialTime = EditorGUILayout.ObjectField("Object Slider: ", itemTarget.ScrollbarAddTimeSpecialTime, typeof(Slider), true) as Slider;
                        Separator();
                        itemTarget.TextAddTimeSpecialTime = EditorGUILayout.ObjectField("Object Text Add Time: ", itemTarget.TextAddTimeSpecialTime, typeof(TextMeshProUGUI), true) as TextMeshProUGUI;
                        Separator();
                        itemTarget.ButtonSpecialTime = EditorGUILayout.ObjectField("Object Button: ", itemTarget.ButtonSpecialTime, typeof(Button), true) as Button;
                        Separator();
                        itemTarget.ButtonTextSpecialTime = EditorGUILayout.ObjectField("Object Text Button: ", itemTarget.ButtonTextSpecialTime, typeof(Text), true) as Text;
                        Separator(10f);

                        // Multiply
                        GUILayout.Label("Multiply", BoldLabel);
                        Separator();
                        itemTarget.PriceTextMultiplyTime = EditorGUILayout.ObjectField("Object Text Price: ", itemTarget.PriceTextMultiplyTime, typeof(Text), true) as Text;
                        Separator();
                        itemTarget.ScrollbarAddTimeMultiplyTime = EditorGUILayout.ObjectField("Object Slider: ", itemTarget.ScrollbarAddTimeMultiplyTime, typeof(Slider), true) as Slider;
                        Separator();
                        itemTarget.TextAddTimeMultiplyTime = EditorGUILayout.ObjectField("Object Text Add Time: ", itemTarget.TextAddTimeMultiplyTime, typeof(TextMeshProUGUI), true) as TextMeshProUGUI;
                        Separator();
                        itemTarget.ButtonMultiplyTime = EditorGUILayout.ObjectField("Object Button: ", itemTarget.ButtonMultiplyTime, typeof(Button), true) as Button;
                        Separator();
                        itemTarget.ButtonTextMultiplyTime = EditorGUILayout.ObjectField("Object Text Button: ", itemTarget.ButtonTextMultiplyTime, typeof(Text), true) as Text;
                        Separator(10f);

                        // Magnet
                        GUILayout.Label("Magnet", BoldLabel);
                        Separator();
                        itemTarget.PriceTextMagnetTime = EditorGUILayout.ObjectField("Object Text Price: ", itemTarget.PriceTextMagnetTime, typeof(Text), true) as Text;
                        Separator();
                        itemTarget.ScrollbarAddTimeMagnetTime = EditorGUILayout.ObjectField("Object Slider: ", itemTarget.ScrollbarAddTimeMagnetTime, typeof(Slider), true) as Slider;
                        Separator();
                        itemTarget.TextAddTimeMagnetTime = EditorGUILayout.ObjectField("Object Text Add Time: ", itemTarget.TextAddTimeMagnetTime, typeof(TextMeshProUGUI), true) as TextMeshProUGUI;
                        Separator();
                        itemTarget.ButtonMagnetTime = EditorGUILayout.ObjectField("Object Button: ", itemTarget.ButtonMagnetTime, typeof(Button), true) as Button;
                        Separator();
                        itemTarget.ButtonTextMagnetTime = EditorGUILayout.ObjectField("Object Text Button: ", itemTarget.ButtonTextMagnetTime, typeof(Text), true) as Text;
                        Separator(10f);

                        // Shield
                        GUILayout.Label("Shield", BoldLabel);
                        Separator();
                        itemTarget.PriceTextShieldTime = EditorGUILayout.ObjectField("Object Text Price: ", itemTarget.PriceTextShieldTime, typeof(Text), true) as Text;
                        Separator();
                        itemTarget.ScrollbarAddTimeShieldTime = EditorGUILayout.ObjectField("Object Slider: ", itemTarget.ScrollbarAddTimeShieldTime, typeof(Slider), true) as Slider;
                        Separator();
                        itemTarget.TextAddTimeShieldTime = EditorGUILayout.ObjectField("Object Text Add Time: ", itemTarget.TextAddTimeShieldTime, typeof(TextMeshProUGUI), true) as TextMeshProUGUI;
                        Separator();
                        itemTarget.ButtonShieldTime = EditorGUILayout.ObjectField("Object Button: ", itemTarget.ButtonShieldTime, typeof(Button), true) as Button;
                        Separator();
                        itemTarget.ButtonTextShieldTime = EditorGUILayout.ObjectField("Object Text Button: ", itemTarget.ButtonTextShieldTime, typeof(Text), true) as Text;

                        GUILayout.EndVertical();
                    }
                    else
                    {
                        OnEnable();
                    }
                }
                break;

            case 6: // Reward
                WindowsValidation();
                if (TitleSceneTC?.RewardWindow)
                {
                    TitleSceneTC.RewardWindow.SetActive(true);
                    GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                    GUILayout.Label("Reward Window", BoldLabel);
                    Separator(10f);

                    if (RewardWindow)
                    {
                        RewardWindow.TextReward = EditorGUILayout.ObjectField("Reward Text: ", RewardWindow.TextReward, typeof(Text), true) as Text;
                        Separator();
                        RewardWindow.ImageReward = EditorGUILayout.ObjectField("Image Reward: ", RewardWindow.ImageReward, typeof(Image), true) as Image;
                    }
                    else
                    {
                        OnEnable();
                    }

                    Separator();
                    GUILayout.EndVertical();
                }
                break;
        }

        GUILayout.EndVertical();

        if (EditorGUI.EndChangeCheck())
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        GUILayout.EndVertical();
    }

    private void WindowsValidation()
    {
        if (TitleSceneTC == null) return;

        DeactivateOrAssign(ref TitleSceneTC.TitleGUI, "Title Window: ");
        DeactivateOrAssign(ref TitleSceneTC.SettingGUI, "Setting Window: ");
        DeactivateOrAssign(ref TitleSceneTC.NoLifeGUI, "No Life Window: ");
        DeactivateOrAssign(ref TitleSceneTC.TextObject, "Texts Objects: ");
        DeactivateOrAssign(ref TitleSceneTC.HeroController, "Hero Window: ");
        DeactivateOrAssign(ref TitleSceneTC.ShopGui, "Shop Window: ");
        DeactivateOrAssign(ref TitleSceneTC.RewardWindow, "Reward Window: ");
    }

    private void ShopManager()
    {
        EditorGUI.BeginChangeCheck();
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        GUILayout.Label("Shop Window", BoldLabel);
        Separator(10f);

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
#if UNITY_ANDROID
        GUILayout.Label("Current Platform: ANDROID");
#endif
#if UNITY_IOS
        GUILayout.Label("Current Platform: iOS");
#endif
#if UNITY_STANDALONE_OSX
        GUILayout.Label("Current Platform: macOS");
#endif
#if UNITY_STANDALONE_WIN
        GUILayout.Label("Current Platform: Windows");
#endif
        GUILayout.EndVertical();

        Separator(10f);

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        Separator();
        GameShop.EnableInAppPurchasing = GUILayout.Toggle(GameShop.EnableInAppPurchasing, " Enable In App Purchasing");
        EditorGUILayout.TextArea(
            "Before setting up the plugin enable/disabled In-App Purchasing from Unity Services,\r\n" +
            "Go to Unity Menu >> Services >> In-App Purchasing >> Configure",
            GUI.skin.GetStyle("HelpBox"));
        Separator();
        GUILayout.EndVertical();

        if (GameShop.EnableInAppPurchasing)
        {
#if UNITY_In_APP
            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
            GUILayout.Label("Revenue Validation", BoldLabel);
            EditorGUILayout.TextArea(
                "Receipt validation helps you prevent users from accessing content they have not purchased.\r\n" +
                "To enable it check the Use Receipt Validation checkbox.",
                GUI.skin.GetStyle("HelpBox"));

            EditorGUILayout.TextArea(
                "To setup validation key:\r\n" +
                "a) Unity Menu >> Services >> In-App Purchasing >> Configure > IAP Receipt Validation Obfuscator\r\n" +
                "b) Paste your GooglePlay public key (Google Play Developer Console > Services & APIs).\r\n" +
                "c) Click Obfuscate Google Play Licence Key.",
                GUI.skin.GetStyle("HelpBox"));

            Separator();
            GameShop.useReceiptValidation = GUILayout.Toggle(GameShop.useReceiptValidation, " Enable Receip Validation");
            Separator();
            GameShop.debug = GUILayout.Toggle(GameShop.debug, " Debug");
            GUILayout.EndVertical();

            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
            GUILayout.Label("Select your platforms:", BoldLabel);

            if (!GameShop.useForAmazon)
            {
                Separator();
                GameShop.useForGooglePlay = GUILayout.Toggle(GameShop.useForGooglePlay, " Google Play");
                if (GameShop.useForGooglePlay) GameShop.useForAmazon = false;
            }

            if (!GameShop.useForGooglePlay)
            {
                Separator();
                GameShop.useForGooglePlay = false;
                GameShop.useForAmazon = GUILayout.Toggle(GameShop.useForAmazon, " Amazon");
            }

            Separator();
            GameShop.useForIos = GUILayout.Toggle(GameShop.useForIos, " iOS");
            Separator();
            GameShop.useForMac = GUILayout.Toggle(GameShop.useForMac, " MacOS");
            Separator();
            GameShop.useForWindows = GUILayout.Toggle(GameShop.useForWindows, " Windows");
            GUILayout.EndVertical();
#else
            var prev = GUI.color; GUI.color = Color.red;
            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true)); GUI.color = prev;
            GUILayout.Label("Unity In-App Purchasing SDK not found");
            Separator();
            if (GUILayout.Button("Import Unity In-App Purchasing Package"))
            {
                OpenPackageWindow<WindowPackageUnityInstallTitle>(
                    "Import Unity In-App Purchasing Package", 2, "com.unity.purchasing", true);
            }
            GUILayout.Label("Attention, after installing the SDK, restart Unity so that the changes are detected.");
            GUILayout.EndVertical();
#endif
        }

        if (!GameShop.EnableInAppPurchasing)
        {
#if UNITY_In_APP
            var prev = GUI.color; GUI.color = Color.red;
            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true)); GUI.color = prev;
            if (GUILayout.Button("Uninstall Unity In App Package"))
            {
                OpenPackageWindow<WindowPackageUnityInstallGame>(
                    "Uninstall Unity in App Package", 2, "com.unity.purchasing", false);
            }
            GUILayout.EndVertical();
#endif
        }

        // Add item button
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        if (GUILayout.Button("Add Item Shop"))
        {
            GameShop.ListItemShop.Add(new D3ItemShop());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }
        GUILayout.EndVertical();

        // Filter (only if IAP on)
        if (GameShop.EnableInAppPurchasing)
        {
            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
            SelectedFilter = EditorGUILayout.Popup("Show Items by: ", SelectedFilter, OptionsFilter);
            GUILayout.EndVertical();
        }

        // Items
        ListOfItems();

        // Templates / Content references
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        Separator();
        GameShop.TempleteListItem = EditorGUILayout.ObjectField("Templete List Item : ", GameShop.TempleteListItem, typeof(D3ListItemShop), true) as D3ListItemShop;
        EditorGUILayout.TextArea("This template is the one used to instantiate the items", GUI.skin.GetStyle("HelpBox"));

        Separator();
        GameShop.TempleteListItemNonConsumable = EditorGUILayout.ObjectField("Templete List Non Consumable: ", GameShop.TempleteListItemNonConsumable, typeof(D3ListItemShop), true) as D3ListItemShop;
        EditorGUILayout.TextArea("This template is the one used to instantiate the items", GUI.skin.GetStyle("HelpBox"));

        Separator();
        GameShop.m_ContentHero = EditorGUILayout.ObjectField("Content Hero : ", GameShop.m_ContentHero, typeof(Transform), true) as Transform;
        Separator();
        GameShop.m_ContentHoverboard = EditorGUILayout.ObjectField("Content Hoverboard : ", GameShop.m_ContentHoverboard, typeof(Transform), true) as Transform;
        Separator();
        GameShop.m_ContentItems = EditorGUILayout.ObjectField("Content Items : ", GameShop.m_ContentItems, typeof(Transform), true) as Transform;
        Separator();
        GameShop.m_ContentNonConsumable = EditorGUILayout.ObjectField("Content Non Consumable : ", GameShop.m_ContentNonConsumable, typeof(Transform), true) as Transform;
        Separator();
        GameShop.PlayerView = EditorGUILayout.ObjectField("Player View : ", GameShop.PlayerView, typeof(GameObject), true) as GameObject;
        Separator();
        GameShop.ScrollbarContentHero = EditorGUILayout.ObjectField("Scrollbar Content Hero : ", GameShop.ScrollbarContentHero, typeof(Scrollbar), true) as Scrollbar;
        Separator();
        GameShop.ScrollbarContentHoverboard = EditorGUILayout.ObjectField("Scrollbar Content Hoverboard: ", GameShop.ScrollbarContentHoverboard, typeof(Scrollbar), true) as Scrollbar;
        Separator();
        GameShop.ScrollbarContentItems = EditorGUILayout.ObjectField("Scrollbar Content Items : ", GameShop.ScrollbarContentItems, typeof(Scrollbar), true) as Scrollbar;
        GUILayout.EndVertical();

        GUILayout.EndVertical();

        if (EditorGUI.EndChangeCheck())
        {
#if UNITY_In_APP
            if (GameShop.useForGooglePlay)
                UnityEditor.Purchasing.UnityPurchasingEditor.TargetAndroidStore(UnityEngine.Purchasing.AppStore.GooglePlay);
            if (GameShop.useForAmazon)
                UnityEditor.Purchasing.UnityPurchasingEditor.TargetAndroidStore(UnityEngine.Purchasing.AppStore.AmazonAppStore);
#endif
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            for (int i = 0; i < GameShop.ListItemShop.Count; i++)
            {
                var it = GameShop.ListItemShop[i];
                if (it?.TypeItem == D3ItemShop.TypeItemShop.Character && it.OnlyForCharacterTypeAddPrefab != null)
                {
                    it.OnlyForCharacterTypeAddPrefab.Name = it.Name;
                    EditorUtility.SetDirty(it.OnlyForCharacterTypeAddPrefab);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(it.OnlyForCharacterTypeAddPrefab);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }
            }
        }
    }

    private void DrawShopItem(D3ItemShop item, int index, bool iapEnabled)
    {
        if (item == null) return;

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        GUILayout.Label($"Item Shop Name: {item.Name}");

        Undo.RecordObject(GameShop, "Edit Shop Item");
        item.Name = EditorGUILayout.TextField("Item Name: ", item.Name);

        if (iapEnabled)
        {
            item.ProductType = (D3ProductType)EditorGUILayout.EnumPopup("Product Item Shop: ", item.ProductType);
        }
        else
        {
            EditorGUILayout.LabelField("Item With In-Game Currency");
            item.ProductType = D3ProductType.VirtualMoney;
        }

        if (item.ProductType == D3ProductType.RealMoneyConsumable || item.ProductType == D3ProductType.VirtualMoney)
            item.TypeItem = (D3ItemShop.TypeItemShop)EditorGUILayout.EnumPopup("Type Item Shop: ", item.TypeItem);

        if (item.ProductType == D3ProductType.RealMoneyNoADS)
            item.TypeItem = D3ItemShop.TypeItemShop.None;

        if (item.ProductType == D3ProductType.RealMoneyNoADS || item.ProductType == D3ProductType.RealMoneyConsumable)
            item.ProductCode = EditorGUILayout.TextField("Product Code ID: ", item.ProductCode);

        switch (item.TypeItem)
        {
            case D3ItemShop.TypeItemShop.Character:
                item.ID = EditorGUILayout.IntField("Player ID: ", item.ID);
                EditorGUILayout.HelpBox("The ID must match the character list position in Game Manager (scene).", MessageType.Info);
                item.OnlyForCharacterTypeAddPrefab = EditorGUILayout.ObjectField("ADD Character Prefab: ", item.OnlyForCharacterTypeAddPrefab, typeof(D3Controller), true) as D3Controller;
                EditorGUILayout.HelpBox("Drag & drop the created character prefab/gameobject here.", MessageType.None);
                break;

            case D3ItemShop.TypeItemShop.HoverBoard:
                item.ID = EditorGUILayout.IntField("HoverBike ID: ", item.ID);
                EditorGUILayout.HelpBox("HoverBike list is positional; list index equals purchase ID. See sample characters.", MessageType.Info);
                break;

            case D3ItemShop.TypeItemShop.Life:
            case D3ItemShop.TypeItemShop.HoverboardKeyUse:
                item.Cant = EditorGUILayout.IntField("Reward Value: ", item.Cant);
                break;
        }

        if (item.ProductType == D3ProductType.VirtualMoney)
            item.Price = EditorGUILayout.FloatField("Price (Virtual Coin): ", item.Price);
        else if (item.ProductType == D3ProductType.RealMoneyNoADS || item.ProductType == D3ProductType.RealMoneyConsumable)
            item.Price = EditorGUILayout.FloatField("Price (Real Money): ", item.Price);

        item.Image = EditorGUILayout.ObjectField("Image: ", item.Image, typeof(Sprite), true) as Sprite;

        Separator(10);

        if (GUILayout.Button("Remove Item"))
        {
            GameShop.ListItemShop.RemoveAt(index);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            GUIUtility.ExitGUI();
        }

        GUILayout.EndVertical();

        if (item.TypeItem == D3ItemShop.TypeItemShop.Character && item.OnlyForCharacterTypeAddPrefab != null)
        {
            item.OnlyForCharacterTypeAddPrefab.Name = item.Name;
            EditorUtility.SetDirty(item.OnlyForCharacterTypeAddPrefab);
            PrefabUtility.RecordPrefabInstancePropertyModifications(item.OnlyForCharacterTypeAddPrefab);
        }
    }

    private void ListOfItems()
    {
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        GameShopS.Update();

        if (GameShop.EnableInAppPurchasing)
        {
            string title = SelectedFilter switch
            {
                0 => "List of All Items",
                1 => "List of items With Virtual Money",
                2 => "List of items With Real Money",
                3 => "List of Undefined Items",
                _ => "List of All Items"
            };
            GUILayout.Label(title, BoldLabel);
        }
        else
        {
            GUILayout.Label("List of items With Virtual Money", BoldLabel);
        }

#if UNITY_In_APP
        if (GameShop.EnableInAppPurchasing)
        {
            if (!GameShop.useForGooglePlay && !GameShop.useForIos && !GameShop.useForAmazon && !GameShop.useForMac && !GameShop.useForWindows)
                EditorGUILayout.HelpBox("Select your Platforms: (Google Play, iOS, macOS, Windows)", MessageType.Warning);
        }
#endif

        if (GameShop.ListItemShop.Count > 0)
        {
            var filter = (ShopFilter)SelectedFilter;
            bool iapEnabled = GameShop.EnableInAppPurchasing;

            for (int i = 0; i < GameShop.ListItemShop.Count; i++)
            {
                var item = GameShop.ListItemShop[i];
                if (!iapEnabled && item?.ProductType != D3ProductType.VirtualMoney) continue;
                if (MatchesFilter(item, filter, iapEnabled))
                    DrawShopItem(item, i, iapEnabled);
            }

            Separator(10);
            if (GUILayout.Button("Add Item Shop"))
            {
                Undo.RecordObject(GameShop, "Add Item Shop");
                GameShop.ListItemShop.Add(new D3ItemShop());
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            Separator(10);
        }

        GameShopS.ApplyModifiedProperties();
        GUILayout.EndVertical();
    }

    private void ADSManager()
    {
#if (UNITY_ANDROID || UNITY_IOS)
        if (!AdsManager)
        {
            var prev = GUI.color; GUI.color = Color.red;
            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true)); GUI.color = prev;
            if (GUILayout.Button("Monetization Manager not found, Click to add"))
            {
                var ass = Instantiate(Resources.Load("Game/MonetizationManager")) as GameObject;
                ass.name = "Monetization Manager";
                ass.transform.position = Vector3.zero;
                ass.transform.SetParent(TitleScene.gameObject.transform);
                AdsManager = ass.GetComponent<D3ADSManager>();
                OnEnable();
                Debug.Log("Monetization Manager Prefabs Created!");
            }
            GUILayout.EndVertical();
        }

        if (!AdsManager) return;

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        GUILayout.Label("ADS Manager", BoldLabel);

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
#if UNITY_ANDROID
        GUILayout.Label("Current Platform: ANDROID");
#endif
#if UNITY_IOS
        GUILayout.Label("Current Platform: iOS");
#endif
        GUILayout.EndVertical();

        if (AdsManager.EnableUnityADS)
        {
#if !UNITY_ADS
            var prev = GUI.color; GUI.color = Color.red;
            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true)); GUI.color = prev;
            GUILayout.Label("Unity ADS SDK not found");
            Separator();
            if (GUILayout.Button("Import Unity Ads Package"))
            {
                OpenPackageWindow<WindowPackageUnityInstallTitle>(
                    "Import Unity Ads Package", 1, "com.unity.ads", true);
            }
            GUILayout.Label("Attention, after installing the SDK, restart Unity so that the changes are detected.");
            GUILayout.EndVertical();
#endif

#if UNITY_ADS
            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
#if UNITY_ANDROID
            GUILayout.Label("Unity ANDROID ADS ID: ");
            AdsManager.UNITY_ADSID_ANDROID = GUILayout.TextField(AdsManager.UNITY_ADSID_ANDROID, 25);
#endif
#if UNITY_IOS
            GUILayout.Label("Unity IOS ADS ID: ");
            AdsManager.UNITY_ADSID_IOS = GUILayout.TextField(AdsManager.UNITY_ADSID_IOS, 25);
#endif
            GUILayout.Label("Interstitial ID Name: ");
            AdsManager._AdInterstitiaUnitName = GUILayout.TextField(AdsManager._AdInterstitiaUnitName, 25);

            GUILayout.Label("Video ID Name: ");
            AdsManager._AdVideoUnitName = GUILayout.TextField(AdsManager._AdVideoUnitName, 25);

            GUILayout.Label("Banner ID Name: ");
            AdsManager._AdBannerUnitName = GUILayout.TextField(AdsManager._AdBannerUnitName, 25);
            GUILayout.EndVertical();

            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
            TitleSceneTC.EnableADSOnScene = GUILayout.Toggle(TitleSceneTC.EnableADSOnScene, " Enable ADS On Scene");
            AdsManager.EnableTESTMODE = GUILayout.Toggle(AdsManager.EnableTESTMODE, " Enable Test Mode");
            AdsManager.TitleScene = TitleSceneTC;
            GUILayout.EndVertical();

            if (TitleSceneTC.EnableADSOnScene)
            {
                AdsScrollPos = EditorGUILayout.BeginScrollView(AdsScrollPos, GUILayout.ExpandWidth(true), GUILayout.Height(600));

                Separator();
                SerializedADSManager.Update();

                // Banner
                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                Separator(10);
                GUILayout.Label("Banner ADS");
                Separator(10);
                TitleSceneTC.UseBanner = GUILayout.Toggle(TitleSceneTC.UseBanner, " Use Banner");

                if (TitleSceneTC.UseBanner)
                {
                    DrawSerializedProp(SerializedADSManager, "_bannerPosition");
                    Separator(10);
                    GUILayout.Label("Banner Events");
                    Separator(10);
                    DrawSerializedProp(SerializedADSManager, "ShowCompleteUnityBanner");
                    Separator(10);
                    DrawSerializedProp(SerializedADSManager, "BannerDestroyOrHide");
                    Separator(10);
                }
                GUILayout.EndVertical();

                // Rewarded
                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                SerializedTitleScene.Update();
                GUILayout.Label("Rewarded Video ADS");
                TitleSceneTC.EnableRewardedADOnScene = GUILayout.Toggle(TitleSceneTC.EnableRewardedADOnScene, " Use Rewarded AD Buttons");

                if (TitleSceneTC.EnableRewardedADOnScene)
                {
                    GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                    GUILayout.Label("Rewarded Window");
                    Separator(10);

                    TitleSceneTC.EnableRewardedWindow = GUILayout.Toggle(TitleSceneTC.EnableRewardedWindow, " Enable Rewarded Window");
                    Separator(10);
                    EditorGUILayout.TextArea("This window is used to show the player the amount of reward obtained.", GUI.skin.GetStyle("HelpBox"));
                    Separator(10);

                    if (TitleSceneTC.EnableRewardedWindow)
                    {
                        TitleSceneTC.RewardWindow = EditorGUILayout.ObjectField("Reward Window: ", TitleSceneTC.RewardWindow, typeof(GameObject), true) as GameObject;
                        if (TitleSceneTC.RewardWindow)
                        {
                            if (RewardWindow)
                            {
                                Separator(10);
                                RewardWindow.TextReward = EditorGUILayout.ObjectField("Reward Text: ", RewardWindow.TextReward, typeof(Text), true) as Text;
                                Separator(10);
                                RewardWindow.ImageReward = EditorGUILayout.ObjectField("Image Reward: ", RewardWindow.ImageReward, typeof(Image), true) as Image;
                            }
                            else
                            {
                                OnEnable();
                            }
                        }
                        Separator(10);
                    }
                    GUILayout.EndVertical();

                    // Buttons
                    GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                    GUILayout.Label("Rewarded AD Buttons");
                    if (GUILayout.Button("Add Reward button"))
                    {
                        TitleSceneTC.ListRewardedADButtons.Add(new D3ADSTypeReward());
                        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                    }
                    Separator(10);

                    if (TitleSceneTC.ListRewardedADButtons.Count > 0)
                    {
                        for (int i = 0; i < TitleSceneTC.ListRewardedADButtons.Count; i++)
                        {
                            var b = TitleSceneTC.ListRewardedADButtons[i];
                            if (b == null) continue;

                            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                            Separator(10);
                            GUILayout.Label("AD Button ID: " + i);
                            Separator(10);

                            b.IdButton = i;
                            Separator(10);
                            b.showAdButton = EditorGUILayout.ObjectField("Ad Button: ", b.showAdButton, typeof(Button), true) as Button;
                            Separator(10);
                            b.TypeReward = (D3TypeReward)EditorGUILayout.EnumPopup("Type Reward: ", b.TypeReward);
                            Separator(10);
                            b.CantReward = EditorGUILayout.IntField("Reward Value: ", b.CantReward);
                            Separator(10);
                            b.ImgReward = EditorGUILayout.ObjectField("Img Reward: ", b.ImgReward, typeof(Sprite), true) as Sprite;
                            Separator(10);

                            if (GUILayout.Button("Remove Reward button"))
                            {
                                TitleSceneTC.ListRewardedADButtons.RemoveAt(i);
                                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                            }

                            Separator(10);
                            GUILayout.EndVertical();
                        }

                        if (GUILayout.Button("Add Reward button"))
                        {
                            TitleSceneTC.ListRewardedADButtons.Add(new D3ADSTypeReward());
                            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                        }
                    }
                    GUILayout.EndVertical();
                    Separator(10);

                    GUILayout.Label("Rewarded Events");
                    Separator(10);
                    DrawSerializedProp(SerializedADSManager, "ShowCompleteUnityRewardedVideo");
                    Separator(10);
                    DrawSerializedProp(SerializedADSManager, "SkippedUnityRewardedVideo");
                    Separator(10);
                }

                GUILayout.EndVertical(); // rewarded group

                // Interstitial
                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                GUILayout.Label("Interstitial ADS");
                TitleSceneTC.EnableInterstitialADSOnScene = GUILayout.Toggle(TitleSceneTC.EnableInterstitialADSOnScene, " Use Interstitial ADS");
                Separator(10);
                EditorGUILayout.TextArea("Enable interstitial ads before loading next scene", GUI.skin.GetStyle("HelpBox"));

                if (TitleSceneTC.EnableInterstitialADSOnScene)
                {
                    GUILayout.Label("Interstitial Events");
                    Separator(10);
                    DrawSerializedProp(SerializedADSManager, "ShowCompleteUnityInterstitial");
                    Separator(10);
                    DrawSerializedProp(SerializedADSManager, "SkippedUnityinterstitial");
                    Separator(10);
                }
                GUILayout.EndVertical();

                SerializedADSManager.ApplyModifiedProperties();
                SerializedTitleScene.ApplyModifiedProperties();

                EditorGUILayout.EndScrollView();
            }

            Separator(10);

            // Disable button
            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
            if (GUILayout.Button("Disable Unity ADS"))
            {
                AdsManager.EnableUnityADS = false;
                TitleSceneTC.EnableInterstitialADSOnScene = false;
                TitleSceneTC.EnableRewardedADOnScene = false;
                TitleSceneTC.UseBanner = false;
                TitleSceneTC.EnableADSOnScene = false;

#if UNITY_ADS
                OpenPackageWindow<WindowPackageUnityInstallTitle>(
                    "Uninstall Unity Ads Package", 1, "com.unity.ads", false);
#endif
            }
            GUILayout.EndVertical();
#endif // UNITY_ADS

            if (!AdsManager.EnableUnityADS)
            {
                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Enable Unity ADS")) AdsManager.EnableUnityADS = true;
                GUILayout.EndVertical();
            }

            GUILayout.EndVertical(); // root group
        }
#else
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        Separator(10f);
        EditorGUILayout.TextArea("ADS Only Available for Android and IOS", GUI.skin.GetStyle("HelpBox"));
        Separator(10f);
        GUILayout.EndVertical();
#endif
    }

    private void LevelSystemManager()
    {
        if (Application.isPlaying) return;

        EditorGUI.BeginChangeCheck();

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        Separator(10f);
        TitleSceneTC.EnabledLevelSystem = GUILayout.Toggle(TitleSceneTC.EnabledLevelSystem, " Enabled Level System");
        Separator(10f);
        GUILayout.EndVertical();

        if (TitleSceneTC.EnabledLevelSystem)
        {
            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
            Separator(5f);
            GUILayout.Label("Level Manager", BoldLabel);
            TitleSceneTC.LevelSystemManager = EditorGUILayout.ObjectField("Level System Manager: ", TitleSceneTC.LevelSystemManager, typeof(D3LevelSystemManager), true) as D3LevelSystemManager;
            Separator(5f);

            if (LevelSystem)
            {
                TitleSceneTC.WindowLevelSystem.TemplateLevelPrefab = EditorGUILayout.ObjectField("Template Level Prefab: ", TitleSceneTC.WindowLevelSystem.TemplateLevelPrefab, typeof(GameObject), true) as GameObject;
                Separator(5f);
                TitleSceneTC.WindowLevelSystem.RootCanvasLevelsParent = EditorGUILayout.ObjectField("Root Canvas Levels: ", TitleSceneTC.WindowLevelSystem.RootCanvasLevelsParent, typeof(Transform), true) as Transform;
                Separator(5f);
            }
            GUILayout.EndVertical();

            if (!LevelSystem)
            {
                var prev = GUI.color; GUI.color = Color.red;
                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true)); GUI.color = prev;
                if (GUILayout.Button("Level Manager not found, Click to add"))
                {
                    var lm = Instantiate(Resources.Load("Game/LevelSystemManager")) as GameObject;
                    lm.name = "Level System Manager";
                    lm.transform.position = Vector3.zero;
                    lm.transform.SetParent(TitleScene.gameObject.transform);
                    TitleSceneTC.LevelSystemManager = lm.GetComponent<D3LevelSystemManager>();
                    TitleSceneTC.LevelSystemManager.EnabledLevelSystem = true;

                    var win = Instantiate(Resources.Load("Game/WindowLevelSystem")) as GameObject;
                    win.name = "Windows Level System";
                    var rootCanvas = TitleScene.gameObject.GetComponentInChildren<Canvas>().rootCanvas;
                    win.transform.SetParent(rootCanvas.transform);
                    var rt = win.GetComponent<RectTransform>();
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    rt.localScale = Vector3.one;
                    TitleSceneTC.WindowLevelSystem = win.GetComponent<D3LevelSystem>();
                    win.gameObject.SetActive(false);

                    OnEnable();
                    Debug.Log("Level Manager Prefabs Created!");
                }
                GUILayout.EndVertical();
            }

            if (LevelSystem)
            {
                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                Separator(5f);
                GUILayout.Label("Level System", BoldLabel);
                EditorGUILayout.TextArea("Any changes made to the level system are automatically saved and the values ​​are reset to prevent errors.", GUI.skin.GetStyle("HelpBox"));
                Separator(5f);

                SerializedLevelSystem.Update();

                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                Separator(5f);
                GUILayout.Label("Save Data Name: ");
                TitleSceneTC.LevelSystemManager.LevelDataKey = GUILayout.TextField(TitleSceneTC.LevelSystemManager.LevelDataKey, 50);
                Separator(5f);
                GUILayout.EndVertical();

                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Delete Save Unlocked Levels"))
                {
                    TitleSceneTC.LevelSystemManager.ClearMemory();
                    TitleSceneTC.LevelSystemManager.SaveToMemory();
                    Debug.Log("Delete Complete!");
                }
                GUILayout.EndVertical();

                if (TitleSceneTC.WindowLevelSystem.TemplateLevelPrefab != null)
                {
                    if (GUILayout.Button("Add New Level"))
                    {
                        TitleSceneTC.LevelSystemManager.LevelSystenData.Add(new D3LevelSystemData());
                        SerializedLevelSystem.ApplyModifiedProperties();
                        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                    }
                }
                else
                {
                    var prev = GUI.color; GUI.color = Color.red;
                    GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true)); GUI.color = prev;
                    if (GUILayout.Button("Template Level Object not found, Click to add"))
                    {
                        var tpl = Resources.Load("Game/TemplateLevelObject") as GameObject;
                        TitleSceneTC.WindowLevelSystem.TemplateLevelPrefab = tpl;
                        Debug.Log("Template Level Object Assign!");
                    }
                    GUILayout.EndVertical();
                }

                SerializedLevelSystem.ApplyModifiedProperties();

                // Levels list
                GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
                LevelSystenScrollPos = EditorGUILayout.BeginScrollView(LevelSystenScrollPos, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                for (int i = 0; i < TitleSceneTC.LevelSystemManager.LevelSystenData.Count; i++)
                {
                    EditorGUI.BeginChangeCheck();
                    GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));

                    EditorGUILayout.LabelField("Level: ", (i + 1).ToString());
                    var data = TitleSceneTC.LevelSystemManager.LevelSystenData[i];
                    data.IDLevel = i + 1;
                    data.LevelLocked = EditorGUILayout.Toggle("Locked: ", data.LevelLocked);
                    data.LevelRating = EditorGUILayout.IntField("Rating: ", data.LevelRating);
                    data.Scene = EditorGUILayout.ObjectField("Scene: ", data.Scene, typeof(SceneAsset), true) as SceneAsset;
                    if (data.Scene != null)
                        data.LevelScene = data.Scene.name;

                    if (GUILayout.Button("Remove Level", GUILayout.Width(100)))
                    {
                        TitleSceneTC.LevelSystemManager.LevelSystenData.RemoveAt(i);
                        SerializedLevelSystem.ApplyModifiedProperties();
                        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                    }

                    GUILayout.EndVertical();

                    if (EditorGUI.EndChangeCheck())
                    {
                        if (i < TitleSceneTC.LevelSystemManager.LevelSystenData.Count && data.Scene != null)
                            data.LevelScene = data.Scene.name;

                        TitleSceneTC.LevelSystemManager.SaveToMemory();
                    }
                }
                EditorGUILayout.EndScrollView();
                GUILayout.EndVertical(); // list

                GUILayout.EndVertical(); // Level System wrapper
            }
        }
        else
        {
            // Simple scene load when level system is disabled
            if (TitleSceneTC.LevelSystemManager != null)
                DestroyImmediate(TitleSceneTC.LevelSystemManager.gameObject);
            if (TitleSceneTC.WindowLevelSystem != null)
                DestroyImmediate(TitleSceneTC.WindowLevelSystem.gameObject);

            GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
            Separator(10f);
            GUILayout.Label("First Scene To Load: ", BoldLabel);
            Separator(10f);
            TitleSceneTC.Scene = EditorGUILayout.ObjectField("Scene: ", TitleSceneTC.Scene, typeof(SceneAsset), true) as SceneAsset;
            if (TitleSceneTC.Scene != null)
                TitleSceneTC.GameScene = TitleSceneTC.Scene.name;
            Separator(10f);
            GUILayout.EndVertical();
        }

        if (EditorGUI.EndChangeCheck())
        {
            if (TitleSceneTC.Scene != null)
                TitleSceneTC.GameScene = TitleSceneTC.Scene.name;
        }
    }

    private void Contact()
    {
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));

        EditorGUILayout.TextArea(
            "Thanks For Choosing 3D Infinite Runner Engine. Still in development — if you have problems write to denvzla@gmail.com",
            GUI.skin.GetStyle("HelpBox"));

        EditorGUILayout.TextArea(
            "Do you want a Redesign? We can do it - Includes Reskin - Code change - Port to Android, iOS, PC, etc.\n" +
            "Contact: denvzla@gmail.com or https://denvzlaestudio.com",
            GUI.skin.GetStyle("HelpBox"));

        var style0 = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        Texture2D promo = (Texture2D)Resources.Load("Img/Promo2", typeof(Texture2D));
        GUILayout.Label(promo, style0, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        GUILayout.EndVertical();
    }

    // -----------------------------
    //  Utilities
    // -----------------------------
    private void DrawSerializedProp(SerializedObject so, string name)
    {
        SerializedProperty prop = so.FindProperty(name);
        if (prop != null) EditorGUILayout.PropertyField(prop, true);
    }

    private static void OpenPackageWindow<T>(string title, int code, string packageId, bool install)
        where T : EditorWindow
    {
        const int width = 600;
        const int height = 150;
        var x = (Screen.currentResolution.width - width) / 2;
        var y = (Screen.currentResolution.height - height) / 2;

        var window = (T)EditorWindow.GetWindow(typeof(T), false, title);
        var pos = new Rect(x, y, width, height);
        window.position = pos;

        if (window is WindowPackageUnityInstallTitle w1)
        {
            w1.CodePackage = code;
            w1.packageToImport = packageId;
            w1.Install = install;
        }
        else if (window is WindowPackageUnityInstallGame w2)
        {
            w2.CodePackage = code;
            w2.packageToImport = packageId;
            w2.Install = install;
        }
        window.Show();
    }
}

class WindowPackageUnityInstallTitle : EditorWindow
{
    private static AddRequest Request;
    public bool Install = true;
    public string packageToImport;
    public int CodePackage = 0;

    void OnGUI()
    {
        GUILayout.BeginVertical("GroupBox");

        if (Install)
        {
            GUILayout.Label("Attention, after installing the SDK, restart Unity so that the changes are detected.", EditorStyles.boldLabel);
            if (GUILayout.Button("Import Unity Package")) DownloadUnity();
        }
        else
        {
            GUILayout.Label("Attention, after Uninstall Unity SDK, restart Unity so that the changes are detected.", EditorStyles.boldLabel);
            if (GUILayout.Button("Disable and Uninstall Unity Package")) RemoveADSUnity();
        }

        GUILayout.Space(20f);
        GUILayout.EndVertical();
    }

    private void DownloadUnity()
    {
        if (CodePackage == 1) Debug.Log("Unity Ads installation started. Please wait");
        if (CodePackage == 2) Debug.Log("Unity In APP installation started. Please wait");

        Request = Client.Add(packageToImport);
        EditorApplication.update += Progress;
    }

    private void Progress()
    {
        if (!Request.IsCompleted) return;

        if (Request.Status == StatusCode.Success)
        {
            Debug.Log("Installed: " + Request.Result.packageId);
            if (CodePackage == 1)
            {
                Debug.LogWarning("<b>UNITY_ADS</b> ADDED TO Scripting Define Symbols in <b>Player Settings</b>");
                AddToPlatform("UNITY_ADS");
            }
            if (CodePackage == 2)
            {
                Debug.LogWarning("<b>UNITY_In_APP</b> ADDED TO Scripting Define Symbols in <b>Player Settings</b>");
                AddToPlatform("UNITY_In_APP");
            }

            Debug.Log("Please restart Unity to apply the changes.");
            EditorUtility.SetDirty(this);
        }
        else if (Request.Status >= StatusCode.Failure)
        {
            Debug.Log(Request.Error.message);
        }

        EditorApplication.update -= Progress;
    }

    private void RemoveADSUnity()
    {
        Debug.Log("Unity Package Uninstallation started. Please wait");
        Client.Remove(packageToImport);

        if (CodePackage == 1) AddToPlatform("UNITY_ADS");
        if (CodePackage == 2) AddToPlatform("UNITY_In_APP");

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    private void AddToPlatform(string directive)
    {
#if UNITY_2023_1_OR_NEWER
        string textToWriteAndroid = PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.Android);
        string textToWriteiOS = PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.iOS);
#else
        string textToWriteAndroid = PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android);
        string textToWriteiOS = PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.iOS);
#endif
        if (!Install)
        {
            if (textToWriteAndroid.Contains(directive)) textToWriteAndroid = textToWriteAndroid.Replace(directive, "");
            if (textToWriteiOS.Contains(directive)) textToWriteiOS = textToWriteiOS.Replace(directive, "");
        }
        else
        {
            if (!textToWriteAndroid.Contains(directive))
                textToWriteAndroid = string.IsNullOrEmpty(textToWriteAndroid) ? directive : textToWriteAndroid + "," + directive;

            if (!textToWriteiOS.Contains(directive))
                textToWriteiOS = string.IsNullOrEmpty(textToWriteiOS) ? directive : textToWriteiOS + "," + directive;
        }

#if UNITY_2023_1_OR_NEWER
        PlayerSettings.SetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.FromBuildTargetGroup(BuildTargetGroup.Android), textToWriteAndroid);
        PlayerSettings.SetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.FromBuildTargetGroup(BuildTargetGroup.iOS), textToWriteiOS);
#else
        PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android, textToWriteAndroid);
        PlayerSettings.SetScriptingDefineSymbolsForGroup(BuildTargetGroup.iOS, textToWriteiOS);
#endif
    }
}

