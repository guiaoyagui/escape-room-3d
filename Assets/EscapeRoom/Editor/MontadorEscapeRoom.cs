using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EscapeRoom.EditorTools
{
    /// <summary>
    /// Monta a cena jogável do Escape Room de forma repetível (menu "Escape Room > Montar cena").
    /// Só cria/sobrescreve arquivos dentro de Assets/EscapeRoom; as outras cenas e assets ficam intactos.
    /// </summary>
    public static class MontadorEscapeRoom
    {
        public const string PastaRaiz = "Assets/EscapeRoom";
        public const string PastaMateriais = PastaRaiz + "/Materials";
        public const string PastaCenas = PastaRaiz + "/Scenes";
        public const string CaminhoCena = PastaCenas + "/EscapeRoom.unity";

        private const int CamadaIgnoreRaycast = 2;

        private static Font fonte;
        private static readonly Dictionary<string, Material> materiais = new Dictionary<string, Material>();

        // ====================================================================
        // Menus
        // ====================================================================

        [MenuItem("Escape Room/Montar cena do Escape Room", priority = 1)]
        public static void MontarPeloMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (File.Exists(CaminhoCena) && !EditorUtility.DisplayDialog("Escape Room",
                    "A cena " + CaminhoCena + " já existe e será recriada do zero.\n" +
                    "Outras cenas e assets do projeto não serão alterados.", "Recriar", "Cancelar"))
            {
                return;
            }

            Montar();
            EditorUtility.DisplayDialog("Escape Room",
                "Cena montada em " + CaminhoCena + " e adicionada ao Build Profile/Build Settings.\n\nAperte Play para jogar.",
                "OK");
        }

        [MenuItem("Escape Room/Abrir cena do Escape Room", priority = 2)]
        public static void AbrirCena()
        {
            if (!File.Exists(CaminhoCena))
            {
                EditorUtility.DisplayDialog("Escape Room", "A cena ainda não existe. Use \"Montar cena do Escape Room\".", "OK");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(CaminhoCena);
            }
        }

        /// <summary>Para linha de comando: Unity.exe -batchmode -executeMethod EscapeRoom.EditorTools.MontadorEscapeRoom.MontarEmLote -quit</summary>
        public static void MontarEmLote()
        {
            Montar();
        }

        // ====================================================================
        // Montagem
        // ====================================================================

        public static void Montar()
        {
            fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            materiais.Clear();
            GarantirPasta(PastaRaiz);
            GarantirPasta(PastaMateriais);
            GarantirPasta(PastaCenas);
            CriarMateriais();

            Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigurarAmbiente();

            Transform sala = new GameObject("Sala").transform;
            ConstruirSala(sala);
            ConstruirCorredor(sala);
            ConstruirMoveis(sala);

            Transform iluminacao = new GameObject("Iluminacao").transform;
            Light[] principais = CriarLuzesPrincipais(iluminacao, sala, out Renderer[] lampadas);
            Light[] emergencia = CriarLuzesEmergencia(iluminacao);

            Transform puzzles = new GameObject("Puzzles").transform;
            Armario armario = CriarArmario(puzzles);
            QuadroEnergia quadro = CriarQuadroEnergia(puzzles, principais, emergencia, lampadas);
            PainelPorta painel = CriarPortaSaida(puzzles, quadro);
            CriarCaixoteEChave(puzzles);
            CriarQuadroECartao(puzzles);
            CriarBilhete(puzzles);
            CriarSaida(puzzles);

            GameObject jogador = CriarJogador(out ControleJogador controle, out InteracaoJogador interacao);

            GameObject gmObjeto = new GameObject("GerenciadorJogo");
            Inventario inventario = gmObjeto.AddComponent<Inventario>();
            GerenciadorJogo gm = gmObjeto.AddComponent<GerenciadorJogo>();

            InterfaceJogo ui = CriarInterface(gm);
            CriarEventSystem();

            Definir(gm, "interfaceJogo", ui);
            Definir(gm, "jogador", controle);
            Definir(gm, "interacao", interacao);
            Definir(gm, "inventario", inventario);
            Definir(gm, "armario", armario);
            Definir(gm, "quadroEnergia", quadro);
            Definir(gm, "painelPorta", painel);

            Selection.activeGameObject = jogador;
            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena, CaminhoCena);
            AdicionarCenaAoBuild();
            AssetDatabase.SaveAssets();
            Debug.Log("[Escape Room] Cena montada e salva em " + CaminhoCena);
        }

        // ====================================================================
        // Materiais
        // ====================================================================

        private static void CriarMateriais()
        {
            // Reaproveita as texturas do trabalho de Composição Visual, se existirem.
            MaterialCopiado("Piso", "Assets/ComposicaoVisual/Materials/PavimentoMedieval.mat", new Vector2(4f, 3f),
                new Color(0.42f, 0.38f, 0.34f));
            MaterialCopiado("Parede", "Assets/ComposicaoVisual/Materials/ConcretoPintado.mat", new Vector2(4f, 1.3f),
                new Color(0.55f, 0.56f, 0.58f));

            Mat("Teto", new Color(0.32f, 0.32f, 0.34f));
            Mat("Madeira", new Color(0.45f, 0.29f, 0.16f), 0.25f);
            Mat("Caixote", new Color(0.62f, 0.44f, 0.22f), 0.15f);
            Mat("CaixaPapelao", new Color(0.70f, 0.56f, 0.38f), 0.05f);
            Mat("Metal", new Color(0.36f, 0.40f, 0.44f), 0.6f);
            Mat("Armario", new Color(0.22f, 0.36f, 0.52f), 0.35f);
            Mat("Porta", new Color(0.50f, 0.18f, 0.14f), 0.3f);
            Mat("Tapete", new Color(0.35f, 0.12f, 0.16f));
            Mat("MolduraQuadro", new Color(0.28f, 0.18f, 0.08f), 0.4f);
            Mat("Papel", new Color(0.95f, 0.93f, 0.82f), 0.1f, new Color(0.25f, 0.24f, 0.18f));

            // Itens escondidos: cores vivas e brilho próprio para serem reconhecidos quando revelados.
            Mat("Chave", new Color(1f, 0.80f, 0.15f), 0.85f, new Color(0.8f, 0.55f, 0.05f));
            Mat("Fusivel", new Color(0.15f, 0.85f, 1f), 0.6f, new Color(0.05f, 0.6f, 0.9f));
            Mat("Cartao", new Color(0.95f, 0.35f, 0.95f), 0.6f, new Color(0.7f, 0.15f, 0.7f));

            Mat("LampadaApagada", new Color(0.25f, 0.25f, 0.25f), 0.3f);
            Mat("LampadaAcesa", new Color(1f, 0.95f, 0.8f), 0.3f, new Color(2.5f, 2.3f, 1.9f));
            Mat("LedVermelho", new Color(0.9f, 0.1f, 0.1f), 0.5f, new Color(2.5f, 0.1f, 0.1f));
            Mat("LedAmarelo", new Color(1f, 0.8f, 0.1f), 0.5f, new Color(2.5f, 1.8f, 0.1f));
            Mat("LedVerde", new Color(0.1f, 0.9f, 0.2f), 0.5f, new Color(0.1f, 2.5f, 0.3f));
            Mat("SinalSaida", new Color(0.1f, 0.7f, 0.25f), 0.3f, new Color(0.1f, 1.6f, 0.4f));
        }

        private static Material Mat(string nome, Color cor, float suavidade = 0.2f, Color? emissao = null)
        {
            string caminho = PastaMateriais + "/" + nome + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null)
            {
                m = new Material(ShaderLit());
                AssetDatabase.CreateAsset(m, caminho);
            }

            m.shader = ShaderLit();
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
            m.color = cor;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", suavidade);

            if (emissao.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emissao.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(m);
            materiais[nome] = m;
            return m;
        }

        private static void MaterialCopiado(string nome, string origem, Vector2 repeticao, Color corReserva)
        {
            string caminho = PastaMateriais + "/" + nome + ".mat";
            Material existente = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            Material fonteMaterial = AssetDatabase.LoadAssetAtPath<Material>(origem);

            if (existente == null && fonteMaterial != null && AssetDatabase.CopyAsset(origem, caminho))
            {
                existente = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            }

            if (existente != null && existente.mainTexture != null)
            {
                existente.mainTextureScale = repeticao;
                EditorUtility.SetDirty(existente);
                materiais[nome] = existente;
                return;
            }

            Mat(nome, corReserva);
        }

        private static Shader ShaderLit()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            return s != null ? s : Shader.Find("Standard");
        }

        private static Material M(string nome)
        {
            return materiais.TryGetValue(nome, out Material m) ? m : null;
        }

        // ====================================================================
        // Ambiente e geometria
        // ====================================================================

        private static void ConfigurarAmbiente()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.09f, 0.12f);
            RenderSettings.fog = false;
        }

        // Sala: interior x [-5, 5], z [-4, 4], altura 3,2 m. Porta de saída na parede norte (z = +4).
        private static void ConstruirSala(Transform pai)
        {
            Cubo("Piso", pai, new Vector3(0f, -0.1f, 0f), new Vector3(10.4f, 0.2f, 8.4f), M("Piso"));
            Cubo("Teto", pai, new Vector3(0f, 3.3f, 0f), new Vector3(10.4f, 0.2f, 8.4f), M("Teto"));
            Cubo("ParedeSul", pai, new Vector3(0f, 1.6f, -4.1f), new Vector3(10.4f, 3.2f, 0.2f), M("Parede"));
            Cubo("ParedeOeste", pai, new Vector3(-5.1f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 8.4f), M("Parede"));
            Cubo("ParedeLeste", pai, new Vector3(5.1f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 8.4f), M("Parede"));
            // Parede norte com vão de 1,2 m x 2,2 m para a porta.
            Cubo("ParedeNorte_Esq", pai, new Vector3(-2.9f, 1.6f, 4.1f), new Vector3(4.6f, 3.2f, 0.2f), M("Parede"));
            Cubo("ParedeNorte_Dir", pai, new Vector3(2.9f, 1.6f, 4.1f), new Vector3(4.6f, 3.2f, 0.2f), M("Parede"));
            Cubo("ParedeNorte_Topo", pai, new Vector3(0f, 2.7f, 4.1f), new Vector3(1.2f, 1.0f, 0.2f), M("Parede"));

            Cubo("Tapete", pai, new Vector3(0f, 0.005f, -0.5f), new Vector3(3.2f, 0.01f, 2.2f), M("Tapete"), false);
            Texto3D("Placa_Saida", pai, "SAÍDA", new Vector3(0f, 2.5f, 3.98f), 0f, 0.09f,
                new Color(0.3f, 1f, 0.45f));
        }

        private static void ConstruirCorredor(Transform pai)
        {
            Transform corredor = new GameObject("Corredor").transform;
            corredor.SetParent(pai);
            Cubo("Corredor_Piso", corredor, new Vector3(0f, -0.1f, 5.75f), new Vector3(2.8f, 0.2f, 3.1f), M("Piso"));
            Cubo("Corredor_Teto", corredor, new Vector3(0f, 2.4f, 5.75f), new Vector3(2.8f, 0.2f, 3.1f), M("Teto"));
            Cubo("Corredor_ParedeOeste", corredor, new Vector3(-1.3f, 1.2f, 5.75f), new Vector3(0.2f, 2.4f, 3.1f), M("Parede"));
            Cubo("Corredor_ParedeLeste", corredor, new Vector3(1.3f, 1.2f, 5.75f), new Vector3(0.2f, 2.4f, 3.1f), M("Parede"));
            Cubo("Corredor_Fundo", corredor, new Vector3(0f, 1.2f, 7.3f), new Vector3(2.8f, 2.4f, 0.2f), M("Parede"));
            Cubo("Corredor_Sinal", corredor, new Vector3(0f, 2.0f, 7.18f), new Vector3(1.0f, 0.3f, 0.04f), M("SinalSaida"), false);

            Light luz = CriarLuz("Luz_Corredor", corredor, new Vector3(0f, 2.1f, 6.2f), new Color(0.6f, 1f, 0.7f), 2.2f, 5f);
            luz.shadows = LightShadows.None;
        }

        private static void ConstruirMoveis(Transform pai)
        {
            Transform mesa = new GameObject("Mesa").transform;
            mesa.SetParent(pai);
            Vector3 centro = new Vector3(2.8f, 0f, -3.3f);
            Cubo("Tampo", mesa, centro + new Vector3(0f, 0.75f, 0f), new Vector3(1.6f, 0.06f, 0.8f), M("Madeira"));
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.72f : 0.72f;
                float z = i < 2 ? -0.32f : 0.32f;
                Cubo("Perna" + i, mesa, centro + new Vector3(x, 0.36f, z), new Vector3(0.06f, 0.72f, 0.06f), M("Madeira"));
            }

            Transform estante = new GameObject("Estante").transform;
            estante.SetParent(pai);
            Vector3 e = new Vector3(-4.75f, 0f, -2.4f);
            Cubo("Estante_Fundo", estante, e + new Vector3(-0.2f, 0.9f, 0f), new Vector3(0.04f, 1.8f, 1.2f), M("Madeira"));
            Cubo("Estante_LadoA", estante, e + new Vector3(0f, 0.9f, -0.58f), new Vector3(0.4f, 1.8f, 0.04f), M("Madeira"));
            Cubo("Estante_LadoB", estante, e + new Vector3(0f, 0.9f, 0.58f), new Vector3(0.4f, 1.8f, 0.04f), M("Madeira"));
            for (int i = 0; i < 4; i++)
            {
                Cubo("Estante_Prateleira" + i, estante, e + new Vector3(0f, 0.05f + i * 0.58f, 0f),
                    new Vector3(0.4f, 0.03f, 1.12f), M("Madeira"));
            }
        }

        // ====================================================================
        // Iluminação
        // ====================================================================

        private static Light[] CriarLuzesPrincipais(Transform pai, Transform sala, out Renderer[] lampadas)
        {
            Vector3[] posicoes = { new Vector3(-2.5f, 2.95f, 0f), new Vector3(2.5f, 2.95f, 0f) };
            Light[] luzes = new Light[posicoes.Length];
            lampadas = new Renderer[posicoes.Length];
            for (int i = 0; i < posicoes.Length; i++)
            {
                luzes[i] = CriarLuz("Luz_Teto" + i, pai, posicoes[i], new Color(1f, 0.94f, 0.85f), 2.6f, 10f);
                // Sem sombras de luz pontual (6 shadow maps cada): meta do relatorio e video integrado.
                luzes[i].shadows = LightShadows.None;
                luzes[i].enabled = false;
                GameObject lampada = Cubo("Luminaria" + i, sala, new Vector3(posicoes[i].x, 3.17f, posicoes[i].z),
                    new Vector3(0.9f, 0.06f, 0.9f), M("LampadaApagada"), false);
                lampadas[i] = lampada.GetComponent<Renderer>();
            }

            return luzes;
        }

        private static Light[] CriarLuzesEmergencia(Transform pai)
        {
            Light porta = CriarLuz("LuzEmergencia_Porta", pai, new Vector3(0f, 2.95f, 3.4f), new Color(1f, 0.28f, 0.22f), 2.2f, 11f);
            Light quadro = CriarLuz("LuzEmergencia_Quadro", pai, new Vector3(-4.3f, 2.6f, 1f), new Color(1f, 0.45f, 0.25f), 1.2f, 5f);
            Light sul = CriarLuz("LuzEmergencia_Sul", pai, new Vector3(0f, 2.8f, -3.2f), new Color(1f, 0.35f, 0.25f), 1.0f, 7f);
            return new[] { porta, quadro, sul };
        }

        private static Light CriarLuz(string nome, Transform pai, Vector3 pos, Color cor, float intensidade, float alcance)
        {
            GameObject go = new GameObject(nome);
            go.transform.SetParent(pai);
            go.transform.position = pos;
            Light luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = cor;
            luz.intensity = intensidade;
            luz.range = alcance;
            luz.shadows = LightShadows.None;
            return luz;
        }

        // ====================================================================
        // Puzzles
        // ====================================================================

        /// Puzzle 1: chave escondida embaixo do caixote (precisa mover o caixote).
        private static void CriarCaixoteEChave(Transform pai)
        {
            GameObject chave = Cubo("Item_Chave", pai, new Vector3(-3.6f, 0.01f, 2.9f), new Vector3(0.2f, 0.02f, 0.08f), M("Chave"));
            ItemColetavel item = chave.AddComponent<ItemColetavel>();
            Definir(item, "idItem", IdsItens.Chave);
            Definir(item, "nomeItem", "Chave do armário");
            Definir(item, "mensagemAoColetar", "Você pegou a chave pequena. Ela parece ser de um armário.");

            GameObject caixote = Cubo("Caixote", pai, new Vector3(-3.6f, 0.42f, 2.9f), new Vector3(0.8f, 0.8f, 0.8f), M("Caixote"));
            Rigidbody rb = caixote.AddComponent<Rigidbody>();
            rb.mass = 12f;
            ObjetoMovel movel = caixote.AddComponent<ObjetoMovel>();
            Definir(movel, "nome", "caixote");
            Definir(movel, "mensagemAoMover", "Algo brilha no chão onde estava o caixote!");

            // Caixa decorativa (também pode ser movida, mas não esconde nada).
            GameObject caixa = Cubo("CaixaPapelao", pai, new Vector3(3.3f, 0.93f, -3.4f), new Vector3(0.3f, 0.3f, 0.3f), M("CaixaPapelao"));
            caixa.AddComponent<Rigidbody>().mass = 1f;
            ObjetoMovel movelCaixa = caixa.AddComponent<ObjetoMovel>();
            Definir(movelCaixa, "nome", "caixa de papelão");
            Definir(movelCaixa, "mensagemAoMover", "Nada embaixo da caixa...");
        }

        /// Puzzle 2: armário trancado (precisa da chave). Dentro, o fusível.
        private static Armario CriarArmario(Transform pai)
        {
            GameObject raiz = new GameObject("Armario");
            raiz.transform.SetParent(pai);
            raiz.transform.position = new Vector3(4.7f, 0f, 1.5f);
            Transform t = raiz.transform;

            Cubo("Armario_Fundo", t, new Vector3(4.97f, 1.0f, 1.5f), new Vector3(0.06f, 2.0f, 1.0f), M("Armario"));
            Cubo("Armario_LadoA", t, new Vector3(4.7f, 1.0f, 1.02f), new Vector3(0.6f, 2.0f, 0.04f), M("Armario"));
            Cubo("Armario_LadoB", t, new Vector3(4.7f, 1.0f, 1.98f), new Vector3(0.6f, 2.0f, 0.04f), M("Armario"));
            Cubo("Armario_Topo", t, new Vector3(4.7f, 1.98f, 1.5f), new Vector3(0.6f, 0.04f, 1.0f), M("Armario"));
            Cubo("Armario_Base", t, new Vector3(4.7f, 0.05f, 1.5f), new Vector3(0.6f, 0.1f, 1.0f), M("Armario"));
            Cubo("Armario_Prateleira", t, new Vector3(4.72f, 1.0f, 1.5f), new Vector3(0.54f, 0.03f, 0.92f), M("Armario"));

            GameObject dobradica = new GameObject("Armario_Dobradica");
            dobradica.transform.SetParent(t);
            dobradica.transform.position = new Vector3(4.385f, 0f, 1.0f);
            Dobradica d = dobradica.AddComponent<Dobradica>();
            Definir(d, "anguloAberto", -95f);
            Cubo("Armario_Porta", dobradica.transform, new Vector3(4.385f, 1.0f, 1.5f), new Vector3(0.03f, 1.98f, 1.0f), M("Armario"));
            Cubo("Armario_Puxador", dobradica.transform, new Vector3(4.355f, 1.05f, 1.88f), new Vector3(0.03f, 0.2f, 0.04f), M("Metal"), false);
            Cubo("Armario_Fechadura", dobradica.transform, new Vector3(4.365f, 1.3f, 1.88f), new Vector3(0.01f, 0.05f, 0.05f), M("Chave"), false);

            Armario armario = raiz.AddComponent<Armario>();
            Definir(armario, "porta", d);

            GameObject fusivel = Cubo("Item_Fusivel", pai, new Vector3(4.7f, 1.075f, 1.5f), new Vector3(0.1f, 0.12f, 0.22f), M("Fusivel"));
            ItemColetavel item = fusivel.AddComponent<ItemColetavel>();
            Definir(item, "idItem", IdsItens.Fusivel);
            Definir(item, "nomeItem", "Fusível reserva");
            Definir(item, "mensagemAoColetar", "Você pegou um fusível reserva. Onde ele encaixaria?");
            return armario;
        }

        /// Puzzle 3: quadro de energia sem fusível. Instalar o fusível liga as luzes e o leitor da porta.
        private static QuadroEnergia CriarQuadroEnergia(Transform pai, Light[] principais, Light[] emergencia, Renderer[] lampadas)
        {
            GameObject caixa = Cubo("QuadroEnergia", pai, new Vector3(-4.92f, 1.5f, 1.0f), new Vector3(0.16f, 0.6f, 0.45f), M("Metal"));
            GameObject led = Cubo("QuadroEnergia_Led", pai, new Vector3(-4.835f, 1.72f, 1.0f), new Vector3(0.02f, 0.06f, 0.06f), M("LedVermelho"), false);
            Cubo("QuadroEnergia_Encaixe", pai, new Vector3(-4.835f, 1.45f, 1.0f), new Vector3(0.015f, 0.14f, 0.26f), M("Teto"), false);
            GameObject fusivel = Cubo("QuadroEnergia_FusivelInstalado", pai, new Vector3(-4.825f, 1.45f, 1.0f),
                new Vector3(0.03f, 0.1f, 0.2f), M("Fusivel"), false);
            Texto3D("QuadroEnergia_Rotulo", pai, "ENERGIA", new Vector3(-4.98f, 1.95f, 1.0f), -90f, 0.05f, new Color(1f, 0.85f, 0.3f));

            QuadroEnergia quadro = caixa.AddComponent<QuadroEnergia>();
            Definir(quadro, "luzesPrincipais", principais);
            Definir(quadro, "luzesEmergencia", emergencia);
            Definir(quadro, "lampadas", lampadas);
            Definir(quadro, "materialLampadaAcesa", M("LampadaAcesa"));
            Definir(quadro, "indicador", led.GetComponent<Renderer>());
            Definir(quadro, "materialIndicadorLigado", M("LedVerde"));
            Definir(quadro, "fusivelInstalado", fusivel);
            fusivel.SetActive(false);
            return quadro;
        }

        /// Porta de saída + leitor de cartão (precisa de energia e cartão).
        private static PainelPorta CriarPortaSaida(Transform pai, QuadroEnergia quadro)
        {
            GameObject dobradica = new GameObject("PortaSaida_Dobradica");
            dobradica.transform.SetParent(pai);
            dobradica.transform.position = new Vector3(-0.6f, 0f, 4.1f);
            Dobradica d = dobradica.AddComponent<Dobradica>();
            Definir(d, "anguloAberto", -100f);
            Definir(d, "duracao", 1.2f);

            GameObject folha = Cubo("PortaSaida", dobradica.transform, new Vector3(0f, 1.1f, 4.1f), new Vector3(1.18f, 2.18f, 0.1f), M("Porta"));
            Cubo("PortaSaida_Macaneta", dobradica.transform, new Vector3(0.42f, 1.05f, 4.03f), new Vector3(0.14f, 0.04f, 0.04f), M("Metal"), false);

            GameObject leitor = Cubo("PainelPorta", pai, new Vector3(1.0f, 1.35f, 3.97f), new Vector3(0.22f, 0.32f, 0.06f), M("Metal"));
            GameObject led = Cubo("PainelPorta_Led", pai, new Vector3(1.0f, 1.45f, 3.935f), new Vector3(0.1f, 0.06f, 0.02f), M("LedVermelho"), false);
            Cubo("PainelPorta_Fenda", pai, new Vector3(1.0f, 1.28f, 3.935f), new Vector3(0.14f, 0.02f, 0.02f), M("Teto"), false);
            Texto3D("PainelPorta_Rotulo", pai, "CARTÃO", new Vector3(1.0f, 1.6f, 3.98f), 0f, 0.035f, Color.white);

            PainelPorta painel = leitor.AddComponent<PainelPorta>();
            Definir(painel, "quadroEnergia", quadro);
            Definir(painel, "porta", d);
            Definir(painel, "indicador", led.GetComponent<Renderer>());
            Definir(painel, "materialSemEnergia", M("LedVermelho"));
            Definir(painel, "materialAguardando", M("LedAmarelo"));
            Definir(painel, "materialLiberado", M("LedVerde"));

            PortaSaida porta = folha.AddComponent<PortaSaida>();
            Definir(porta, "painel", painel);
            return painel;
        }

        /// Puzzle 4: cartão de acesso preso na parede atrás do quadro (precisa mover o quadro).
        private static void CriarQuadroECartao(Transform pai)
        {
            GameObject cartao = Cubo("Item_Cartao", pai, new Vector3(-2.05f, 1.55f, -3.997f), new Vector3(0.14f, 0.09f, 0.004f), M("Cartao"));
            ItemColetavel item = cartao.AddComponent<ItemColetavel>();
            Definir(item, "idItem", IdsItens.Cartao);
            Definir(item, "nomeItem", "Cartão de acesso");
            Definir(item, "mensagemAoColetar", "Um cartão de acesso! Deve abrir a porta... se houver energia.");

            GameObject quadro = Cubo("QuadroParede", pai, new Vector3(-2f, 1.6f, -3.97f), new Vector3(1.0f, 0.75f, 0.05f), M("MolduraQuadro"));
            Cubo("QuadroParede_Tela", quadro.transform, quadro.transform.position + new Vector3(0f, 0f, 0.027f),
                new Vector3(0.82f, 0.82f, 0.1f), M("Tapete"), false, true);
            Rigidbody rb = quadro.AddComponent<Rigidbody>();
            rb.mass = 2f;
            ObjetoMovel movel = quadro.AddComponent<ObjetoMovel>();
            Definir(movel, "nome", "quadro");
            Definir(movel, "comecaFixo", true);
            Definir(movel, "mensagemAoMover", "Tinha algo preso na parede atrás do quadro!");
        }

        private static void CriarBilhete(Transform pai)
        {
            GameObject papel = Cubo("Bilhete", pai, new Vector3(2.5f, 0.79f, -3.2f), new Vector3(0.28f, 0.01f, 0.2f), M("Papel"));
            papel.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
            Bilhete bilhete = papel.AddComponent<Bilhete>();
            Definir(bilhete, "titulo", "Bilhete");
            Definir(bilhete, "texto",
                "Se você está lendo isto, a porta trancou de novo.\n\n" +
                "• O leitor da porta só funciona com ENERGIA e com o CARTÃO DE ACESSO.\n" +
                "• O fusível queimou. Deixei um reserva trancado no armário azul.\n" +
                "• A chave do armário sumiu quando arrastaram o caixote para o canto.\n" +
                "• O cartão? Escondi atrás de algo pendurado na parede.\n\n" +
                "Seja rápido. — O zelador");
        }

        private static void CriarSaida(Transform pai)
        {
            GameObject saida = new GameObject("SaidaTrigger");
            saida.transform.SetParent(pai);
            saida.transform.position = new Vector3(0f, 1.1f, 6.3f);
            BoxCollider col = saida.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.4f, 2.2f, 1.2f);
            saida.AddComponent<SaidaTrigger>();
        }

        // ====================================================================
        // Jogador
        // ====================================================================

        private static GameObject CriarJogador(out ControleJogador controle, out InteracaoJogador interacao)
        {
            GameObject jogador = new GameObject("Jogador");
            jogador.layer = CamadaIgnoreRaycast; // o raio de interação nunca acerta o próprio jogador
            jogador.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -1.8f), Quaternion.identity);

            CharacterController cc = jogador.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.04f;

            GameObject camObjeto = new GameObject("CameraJogador");
            camObjeto.tag = "MainCamera";
            camObjeto.layer = CamadaIgnoreRaycast;
            camObjeto.transform.SetParent(jogador.transform, false);
            camObjeto.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            Camera cam = camObjeto.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camObjeto.AddComponent<AudioListener>();

            controle = jogador.AddComponent<ControleJogador>();
            Definir(controle, "cameraJogador", camObjeto.transform);
            interacao = jogador.AddComponent<InteracaoJogador>();
            Definir(interacao, "controle", controle);
            Definir(interacao, "cameraJogador", camObjeto.transform);
            return jogador;
        }

        // ====================================================================
        // Interface (uGUI)
        // ====================================================================

        private static InterfaceJogo CriarInterface(GerenciadorJogo gm)
        {
            GameObject canvasObjeto = new GameObject("Interface", typeof(RectTransform));
            Canvas canvas = canvasObjeto.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObjeto.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObjeto.AddComponent<GraphicRaycaster>();
            InterfaceJogo ui = canvasObjeto.AddComponent<InterfaceJogo>();
            Transform c = canvasObjeto.transform;

            // ---- HUD ----
            GameObject hud = Painel("HUD", c, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            hud.GetComponent<Image>().raycastTarget = false;
            Transform h = hud.transform;

            Painel("Cronometro_Fundo", h, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(220f, 80f), new Color(0f, 0f, 0f, 0.55f));
            Text cronometro = Texto("Cronometro", h, "05:00", 54, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(220f, 80f));
            cronometro.fontStyle = FontStyle.Bold;

            Painel("Objetivo_Fundo", h, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(255f, -140f), new Vector2(470f, 240f), new Color(0f, 0f, 0f, 0.55f));
            Text objetivo = Texto("Objetivo", h, "OBJETIVO", 22, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(260f, -145f), new Vector2(440f, 220f));

            Text inventario = Texto("Inventario", h, "Inventário: vazio", 24, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(420f, 50f), new Vector2(800f, 60f));

            Image mira = Painel("Mira", h, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f), Color.white).GetComponent<Image>();
            mira.raycastTarget = false;
            Text dica = Texto("Dica", h, "", 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1000f, 50f));
            dica.color = new Color(1f, 0.9f, 0.4f);
            Text mensagem = Texto("Mensagem", h, "", 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(1300f, 90f));

            // ---- Leitura (bilhete) ----
            GameObject leitura = Painel("PainelLeitura", c, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 580f), new Color(0.93f, 0.9f, 0.78f, 0.97f));
            Text tituloLeitura = Texto("Titulo", leitura.transform, "Bilhete", 40, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(880f, 60f), false);
            tituloLeitura.color = new Color(0.2f, 0.15f, 0.1f);
            tituloLeitura.fontStyle = FontStyle.Bold;
            Text corpoLeitura = Texto("Texto", leitura.transform, "", 27, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(860f, 390f), false);
            corpoLeitura.color = new Color(0.15f, 0.12f, 0.08f);
            Text rodape = Texto("Rodape", leitura.transform, "[E] ou [Esc] para fechar", 22, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 35f), new Vector2(880f, 40f), false);
            rodape.color = new Color(0.35f, 0.3f, 0.25f);

            // ---- Pausa ----
            GameObject pausa = Painel("PainelPausa", c, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.75f));
            Texto("Titulo", pausa.transform, "PAUSADO", 72, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(900f, 110f)).fontStyle = FontStyle.Bold;
            Botao("Botao_Continuar", pausa.transform, "Continuar", new Vector2(0f, 90f), gm.Continuar);
            Botao("Botao_Reiniciar", pausa.transform, "Reiniciar", new Vector2(0f, -5f), gm.Reiniciar);
            Botao("Botao_Menu", pausa.transform, "Menu principal", new Vector2(0f, -100f), gm.VoltarAoMenu);
            Botao("Botao_Sair", pausa.transform, "Sair", new Vector2(0f, -195f), gm.Sair);

            // ---- Fim (vitória/derrota) ----
            GameObject fim = Painel("PainelFim", c, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.85f));
            Text tituloFim = Texto("Titulo", fim.transform, "", 84, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(1200f, 120f));
            tituloFim.fontStyle = FontStyle.Bold;
            Text detalheFim = Texto("Detalhe", fim.transform, "", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 135f), new Vector2(1200f, 120f));
            Botao("Botao_Reiniciar", fim.transform, "Reiniciar", new Vector2(0f, 0f), gm.Reiniciar);
            Botao("Botao_Menu", fim.transform, "Menu principal", new Vector2(0f, -95f), gm.VoltarAoMenu);
            Botao("Botao_Sair", fim.transform, "Sair", new Vector2(0f, -190f), gm.Sair);

            // ---- Menu principal ----
            GameObject menu = Painel("PainelMenu", c, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.06f, 0.92f));
            Text titulo = Texto("Titulo", menu.transform, "ESCAPE ROOM 3D", 96, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1400f, 140f));
            titulo.fontStyle = FontStyle.Bold;
            titulo.color = new Color(1f, 0.85f, 0.35f);
            Texto("Subtitulo", menu.transform, "Encontre os materiais escondidos e saia antes que o tempo acabe.", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 195f), new Vector2(1400f, 60f));
            Botao("Botao_Iniciar", menu.transform, "Iniciar", new Vector2(0f, 60f), gm.IniciarJogo);
            Botao("Botao_Reiniciar", menu.transform, "Reiniciar", new Vector2(0f, -35f), gm.Reiniciar);
            Botao("Botao_Sair", menu.transform, "Sair", new Vector2(0f, -130f), gm.Sair);
            Texto("Controles", menu.transform,
                "WASD / setas: andar    Shift: correr    Mouse: olhar    E: interagir / pegar / soltar    Esc ou P: pausar",
                24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1700f, 50f)).color = new Color(0.8f, 0.8f, 0.85f);
            Texto("Creditos", menu.transform, "UNITRI | Computação Gráfica — Guilherme Aoyagui Ide e Pedro Tanure",
                20, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1700f, 40f)).color = new Color(0.6f, 0.6f, 0.65f);

            Definir(ui, "hud", hud);
            Definir(ui, "textoCronometro", cronometro);
            Definir(ui, "textoObjetivo", objetivo);
            Definir(ui, "textoInventario", inventario);
            Definir(ui, "textoDica", dica);
            Definir(ui, "textoMensagem", mensagem);
            Definir(ui, "painelMenu", menu);
            Definir(ui, "painelPausa", pausa);
            Definir(ui, "painelFim", fim);
            Definir(ui, "textoTituloFim", tituloFim);
            Definir(ui, "textoDetalheFim", detalheFim);
            Definir(ui, "painelLeitura", leitura);
            Definir(ui, "textoTituloLeitura", tituloLeitura);
            Definir(ui, "textoLeitura", corpoLeitura);

            pausa.SetActive(false);
            fim.SetActive(false);
            leitura.SetActive(false);
            return ui;
        }

        private static void CriarEventSystem()
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem));
            InputSystemUIInputModule modulo = es.AddComponent<InputSystemUIInputModule>();
            modulo.AssignDefaultActions();
        }

        private static GameObject Painel(string nome, Transform pai, Vector2 ancoraMin, Vector2 ancoraMax, Vector2 posicao, Vector2 tamanho, Color cor)
        {
            GameObject go = new GameObject(nome, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(pai, false);
            rt.anchorMin = ancoraMin;
            rt.anchorMax = ancoraMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = posicao;
            rt.sizeDelta = tamanho;
            go.GetComponent<Image>().color = cor;
            return go;
        }

        private static Text Texto(string nome, Transform pai, string conteudo, int tamanho, TextAnchor alinhamento,
            Vector2 ancora, Vector2 posicao, Vector2 dimensao, bool contorno = true)
        {
            GameObject go = new GameObject(nome, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(pai, false);
            rt.anchorMin = ancora;
            rt.anchorMax = ancora;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = posicao;
            rt.sizeDelta = dimensao;

            Text t = go.GetComponent<Text>();
            t.font = fonte;
            t.text = conteudo;
            t.fontSize = tamanho;
            t.alignment = alinhamento;
            t.color = Color.white;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            if (contorno)
            {
                Outline o = go.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.85f);
                o.effectDistance = new Vector2(1.5f, -1.5f);
            }

            return t;
        }

        private static void Botao(string nome, Transform pai, string rotulo, Vector2 posicao, UnityAction acao)
        {
            GameObject go = Painel(nome, pai, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), posicao, new Vector2(380f, 76f), new Color(0.16f, 0.2f, 0.28f, 1f));
            Button botao = go.AddComponent<Button>();
            botao.targetGraphic = go.GetComponent<Image>();
            ColorBlock cores = botao.colors;
            cores.highlightedColor = new Color(0.55f, 0.75f, 1f);
            cores.pressedColor = new Color(0.35f, 0.5f, 0.8f);
            botao.colors = cores;
            UnityEventTools.AddPersistentListener(botao.onClick, acao);

            Text t = Texto("Rotulo", go.transform, rotulo, 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380f, 76f));
            t.fontStyle = FontStyle.Bold;
        }

        // ====================================================================
        // Utilitários
        // ====================================================================

        private static GameObject Cubo(string nome, Transform pai, Vector3 posicao, Vector3 escala, Material material,
            bool colisor = true, bool posicaoLocalJaAplicada = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            if (posicaoLocalJaAplicada)
            {
                // Filho de objeto escalado: escala relativa ao pai.
                go.transform.SetParent(pai, false);
                go.transform.position = posicao;
                go.transform.localScale = escala;
            }
            else
            {
                go.transform.SetParent(pai, true);
                go.transform.position = posicao;
                go.transform.localScale = escala;
            }

            if (material != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = material;
            }

            if (!colisor)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            return go;
        }

        private static void Texto3D(string nome, Transform pai, string texto, Vector3 posicao, float rotacaoY, float tamanho, Color cor)
        {
            GameObject go = new GameObject(nome);
            go.transform.SetParent(pai, true);
            go.transform.SetPositionAndRotation(posicao, Quaternion.Euler(0f, rotacaoY, 0f));
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = texto;
            tm.font = fonte;
            tm.fontSize = 64;
            tm.characterSize = tamanho;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = cor;
            go.GetComponent<MeshRenderer>().sharedMaterial = fonte.material;
        }

        private static void Definir(Object alvo, string campo, object valor)
        {
            SerializedObject so = new SerializedObject(alvo);
            SerializedProperty p = so.FindProperty(campo);
            if (p == null)
            {
                Debug.LogError($"[Escape Room] Campo '{campo}' não encontrado em {alvo.GetType().Name}.");
                return;
            }

            switch (valor)
            {
                case Object o:
                    p.objectReferenceValue = o;
                    break;
                case string s:
                    p.stringValue = s;
                    break;
                case float f:
                    p.floatValue = f;
                    break;
                case bool b:
                    p.boolValue = b;
                    break;
                case Color cor:
                    p.colorValue = cor;
                    break;
                case Object[] lista:
                    p.arraySize = lista.Length;
                    for (int i = 0; i < lista.Length; i++)
                    {
                        p.GetArrayElementAtIndex(i).objectReferenceValue = lista[i];
                    }

                    break;
                default:
                    Debug.LogError($"[Escape Room] Tipo não suportado para '{campo}'.");
                    break;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void GarantirPasta(string caminho)
        {
            if (AssetDatabase.IsValidFolder(caminho))
            {
                return;
            }

            string pai = Path.GetDirectoryName(caminho)?.Replace('\\', '/');
            string nome = Path.GetFileName(caminho);
            if (!string.IsNullOrEmpty(pai) && !AssetDatabase.IsValidFolder(pai))
            {
                GarantirPasta(pai);
            }

            AssetDatabase.CreateFolder(pai, nome);
        }

        private static void AdicionarCenaAoBuild()
        {
            List<EditorBuildSettingsScene> cenas = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(CaminhoCena, true)
            };

            foreach (EditorBuildSettingsScene existente in EditorBuildSettings.scenes)
            {
                // Mantém as cenas existentes; descarta só a própria cena (já incluída) e entradas cujo arquivo não existe.
                if (existente.path == CaminhoCena || !File.Exists(existente.path))
                {
                    continue;
                }

                cenas.Add(existente);
            }

            EditorBuildSettings.scenes = cenas.ToArray();
        }
    }
}
