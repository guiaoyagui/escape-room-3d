using UnityEngine;

namespace EscapeRoom
{
    public class ItemColetavel : Interagivel
    {
        [SerializeField] private string idItem = IdsItens.Chave;
        [SerializeField] private string nomeItem = "Item";
        [SerializeField, TextArea] private string mensagemAoColetar = "";

        public string IdItem => idItem;
        public bool Coletado { get; private set; }

        public override bool PodeInteragir => base.PodeInteragir && !Coletado;

        public override string ObterDica(InteracaoJogador jogador)
        {
            return "Pegar " + nomeItem.ToLowerInvariant();
        }

        public override void Interagir(InteracaoJogador jogador)
        {
            if (Coletado || jogador == null)
            {
                return;
            }

            Inventario inventario = jogador.Inventario;
            if (inventario == null)
            {
                return;
            }

            bool adicionou = inventario.Adicionar(idItem, nomeItem);
            Coletado = true;
            gameObject.SetActive(false);

            if (adicionou)
            {
                string mensagem = string.IsNullOrEmpty(mensagemAoColetar)
                    ? "Você pegou: " + nomeItem
                    : mensagemAoColetar;
                jogador.Mensagem(mensagem);
            }
            else
            {
                jogador.Mensagem("Você já tem " + nomeItem.ToLowerInvariant() + ".");
            }

            AtualizarObjetivo();
        }
    }
}
