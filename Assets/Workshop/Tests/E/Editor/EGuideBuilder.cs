using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace WorkshopVR.EditorTools
{
    /// <summary>
    /// E 阶段资源生成器（仅编辑器工具）：
    ///   1. 用 Guide/Fonts 下的 Noto Sans CJK SC 与 GuideCharacters.txt 生成静态 TMP SDF 字库；
    ///   2. 用 Unity API 生成 PF_Guide.prefab（不手写 YAML）；
    ///   3. 生成 E_Guide.unity 静态预览测试场景。
    /// 命令行：
    ///   Unity.exe -batchmode -quit -projectPath &lt;项目&gt; -executeMethod WorkshopVR.EditorTools.EGuideBuilder.BuildAll -logFile &lt;log&gt;
    /// 或在 Unity 菜单 Tools/E Guide/Rebuild All Assets 执行。
    /// </summary>
    public static class EGuideBuilder
    {
        private const string GuideDir = "Assets/Workshop/Guide";
        private const string ETestDir = "Assets/Workshop/Tests/E";
        private const string FontDir = GuideDir + "/Fonts";
        private const string FontAssetPath = FontDir + "/WorkshopCN SDF.asset";
        private const string PrefabPath = GuideDir + "/PF_Guide.prefab";
        private const string ScenePath = ETestDir + "/E_Guide.unity";

        private static readonly Color MarkerColor = new Color(1f, 0.55f, 0.08f, 1f);
        private static readonly Color ResetSignColor = new Color(0.10f, 0.32f, 0.85f, 1f);

        [MenuItem("Tools/E Guide/Rebuild All Assets")]
        public static void BuildMenu()
        {
            BuildAll();
        }

        public static void BuildAll()
        {
            try
            {
                AssetDatabase.Refresh();
                TMP_FontAsset fontAsset = EnsureFontAsset();
                GameObject prefab = BuildPrefab(fontAsset);
                BuildScene(prefab);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Validate();
                Debug.Log("[EGuideBuilder] BUILD_COMPLETE");
            }
            catch (Exception e)
            {
                Debug.LogError("[EGuideBuilder] BUILD_FAILED: " + e);
                throw;
            }
        }

        // ───────────────────────── 字体 ─────────────────────────

        private static TMP_FontAsset EnsureFontAsset()
        {
            string fontPath = FontDir + "/NotoSansCJKsc-Regular.otf";
            AssetDatabase.ImportAsset(fontPath, ImportAssetOptions.ForceUpdate);
            Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null)
                throw new Exception("源字体未导入：" + fontPath);

            string charsFile = FontDir + "/GuideCharacters.txt";
            string required = CollectRequiredCharacters(File.ReadAllText(charsFile, Encoding.UTF8));
            Debug.Log("[EGuideBuilder] 所需字符数=" + required.Length);

            if (File.Exists(FontAssetPath) || File.Exists(FontAssetPath + ".meta"))
                AssetDatabase.DeleteAsset(FontAssetPath);

            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(
                font, 48, 5, GlyphRenderMode.SDFAA, 2048, 2048,
                AtlasPopulationMode.Dynamic, true);
            if (fa == null)
                throw new Exception("TMP_FontAsset.CreateFontAsset 返回 null，字体可能无法加载。");

            fa.name = "WorkshopCN SDF";
            bool added = fa.TryAddCharacters(required, out string missing);
            int missingCount = string.IsNullOrEmpty(missing) ? 0 : missing.Length;
            Debug.Log($"[EGuideBuilder] TryAddCharacters={added} missing={missingCount} missingChars=[{missing}]");
            if (missingCount > 0)
                throw new Exception("字图生成缺字：" + missing);

            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(fa, FontAssetPath);

            Texture2D tex = fa.atlasTexture;
            if (tex != null)
            {
                tex.name = "WorkshopCN SDF Atlas";
                AssetDatabase.AddObjectToAsset(tex, fa);
            }

            Material mat = fa.material;
            if (mat != null)
            {
                mat.name = "WorkshopCN SDF Material";
                AssetDatabase.AddObjectToAsset(mat, fa);
            }

            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(FontAssetPath, ImportAssetOptions.ForceUpdate);

            TMP_FontAsset loaded = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (loaded == null)
                throw new Exception("字库资产保存后无法加载：" + FontAssetPath);

            Debug.Log($"[EGuideBuilder] 字库已保存：{FontAssetPath}；glyph={loaded.characterTable.Count}；atlas={(loaded.atlasTexture != null ? loaded.atlasTexture.width + "x" + loaded.atlasTexture.height : "null")}");
            return loaded;
        }

        /// <summary>字符文件 + 运行时所有文案 + 诊断名称，去重去控制符。</summary>
        private static string CollectRequiredCharacters(string fromFile)
        {
            var sb = new StringBuilder(fromFile);
            foreach (TargetId id in Enum.GetValues(typeof(TargetId)))
            {
                sb.Append(GuideView.TitleFor(id));
                sb.Append(GuideView.BusyTitleFor(id));
                sb.Append(GuideView.ActionFor(id));
                sb.Append(GuideView.DoneFeedbackFor(id));
                sb.Append(id.ToString());
            }
            sb.Append("正在准备请等待流程就绪本轮拆卸完成请等待零件放稳定位标记缺失（），请检查场景配置");
            sb.Append("0123456789/ ");
            var seen = new HashSet<char>();
            var sb2 = new StringBuilder();
            foreach (char c in sb.ToString())
            {
                if (char.IsControl(c)) continue;
                if (seen.Add(c)) sb2.Append(c);
            }
            return sb2.ToString();
        }

        // ───────────────────────── 材质 ─────────────────────────

        private static Material GetOrCreateMaterial(string path, string shaderName, Color color)
        {
            string dir = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Path.GetDirectoryName(dir).Replace('\\', '/'), Path.GetFileName(dir));
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader sh = Shader.Find(shaderName);
                if (sh == null) throw new Exception("找不到 Shader：" + shaderName);
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_Color", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ───────────────────────── Prefab ─────────────────────────

        private static GameObject BuildPrefab(TMP_FontAsset fontAsset)
        {
            Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 新建场景会卸载未使用的资产，这里从磁盘重新取字库，避免拿到已失效的引用。
            fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (fontAsset == null) throw new Exception("字库资产无法加载：" + FontAssetPath);

            GameObject root = new GameObject("PF_Guide");
            GuideView guide = root.AddComponent<GuideView>();

            Material markerMat = GetOrCreateMaterial(GuideDir + "/Materials/M_Marker.mat", "Unlit/Color", MarkerColor);
            Material resetMat = GetOrCreateMaterial(GuideDir + "/Materials/M_ResetSign.mat", "Unlit/Color", ResetSignColor);

            // ── InfoCanvas ──
            GameObject canvasGo = new GameObject("InfoCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(root.transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(900f, 270f);
            canvasRt.localScale = Vector3.one * 0.0008f;
            canvasRt.localPosition = new Vector3(0f, 1.55f, 1.4f);
            canvasRt.localRotation = Quaternion.identity;

            GameObject panelGo = new GameObject("Panel", typeof(RectTransform));
            panelGo.transform.SetParent(canvasGo.transform, false);
            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
            Image panelImage = panelGo.AddComponent<Image>();
            panelImage.color = new Color(0.04f, 0.06f, 0.10f, 0.82f);
            panelImage.raycastTarget = false;

            TextMeshProUGUI stepText = CreateUiText(canvasGo.transform, "StepText", fontAsset, "1/6",
                48f, new Color(1f, 0.86f, 0.35f, 1f), FontStyles.Bold, new Vector2(20f, -12f), new Vector2(160f, 60f));
            TextMeshProUGUI titleText = CreateUiText(canvasGo.transform, "TitleText", fontAsset, "打开引擎盖",
                56f, Color.white, FontStyles.Bold, new Vector2(20f, -74f), new Vector2(860f, 64f));
            TextMeshProUGUI hintText = CreateUiText(canvasGo.transform, "HintText", fontAsset, "瞄准前沿箭头，按右手侧握键",
                36f, new Color(0.86f, 0.89f, 0.93f, 1f), FontStyles.Normal, new Vector2(20f, -150f), new Vector2(860f, 100f));

            // ── Marker（三维向下箭头，无碰撞体）──
            GameObject markerGo = new GameObject("Marker");
            markerGo.transform.SetParent(root.transform, false);
            markerGo.transform.localPosition = new Vector3(0f, 1.6f, 1.4f);

            AddArrowPrimitive(markerGo.transform, PrimitiveType.Cylinder, "Pole", markerMat,
                new Vector3(0f, 0.22f, 0f), new Vector3(0.012f, 0.14f, 0.012f), Quaternion.identity);
            AddArrowPrimitive(markerGo.transform, PrimitiveType.Cube, "WingL", markerMat,
                new Vector3(-0.025f, 0.05f, 0f), new Vector3(0.012f, 0.11f, 0.012f), Quaternion.Euler(0f, 0f, 30f));
            AddArrowPrimitive(markerGo.transform, PrimitiveType.Cube, "WingR", markerMat,
                new Vector3(0.025f, 0.05f, 0f), new Vector3(0.012f, 0.11f, 0.012f), Quaternion.Euler(0f, 0f, -30f));

            // ── 预览虚拟锚点（仅 flow 为空时使用）──
            GameObject previewCue = new GameObject("PreviewCue");
            previewCue.transform.SetParent(root.transform, false);
            previewCue.transform.localPosition = new Vector3(0f, 1.20f, 1.4f);
            previewCue.layer = 2;

            // ── ResetSign（蓝牌，保留碰撞体给 C 命中，不加点击脚本）──
            GameObject resetGo = new GameObject("ResetSign");
            resetGo.transform.SetParent(root.transform, false);
            resetGo.transform.localPosition = new Vector3(0.95f, 0.95f, 1.45f);
            resetGo.transform.localRotation = Quaternion.identity;
            resetGo.transform.localScale = Vector3.one;

            GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Plate";
            plate.transform.SetParent(resetGo.transform, false);
            plate.transform.localPosition = Vector3.zero;
            plate.transform.localRotation = Quaternion.identity;
            plate.transform.localScale = new Vector3(0.24f, 0.12f, 0.016f);
            MeshRenderer plateRenderer = plate.GetComponent<MeshRenderer>();
            plateRenderer.sharedMaterial = resetMat;
            plateRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            plateRenderer.receiveShadows = false;

            GameObject resetTextGo = new GameObject("ResetText", typeof(RectTransform));
            resetTextGo.transform.SetParent(resetGo.transform, false);
            RectTransform rt = resetTextGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(200f, 80f);
            rt.localScale = Vector3.one * 0.001f;
            rt.localPosition = new Vector3(0f, 0f, -0.012f);
            rt.localRotation = Quaternion.identity;
            TextMeshPro resetTmp = resetTextGo.AddComponent<TextMeshPro>();
            resetTmp.font = fontAsset;
            resetTmp.fontSharedMaterial = fontAsset.material;
            resetTmp.fontSize = 72f;
            resetTmp.fontStyle = FontStyles.Bold;
            resetTmp.alignment = TextAlignmentOptions.Center;
            resetTmp.color = Color.white;
            resetTmp.text = "重置";
            resetTmp.raycastTarget = false;
            resetTmp.enableWordWrapping = false;
            resetTmp.overflowMode = TextOverflowModes.Overflow;

            // ── 绑定 GuideView ──
            guide.flow = null;
            guide.stepText = stepText;
            guide.titleText = titleText;
            guide.hintText = hintText;
            guide.marker = markerGo.transform;
            guide.resetSign = resetGo;
            guide.previewCue = previewCue.transform;
            guide.markerFacePlayer = true;
            guide.feedbackDuration = 2.5f;
            guide.emphasisProperty = "_Emphasis";
            guide.emphasisValue = 0.65f;
            guide.previewStateIndex = 0;
            guide.previewAutoPlay = false;
            guide.previewInterval = 2.5f;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null)
                throw new Exception("保存 Prefab 失败：" + PrefabPath);

            Debug.Log("[EGuideBuilder] Prefab 已保存：" + PrefabPath);
            return prefab;
        }

        private static TextMeshProUGUI CreateUiText(Transform parent, string name, TMP_FontAsset font, string text,
            float fontSize, Color color, FontStyles style, Vector2 anchoredTopLeft, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredTopLeft;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = font.material;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.text = text;
            tmp.raycastTarget = false;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        private static void AddArrowPrimitive(Transform parent, PrimitiveType type, string name, Material material,
            Vector3 localPos, Vector3 localScale, Quaternion localRot)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            go.layer = 2; // Ignore Raycast

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // ───────────────────────── 测试场景 ─────────────────────────

        private static void BuildScene(GameObject prefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new Exception("Prefab 资产无法加载：" + PrefabPath);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 1.6f, 0f);
            camGo.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.12f, 0.16f, 1f);
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;

            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            Material groundMat = GetOrCreateMaterial(ETestDir + "/Materials/M_Ground.mat", "Standard",
                new Color(0.5f, 0.5f, 0.5f, 1f));
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(3f, 1f, 3f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = "PF_Guide";
            inst.transform.position = Vector3.zero;
            GuideView gv = inst.GetComponent<GuideView>();
            gv.flow = null;
            gv.previewAutoPlay = true;
            gv.previewInterval = 2.5f;
            gv.previewStateIndex = 0;

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
                throw new Exception("保存场景失败：" + ScenePath);

            Debug.Log("[EGuideBuilder] 测试场景已保存：" + ScenePath);
        }

        // ───────────────────────── 校验 ─────────────────────────

        public static void Validate()
        {
            Validate(null);
        }

        private static void Validate(TMP_FontAsset font)
        {
            if (font == null || !font)
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (font == null) throw new Exception("缺字库资产：" + FontAssetPath);

            string charsFile = File.ReadAllText(FontDir + "/GuideCharacters.txt", Encoding.UTF8);
            string required = CollectRequiredCharacters(charsFile);
            var missing = new List<char>();
            foreach (char c in required)
                if (!font.HasCharacter(c, false, false)) missing.Add(c);
            if (missing.Count > 0)
                throw new Exception("静态字库缺字：" + new string(missing.ToArray()));
            Debug.Log($"[EGuideBuilder] 字库覆盖校验通过：{required.Length}/{required.Length}；atlasPopulationMode={font.atlasPopulationMode}；atlas={(font.atlasTexture != null ? font.atlasTexture.width + "x" + font.atlasTexture.height : "null")}");

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new Exception("缺 PF_Guide.prefab");
            GuideView guide = prefab.GetComponent<GuideView>();
            if (guide == null) throw new Exception("PF_Guide 根缺 GuideView");
            if (guide.stepText == null || guide.titleText == null || guide.hintText == null ||
                guide.marker == null || guide.resetSign == null || guide.previewCue == null)
                throw new Exception("GuideView 绑定不完整");
            if (guide.stepText.font != font || guide.titleText.font != font || guide.hintText.font != font)
                throw new Exception("文本未使用 WorkshopCN SDF");

            Canvas canvas = prefab.GetComponentInChildren<Canvas>(true);
            if (canvas == null || canvas.renderMode != RenderMode.WorldSpace) throw new Exception("InfoCanvas 不是 World Space");
            if (canvas.GetComponent<GraphicRaycaster>() != null) throw new Exception("InfoCanvas 不应带 GraphicRaycaster");
            RectTransform crt = canvas.GetComponent<RectTransform>();
            if (crt == null || crt.sizeDelta != new Vector2(900f, 270f)) throw new Exception("画布尺寸不是 900x270");
            if (Mathf.Abs(crt.localScale.x - 0.0008f) > 1e-5f) throw new Exception("画布缩放不是 0.0008");

            TMP_Text[] texts = canvas.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length < 3) throw new Exception("InfoCanvas 缺文本");
            foreach (TMP_Text t in texts)
            {
                if (t.raycastTarget) throw new Exception("文本 Raycast Target 未关闭：" + t.name);
                if (t.font != font) throw new Exception("文本未用中文字库：" + t.name);
            }

            Transform marker = guide.marker;
            if (marker.GetComponentsInChildren<Collider>(true).Length > 0)
                throw new Exception("Marker 子物体存在碰撞体");
            foreach (MeshRenderer mr in marker.GetComponentsInChildren<MeshRenderer>(true))
                if (mr.gameObject.layer != 2) throw new Exception("Marker 子物体不在 Ignore Raycast 层：" + mr.name);

            GameObject reset = guide.resetSign;
            if (reset.GetComponentInChildren<Collider>(true) == null) throw new Exception("ResetSign 缺 Plate 碰撞体（给 C 命中）");
            foreach (MonoBehaviour mb in reset.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb is TMP_Text) continue; // ResetText 的 TMP 文字组件允许
                throw new Exception("ResetSign 不应挂点击/流程脚本：" + mb.GetType().FullName);
            }

            TextMeshPro resetTmp = reset.GetComponentInChildren<TextMeshPro>(true);
            if (resetTmp == null || resetTmp.font != font) throw new Exception("ResetText 未使用中文字库");
            if (resetTmp.text != "重置") throw new Exception("ResetText 不是 重置");

            Debug.Log("[EGuideBuilder] Prefab 结构校验通过：Canvas 900x270（scale 0.0008）、三文本无 Raycast、Marker 无碰撞体、ResetSign 保留 Plate 碰撞体且无脚本。");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject inst = GameObject.Find("PF_Guide");
            if (inst == null) throw new Exception("E_Guide 场景找不到 PF_Guide 实例");
            GuideView ig = inst.GetComponent<GuideView>();
            if (ig == null || ig.previewCue == null) throw new Exception("E_Guide 实例绑定不完整");
            if (!ig.previewAutoPlay) throw new Exception("E_Guide 实例未开启 Preview Auto Play");
            Debug.Log("[EGuideBuilder] 场景校验通过：" + ScenePath);
        }
    }
}
