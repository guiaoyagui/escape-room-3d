using UnityEngine;
using UnityEngine.InputSystem;

namespace EscapeRoom
{
    /// <summary>
    /// Movimento em primeira pessoa: WASD/setas para andar, Shift para correr, mouse para olhar.
    /// O CharacterController faz a colisão com paredes e objetos.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ControleJogador : MonoBehaviour
    {
        [SerializeField] private Transform cameraJogador;
        [SerializeField, Min(0f)] private float velocidadeAndar = 3.2f;
        [SerializeField, Min(0f)] private float velocidadeCorrer = 5.2f;
        [Tooltip("Graus por pixel de movimento do mouse.")]
        [SerializeField, Min(0.01f)] private float sensibilidadeMouse = 0.12f;
        [SerializeField] private float gravidade = -20f;
        [SerializeField, Range(30f, 89f)] private float limiteVertical = 85f;

        private CharacterController controller;
        private float pitch;
        private float velocidadeVertical;

        public bool ControleAtivo { get; set; }
        public Transform CameraJogador => cameraJogador;
        public CharacterController Controller => controller;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraJogador == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null)
                {
                    cameraJogador = cam.transform;
                }
            }
        }

        private void Update()
        {
            if (!ControleAtivo)
            {
                return;
            }

            GerenciadorJogo gm = GerenciadorJogo.Instancia;
            bool lendo = gm != null && gm.Interface != null && gm.Interface.LeituraAberta;

            Vector2 entrada = Vector2.zero;
            bool correndo = false;

            if (!lendo)
            {
                Olhar();
                Keyboard teclado = Keyboard.current;
                if (teclado != null)
                {
                    if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) entrada.y += 1f;
                    if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) entrada.y -= 1f;
                    if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) entrada.x += 1f;
                    if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) entrada.x -= 1f;
                    correndo = teclado.leftShiftKey.isPressed;
                }
            }

            entrada = Vector2.ClampMagnitude(entrada, 1f);
            float velocidade = correndo ? velocidadeCorrer : velocidadeAndar;
            Vector3 movimento = (transform.right * entrada.x + transform.forward * entrada.y) * velocidade;

            if (controller.isGrounded && velocidadeVertical < 0f)
            {
                velocidadeVertical = -2f;
            }

            velocidadeVertical += gravidade * Time.deltaTime;
            movimento.y = velocidadeVertical;
            controller.Move(movimento * Time.deltaTime);
        }

        private void Olhar()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || cameraJogador == null)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue() * sensibilidadeMouse;
            transform.Rotate(0f, delta.x, 0f, Space.Self);
            pitch = Mathf.Clamp(pitch - delta.y, -limiteVertical, limiteVertical);
            cameraJogador.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        /// <summary>Move o jogador sem passar pela física (usado em testes).</summary>
        public void Teleportar(Vector3 posicao, float yaw)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(posicao, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
            velocidadeVertical = 0f;
        }
    }
}
