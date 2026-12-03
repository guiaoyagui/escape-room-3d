using UnityEngine;

namespace EscapeRoom
{
    /// <summary>Área depois da porta: quando o jogador entra, a partida é vencida.</summary>
    [RequireComponent(typeof(Collider))]
    public class SaidaTrigger : MonoBehaviour
    {
        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider outro)
        {
            if (outro.GetComponentInParent<ControleJogador>() != null && GerenciadorJogo.Instancia != null)
            {
                GerenciadorJogo.Instancia.Vitoria();
            }
        }
    }
}
