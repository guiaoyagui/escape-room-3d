using UnityEngine;

namespace EscapeRoom
{
    /// <summary>A folha da porta de saída: só explica que é preciso usar o painel ao lado.</summary>
    public class PortaSaida : Interagivel
    {
        [SerializeField] private PainelPorta painel;

        public override bool PodeInteragir => base.PodeInteragir && (painel == null || !painel.Liberado);

        public override string ObterDica(InteracaoJogador jogador)
        {
            return "Abrir porta";
        }

        public override void Interagir(InteracaoJogador jogador)
        {
            if (jogador != null)
            {
                jogador.Mensagem("Trancada eletronicamente. Use o leitor de cartão ao lado da porta.");
            }
        }
    }
}
