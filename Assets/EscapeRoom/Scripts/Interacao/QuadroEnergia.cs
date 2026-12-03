using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeRoom
{
    public class QuadroEnergia : Interagivel
    {
        [SerializeField] private string idFusivel = IdsItens.Fusivel;

        [Header("Iluminação")]
        [SerializeField] private Light[] luzesPrincipais = Array.Empty<Light>();
        [SerializeField] private Light[] luzesEmergencia = Array.Empty<Light>();
        [SerializeField] private Renderer[] lampadas = Array.Empty<Renderer>();
        [SerializeField] private Material materialLampadaAcesa;
        [SerializeField] private Color ambienteSemEnergia = new Color(0.10f, 0.09f, 0.12f);
        [SerializeField] private Color ambienteComEnergia = new Color(0.33f, 0.32f, 0.30f);

        [Header("Visual do quadro")]
        [SerializeField] private Renderer indicador;
        [SerializeField] private Material materialIndicadorLigado;
        [SerializeField] private GameObject fusivelInstalado;

        public bool EnergiaLigada { get; private set; }
        public event Action EnergiaMudou;

        public override bool PodeInteragir => base.PodeInteragir && !EnergiaLigada;

        private void Awake()
        {
            foreach (Light luz in luzesPrincipais)
            {
                if (luz != null) luz.enabled = false;
            }

            foreach (Light luz in luzesEmergencia)
            {
                if (luz != null) luz.enabled = true;
            }

            if (fusivelInstalado != null)
            {
                fusivelInstalado.SetActive(false);
            }

            AplicarAmbiente(ambienteSemEnergia);
        }

        public override string ObterDica(InteracaoJogador jogador)
        {
            Inventario inventario = jogador != null ? jogador.Inventario : null;
            return inventario != null && inventario.Possui(idFusivel)
                ? "Instalar fusível no quadro de energia"
                : "Examinar quadro de energia";
        }

        public override void Interagir(InteracaoJogador jogador)
        {
            if (EnergiaLigada || jogador == null)
            {
                return;
            }

            Inventario inventario = jogador.Inventario;
            if (inventario == null || !inventario.Possui(idFusivel))
            {
                jogador.Mensagem("Um encaixe está vazio: falta um fusível. A sala está sem energia.");
                return;
            }

            inventario.Remover(idFusivel);
            Ligar();
            jogador.Mensagem("Energia restaurada! As luzes e o painel da porta acenderam.");
        }

        private void Ligar()
        {
            EnergiaLigada = true;

            foreach (Light luz in luzesPrincipais)
            {
                if (luz != null) luz.enabled = true;
            }

            foreach (Light luz in luzesEmergencia)
            {
                if (luz != null) luz.enabled = false;
            }

            if (materialLampadaAcesa != null)
            {
                foreach (Renderer r in lampadas)
                {
                    if (r != null) r.sharedMaterial = materialLampadaAcesa;
                }
            }

            if (indicador != null && materialIndicadorLigado != null)
            {
                indicador.sharedMaterial = materialIndicadorLigado;
            }

            if (fusivelInstalado != null)
            {
                fusivelInstalado.SetActive(true);
            }

            AplicarAmbiente(ambienteComEnergia);
            EnergiaMudou?.Invoke();
            AtualizarObjetivo();
        }

        private static void AplicarAmbiente(Color cor)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = cor;
            SphericalHarmonicsL2 sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(cor);
            RenderSettings.ambientProbe = sh;
        }
    }
}
