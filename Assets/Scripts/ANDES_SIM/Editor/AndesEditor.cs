using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Voz de ANDES-BOT: los WAV de Resources/ANDES_Voice se comprimen a Vorbis mono para un APK ligero.</summary>
public class AndesAudioPostprocessor : AssetPostprocessor
{
    void OnPreprocessAudioClip()
    {
        if (!assetPath.Replace('\\', '/').Contains("Resources/ANDES_Voice")) return;
        var ai = (AudioImporter)assetImporter;
        ai.forceToMono = true;
        ai.loadInBackground = false;
        var s = ai.defaultSampleSettings;
        s.loadType = AudioClipLoadType.CompressedInMemory;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.6f;
        s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        ai.defaultSampleSettings = s;
    }
}

/// <summary>
/// Menú ANDES-SIM: construye la escena del Escenario 1, configura Unity 6 para Android (ARM64 + Cardboard XR,
/// orientación horizontal) y compila el .apk instalable.
/// </summary>
public static class AndesEditor
{
    const string ScenePath = "Assets/Scenes/Escenario01_BancoAndino.unity";
    const string OldScenePath = "Assets/Scenes/Escenario01_OficinaPagos.unity";
    const string DataPath = "Assets/ANDES_SIM_Data/Escenario01_BancoAndino.asset";
    const string ApkPath = "Builds/ANDES-SIM_Escenario01_BancoAndino.apk";

