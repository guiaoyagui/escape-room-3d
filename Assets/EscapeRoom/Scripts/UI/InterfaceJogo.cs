using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom
{
    /// <summary>HUD (cronômetro, objetivo, inventário, dica de interação, mensagens) e painéis de menu.</summary>
    public class InterfaceJogo : MonoBehaviour
    {
        [Header("HUD")]
        [SerializeField] private GameObject hud;
        [SerializeField] private Text textoCronometro;
        [SerializeField] private Text textoObjetivo;
        [SerializeField] private Text textoInventario;
        [SerializeField] private Text textoDica;
        [SerializeField] private Text textoMensagem;
        [SerializeField] private Color corCronometro = Color.white;
        [SerializeField] private Color corCronometroAlerta = new Color(1f, 0.35f, 0.3f);
        [SerializeField, Min(0f)] private float segundosAlerta = 60f;

        [Header("Painéis")]
        [SerializeField] private GameObject painelMenu;
        [SerializeField] private GameObject painelPausa;
        [SerializeField] private GameObject painelFim;
        [SerializeField] private Text textoTituloFim;
        [SerializeField] private Text textoDetalheFim;
        [SerializeField] private GameObject painelLeitura;
        [SerializeField] private Text textoTituloLeitura;
        [SerializeField] private Text textoLeitura;

        private float fimMensagem;

        public bool LeituraAberta => painelLeitura != null && painelLeitura.activeSelf;

        private void Awake()
        {
            if (textoMensagem != null) textoMensagem.text = "";
            if (textoDica != null) textoDica.text = "";
            FecharLeitura();
        }

        private void Update()
        {
            if (textoMensagem != null && textoMensagem.text.Length > 0 && Time.unscaledTime > fimMensagem)
            {
                textoMensagem.text = "";
            }
        }

        public void MostrarEstado(EstadoJogo estado)
        {
            bool emPartida = estado == EstadoJogo.Jogando || estado == EstadoJogo.Pausado;
            Ativar(hud, emPartida);
            Ativar(painelMenu, estado == EstadoJogo.Menu);
            Ativar(painelPausa, estado == EstadoJogo.Pausado);
            Ativar(painelFim, estado == EstadoJogo.Vitoria || estado == EstadoJogo.Derrota);

            if (estado != EstadoJogo.Jogando)
            {
                MostrarDica(null);
            }

            if (!emPartida)
            {
                FecharLeitura();
            }
        }

        public void AtualizarCronometro(float restante, float limite)
        {
            if (textoCronometro == null)
            {
                return;
            }

            textoCronometro.text = GerenciadorJogo.FormatarTempo(restante);
            textoCronometro.color = restante <= segundosAlerta ? corCronometroAlerta : corCronometro;
        }

        public void AtualizarObjetivo(string texto)
        {
            if (textoObjetivo != null) textoObjetivo.text = texto;
        }

        public void AtualizarInventario(string texto)
        {
            if (textoInventario != null) textoInventario.text = texto;
        }

        public void MostrarDica(string texto)
        {
            if (textoDica != null) textoDica.text = texto ?? "";
        }

        public void MostrarMensagem(string texto, float duracao = 3.5f)
        {
            if (textoMensagem == null)
            {
                return;
            }

            textoMensagem.text = texto;
            fimMensagem = Time.unscaledTime + duracao;
        }

        public void MostrarLeitura(string titulo, string texto)
        {
            if (painelLeitura == null)
            {
                MostrarMensagem(texto, 8f);
                return;
            }

            if (textoTituloLeitura != null) textoTituloLeitura.text = titulo;
            if (textoLeitura != null) textoLeitura.text = texto;
            painelLeitura.SetActive(true);
        }

        public void FecharLeitura()
        {
            Ativar(painelLeitura, false);
        }

        public void MostrarFim(bool vitoria, string detalhe)
        {
            if (textoTituloFim != null)
            {
                textoTituloFim.text = vitoria ? "VOCÊ ESCAPOU!" : "TEMPO ESGOTADO";
                textoTituloFim.color = vitoria ? new Color(0.5f, 1f, 0.55f) : new Color(1f, 0.4f, 0.35f);
            }

            if (textoDetalheFim != null) textoDetalheFim.text = detalhe;
        }

        private static void Ativar(GameObject alvo, bool ativo)
        {
            if (alvo != null && alvo.activeSelf != ativo)
            {
                alvo.SetActive(ativo);
            }
        }
    }
}
