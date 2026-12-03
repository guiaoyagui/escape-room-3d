using UnityEngine;

namespace EscapeRoom
{
    /// <summary>Gira uma porta em torno do eixo Y local (pivô na dobradiça).</summary>
    public class Dobradica : MonoBehaviour
    {
        [SerializeField] private float anguloAberto = -95f;
        [SerializeField, Min(0.05f)] private float duracao = 0.9f;

        private Quaternion rotacaoFechada;
        private float progresso;

        public bool Aberta { get; private set; }

        private void Awake()
        {
            rotacaoFechada = transform.localRotation;
        }

        public void Abrir()
        {
            Aberta = true;
        }

        private void Update()
        {
            float alvo = Aberta ? 1f : 0f;
            if (Mathf.Approximately(progresso, alvo))
            {
                return;
            }

            progresso = Mathf.MoveTowards(progresso, alvo, Time.deltaTime / duracao);
            transform.localRotation = rotacaoFechada *
                                      Quaternion.Euler(0f, anguloAberto * Mathf.SmoothStep(0f, 1f, progresso), 0f);
        }
    }
}
