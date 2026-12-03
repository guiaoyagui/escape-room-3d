using UnityEngine;

namespace EscapeRoom
{
    public class PainelPorta : Interagivel
    {
        [SerializeField] private string idCartao = IdsItens.Cartao;
        [SerializeField] private QuadroEnergia quadroEnergia;
        [SerializeField] private Dobradica porta;

        [Header("Indicador")]
        [SerializeField] private Renderer indicador;
        [SerializeField] private Material materialSemEnergia;
        [SerializeField] private Material materialAguardando;
        [SerializeField] private Material materialLiberado;

        public bool Liberado { get; private set; }

        public override bool PodeInteragir => base.PodeInteragir && !Liberado;

        private void Start()
        {
            if (quadroEnergia != null)
            {
                quadroEnergia.EnergiaMudou += AtualizarIndicador;
            }

            AtualizarIndicador();
        }

        private void OnDestroy()
        {
            if (quadroEnergia != null)
            {
                quadroEnergia.EnergiaMudou -= AtualizarIndicador;
            }
        }

        public override string ObterDica(InteracaoJogador jogador)
        {
            return "Usar leitor de cartão da porta";
        }

        public override void Interagir(InteracaoJogador jogador)
        {
            if (Liberado || jogador == null)
            {
                return;
            }

            if (quadroEnergia == null || !quadroEnergia.EnergiaLigada)
            {
                jogador.Mensagem("O leitor está apagado. Parece que falta energia.");
                return;
            }

            Inventario inventario = jogador.Inventario;
            if (inventario == null || !inventario.Possui(idCartao))
            {
                jogador.Mensagem("ACESSO NEGADO: aproxime um cartão de acesso.");
                return;
            }

            Liberado = true;
            inventario.Remover(idCartao);
            if (porta != null)
            {
                porta.Abrir();
            }

            AtualizarIndicador();
            jogador.Mensagem("ACESSO LIBERADO! A porta abriu. Saia da sala!");
            AtualizarObjetivo();
        }

        private void AtualizarIndicador()
        {
            if (indicador == null)
            {
                return;
            }

            Material material = materialSemEnergia;
            if (Liberado)
            {
                material = materialLiberado;
            }
            else if (quadroEnergia != null && quadroEnergia.EnergiaLigada)
            {
                material = materialAguardando;
            }

            if (material != null)
            {
                indicador.sharedMaterial = material;
            }
        }
    }
}
