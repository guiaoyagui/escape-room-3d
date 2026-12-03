using UnityEngine;
using UnityEngine.InputSystem;

namespace EscapeRoom
{
    /// <summary>
    /// Lança um raio a partir da câmera, mostra "[E] ação" quando há algo interagível
    /// e executa a interação ao apertar E. Também controla o objeto que está sendo carregado.
    /// </summary>
    public class InteracaoJogador : MonoBehaviour
    {
        [SerializeField] private ControleJogador controle;
        [SerializeField] private Transform cameraJogador;
        [SerializeField, Min(0.5f)] private float alcance = 2.6f;
        [SerializeField, Min(0.5f)] private float distanciaSegurar = 1.5f;
        [SerializeField] private LayerMask camadas = Physics.DefaultRaycastLayers;

        public bool Ativa { get; set; }
        public Interagivel AlvoAtual { get; private set; }
        public ObjetoMovel ObjetoSegurado { get; private set; }
        public Transform CameraJogador => cameraJogador;
        public float DistanciaSegurar => distanciaSegurar;
        public Collider ColisorJogador => controle != null ? controle.Controller : null;

        public Inventario Inventario
        {
            get
            {
                GerenciadorJogo gm = GerenciadorJogo.Instancia;
                return gm != null ? gm.Inventario : null;
            }
        }

        private void Awake()
        {
            if (controle == null)
            {
                controle = GetComponent<ControleJogador>();
            }

            if (cameraJogador == null && controle != null)
            {
                cameraJogador = controle.CameraJogador;
            }
        }

        private void Update()
        {
            InterfaceJogo ui = GerenciadorJogo.Instancia != null ? GerenciadorJogo.Instancia.Interface : null;

            if (!Ativa)
            {
                AlvoAtual = null;
                return;
            }

            Keyboard teclado = Keyboard.current;
            bool apertouE = teclado != null && teclado.eKey.wasPressedThisFrame;

            if (ui != null && ui.LeituraAberta)
            {
                ui.MostrarDica(null);
                if (apertouE)
                {
                    ui.FecharLeitura();
                }

                return;
            }

            if (ObjetoSegurado != null)
            {
                AlvoAtual = null;
                if (ui != null)
                {
                    ui.MostrarDica("[E] Soltar " + ObjetoSegurado.Nome);
                }

                if (apertouE)
                {
                    TentarSoltar();
                }

                return;
            }

            AlvoAtual = ProcurarAlvo();
            if (ui != null)
            {
                ui.MostrarDica(AlvoAtual != null ? "[E] " + AlvoAtual.ObterDica(this) : null);
            }

            if (apertouE && AlvoAtual != null)
            {
                InteragirCom(AlvoAtual);
            }
        }

        private Interagivel ProcurarAlvo()
        {
            if (cameraJogador == null)
            {
                return null;
            }

            if (Physics.Raycast(cameraJogador.position, cameraJogador.forward, out RaycastHit hit, alcance,
                    camadas, QueryTriggerInteraction.Ignore))
            {
                Interagivel alvo = hit.collider.GetComponentInParent<Interagivel>();
                if (alvo != null && alvo.PodeInteragir)
                {
                    return alvo;
                }
            }

            return null;
        }

        /// <summary>Executa a interação (o raio já validou que o alvo está visível).</summary>
        public void InteragirCom(Interagivel alvo)
        {
            if (alvo != null && alvo.PodeInteragir)
            {
                alvo.Interagir(this);
            }
        }

        public void ComecarASegurar(ObjetoMovel objeto)
        {
            ObjetoSegurado = objeto;
        }

        public bool TentarSoltar()
        {
            if (ObjetoSegurado == null)
            {
                return false;
            }

            if (!ObjetoSegurado.TentarSoltar())
            {
                return false;
            }

            ObjetoSegurado = null;
            return true;
        }

        public void Mensagem(string texto)
        {
            if (GerenciadorJogo.Instancia != null)
            {
                GerenciadorJogo.Instancia.MostrarMensagem(texto);
            }
        }
    }
}
