using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Gera o prefab "UrsoPolar" a partir do prefab interativo do template (Cube.prefab),
/// que já tem XR Grab Interactable + AR Transformer: arrastar move, dois dedos giram
/// e pinça escala. Dentro dele coloca os modelos 3D baixados (urso animado + garrafa
/// de Coca-Cola presa na pata da frente) e põe o urso como único objeto do ObjectSpawner.
///
/// Os modelos .glb/.gltf são importados pelo pacote glTFast (com.unity.cloud.gltfast).
/// Roda sozinho quando os modelos terminam de importar e pode ser refeito pelo menu:
/// Urso Polar > Gerar Urso e Configurar Cena.
/// </summary>
[InitializeOnLoad]
public static class UrsoPolarGerador
{
    const string Pasta = "Assets/UrsoPolar";
    const string CaminhoPrefab = Pasta + "/UrsoPolar.prefab";
    const string CaminhoAnimacao = Pasta + "/UrsoPolar_Animacao.anim";
    const string ModeloUrso = Pasta + "/Modelos/UrsoPolar/PolarBear.glb";
    const string ModeloCoca = Pasta + "/Modelos/CocaCola/scene.gltf";
    const string CaminhoBase = "Assets/Samples/XR Interaction Toolkit/3.5.1/AR Starter Assets/DemoAssets/Prefabs/Cube.prefab";
    const string CaminhoCena = "Assets/Scenes/SampleScene.unity";

    // Tamanhos finais no mundo (metros), na escala 1 do objeto
    const float ComprimentoUrso = 0.40f;
    const float AlturaGarrafa = 0.09f;

    const string NomeModeloUrso = "ModeloUrso";