    [MenuItem("ANDES-SIM/Todo en uno (Escena + Android + APK)")]
    public static void BatchAll()
    {
        try
        {
            BuildScene();
            ConfigureAndroid();
            BuildApk();
        }
        catch (Exception e)
        {
            Debug.LogError("[ANDES-SIM] Error: " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    public static void SceneAndAndroidOnly()
    {
        BuildScene();
        ConfigureAndroid();
        AssetDatabase.SaveAssets();
        Debug.Log("[ANDES-SIM] Escena y configuración Android listas.");
    }

    // ------------------------------------------------------------------ materiales (incluye los shaders en el build)
    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void CreateMat(string name, params string[] shaderNames)
    {
        string p = "Assets/Resources/ANDES_Mats/" + name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(p) != null) return;
        Shader sh = null;
        foreach (var n in shaderNames) { sh = Shader.Find(n); if (sh != null) break; }
        if (sh == null) { Debug.LogWarning("[ANDES-SIM] Shader no encontrado para " + name); return; }
        AssetDatabase.CreateAsset(new Material(sh), p);
    }

    static void CreateMaterials()
    {
        EnsureFolder("Assets/Resources/ANDES_Mats");
        CreateMat("ANDES_Lit", "Universal Render Pipeline/Lit", "Standard");
        CreateMat("ANDES_Unlit", "Universal Render Pipeline/Unlit", "Unlit/Texture");
        CreateMat("ANDES_Additive", "Legacy Shaders/Particles/Additive", "Mobile/Particles/Additive", "Sprites/Default");
        CreateMat("ANDES_Alpha", "Sprites/Default");
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ nitidez: MSAA 4x y escala 1.0 en todos los URP asset
    static void SharpenURP()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (asset == null) continue;
            var so = new SerializedObject(asset);
            var msaa = so.FindProperty("m_MSAA");
            if (msaa != null) msaa.intValue = 4;
            var rs = so.FindProperty("m_RenderScale");
            if (rs != null) rs.floatValue = 1f;
            var hdr = so.FindProperty("m_SupportsHDR");
            if (hdr != null) hdr.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
        QualitySettings.antiAliasing = 4;
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ 1. escena
    [MenuItem("ANDES-SIM/1. Construir Escenario 1 (reemplaza CubeRoom)")]
    public static void BuildScene()
    {
        CreateMaterials();
        SharpenURP();

        UnityEngine.SceneManagement.Scene scene;
        if (File.Exists(OldScenePath)) scene = EditorSceneManager.OpenScene(OldScenePath, OpenSceneMode.Single);
        else scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // conservar solo el Player con su cámara Cardboard (TrackedPoseDriver ya configurado)
        Camera cam = null;
        foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { if (c.CompareTag("MainCamera")) { cam = c; break; } }
        if (cam == null) cam = UnityEngine.Object.FindFirstObjectByType<Camera>();

        GameObject keepRoot = null;
        if (cam != null) keepRoot = cam.transform.root.gameObject;
        foreach (var root in scene.GetRootGameObjects())
            if (root != keepRoot) UnityEngine.Object.DestroyImmediate(root);

        if (keepRoot == null)
        {
            var p = new GameObject("Player");
            p.transform.position = new Vector3(0f, 1.6f, -5.5f);
            var cg = new GameObject("Main Camera");
            cg.tag = "MainCamera";
            cg.transform.SetParent(p.transform, false);
            cam = cg.AddComponent<Camera>();
            cg.AddComponent<AudioListener>();
            keepRoot = p;
        }
        else
        {
            // limpiar hijos y scripts de ejemplo de la cámara (retícula/objetos del sample)
            for (int i = cam.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(cam.transform.GetChild(i).gameObject);
            foreach (var mb in keepRoot.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                string tn = mb.GetType().Name;
                if (tn.Contains("TrackedPoseDriver") || tn.Contains("UniversalAdditionalCameraData")) continue;
                UnityEngine.Object.DestroyImmediate(mb);
            }
        }
        keepRoot.name = "Player";
        keepRoot.transform.position = new Vector3(0f, 1.6f, -5.5f);
        keepRoot.transform.rotation = Quaternion.identity;
        cam.transform.localPosition = Vector3.zero;
        cam.transform.localRotation = Quaternion.identity;
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(5 / 255f, 12 / 255f, 20 / 255f);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        cam.fieldOfView = 90f;

        // datos del escenario (ScriptableObject)
        EnsureFolder("Assets/ANDES_SIM_Data");
        var data = AssetDatabase.LoadAssetAtPath<ScenarioData>(DataPath);
        if (data == null)
        {
            data = ScenarioData.CreateDefault();
            AssetDatabase.CreateAsset(data, DataPath);
        }
        else
        {
            data.Fill();
            EditorUtility.SetDirty(data);
        }

        var boot = new GameObject("ANDES_Bootstrap").AddComponent<AndesBootstrap>();
        boot.data = data;

        EnsureFolder("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ANDES-SIM] Escena creada: " + ScenePath);
    }

    // ------------------------------------------------------------------ 2. Android + Cardboard
    [MenuItem("ANDES-SIM/2. Configurar Android (ARM64 + Cardboard XR)")]
    public static void ConfigureAndroid()
    {
        PlayerSettings.productName = "ANDES-SIM Escenario 1";
        PlayerSettings.companyName = "ANDES-SIM";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "pe.andessim.escenario01");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.bundleVersionCode = 1;

        // orientación horizontal fija
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.startInFullscreen = true;

        // gráficos: OpenGL ES 3 (compatible con el plugin Cardboard) y sin pantalla de logo si la licencia lo permite
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.SplashScreen.show = false;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        EditorUserBuildSettings.development = false;
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);

        ConfigureXR();
        AssetDatabase.SaveAssets();
        Debug.Log("[ANDES-SIM] Android configurado: ARM64 · IL2CPP · Cardboard XR · horizontal.");
    }

    /// <summary>Activa el plug-in Cardboard XR para Android en XR Plug-in Management (vía reflexión, tolerante a cambios de API).</summary>
    static void ConfigureXR()
    {
        try
        {
            Func<string, Type> T = n => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n, false)).FirstOrDefault(t => t != null);
            var tGS = T("UnityEngine.XR.Management.XRGeneralSettings");
            var tPer = T("UnityEngine.XR.Management.XRGeneralSettingsPerBuildTarget");
            var tMeta = T("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore");
            if (tGS == null || tPer == null || tMeta == null) { Debug.LogWarning("[ANDES-SIM] XR Management no encontrado; actívalo en Project Settings › XR Plug-in Management › Android › Cardboard XR Plugin."); return; }

            var bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
            string key = (string)tGS.GetField("k_SettingsKey", bf).GetValue(null);

            var tryGet = typeof(EditorBuildSettings).GetMethods().First(m => m.Name == "TryGetConfigObject" && m.IsGenericMethodDefinition).MakeGenericMethod(tPer);
            var a = new object[] { key, null };
            tryGet.Invoke(null, a);
            var per = a[1] as UnityEngine.Object;
            if (per == null)
            {
                per = ScriptableObject.CreateInstance(tPer);
                EnsureFolder("Assets/XR");
                AssetDatabase.CreateAsset(per, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(key, per, true);
            }

            object group = BuildTargetGroup.Android;
            Func<string, object[], object> call = (name, args) => tPer.GetMethod(name, bf).Invoke(per, args);

            if (!(bool)call("HasSettingsForBuildTarget", new[] { group })) call("CreateDefaultSettingsForBuildTarget", new[] { group });
            if (!(bool)call("HasManagerSettingsForBuildTarget", new[] { group })) call("CreateDefaultManagerSettingsForBuildTarget", new[] { group });

            var gs = call("SettingsForBuildTarget", new[] { group });
            tGS.GetProperty("InitManagerOnStart", bf).SetValue(gs, true);
            var manager = tGS.GetProperty("Manager", bf).GetValue(gs);

            var assign = tMeta.GetMethod("AssignLoader", bf);
            bool ok = (bool)assign.Invoke(null, new object[] { manager, "Google.XR.Cardboard.XRLoader", group });
            Debug.Log("[ANDES-SIM] Cardboard XR Loader asignado a Android: " + ok);
            EditorUtility.SetDirty(per);
            AssetDatabase.SaveAssets();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[ANDES-SIM] No se pudo configurar XR automáticamente (" + e.Message + "). Actívalo manualmente: Project Settings › XR Plug-in Management › Android › Cardboard XR Plugin.");
        }
    }

    // ------------------------------------------------------------------ 3. APK
    [MenuItem("ANDES-SIM/3. Compilar APK Android")]
    public static void BuildApk()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Android, BuildTarget.Android);

        Directory.CreateDirectory("Builds");
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        var sum = report.summary;
        if (sum.result == BuildResult.Succeeded)
            Debug.Log("[ANDES-SIM] APK listo: " + Path.GetFullPath(ApkPath) + " (" + (sum.totalSize / (1024 * 1024)) + " MB)");
        else
        {
            Debug.LogError("[ANDES-SIM] Falló la compilación del APK: " + sum.result);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
