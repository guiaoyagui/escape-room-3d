using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ComposicaoVisual.Editor
{
    public static class CriadorCuboAberto
    {
        // Gera materiais URP completos e a cena editavel em uma unica operacao.
        private const string PastaRaiz = "Assets/ComposicaoVisual";
        private const string PastaMateriais = PastaRaiz + "/Materials";
        private const string PastaTexturas = PastaRaiz + "/Textures";
        private const string PastaDerivadas = PastaTexturas + "/Derived";
        private const string PastaCenas = PastaRaiz + "/Scenes";
        private const string CaminhoCena = PastaCenas + "/CuboAberto.unity";

        private static readonly ConjuntoTexturas Pavimento = new ConjuntoTexturas(
            "MedievalPavement/TCom_Pavement_Medieval_1K",
            "PavimentoMedieval",
            new Vector2(2.6f, 2.6f),
            0.72f,
            1.0f,
            0.018f);

        private static readonly ConjuntoTexturas Rocha = new ConjuntoTexturas(
            "RockCliff/TCom_Rock_CliffVolcanic_1K",
            "RochaVulcanica",
            new Vector2(1.7f, 1.7f),
            0.62f,
            0.9f,
            0.022f);

        private static readonly ConjuntoTexturas Areia = new ConjuntoTexturas(
            "MuddyWetSand/TCom_Sand_Muddy2_2x2_1K",
            "AreiaMolhada",
            new Vector2(1.25f, 1.25f),
            0.58f,
            0.85f,
            0.014f);

        private static readonly ConjuntoTexturas CelulasSolares = new ConjuntoTexturas(
            "SolarCells/TCom_SolarCells_1K",
            "CelulasSolares",
            Vector2.one,
            0.64f,
            0.72f,
            0f,
            false,
            true);

        private static readonly ConjuntoTexturas ConcretoPintado = new ConjuntoTexturas(
            "PaintedConcrete/TCom_Pavement_PaintedConcrete3_1K",
            "ConcretoPintado",
            new Vector2(1.25f, 1.25f),
            0.66f,
            0.9f,
            0.016f,
            true,
            false);

        [MenuItem("Tools/Composicao Visual/Criar Cubo Aberto")]
        public static void CriarComposicao()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            GarantirPastas();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Material materialPavimento = PrepararMaterial(Pavimento);
            Material materialRocha = PrepararMaterial(Rocha);
            Material materialAreia = PrepararMaterial(Areia);
            Material materialCelulasSolares = PrepararMaterial(CelulasSolares);
            Material materialConcretoPintado = PrepararMaterial(ConcretoPintado);

            Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            cena.name = "CuboAberto";

            GameObject raiz = new GameObject("CuboAberto");
            MontarCaixa(raiz.transform, materialPavimento, materialRocha);
            MontarElementosInternos(
                raiz.transform,
                materialAreia,
                materialRocha,
                materialConcretoPintado,
                materialCelulasSolares);
            ConfigurarCamera(raiz.transform);
            ConfigurarIluminacao(raiz.transform);
            ConfigurarAmbiente();

            EditorSceneManager.MarkSceneDirty(cena);
            bool salvou = EditorSceneManager.SaveScene(cena, CaminhoCena);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeGameObject = raiz;
            EditorGUIUtility.PingObject(raiz);

            if (salvou)
            {
                Debug.Log($"Composicao visual com AO e sombras criada e salva em {CaminhoCena}");
            }
            else
            {
                Debug.LogError($"Nao foi possivel salvar a cena em {CaminhoCena}");
            }
        }

        private static void GarantirPastas()
        {
            GarantirPasta(PastaRaiz);
            GarantirPasta(PastaMateriais);
            GarantirPasta(PastaTexturas);
            GarantirPasta(PastaDerivadas);
            GarantirPasta(PastaCenas);
        }

        private static void GarantirPasta(string caminho)
        {
            if (AssetDatabase.IsValidFolder(caminho))
            {
                return;
            }

            string pai = Path.GetDirectoryName(caminho)?.Replace('\\', '/');
            string nome = Path.GetFileName(caminho);
            if (string.IsNullOrEmpty(pai) || string.IsNullOrEmpty(nome))
            {
                return;
            }

            if (!AssetDatabase.IsValidFolder(pai))
            {
                GarantirPasta(pai);
            }

            AssetDatabase.CreateFolder(pai, nome);
        }

        private static Material PrepararMaterial(ConjuntoTexturas conjunto)
        {
            ConfigurarImportacao(conjunto.Albedo, TipoTextura.Albedo);
            ConfigurarImportacao(conjunto.Normal, TipoTextura.Normal);
            ConfigurarImportacao(conjunto.AmbientOcclusion, TipoTextura.Dados);
            ConfigurarImportacao(conjunto.Roughness, TipoTextura.Dados);
            if (!string.IsNullOrEmpty(conjunto.Height))
            {
                ConfigurarImportacao(conjunto.Height, TipoTextura.Dados);
            }
            if (!string.IsNullOrEmpty(conjunto.Metallic))
            {
                ConfigurarImportacao(conjunto.Metallic, TipoTextura.Dados);
            }

            Texture2D mapaMetallicSmoothness = CriarMetallicSmoothness(
                conjunto.Roughness,
                conjunto.Metallic,
                PastaDerivadas + "/" + conjunto.NomeMaterial + "_MetallicSmoothness.asset");

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new System.InvalidOperationException(
                    "O shader Universal Render Pipeline/Lit nao foi encontrado no projeto.");
            }

            string caminhoMaterial = PastaMateriais + "/" + conjunto.NomeMaterial + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(caminhoMaterial);
            if (material == null)
            {
                material = new Material(shader)
                {
                    name = conjunto.NomeMaterial
                };
                AssetDatabase.CreateAsset(material, caminhoMaterial);
            }
            else
            {
                material.shader = shader;
            }

            Texture2D albedo = CarregarTextura(conjunto.Albedo);
            Texture2D normal = CarregarTextura(conjunto.Normal);
            Texture2D oclusao = CarregarTextura(conjunto.AmbientOcclusion);
            Texture2D altura = string.IsNullOrEmpty(conjunto.Height)
                ? null
                : CarregarTextura(conjunto.Height);

            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", conjunto.IntensidadeNormal);
            material.SetTexture("_ParallaxMap", altura);
            material.SetFloat("_Parallax", altura == null ? 0f : conjunto.IntensidadeParallax);
            material.SetTexture("_OcclusionMap", oclusao);
            material.SetFloat("_OcclusionStrength", conjunto.IntensidadeOclusao);
            material.SetTexture("_MetallicGlossMap", mapaMetallicSmoothness);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);

            AplicarTiling(material, "_BaseMap", conjunto.Tiling);
            AplicarTiling(material, "_BumpMap", conjunto.Tiling);
            AplicarTiling(material, "_ParallaxMap", conjunto.Tiling);
            AplicarTiling(material, "_OcclusionMap", conjunto.Tiling);
            AplicarTiling(material, "_MetallicGlossMap", conjunto.Tiling);

            material.EnableKeyword("_NORMALMAP");
            if (altura == null)
            {
                material.DisableKeyword("_PARALLAXMAP");
            }
            else
            {
                material.EnableKeyword("_PARALLAXMAP");
            }
            material.EnableKeyword("_OCCLUSIONMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AplicarTiling(Material material, string propriedade, Vector2 tiling)
        {
            if (material.HasProperty(propriedade))
            {
                material.SetTextureScale(propriedade, tiling);
                material.SetTextureOffset(propriedade, Vector2.zero);
            }
        }

        private static void ConfigurarImportacao(string caminho, TipoTextura tipo)
        {
            TextureImporter importador = AssetImporter.GetAtPath(caminho) as TextureImporter;
            if (importador == null)
            {
                throw new FileNotFoundException("Textura nao encontrada no projeto.", caminho);
            }

            bool normal = tipo == TipoTextura.Normal;
            bool dados = tipo == TipoTextura.Dados || normal;
            importador.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importador.sRGBTexture = !dados;
            importador.mipmapEnabled = true;
            importador.wrapMode = TextureWrapMode.Repeat;
            importador.filterMode = FilterMode.Trilinear;
            importador.anisoLevel = 8;
            importador.textureCompression = dados
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.CompressedHQ;
            importador.SaveAndReimport();
        }

        private static Texture2D CriarMetallicSmoothness(
            string caminhoRoughness,
            string caminhoMetallic,
            string caminhoSaida)
        {
            TextureImporter importadorRoughness = AssetImporter.GetAtPath(caminhoRoughness) as TextureImporter;
            if (importadorRoughness == null)
            {
                throw new FileNotFoundException("Mapa de roughness nao encontrado.", caminhoRoughness);
            }

            TextureImporter importadorMetallic = string.IsNullOrEmpty(caminhoMetallic)
                ? null
                : AssetImporter.GetAtPath(caminhoMetallic) as TextureImporter;
            if (!string.IsNullOrEmpty(caminhoMetallic) && importadorMetallic == null)
            {
                throw new FileNotFoundException("Mapa metallic nao encontrado.", caminhoMetallic);
            }

            bool leituraRoughnessOriginal = importadorRoughness.isReadable;
            bool leituraMetallicOriginal = importadorMetallic != null && importadorMetallic.isReadable;
            if (!leituraRoughnessOriginal)
            {
                importadorRoughness.isReadable = true;
                importadorRoughness.SaveAndReimport();
            }
            if (importadorMetallic != null && !leituraMetallicOriginal)
            {
                importadorMetallic.isReadable = true;
                importadorMetallic.SaveAndReimport();
            }

            Texture2D resultado;
            try
            {
                Texture2D roughness = CarregarTextura(caminhoRoughness);
                Texture2D metallic = importadorMetallic == null ? null : CarregarTextura(caminhoMetallic);
                Color32[] pixelsRoughness = roughness.GetPixels32();
                Color32[] pixelsMetallic = metallic == null ? null : metallic.GetPixels32();
                var destino = new Color32[pixelsRoughness.Length];

                if (pixelsMetallic != null && pixelsMetallic.Length != pixelsRoughness.Length)
                {
                    throw new System.InvalidOperationException(
                        "Metallic e roughness precisam ter a mesma resolucao para empacotamento.");
                }

                for (int i = 0; i < pixelsRoughness.Length; i++)
                {
                    byte valorMetallic = pixelsMetallic == null ? (byte)0 : pixelsMetallic[i].r;
                    byte smoothness = (byte)(255 - pixelsRoughness[i].r);
                    destino[i] = new Color32(valorMetallic, valorMetallic, valorMetallic, smoothness);
                }

                var novaTextura = new Texture2D(
                    roughness.width,
                    roughness.height,
                    TextureFormat.RGBA32,
                    true,
                    true)
                {
                    name = Path.GetFileNameWithoutExtension(caminhoSaida),
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Trilinear,
                    anisoLevel = 8
                };
                novaTextura.SetPixels32(destino);
                novaTextura.Apply(true, false);

                Texture2D existente = AssetDatabase.LoadAssetAtPath<Texture2D>(caminhoSaida);
                if (existente == null)
                {
                    AssetDatabase.CreateAsset(novaTextura, caminhoSaida);
                    resultado = novaTextura;
                }
                else
                {
                    EditorUtility.CopySerialized(novaTextura, existente);
                    Object.DestroyImmediate(novaTextura);
                    EditorUtility.SetDirty(existente);
                    resultado = existente;
                }
            }
            finally
            {
                if (!leituraRoughnessOriginal)
                {
                    importadorRoughness.isReadable = false;
                    importadorRoughness.SaveAndReimport();
                }
                if (importadorMetallic != null && !leituraMetallicOriginal)
                {
                    importadorMetallic.isReadable = false;
                    importadorMetallic.SaveAndReimport();
                }
            }

            return resultado;
        }

        private static Texture2D CarregarTextura(string caminho)
        {
            Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
            if (textura == null)
            {
                throw new FileNotFoundException("Textura nao pode ser carregada.", caminho);
            }

            return textura;
        }

        private static void MontarCaixa(Transform raiz, Material materialPiso, Material materialParede)
        {
            Transform estrutura = new GameObject("Estrutura").transform;
            estrutura.SetParent(raiz, false);

            const float tamanho = 6f;
            const float espessura = 0.25f;
            const float meio = tamanho * 0.5f;
            float vao = tamanho - (2f * espessura);

            CriarCubo("Piso", estrutura, new Vector3(0f, espessura * 0.5f, 0f),
                new Vector3(tamanho, espessura, tamanho), materialPiso);
            CriarCubo("Teto", estrutura, new Vector3(0f, tamanho - (espessura * 0.5f), 0f),
                new Vector3(tamanho, espessura, tamanho), materialParede);
            CriarCubo("Parede Esquerda", estrutura, new Vector3(-meio + (espessura * 0.5f), meio, 0f),
                new Vector3(espessura, vao, tamanho), materialParede);
            CriarCubo("Parede Direita", estrutura, new Vector3(meio - (espessura * 0.5f), meio, 0f),
                new Vector3(espessura, vao, tamanho), materialParede);
            CriarCubo("Parede do Fundo", estrutura, new Vector3(0f, meio, meio - (espessura * 0.5f)),
                new Vector3(vao, vao, espessura), materialParede);
        }

        private static void MontarElementosInternos(
            Transform raiz,
            Material materialEsfera,
            Material materialBloco,
            Material materialCilindroConcreto,
            Material materialCilindroSolar)
        {
            Transform elementos = new GameObject("ElementosInternos").transform;
            elementos.SetParent(raiz, false);

            const float superficiePiso = 0.25f;
            const float diametroEsfera = 1.55f;
            float raioEsfera = diametroEsfera * 0.5f;

            GameObject esfera = CriarPrimitiva(
                PrimitiveType.Sphere,
                "Esfera",
                elementos,
                new Vector3(-1.35f, superficiePiso + raioEsfera, 0.65f),
                Vector3.one * diametroEsfera,
                materialEsfera);
            esfera.isStatic = true;

            Vector3 escalaBloco = new Vector3(1.55f, 1.3f, 1.25f);
            GameObject bloco = CriarPrimitiva(
                PrimitiveType.Cube,
                "BlocoRetangular",
                elementos,
                new Vector3(1.35f, superficiePiso + (escalaBloco.y * 0.5f), 0.7f),
                escalaBloco,
                materialBloco);
            bloco.isStatic = true;

            Vector3 escalaCilindroConcreto = new Vector3(0.86f, 1.3f, 0.86f);
            GameObject cilindroConcreto = CriarPrimitiva(
                PrimitiveType.Cylinder,
                "CilindroConcretoPintado",
                elementos,
                new Vector3(-1.9f, superficiePiso + escalaCilindroConcreto.y, 1.65f),
                escalaCilindroConcreto,
                materialCilindroConcreto);
            cilindroConcreto.isStatic = true;

            Vector3 escalaCilindroSolar = new Vector3(0.86f, 1.38f, 0.86f);
            GameObject cilindroSolar = CriarPrimitiva(
                PrimitiveType.Cylinder,
                "CilindroCelulasSolares",
                elementos,
                new Vector3(1.95f, superficiePiso + escalaCilindroSolar.y, 1.65f),
                escalaCilindroSolar,
                materialCilindroSolar);
            cilindroSolar.isStatic = true;
        }

        private static GameObject CriarCubo(
            string nome,
            Transform pai,
            Vector3 posicaoLocal,
            Vector3 escalaLocal,
            Material material)
        {
            return CriarPrimitiva(PrimitiveType.Cube, nome, pai, posicaoLocal, escalaLocal, material);
        }

        private static GameObject CriarPrimitiva(
            PrimitiveType tipo,
            string nome,
            Transform pai,
            Vector3 posicaoLocal,
            Vector3 escalaLocal,
            Material material)
        {
            GameObject objeto = GameObject.CreatePrimitive(tipo);
            objeto.name = nome;
            objeto.transform.SetParent(pai, false);
            objeto.transform.localPosition = posicaoLocal;
            objeto.transform.localRotation = Quaternion.identity;
            objeto.transform.localScale = escalaLocal;

            MeshRenderer renderer = objeto.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return objeto;
        }

        private static void ConfigurarCamera(Transform raiz)
        {
            GameObject objetoCamera = new GameObject("Camera Principal");
            objetoCamera.transform.SetParent(raiz, false);
            objetoCamera.tag = "MainCamera";
            objetoCamera.transform.localPosition = new Vector3(0f, 2.75f, -10f);
            objetoCamera.transform.LookAt(new Vector3(0f, 1.55f, 0.6f));

            Camera camera = objetoCamera.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.065f, 0.085f, 1f);
            camera.fieldOfView = 45f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.allowHDR = true;
            objetoCamera.AddComponent<AudioListener>();
        }

        private static void ConfigurarIluminacao(Transform raiz)
        {
            Transform iluminacao = new GameObject("Iluminacao").transform;
            iluminacao.SetParent(raiz, false);

            GameObject direcional = new GameObject("Luz Principal");
            direcional.transform.SetParent(iluminacao, false);
            direcional.transform.localRotation = Quaternion.Euler(38f, -18f, 0f);
            Light luzDirecional = direcional.AddComponent<Light>();
            luzDirecional.type = LightType.Directional;
            luzDirecional.color = new Color(1f, 0.91f, 0.80f);
            luzDirecional.intensity = 1.25f;
            luzDirecional.shadows = LightShadows.Soft;
            luzDirecional.shadowStrength = 0.82f;
            luzDirecional.shadowBias = 0.035f;
            luzDirecional.shadowNormalBias = 0.28f;
            luzDirecional.shadowNearPlane = 0.2f;
            luzDirecional.shadowResolution = LightShadowResolution.High;

            GameObject preenchimento = new GameObject("Luz de Preenchimento");
            preenchimento.transform.SetParent(iluminacao, false);
            preenchimento.transform.localPosition = new Vector3(0f, 4.2f, -1.8f);
            Light luzPreenchimento = preenchimento.AddComponent<Light>();
            luzPreenchimento.type = LightType.Point;
            luzPreenchimento.color = new Color(0.58f, 0.72f, 1f);
            luzPreenchimento.intensity = 2.05f;
            luzPreenchimento.range = 9f;
            luzPreenchimento.shadows = LightShadows.None;
        }

        private static void ConfigurarAmbiente()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.235f, 0.255f, 0.30f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = 0.35f;
            RenderSettings.fog = false;
        }

        private enum TipoTextura
        {
            Albedo,
            Normal,
            Dados
        }

        private sealed class ConjuntoTexturas
        {
            public readonly string NomeMaterial;
            public readonly Vector2 Tiling;
            public readonly float IntensidadeOclusao;
            public readonly float IntensidadeNormal;
            public readonly float IntensidadeParallax;
            public readonly string Albedo;
            public readonly string AmbientOcclusion;
            public readonly string Height;
            public readonly string Metallic;
            public readonly string Normal;
            public readonly string Roughness;

            public ConjuntoTexturas(
                string prefixo,
                string nomeMaterial,
                Vector2 tiling,
                float intensidadeOclusao,
                float intensidadeNormal,
                float intensidadeParallax,
                bool possuiHeight = true,
                bool possuiMetallic = false)
            {
                string caminhoBase = PastaTexturas + "/" + prefixo;
                NomeMaterial = nomeMaterial;
                Tiling = tiling;
                IntensidadeOclusao = intensidadeOclusao;
                IntensidadeNormal = intensidadeNormal;
                IntensidadeParallax = intensidadeParallax;
                Albedo = caminhoBase + "_albedo.tif";
                AmbientOcclusion = caminhoBase + "_ao.tif";
                Height = possuiHeight ? caminhoBase + "_height.tif" : null;
                Metallic = possuiMetallic ? caminhoBase + "_metallic.tif" : null;
                Normal = caminhoBase + "_normal.tif";
                Roughness = caminhoBase + "_roughness.tif";
            }
        }
    }
}
