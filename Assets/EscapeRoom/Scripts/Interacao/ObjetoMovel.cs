using UnityEngine;

namespace EscapeRoom
{
    /// <summary>
    /// Objeto que o jogador pode pegar (E), carregar à frente da câmera e soltar (E).
    /// Usado para revelar materiais escondidos embaixo ou atrás dele.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ObjetoMovel : Interagivel
    {
        private const int CamadaIgnoreRaycast = 2;

        [SerializeField] private string nome = "objeto";
        [Tooltip("Começa preso (ex.: quadro pendurado) até ser pego pela primeira vez.")]
        [SerializeField] private bool comecaFixo;
        [Tooltip("Mensagem exibida na primeira vez que o objeto é movido.")]
        [SerializeField, TextArea] private string mensagemAoMover = "";
        [SerializeField, Min(1f)] private float suavidade = 18f;

        private Rigidbody rb;
        private BoxCollider caixa;
        private Collider[] colisores;
        private int camadaOriginal;
        private Vector3 posicaoInicial;
        private Quaternion rotacaoInicial;
        private InteracaoJogador segurador;
        private float raio;
        private float distanciaAtual;

        public string Nome => nome;
        public bool Segurado => segurador != null;
        public bool JaMovido { get; private set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            caixa = GetComponent<BoxCollider>();
            colisores = GetComponentsInChildren<Collider>();
            camadaOriginal = gameObject.layer;
            posicaoInicial = transform.position;
            rotacaoInicial = transform.rotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            if (comecaFixo)
            {
                rb.isKinematic = true;
            }

            Vector3 meio = MeiaExtensao();
            raio = Mathf.Max(meio.x, Mathf.Max(meio.y, meio.z));
        }

        public override bool PodeInteragir => base.PodeInteragir && !Segurado;

        public override string ObterDica(InteracaoJogador jogador)
        {
            return "Mover " + nome;
        }

        public override void Interagir(InteracaoJogador jogador)
        {
            if (jogador == null || Segurado)
            {
                return;
            }

            if (jogador.ObjetoSegurado != null)
            {
                jogador.Mensagem("Solte o que está carregando primeiro.");
                return;
            }

            segurador = jogador;
            rb.isKinematic = true;
            DefinirCamada(CamadaIgnoreRaycast);
            IgnorarJogador(true);
            distanciaAtual = DistanciaDesejada();
            jogador.ComecarASegurar(this);

            if (!JaMovido)
            {
                JaMovido = true;
                if (!string.IsNullOrEmpty(mensagemAoMover))
                {
                    jogador.Mensagem(mensagemAoMover);
                }
            }
        }

        /// <returns>false se não houver espaço livre para soltar (o objeto continua na mão).</returns>
        public bool TentarSoltar()
        {
            if (!Segurado)
            {
                return true;
            }

            Vector3 meio = MeiaExtensao() * 0.95f;
            bool bloqueado = Physics.CheckBox(rb.position, meio, rb.rotation, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            bool pertoDemais = distanciaAtual < raio + 0.45f;

            if (bloqueado || pertoDemais)
            {
                segurador.Mensagem(pertoDemais
                    ? "Muito perto de você. Afaste-se um pouco para soltar."
                    : "Não há espaço para soltar aqui.");
                return false;
            }

            IgnorarJogador(false);
            segurador = null;
            DefinirCamada(camadaOriginal);
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            return true;
        }

        private void FixedUpdate()
        {
            if (Segurado)
            {
                Segurar();
                return;
            }

            // Proteção: se o objeto cair para fora do mapa, volta para a posição inicial.
            if (!rb.isKinematic && rb.position.y < -5f)
            {
                rb.position = posicaoInicial;
                rb.rotation = rotacaoInicial;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        private void Segurar()
        {
            Transform cam = segurador.CameraJogador;
            if (cam == null)
            {
                return;
            }

            distanciaAtual = DistanciaDesejada();
            Vector3 alvo = cam.position + cam.forward * distanciaAtual;
            Quaternion rotacaoAlvo = Quaternion.Euler(0f, segurador.transform.eulerAngles.y, 0f);

            float t = 1f - Mathf.Exp(-suavidade * Time.fixedDeltaTime);
            rb.MovePosition(Vector3.Lerp(rb.position, alvo, t));
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, rotacaoAlvo, t));
        }

        private float DistanciaDesejada()
        {
            Transform cam = segurador.CameraJogador;
            float desejada = Mathf.Max(segurador.DistanciaSegurar, raio + 0.6f);
            if (Physics.SphereCast(cam.position, raio, cam.forward, out RaycastHit hit, desejada,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                desejada = Mathf.Max(0.1f, hit.distance);
            }

            return desejada;
        }

        private Vector3 MeiaExtensao()
        {
            if (caixa != null)
            {
                return Vector3.Scale(caixa.size, transform.lossyScale) * 0.5f;
            }

            Renderer r = GetComponentInChildren<Renderer>();
            return r != null ? r.bounds.extents : Vector3.one * 0.25f;
        }

        private void DefinirCamada(int camada)
        {
            foreach (Collider c in colisores)
            {
                c.gameObject.layer = camada;
            }
        }

        private void IgnorarJogador(bool ignorar)
        {
            Collider jogador = segurador != null ? segurador.ColisorJogador : null;
            if (jogador == null)
            {
                return;
            }

            foreach (Collider c in colisores)
            {
                Physics.IgnoreCollision(c, jogador, ignorar);
            }
        }
    }
}
