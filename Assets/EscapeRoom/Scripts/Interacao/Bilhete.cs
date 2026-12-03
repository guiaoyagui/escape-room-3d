using UnityEngine;

namespace EscapeRoom
{
    /// <summary>Pista em texto, aberta em um painel de leitura (fecha com E ou Esc).</summary>
    public class Bilhete : Interagivel
    {
        [SerializeField] private string titulo = "Bilhete";
        [SerializeField, TextArea(4, 14)] private string texto = "";

        public bool FoiLido { get; private set; }

        public override string ObterDica(InteracaoJogador jogador)
        {
            return "Ler " + titulo.ToLowerInvariant();
        }

        public override void Interagir(InteracaoJogador jogador)
        {
            GerenciadorJogo gm = GerenciadorJogo.Instancia;
            if (gm != null && gm.Interface != null)
            {
                FoiLido = true;
                gm.Interface.MostrarLeitura(titulo, texto);
            }
        }
    }
}
