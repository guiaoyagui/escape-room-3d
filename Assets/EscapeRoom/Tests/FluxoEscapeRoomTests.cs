using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EscapeRoom.Tests
{
    /// <summary>
    /// Testes PlayMode do fluxo completo. Rode pelo Test Runner (Window > General > Test Runner > PlayMode)
    /// depois de montar a cena pelo menu "Escape Room > Montar cena do Escape Room".
    /// </summary>
    public class FluxoEscapeRoomTests
    {
        private const string CaminhoCena = "Assets/EscapeRoom/Scenes/EscapeRoom.unity";

        private GerenciadorJogo gm;
        private InteracaoJogador interacao;
        private Inventario inventario;

        private IEnumerator CarregarCena()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                CaminhoCena, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("EscapeRoom");
#endif
            yield return null;
            yield return null;
            PegarReferencias();
        }

        private void PegarReferencias()
        {
            gm = GerenciadorJogo.Instancia;
            Assert.IsNotNull(gm, "GerenciadorJogo não encontrado na cena.");
            interacao = gm.Interacao;
            inventario = gm.Inventario;
            Assert.IsNotNull(interacao, "Referência de InteracaoJogador faltando no GerenciadorJogo.");
            Assert.IsNotNull(inventario, "Referência de Inventario faltando no GerenciadorJogo.");
            Assert.IsNotNull(gm.Interface, "Referência de InterfaceJogo faltando no GerenciadorJogo.");
            Assert.IsNotNull(gm.Jogador, "Referência de ControleJogador faltando no GerenciadorJogo.");
        }

        private static T Achar<T>(string nome) where T : Component
        {
            GameObject go = GameObject.Find(nome);
            Assert.IsNotNull(go, $"Objeto '{nome}' não encontrado.");
            T componente = go.GetComponent<T>();
            Assert.IsNotNull(componente, $"'{nome}' não tem {typeof(T).Name}.");
            return componente;
        }

        private static IEnumerator EsperarFisica(int passos = 5)
        {
            for (int i = 0; i < passos; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        private static bool RaioAcerta(Vector3 origem, Vector3 destino, GameObject esperado)
        {
            Vector3 direcao = destino - origem;
            return Physics.Raycast(origem, direcao.normalized, out RaycastHit hit, direcao.magnitude + 0.5f,
                       Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                   && hit.collider.gameObject == esperado;
        }

        [TearDown]
        public void Limpar()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Inicia_NoMenu_ComCronometroCheioEJogoParado()
        {
            yield return CarregarCena();

            Assert.AreEqual(EstadoJogo.Menu, gm.Estado);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(gm.TempoLimite, gm.TempoRestante, 0.001f);
            Assert.IsFalse(gm.Jogador.ControleAtivo, "Jogador não deve andar no menu.");

            gm.IniciarJogo();
            yield return null;
            Assert.AreEqual(EstadoJogo.Jogando, gm.Estado);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(gm.Jogador.ControleAtivo);

            gm.Pausar();
            float tempo = gm.TempoRestante;
            yield return null;
            yield return null;
            Assert.AreEqual(EstadoJogo.Pausado, gm.Estado);
            Assert.AreEqual(tempo, gm.TempoRestante, 0.0001f, "Cronômetro deve parar na pausa.");
            gm.Continuar();
            Assert.AreEqual(EstadoJogo.Jogando, gm.Estado);
        }

        [UnityTest]
        public IEnumerator FluxoCompleto_ComTentativasErradasForaDeOrdem_TerminaEmVitoria()
        {
            yield return CarregarCena();
            gm.IniciarJogo();
            yield return null;

            PainelPorta painel = Achar<PainelPorta>("PainelPorta");
            Armario armario = Achar<Armario>("Armario");
            QuadroEnergia quadro = Achar<QuadroEnergia>("QuadroEnergia");
            PortaSaida porta = Achar<PortaSaida>("PortaSaida");
            ItemColetavel chave = Achar<ItemColetavel>("Item_Chave");
            ItemColetavel fusivel = Achar<ItemColetavel>("Item_Fusivel");
            ItemColetavel cartao = Achar<ItemColetavel>("Item_Cartao");
            ObjetoMovel caixote = Achar<ObjetoMovel>("Caixote");
            ObjetoMovel quadroParede = Achar<ObjetoMovel>("QuadroParede");
            Dobradica dobradicaPorta = Achar<Dobradica>("PortaSaida_Dobradica");

            // --- Tentativas inválidas (fora de ordem): nada muda ---
            interacao.InteragirCom(porta);
            interacao.InteragirCom(painel);
            interacao.InteragirCom(armario);
            interacao.InteragirCom(quadro);
            Assert.IsFalse(painel.Liberado, "Porta não pode liberar sem energia e cartão.");
            Assert.IsFalse(dobradicaPorta.Aberta);
            Assert.IsFalse(armario.Aberto, "Armário não pode abrir sem chave.");
            Assert.IsFalse(quadro.EnergiaLigada, "Energia não pode ligar sem fusível.");
            Assert.AreEqual(0, inventario.Itens.Count);

            // --- Itens escondidos não são alcançáveis pelo raio antes de mover os objetos ---
            Vector3 acimaDaChave = chave.transform.position + new Vector3(0.7f, 1.5f, -0.7f);
            Assert.IsFalse(RaioAcerta(acimaDaChave, chave.transform.position, chave.gameObject),
                "A chave deveria estar escondida pelo caixote.");
            Vector3 frenteDoCartao = cartao.transform.position + new Vector3(0.3f, 0.1f, 1.2f);
            Assert.IsFalse(RaioAcerta(frenteDoCartao, cartao.transform.position, cartao.gameObject),
                "O cartão deveria estar escondido pelo quadro.");

            // --- Puzzle 1: mover o caixote e pegar a chave ---
            interacao.InteragirCom(caixote);
            Assert.AreSame(caixote, interacao.ObjetoSegurado);
            yield return EsperarFisica(20);
            Assert.IsTrue(interacao.TentarSoltar(), "Deveria haver espaço para soltar o caixote.");
            yield return EsperarFisica(30);
            Assert.IsTrue(RaioAcerta(acimaDaChave, chave.transform.position, chave.gameObject),
                "Depois de mover o caixote a chave deveria ficar visível.");

            interacao.InteragirCom(chave);
            interacao.InteragirCom(chave); // repetido: não duplica
            Assert.IsTrue(inventario.Possui(IdsItens.Chave));
            Assert.AreEqual(1, inventario.Itens.Count);
            Assert.IsFalse(chave.gameObject.activeSelf);

            // --- Puzzle 2: abrir o armário com a chave e pegar o fusível ---
            interacao.InteragirCom(armario);
            Assert.IsTrue(armario.Aberto);
            Assert.IsFalse(inventario.Possui(IdsItens.Chave), "A chave é consumida ao abrir o armário.");
            interacao.InteragirCom(armario); // repetido: sem efeito
            Assert.IsTrue(armario.Aberto);

            interacao.InteragirCom(fusivel);
            Assert.IsTrue(inventario.Possui(IdsItens.Fusivel));

            // Porta ainda trancada: tem fusível no bolso, mas sem energia e sem cartão.
            interacao.InteragirCom(painel);
            Assert.IsFalse(painel.Liberado);

            // --- Puzzle 3: instalar o fusível ---
            interacao.InteragirCom(quadro);
            Assert.IsTrue(quadro.EnergiaLigada);
            Assert.IsFalse(inventario.Possui(IdsItens.Fusivel));
            interacao.InteragirCom(quadro); // repetido: sem efeito
            Assert.IsTrue(quadro.EnergiaLigada);

            // Energia sem cartão: continua trancada.
            interacao.InteragirCom(painel);
            Assert.IsFalse(painel.Liberado, "Sem cartão a porta deve continuar trancada.");

            // --- Puzzle 4: mover o quadro e pegar o cartão ---
            interacao.InteragirCom(quadroParede);
            Assert.AreSame(quadroParede, interacao.ObjetoSegurado);
            yield return EsperarFisica(20);
            Assert.IsTrue(interacao.TentarSoltar());
            yield return EsperarFisica(10);
            Assert.IsTrue(RaioAcerta(frenteDoCartao, cartao.transform.position, cartao.gameObject),
                "Depois de mover o quadro o cartão deveria ficar visível.");
            interacao.InteragirCom(cartao);
            Assert.IsTrue(inventario.Possui(IdsItens.Cartao));

            // --- Porta: energia + cartão ---
            interacao.InteragirCom(painel);
            Assert.IsTrue(painel.Liberado);
            Assert.IsTrue(dobradicaPorta.Aberta);
            Assert.AreEqual(5, gm.ContarEtapasConcluidas());
            yield return new WaitForSeconds(1.5f); // animação da porta

            // --- Saída ---
            Assert.AreEqual(EstadoJogo.Jogando, gm.Estado);
            gm.Jogador.Teleportar(new Vector3(0f, 0.1f, 6.3f), 0f);
            // A vitória zera o timeScale; espera por quadros (não por FixedUpdate) para não travar.
            for (int i = 0; i < 30 && gm.Estado == EstadoJogo.Jogando; i++)
            {
                yield return null;
            }
            Assert.AreEqual(EstadoJogo.Vitoria, gm.Estado, "Entrar na área de saída deve vencer a partida.");
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator PortaFechada_BloqueiaPassagemParaSaida()
        {
            yield return CarregarCena();
            gm.IniciarJogo();
            yield return null;

            // Encostado na porta fechada, tentar atravessar com o CharacterController.
            gm.Jogador.Teleportar(new Vector3(0f, 0.05f, 3.4f), 0f);
            yield return null;
            CharacterController cc = gm.Jogador.Controller;
            for (int i = 0; i < 60; i++)
            {
                cc.Move(Vector3.forward * 0.1f);
                yield return null;
            }

            Assert.Less(gm.Jogador.transform.position.z, 4.0f, "A porta fechada deve colidir com o jogador.");
            Assert.AreEqual(EstadoJogo.Jogando, gm.Estado);
        }

        [UnityTest]
        public IEnumerator CronometroZerado_CausaDerrota()
        {
            yield return CarregarCena();
            gm.IniciarJogo();
            yield return null;

            gm.DefinirTempoRestante(0.05f);
            // Tempo real: depois da derrota o timeScale vai a zero.
            yield return new WaitForSecondsRealtime(0.3f);
            yield return null;

            Assert.AreEqual(EstadoJogo.Derrota, gm.Estado);
            Assert.AreEqual(0f, gm.TempoRestante);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsFalse(gm.Jogador.ControleAtivo);

            gm.Vitoria(); // depois da derrota não pode virar vitória
            Assert.AreEqual(EstadoJogo.Derrota, gm.Estado);
        }

        [UnityTest]
        public IEnumerator Reiniciar_RestauraPortasItensELuzes()
        {
            yield return CarregarCena();
            gm.IniciarJogo();
            yield return null;

            interacao.InteragirCom(Achar<ItemColetavel>("Item_Chave"));
            interacao.InteragirCom(Achar<Armario>("Armario"));
            interacao.InteragirCom(Achar<ItemColetavel>("Item_Fusivel"));
            interacao.InteragirCom(Achar<QuadroEnergia>("QuadroEnergia"));
            Assert.IsTrue(Achar<QuadroEnergia>("QuadroEnergia").EnergiaLigada);
            gm.DefinirTempoRestante(30f);

            GerenciadorJogo antigo = gm;
            gm.Reiniciar();
            yield return null;
            yield return null;
            yield return null;
            PegarReferencias();

            Assert.AreNotSame(antigo, gm, "A cena deveria ter sido recarregada.");
            Assert.AreEqual(EstadoJogo.Jogando, gm.Estado, "Reiniciar começa a partida direto, sem menu.");
            Assert.AreEqual(gm.TempoLimite, gm.TempoRestante, 0.1f);
            Assert.AreEqual(0, inventario.Itens.Count);
            Assert.IsFalse(Achar<Armario>("Armario").Aberto);
            Assert.IsFalse(Achar<QuadroEnergia>("QuadroEnergia").EnergiaLigada);
            Assert.IsFalse(Achar<PainelPorta>("PainelPorta").Liberado);
            Assert.IsTrue(Achar<ItemColetavel>("Item_Chave").gameObject.activeSelf);

            gm.VoltarAoMenu();
            yield return null;
            yield return null;
            yield return null;
            PegarReferencias();
            Assert.AreEqual(EstadoJogo.Menu, gm.Estado, "Menu principal recarrega a cena e mostra o menu.");
        }
    }
}
