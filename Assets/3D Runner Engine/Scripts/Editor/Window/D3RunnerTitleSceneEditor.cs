using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class D3RunnerTitleSceneEditor : EditorWindow
{
    private static D3RunnerTitleSceneEditor window;

    private D3TitleScene titleScene;
    private D3RunnerGame gameM;

    private int selectedTab = 0;
    private readonly string[] tabs = { "New Scene", "Shaders" };

    private const string ShadersResourcesFolder = "Assets/3D Runner Engine/Resources/Shaders";
    private static readonly string[] ShaderPackages =
    {
        "Shader Build-In.unitypackage",
       // "Shader HDRP.unitypackage",
        "Shader URP.unitypackage"
    };

    private const string CurvedWorldRelative = "Assets/3D Runner Engine/CurvedWorld/";

    [MenuItem("Denvzla Estudio/3D Infinity Runner Engine/Welcome Window")]
    public static void Init()
    {
        window = GetWindow<D3RunnerTitleSceneEditor>(true, "Welcome To 3D Runner Editor");
        window.Show();
    }

    [MenuItem("Denvzla Estudio/3D Infinity Runner Engine/Online Manual")]
    public static void OpenOnlineManual() =>
        Application.OpenURL("https://denvzla-estudio.gitbook.io/infinite-runner-engine-3d/");

    [MenuItem("Denvzla Estudio/Official Website")]
    public static void OpenOfficialWebsite() =>
        Application.OpenURL("https://denvzlaestudio.com");

    [MenuItem("Denvzla Estudio/Forum Oficial")]
    public static void OpenOfficialForum() =>
        Application.OpenURL("https://denvzlaestudio.proboards.com/");

    private void RefreshReferences()
    {
        titleScene = FindFirstObjectByType<D3TitleScene>();
        gameM = FindFirstObjectByType<D3RunnerGame>();
    }

    private void OnGUI()
    {
        RefreshReferences();

        var styleCenter = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true), GUILayout.Height(150f));
        Texture2D logo = Resources.Load<Texture2D>("Img/D3Icon");
        if (logo) GUILayout.Label(logo, styleCenter, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        GUILayout.EndVertical();


        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        selectedTab = GUILayout.Toolbar(selectedTab, tabs);
        GUILayout.EndVertical();

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));

        switch (selectedTab)
        {
            case 0:
                DrawGameEditorUI(styleCenter);
                GUILayout.Space(10f);
                DrawTitleSceneUI(styleCenter);

                if (!titleScene && !gameM)
                {
                    DrawCreateSceneUI(styleCenter);
                }
                break;

            case 1:
                DrawShadersUI(styleCenter);
                break;
        }

        GUILayout.EndVertical();

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        EditorGUILayout.HelpBox(
           "Remember to keep the Template Updated for better performance.\n" +
           "Your Rating is important. Go to Unity Asset Store and leave your comment.",
           MessageType.Info);
        if (GUILayout.Button("Visit Infinite Runner Engine 3D in Unity Asset Store"))
        {
            Application.OpenURL("https://assetstore.unity.com/packages/templates/systems/infinite-runner-engine-3d-60326");
        }
        GUILayout.EndVertical();
    }

    private void DrawGameEditorUI(GUIStyle styleCenter)
    {
        if (!gameM) return;

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        EditorGUILayout.TextArea("Current Scene: Game Editor", styleCenter);
        GUILayout.EndVertical();

        if (GUILayout.Button("Edit in the Inspector Window"))
        {
            PingAndSelect(gameM.gameObject);
        }
        GUILayout.Space(10f);

        if (GUILayout.Button("Delete and Create a New Scene"))
        {
            DestroyImmediate(gameM.gameObject);
            gameM = null;
        }
    }

    private void DrawTitleSceneUI(GUIStyle styleCenter)
    {
        if (!titleScene) return;

        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        EditorGUILayout.TextArea("Current Scene: Title And Shop Editor", styleCenter);
        GUILayout.EndVertical();

        if (GUILayout.Button("Edit in the Inspector Window"))
        {
            PingAndSelect(titleScene.gameObject);
        }
        GUILayout.Space(10f);
        if (GUILayout.Button("Delete and Create a New Scene"))
        {
            DestroyImmediate(titleScene.gameObject);
            titleScene = null;
        }
    }

    private void DrawCreateSceneUI(GUIStyle styleCenter)
    {
        GUILayout.BeginVertical("GroupBox", GUILayout.ExpandWidth(true));
        EditorGUILayout.TextArea("ATTENTION: No Game Scene Detected", styleCenter);
        GUILayout.EndVertical();

        if (GUILayout.Button("Create New Title And Shop Scene"))
        {
            CreateSceneFromPrefab("Game/3DRunnerTitleScene", "3DRunnerTitleScene");
            Debug.Log("Infinity Runner Title And Shop Scene Prefabs Created!");
        }
        GUILayout.Space(10f);
        if (GUILayout.Button("Create New Infinity Runner Game Scene"))
        {
            CreateSceneFromPrefab("Game/3DRunnerGameScene", "3DRunnerGameScene");
            Debug.Log("Infinity Runner Game Prefabs Created!");
        }
    }

    private void CreateSceneFromPrefab(string resourcePath, string newName)
    {
        GameObject obj = Instantiate(Resources.Load<GameObject>(resourcePath));
        obj.name = newName;
        obj.transform.position = Vector3.zero;
    }

    private static void PingAndSelect(GameObject obj)
    {
        EditorGUIUtility.PingObject(obj);
        Selection.activeGameObject = obj;
        SceneView.lastActiveSceneView?.FrameSelected();
    }

    private Vector2 _shaderScroll;
    private string _statusMsg;

    private enum PipelineSet { None, BuiltIn, URP,/* HDRP */}

    private void DrawShadersUI(GUIStyle styleCenter)
    {
        EditorGUILayout.LabelField("Install Shaders (only 1 active)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "The Shaders packages must be in Assets/3D Runner Engine/Resources/Shaders.\n" +
            "They will be installed in 'Assets/3D Runner Engine/CurvedWorld'.\n" +
            "If you want to change pipelines, clean that folder first to avoid 'unrecognized shader' errors.",
            MessageType.Info);

        bool curvedWorldExists = Directory.Exists(CurvedWorldRelative);
        bool curvedWorldHasFiles = curvedWorldExists && Directory.GetFileSystemEntries(CurvedWorldRelative).Length > 0;

        using (new EditorGUILayout.VerticalScope("box"))
        {
            EditorGUILayout.LabelField("Destination:", CurvedWorldRelative);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = curvedWorldExists;
                if (GUILayout.Button("Open Folder"))
                {
                    EditorUtility.RevealInFinder(CurvedWorldRelative);
                }
                GUI.enabled = true;

                if (GUILayout.Button("Clean Folder (Reset)"))
                {
                    if (EditorUtility.DisplayDialog("Clean CurvedWorld",
                        "This will erase the contents of '" + CurvedWorldRelative + "' and your .goal. Continue?",
                        "Yes, clean", "Cancel"))
                    {
                        SafeDeleteDirectory(CurvedWorldRelative);
                        AssetDatabase.Refresh();
                        _statusMsg = "CurvedWorld folder cleaned.";
                    }
                }
            }
        }

        _shaderScroll = EditorGUILayout.BeginScrollView(_shaderScroll);
        foreach (var pkg in ShaderPackages)
        {
            DrawShaderPackageRow(pkg, curvedWorldHasFiles);
        }
        EditorGUILayout.EndScrollView();

        if (curvedWorldHasFiles)
        {
            EditorGUILayout.LabelField("Update Materials", EditorStyles.boldLabel);

            var activeSet = DetectActivePipelineSet();
            EditorGUILayout.LabelField("Detected:", activeSet.ToString());

            using (new EditorGUILayout.HorizontalScope())
            {
                GUI.enabled = activeSet != PipelineSet.None;
                if (GUILayout.Button("Update Scene Materials"))
                {
                    int changed = UpdateSceneMaterials(activeSet);
                    _statusMsg = $"Scene materials updated: {changed}";
                }
                if (GUILayout.Button("Update All Project Materials"))
                {
                    int changed = UpdateProjectMaterials(activeSet);
                    _statusMsg = $"Project materials updated: {changed}";
                }
                GUI.enabled = true;
            }
            EditorGUILayout.HelpBox(
                "Rules:\n" +
                "- Built-In: CurvedSurface (opaque), CurvedSurfaceAlpha / CurvedSurfaceAdditive (transparent).\n" +
                "- URP: CurvedSurfaceURPCurvedSurface (opaque), CurvedSurfaceURPLitAlpha / CurvedSurfaceURPUnlitAlpha (transparent).\n", /*+
                "- HDRP: CurvedSurfaceHDRP_Opaque (opaque), CurvedSurfaceHDRP_Transparent / CurvedSurfaceHDRP_UnlitAlpha (transparent).",*/
                MessageType.None);

        }

        if (!string.IsNullOrEmpty(_statusMsg))
        {
            EditorGUILayout.HelpBox(_statusMsg, MessageType.None);
        }
    }

    private void DrawShaderPackageRow(string packageFileName, bool curvedWorldHasFiles)
    {
        using (new EditorGUILayout.HorizontalScope("box"))
        {
            GUILayout.Label(Path.GetFileNameWithoutExtension(packageFileName), GUILayout.Width(220));

            string projectRelativePath = Path.Combine(ShadersResourcesFolder, packageFileName).Replace("\\", "/");
            bool exists = File.Exists(projectRelativePath);

            if (!exists)
            {
                EditorGUILayout.HelpBox("Not found:" + projectRelativePath, MessageType.Warning);
                GUI.enabled = false;
                GUILayout.Button("Install");
                GUI.enabled = true;
                return;
            }

            if (curvedWorldHasFiles)
            {
                GUI.enabled = false;
                if (GUILayout.Button("Install")) { }
                GUI.enabled = true;
                GUILayout.Label("Clean the folder before installing another one.");
                return;
            }

            if (GUILayout.Button("Install"))
            {
                InstallShaderPackage(projectRelativePath);
            }
        }
    }

    private static void InstallShaderPackage(string projectRelativePath)
    {
        string absolute = ToAbsoluteProjectPath(projectRelativePath);
        if (!File.Exists(absolute))
        {
            EditorUtility.DisplayDialog("Install Shaders", "The package cannot be found:\n" + absolute, "Ok");
            return;
        }

        if (!Directory.Exists(CurvedWorldRelative))
        {
            Directory.CreateDirectory(CurvedWorldRelative);
            AssetDatabase.Refresh();
        }

        bool interactive = false;
        AssetDatabase.ImportPackage(absolute, interactive);
        EditorUtility.DisplayDialog("Install Shaders", "Installation completed from:\n" + projectRelativePath, "Ok");
    }

    private static void SafeDeleteDirectory(string projectRelativeDir)
    {
        if (Directory.Exists(projectRelativeDir))
        {
            FileUtil.DeleteFileOrDirectory(projectRelativeDir);
            var meta = projectRelativeDir.TrimEnd('/') + ".meta";
            if (File.Exists(meta)) FileUtil.DeleteFileOrDirectory(meta);
        }
    }

    private static string ToAbsoluteProjectPath(string projectRelativePath)
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName.Replace("\\", "/");
        return Path.GetFullPath(Path.Combine(projectRoot, projectRelativePath)).Replace("\\", "/");
    }

    private static Shader FindShaderSmart(string desiredName)
    {
        var s = Shader.Find(desiredName);
        if (s) return s;

#if UNITY_EDITOR
        var shaderGuids = AssetDatabase.FindAssets("t:Shader");
        foreach (var guid in shaderGuids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var sh = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (!sh) continue;

            var n = sh.name; 
            if (n.Equals(desiredName)
                || n.EndsWith("/" + desiredName)
                || n.EndsWith(" " + desiredName)  
                || n.EndsWith(desiredName))
            {
                return sh;
            }
        }
#endif
        return null;
    }
    private PipelineSet DetectActivePipelineSet()
    {
        string bi = Path.Combine(CurvedWorldRelative, "Shaders Build-In/Curved").Replace("\\", "/");
        string urp = Path.Combine(CurvedWorldRelative, "Shaders Universal RP").Replace("\\", "/");
        //string hdrp = Path.Combine(CurvedWorldRelative, "Shaders HDRP").Replace("\\", "/");

        bool hasBI = Directory.Exists(bi);
        bool hasURP = Directory.Exists(urp);
      //  bool hasHDRP = Directory.Exists(hdrp);

        if (hasBI && !hasURP /*&& !hasHDRP*/) return PipelineSet.BuiltIn;
        if (!hasBI && hasURP /*&& !hasHDRP*/) return PipelineSet.URP;
        /*if (!hasBI && !hasURP && hasHDRP) return PipelineSet.HDRP;*/

        if (hasBI) return PipelineSet.BuiltIn;
        if (hasURP) return PipelineSet.URP;
        //if (hasHDRP) return PipelineSet.HDRP;
        return PipelineSet.None;
    }

    private struct TargetShaders
    {
        public string Opaque;
        public string TransparentLit;
        public string TransparentUnlitOrAdd;
    }

    private TargetShaders GetTargets(PipelineSet set)
    {
        switch (set)
        {
            case PipelineSet.BuiltIn:
                return new TargetShaders
                {
                    Opaque = "CurvedSurface",
                    TransparentLit = "CurvedSurfaceAlpha",
                    TransparentUnlitOrAdd = "CurvedSurfaceAdditive"
                };
            case PipelineSet.URP:
                return new TargetShaders
                {
                    Opaque = "CurvedSurface Lit",
                    TransparentLit = "CurvedSurface Lit Alpha",
                    TransparentUnlitOrAdd = "CurvedSurface Unlit Alpha"
                };
           /* case PipelineSet.HDRP:
                return new TargetShaders
                {
                    Opaque = "CurvedSurfaceHDRP_Opaque",
                    TransparentLit = "CurvedSurfaceHDRP_Transparent",
                    TransparentUnlitOrAdd = "CurvedSurfaceHDRP_UnlitAlpha"
                };*/
            default:
                return default;
        }
    }

    private int UpdateSceneMaterials(PipelineSet set)
    {
        var mats = new HashSet<Material>();
        foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
        {
            if (r == null) continue;
            if (ShouldSkipRenderer(r)) continue;
            var shared = r.sharedMaterials;
            if (shared == null) continue;
            foreach (var m in shared)
                if (m && !ShouldSkipMaterial(m)) 
                    mats.Add(m);
        }
        Debug.Log($"[D3] Unique materials on the scene: {mats.Count}");
        return UpdateMaterialsCore(mats, set);
    }

    private int UpdateProjectMaterials(PipelineSet set)
    {
        var ids = AssetDatabase.FindAssets("t:Material");
        var mats = new HashSet<Material>();
        foreach (var id in ids)
        {
            var path = AssetDatabase.GUIDToAssetPath(id);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat && !ShouldSkipMaterial(mat)) 
                mats.Add(mat);
        }
        Debug.Log($"[D3] Unique materials in the project (leaked): {mats.Count}");
        return UpdateMaterialsCore(mats, set);
    }
    
    
    private static readonly string[] ShaderPrefixesToSkip =
    {
    "textmeshpro/", "tmpro/", "ui/", "ui/unlit/", "textmeshpro/sprite",
    "particles/", "legacy shaders/particles", "fx/", "vfx/", "mobile/particles",
    "sprites/", "skybox/","legacy shaders/sprites", "universal render pipeline/particles"
    };

    private static readonly string[] ShaderContainsToSkip =
    {
    "text", "font", "tmpro", "sprite", "particle", "particles",
    "trail", "line", "fx", "vfx", "effect", "ui","skybox"
    };
    private static bool ShouldSkipShaderName(string shaderName)
    {
        if (string.IsNullOrEmpty(shaderName)) return false;
        shaderName = shaderName.ToLowerInvariant();

        foreach (var p in ShaderPrefixesToSkip)
            if (shaderName.StartsWith(p)) return true;

        foreach (var c in ShaderContainsToSkip)
            if (shaderName.Contains(c)) return true;

        return false;
    }

    private static bool ShouldSkipMaterial(Material m)
    {
        if (m == null) return true;

        if (m.shader != null && ShouldSkipShaderName(m.shader.name)) return true;

        var mn = m.name?.ToLowerInvariant() ?? "";
        foreach (var c in ShaderContainsToSkip)
            if (mn.Contains(c)) return true;

#if UNITY_EDITOR
        var path = AssetDatabase.GetAssetPath(m);
        if (!string.IsNullOrEmpty(path))
        {
            var lp = path.ToLowerInvariant();
            if (lp.Contains("/textmesh pro/") || lp.Contains("/tmpro/") ||
                lp.Contains("/fonts/") || lp.Contains("/ui/") ||
                lp.Contains("/particles/") || lp.Contains("/vfx/") ||
                lp.Contains("/effects/") || lp.Contains("/sprites/"))
            {
                return true;
            }
        }
#endif
        return false;
    }

    private static bool ShouldSkipRenderer(Renderer r)
    {
        if (r == null) return true;

        if (r is ParticleSystemRenderer) return true;
        if (r is TrailRenderer) return true;
        if (r is LineRenderer) return true;
#if UNITY_2D_COMMON 
    if (r is SpriteRenderer) return true;
#endif

        var go = r.gameObject;
        var tmpType = System.Type.GetType("TMPro.TextMeshPro, Unity.TextMeshPro");
        if (tmpType != null && go.GetComponent(tmpType) != null) return true;
        if (go.GetComponentInParent<Canvas>() != null) return true;

        return false;
    }


    private int UpdateMaterialsCore(IEnumerable<Material> materials, PipelineSet set)
    {
        var map = GetTargets(set);
        int changed = 0;

        foreach (var mat in materials)
        {
            if (mat == null) continue;
            if (ShouldSkipMaterial(mat)) continue;
            bool isTransparent = IsTransparent(mat);
            bool isAdditive = IsAdditive(mat);
            bool isUnlit = IsUnlit(mat);

            string targetName;
            if (!isTransparent)
            {
                targetName = map.Opaque;
            }
            else
            {
                if (set == PipelineSet.BuiltIn)
                {
                    targetName = isAdditive ? map.TransparentUnlitOrAdd : map.TransparentLit;
                }
                else
                {
                    targetName = isUnlit ? map.TransparentUnlitOrAdd : map.TransparentLit;
                }
            }

            var targetShader = FindShaderSmart(targetName);
            if (targetShader == null)
            {
                Debug.LogWarning($"[D3] Shader '{targetName}' was not found. Check its name in your project (Shader name: …).");
                continue;
            }

            if (mat.shader == targetShader) continue;

            CopyCommonPropsAndSwap(mat, targetShader);
            EditorUtility.SetDirty(mat);
            changed++;
        }

        if (changed > 0)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.MarkAllScenesDirty();
        }

        return changed;
    }

 
    private static bool IsTransparent(Material m)
    {
        if (m == null) return false;

        if (m.renderQueue >= 2500) return true;

        if (m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")) return true;
        if (m.IsKeywordEnabled("_ALPHATEST_ON")) return true;
        if (m.IsKeywordEnabled("_ALPHABLEND_ON")) return true;

        var sn = m.shader ? m.shader.name.ToLowerInvariant() : "";
        if (sn.Contains("transparent") || sn.Contains("alpha") || sn.Contains("fade")) return true;

        string rqTag = m.GetTag("RenderType", false, "");
        if (rqTag.Contains("Transparent")) return true;

        return false;
    }

    private static bool IsAdditive(Material m)
    {
        if (m == null) return false;
        var sn = m.shader ? m.shader.name.ToLowerInvariant() : "";
        if (sn.Contains("add") || sn.Contains("additive")) return true;
        string bt = m.GetTag("BlendOp", false, "").ToLowerInvariant();
        if (bt.Contains("add")) return true;
        return false;
    }

    private static bool IsUnlit(Material m)
    {
        if (m == null) return false;
        var sn = m.shader ? m.shader.name.ToLowerInvariant() : "";
        if (sn.Contains("unlit")) return true;
        if (m.IsKeywordEnabled("_UNLIT")) return true;
        return false;
    }

    private static void CopyCommonPropsAndSwap(Material m, Shader target)
    {
        Texture mainTex = null;
        Color color = Color.white;

        if (m.HasProperty("_MainTex")) mainTex = m.GetTexture("_MainTex");
        if (m.HasProperty("_BaseMap") && mainTex == null) mainTex = m.GetTexture("_BaseMap");

        if (m.HasProperty("_Color")) color = m.GetColor("_Color");
        else if (m.HasProperty("_BaseColor")) color = m.GetColor("_BaseColor");

        m.shader = target;

        if (mainTex && m.HasProperty("_MainTex")) m.SetTexture("_MainTex", mainTex);
        if (mainTex && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", mainTex);

        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
    }
}
