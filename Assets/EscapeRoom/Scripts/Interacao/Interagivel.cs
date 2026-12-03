using UnityEngine;

namespace EscapeRoom
{
    /// <summary>Base de tudo que o jogador pode usar com a tecla E.</summary>
    public abstract class Interagivel : MonoBehaviour
    {
        /// <summary>Texto exibido depois de "[E] ".</summary>
        public abstract string ObterDica(InteracaoJogador jogador);

        public abstract void Interagir(InteracaoJogador jogador);

        /// <summary>Quando falso, o objeto deixa de mostrar dica e ignora o E.</summary>
        public virtual bool PodeInteragir => isActiveAndEnabled;

        protected static void AtualizarObjetivo()
        {
            if (GerenciadorJogo.Instancia != null)
            {
                GerenciadorJogo.Instancia.AtualizarObjetivo();
            }
        }
    }
}
