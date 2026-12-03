using UnityEngine;

namespace EscapeRoom
{
    public class Armario : Interagivel
    {
        [SerializeField] private string idChave = IdsItens.Chave;
        [SerializeField] private Dobradica porta;
        [SerializeField] private bool consumirChave = true;

        public bool Aberto { get; private set; }

        public override bool PodeInteragir => base.PodeInteragir && !Aberto;

        public override string ObterDica(InteracaoJogador jogador)
        {
            return "Abrir armário";
        }

        public override void Interagir(InteracaoJogador jogador)
        {
            if (Aberto || jogador == null)
            {
                return;
            }

            Inventario inventario = jogador.Inventario;
            if (inventario == null || !inventario.Possui(idChave))
            {
                jogador.Mensagem("Trancado. A fechadura pede uma chave pequena.");
                return;
            }

            Aberto = true;
            if (consumirChave)
            {
                inventario.Remover(idChave);
            }

            if (porta != null)
            {
                porta.Abrir();
            }

            jogador.Mensagem("A chave serviu! O armário abriu.");
            AtualizarObjetivo();
        }
    }
}
