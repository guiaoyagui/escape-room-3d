using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EscapeRoom
{
    public enum EstadoJogo
    {
        Menu,
        Jogando,
        Pausado,
        Vitoria,
        Derrota
    }

    [DefaultExecutionOrder(-100)]
    public class GerenciadorJogo : MonoBehaviour
    {
        public static GerenciadorJogo Instancia { get; private set; }

        // Ao reiniciar, a cena abre direto no jogo. Ao voltar ao menu, ela abre no menu.
        private static bool iniciarAoCarregar;

        [Header("Regras da partida")]
        [Tooltip("Tempo total para escapar, em segundos.")]
        [SerializeField, Min(10f)] private float tempoLimiteSegundos = 300f;

        [Header("Referências da cena")]
        [SerializeField] private InterfaceJogo interfaceJogo;
        [SerializeField] private ControleJogador jogador;
        [SerializeField] private InteracaoJogador interacao;
        [SerializeField] private Inventario inventario;

        [Header("Etapas acompanhadas no objetivo")]
        [SerializeField] private Armario armario;
        [SerializeField] private QuadroEnergia quadroEnergia;
        [SerializeField] private PainelPorta painelPorta;

        public EstadoJogo Estado { get; private set; } = EstadoJogo.Menu;
        public float TempoRestante { get; private set; }
        public float TempoLimite => tempoLimiteSegundos;
        public Inventario Inventario => inventario;
        public InterfaceJogo Interface => interfaceJogo;
        public ControleJogador Jogador => jogador;
        public InteracaoJogador Interacao => interacao;

        public event Action<EstadoJogo> EstadoMudou;

        private void Awake()
        {
            Instancia = this;
            Time.timeScale = 1f;
            TempoRestante = tempoLimiteSegundos;
            if (inventario != null)
            {
                inventario.Mudou += AtualizarObjetivo;
            }
        }

        private void OnDestroy()
        {
            if (inventario != null)
            {
                inventario.Mudou -= AtualizarObjetivo;
            }

            if (Instancia == this)
            {
                Instancia = null;
            }
        }

        private void Start()
        {
            AtualizarObjetivo();
            if (interfaceJogo != null)
            {
                interfaceJogo.AtualizarCronometro(TempoRestante, tempoLimiteSegundos);
            }

            if (iniciarAoCarregar)
            {
                iniciarAoCarregar = false;
                IniciarJogo();
            }
            else
            {
                MudarEstado(EstadoJogo.Menu);
            }
        }

        private void Update()
        {
            Keyboard teclado = Keyboard.current;
            bool pausaPressionada = teclado != null &&
                                    (teclado.escapeKey.wasPressedThisFrame || teclado.pKey.wasPressedThisFrame);

            if (Estado == EstadoJogo.Pausado)
            {
                if (pausaPressionada)
                {
                    Continuar();
                }

                return;
            }

            if (Estado != EstadoJogo.Jogando)
            {
                return;
            }

            if (pausaPressionada)
            {
                if (interfaceJogo != null && interfaceJogo.LeituraAberta)
                {
                    interfaceJogo.FecharLeitura();
                }
                else
                {
                    Pausar();
                    return;
                }
            }

            TempoRestante = Mathf.Max(0f, TempoRestante - Time.deltaTime);
            if (interfaceJogo != null)
            {
                interfaceJogo.AtualizarCronometro(TempoRestante, tempoLimiteSegundos);
            }

            if (TempoRestante <= 0f)
            {
                Derrota();
            }
        }

        // Os botões chamam estes métodos pelo Inspector.

        public void IniciarJogo()
        {
            if (Estado == EstadoJogo.Jogando)
            {
                return;
            }

            TempoRestante = tempoLimiteSegundos;
            MudarEstado(EstadoJogo.Jogando);
            MostrarMensagem("Você está trancado. Leia o bilhete na mesa e encontre a saída.", 5f);
        }

        public void Pausar()
        {
            if (Estado == EstadoJogo.Jogando)
            {
                MudarEstado(EstadoJogo.Pausado);
            }
        }

        public void Continuar()
        {
            if (Estado == EstadoJogo.Pausado)
            {
                MudarEstado(EstadoJogo.Jogando);
            }
        }

        public void Reiniciar()
        {
            iniciarAoCarregar = true;
            RecarregarCena();
        }

        public void VoltarAoMenu()
        {
            iniciarAoCarregar = false;
            RecarregarCena();
        }

        public void Sair()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Vitoria()
        {
            if (Estado != EstadoJogo.Jogando)
            {
                return;
            }

            MudarEstado(EstadoJogo.Vitoria);
            if (interfaceJogo != null)
            {
                float usado = tempoLimiteSegundos - TempoRestante;
                interfaceJogo.MostrarFim(true,
                    $"Você escapou em {FormatarTempo(usado)}.\nTempo restante: {FormatarTempo(TempoRestante)}.");
            }
        }

        public void Derrota()
        {
            if (Estado != EstadoJogo.Jogando)
            {
                return;
            }

            TempoRestante = 0f;
            MudarEstado(EstadoJogo.Derrota);
            if (interfaceJogo != null)
            {
                interfaceJogo.MostrarFim(false,
                    $"O tempo acabou antes de você sair.\nEtapas concluídas: {ContarEtapasConcluidas()} de 5.");
            }
        }

        /// <summary>Usado por testes e para demonstração rápida da derrota.</summary>
        public void DefinirTempoRestante(float segundos)
        {
            TempoRestante = Mathf.Clamp(segundos, 0f, tempoLimiteSegundos);
        }

        public void MostrarMensagem(string texto, float duracao = 3.5f)
        {
            if (interfaceJogo != null)
            {
                interfaceJogo.MostrarMensagem(texto, duracao);
            }
        }

        public void AtualizarObjetivo()
        {
            if (interfaceJogo == null)
            {
                return;
            }

            string texto = "OBJETIVO\nEscape da sala antes que o tempo acabe.\n\n";
            foreach (var etapa in ObterEtapas())
            {
                texto += Linha(etapa.Concluida, etapa.Texto);
            }

            interfaceJogo.AtualizarObjetivo(texto);
            interfaceJogo.AtualizarInventario("Inventário: " +
                                              (inventario != null ? inventario.Descricao() : "vazio"));
        }

        public int ContarEtapasConcluidas()
        {
            int total = 0;
            foreach (var etapa in ObterEtapas())
            {
                if (etapa.Concluida)
                {
                    total++;
                }
            }

            return total;
        }

        public static string FormatarTempo(float segundos)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, segundos));
            return $"{total / 60:00}:{total % 60:00}";
        }

        private (bool Concluida, string Texto)[] ObterEtapas()
        {
            bool Possui(string id) => inventario != null && inventario.Possui(id);
            bool armarioAberto = armario != null && armario.Aberto;
            bool energiaLigada = quadroEnergia != null && quadroEnergia.EnergiaLigada;
            bool portaLiberada = painelPorta != null && painelPorta.Liberado;

            // A etapa continua marcada depois que o item é usado.
            return new[]
            {
                (Possui(IdsItens.Chave) || armarioAberto, "Encontrar a chave do armário"),
                (Possui(IdsItens.Fusivel) || energiaLigada, "Pegar o fusível reserva"),
                (energiaLigada, "Restaurar a energia"),
                (Possui(IdsItens.Cartao) || portaLiberada, "Encontrar o cartão de acesso"),
                (portaLiberada, "Liberar a porta e sair")
            };
        }

        private static string Linha(bool feito, string texto)
        {
            return feito ? $"<color=#7CFC8A>[X] {texto}</color>\n" : $"[  ] {texto}\n";
        }

        private void MudarEstado(EstadoJogo novo)
        {
            Estado = novo;
            bool jogando = novo == EstadoJogo.Jogando;

            Time.timeScale = jogando ? 1f : 0f;
            Cursor.lockState = jogando ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !jogando;

            if (jogador != null)
            {
                jogador.ControleAtivo = jogando;
            }

            if (interacao != null)
            {
                interacao.Ativa = jogando;
            }

            if (interfaceJogo != null)
            {
                interfaceJogo.MostrarEstado(novo);
            }

            EstadoMudou?.Invoke(novo);
        }

        private void RecarregarCena()
        {
            Time.timeScale = 1f;
            Scene cena = gameObject.scene;
            if (cena.buildIndex >= 0)
            {
                SceneManager.LoadScene(cena.buildIndex);
                return;
            }

#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                cena.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(cena.name);
#endif
        }
    }
}