    static UrsoPolarGerador()
    {
        EditorApplication.delayCall += TentarGerarAutomatico;
        // Se os modelos importaram durante o Play, gera ao voltar pro modo de edição
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += TentarGerarAutomatico;
        };
    }

    /// <summary>Quando os modelos são (re)importados, tenta gerar de novo.</summary>
    class Observador : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] importados, string[] apagados, string[] movidos, string[] origens)
        {
            if (importados.Any(p => p == ModeloUrso || p == ModeloCoca))
                EditorApplication.delayCall += TentarGerarAutomatico;
        }
    }

    static void TentarGerarAutomatico()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (PrefabEstaAtualizado()) return;
        if (!ModelosImportados()) return; // glTFast ainda não importou; o Observador chama de novo depois
        GerarTudo();
    }

    static bool ModelosImportados() =>
        AssetDatabase.LoadAssetAtPath<GameObject>(ModeloUrso) != null &&
        AssetDatabase.LoadAssetAtPath<GameObject>(ModeloCoca) != null;

    static bool PrefabEstaAtualizado()
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(CaminhoPrefab);
        return p != null && p.transform.Find("Urso/" + NomeModeloUrso) != null;
    }

    [MenuItem("Urso Polar/Gerar Urso e Configurar Cena")]
    public static void GerarTudo()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Urso Polar",
                "O Unity está em modo Play.\n\nClique no botão ▶ (Play) lá em cima para PARAR e depois use de novo " +
                "o menu Urso Polar > Gerar Urso e Configurar Cena.", "OK");
            return;
        }

        if (!ModelosImportados())
        {
            EditorUtility.DisplayDialog("Urso Polar",
                "Os modelos 3D ainda não foram importados.\n\nEspere a barra de progresso do Unity terminar e tente de novo.", "OK");
            return;
        }

        var prefab = GerarPrefab();
        if (prefab != null)
        {
            ConfigurarCena(prefab);
            EditorUtility.DisplayDialog("Urso Polar",
                "Pronto! O urso polar com a Coca-Cola foi criado.\n\nAperte ▶ (Play) e clique no chão para colocar o urso.", "Oba!");
        }
    }

    // ---------------------------------------------------------------- Prefab

    static GameObject GerarPrefab()
    {
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CaminhoBase);
        if (basePrefab == null)
        {
            Debug.LogError("[Urso Polar] Não achei o prefab base em " + CaminhoBase);
            return null;
        }

        var raiz = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        raiz.name = "UrsoPolar";
        raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        raiz.transform.localScale = Vector3.one;

        // Remove o visual / colisor do cubo e o highlight de cor (que apontava pro renderer do cubo)
        foreach (var nome in new[] { "Visuals", "Cube_COL", "Interaction Affordance" })
        {
            var filho = raiz.transform.Find(nome);
            if (filho) Object.DestroyImmediate(filho.gameObject);
        }

        // Mesma escala mínima do template
        var transformer = raiz.GetComponents<MonoBehaviour>().FirstOrDefault(c => c && c.GetType().Name == "ARTransformer");
        if (transformer)
        {
            var so = new SerializedObject(transformer);
            var min = so.FindProperty("m_MinScale");
            var max = so.FindProperty("m_MaxScale");
            if (min != null) min.floatValue = 0.3f;
            if (max != null) max.floatValue = 3f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var limitesUrso = MontarUrso(raiz.transform, out var modelo);
        MontarGarrafa(modelo, limitesUrso);

        // Colisor que cobre o urso inteiro (usado pra tocar/arrastar)
        var col = new GameObject("Urso_COL");
        col.transform.SetParent(raiz.transform, false);
        var box = col.AddComponent<BoxCollider>();
        box.center = limitesUrso.center;
        box.size = limitesUrso.size * 1.05f;

        var prefab = PrefabUtility.SaveAsPrefabAsset(raiz, CaminhoPrefab);
        Object.DestroyImmediate(raiz);
        AssetDatabase.SaveAssets();
        Debug.Log("[Urso Polar] Prefab criado em " + CaminhoPrefab);
        return prefab;
    }

    /// <summary>Coloca o urso centralizado, com os pés no chão e a cabeça virada pra câmera (+Z).</summary>
    static Bounds MontarUrso(Transform raiz, out Transform modelo)
    {
        var urso = new GameObject("Urso").transform;
        urso.SetParent(raiz, false);

        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModeloUrso);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = NomeModeloUrso;
        modelo = go.transform;
        modelo.SetParent(urso, false);

        // Escala: comprimento horizontal maior = ComprimentoUrso
        var b = Limites(modelo.gameObject);
        float maior = Mathf.Max(b.size.x, b.size.z);
        if (maior > 0f) modelo.localScale *= ComprimentoUrso / maior;

        // Vira pra que a cabeça aponte para +Z (o spawner vira o +Z do objeto para a câmera)
        var cabeca = AcharCabeca(modelo);
        if (cabeca != null)
        {
            var centro = Limites(modelo.gameObject).center;
            var dir = cabeca.position - centro;
            dir.y = 0f;
            if (dir.sqrMagnitude > 1e-6f)
                modelo.rotation = Quaternion.FromToRotation(dir.normalized, Vector3.forward) * modelo.rotation;
        }

        // Centraliza em X/Z e apoia no chão (y = 0)
        b = Limites(modelo.gameObject);
        modelo.position -= new Vector3(b.center.x, b.min.y, b.center.z);

        ConfigurarAnimacao(go);
        return Limites(modelo.gameObject);
    }

    /// <summary>Usa a animação que veio no .glb em loop (componente Animation legado, simples e leve).</summary>
    static void ConfigurarAnimacao(GameObject modelo)
    {
        var clipOriginal = AssetDatabase.LoadAllAssetsAtPath(ModeloUrso).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));

        // Os caminhos das curvas são relativos ao objeto onde o glTFast pôs a animação
        Component original = modelo.GetComponentInChildren<Animation>(true);
        if (original == null) original = modelo.GetComponentInChildren<Animator>(true);
        var dono = original != null ? original.gameObject : modelo;

        foreach (var a in modelo.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
        foreach (var a in modelo.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);

        if (clipOriginal == null)
        {
            Debug.LogWarning("[Urso Polar] O modelo do urso não trouxe animação.");
            return;
        }

        // Cópia editável do clipe, marcada como legado e em loop
        var clip = Object.Instantiate(clipOriginal);
        clip.name = "UrsoPolar_Animacao";
        clip.legacy = true;
        clip.wrapMode = WrapMode.Loop;
        AssetDatabase.DeleteAsset(CaminhoAnimacao);
        AssetDatabase.CreateAsset(clip, CaminhoAnimacao);

        var anim = dono.AddComponent<Animation>();
        anim.clip = clip;
        anim.AddClip(clip, clip.name);
        anim.playAutomatically = true;
        anim.wrapMode = WrapMode.Loop;
        anim.cullingType = AnimationCullingType.AlwaysAnimate;

        foreach (var smr in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            smr.updateWhenOffscreen = true;
    }

    /// <summary>
    /// O urso "oferece" a Coca: a garrafa fica atravessada na boca, na frente do focinho,
    /// presa no osso da cabeça para acompanhar a animação.
    /// </summary>
    static void MontarGarrafa(Transform modeloUrso, Bounds limitesUrso)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModeloCoca);
        var garrafaModelo = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        PrefabUtility.UnpackPrefabInstance(garrafaModelo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        garrafaModelo.name = "ModeloCocaCola";

        // "CocaCola" = pivô no meio da garrafa
        var garrafa = new GameObject("CocaCola").transform;
        garrafaModelo.transform.SetParent(garrafa, false);
        var b = Limites(garrafaModelo);
        if (b.size.y > 0f) garrafaModelo.transform.localScale *= AlturaGarrafa / b.size.y;
        b = Limites(garrafaModelo);
        garrafaModelo.transform.position -= b.center;

        // Ponta do focinho = vértices mais à frente (+Z) do urso
        var boca = AcharBoca(modeloUrso, limitesUrso);

        // Deitada de lado (atravessada na boca), com o rótulo virado pra câmera
        garrafa.SetPositionAndRotation(boca, Quaternion.Euler(0f, 0f, 90f));

        var osso = Ossos(modeloUrso).OrderBy(o => (o.position - boca).sqrMagnitude).FirstOrDefault();
        garrafa.SetParent(osso != null ? osso : modeloUrso.parent, true);
        Debug.Log($"[Urso Polar] Garrafa colocada na boca (osso \"{(osso ? osso.name : "nenhum")}\").");
    }

    static Vector3 AcharBoca(Transform modeloUrso, Bounds limites)
    {
        // A frente da caixa do urso é a ponta do focinho (ele está virado para +Z).
        // A altura vem do osso mais à frente na metade de cima do corpo (cabeça).
        float meio = limites.min.y + limites.size.y * 0.5f;
        var cabeca = Ossos(modeloUrso).Where(o => o.position.y > meio).OrderByDescending(o => o.position.z).FirstOrDefault();

        float altura = cabeca != null ? cabeca.position.y : limites.min.y + limites.size.y * 0.65f;
        altura = Mathf.Clamp(altura, limites.min.y + limites.size.y * 0.45f, limites.min.y + limites.size.y * 0.8f);

        return new Vector3(limites.center.x, altura, limites.max.z - limites.size.z * 0.06f);
    }

    // ---------------------------------------------------------------- Esqueleto

    static Transform[] Ossos(Transform modelo) =>
        modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s => s.bones).Where(o => o).Distinct().ToArray();

    /// <summary>Ossos sem nenhum osso filho (ponta de pata, cabeça, rabo...).</summary>
    static List<Transform> Pontas(Transform modelo)
    {
        var ossos = Ossos(modelo);
        var conjunto = new HashSet<Transform>(ossos);
        return ossos.Where(o => !o.Cast<Transform>().Any(conjunto.Contains)).ToList();
    }

    static Transform AcharCabeca(Transform modelo) =>
        Pontas(modelo).OrderByDescending(o => o.position.y).FirstOrDefault();

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // ---------------------------------------------------------------- Cena

    static void ConfigurarCena(GameObject prefab)
    {
        var cena = EditorSceneManager.GetActiveScene();
        if (cena.path != CaminhoCena)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            cena = EditorSceneManager.OpenScene(CaminhoCena, OpenSceneMode.Single);
        }

        var spawner = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(c => c && c.GetType().Name == "ObjectSpawner");
        if (spawner == null)
        {
            Debug.LogError("[Urso Polar] Não achei o ObjectSpawner na cena.");
            return;
        }

        var so = new SerializedObject(spawner);
        var lista = so.FindProperty("m_ObjectPrefabs");
        lista.arraySize = 1;
        lista.GetArrayElementAtIndex(0).objectReferenceValue = prefab;
        so.FindProperty("m_SpawnOptionIndex").intValue = 0;
        so.FindProperty("m_ApplyRandomAngleAtSpawn").boolValue = false; // urso sempre de frente pra câmera
        so.ApplyModifiedProperties();

        // Esconde o botão "+" (menu de escolher objeto), já que só existe o urso
        var menu = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(c => c && c.GetType().Name == "ARTemplateMenuManager");
        if (menu != null)
        {
            var botao = new SerializedObject(menu).FindProperty("m_CreateButton")?.objectReferenceValue as Component;
            if (botao != null)
            {
                var cg = botao.GetComponent<CanvasGroup>();
                if (cg == null) cg = botao.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
                EditorUtility.SetDirty(botao.gameObject);
            }
        }

        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
        Debug.Log("[Urso Polar] Cena configurada: toque num plano para colocar o urso.");
    }
}
