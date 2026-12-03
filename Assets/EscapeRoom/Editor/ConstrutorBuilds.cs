using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EscapeRoom.EditorTools
{
    /// <summary>Gera as versões jogáveis (Web para o Unity Play e Windows) pelo menu ou por linha de comando.</summary>
    public static class ConstrutorBuilds
    {
        public const string PastaWeb = "Builds/EscapeRoom3D_Web";
        public const string ExeWindows = "Builds/EscapeRoom3D/EscapeRoom3D.exe";

        [MenuItem("Escape Room/Gerar versão Web (Unity Play)", priority = 20)]
        public static void GerarWebPeloMenu()
        {
            if (GerarWeb())
            {
                EditorUtility.RevealInFinder(PastaWeb);
            }
        }

        [MenuItem("Escape Room/Gerar versão Windows (.exe)", priority = 21)]
        public static void GerarWindowsPeloMenu()
        {
            if (Gerar(BuildTarget.StandaloneWindows64, ExeWindows))
            {
                EditorUtility.RevealInFinder(ExeWindows);
            }
        }

        /// <summary>Linha de comando: -executeMethod EscapeRoom.EditorTools.ConstrutorBuilds.GerarWebEmLote</summary>
        public static void GerarWebEmLote()
        {
            EditorApplication.Exit(GerarWeb() ? 0 : 1);
        }

        public static bool GerarWeb()
        {
            // Gzip com descompressão no navegador: funciona no Unity Play e em qualquer servidor.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            return Gerar(BuildTarget.WebGL, PastaWeb);
        }

        private static bool Gerar(BuildTarget alvo, string caminho)
        {
            string[] cenas = EditorBuildSettings.scenes.Where(c => c.enabled && File.Exists(c.path))
                .Select(c => c.path).ToArray();
            if (cenas.Length == 0)
            {
                Debug.LogError("[Escape Room] Nenhuma cena no Build Profile. Use Escape Room > Montar cena.");
                return false;
            }

            BuildReport relatorio = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = cenas,
                locationPathName = caminho,
                target = alvo,
                options = BuildOptions.None
            });

            bool ok = relatorio.summary.result == BuildResult.Succeeded;
            Debug.Log($"[Escape Room] Build {alvo}: {relatorio.summary.result} em {caminho}");
            return ok;
        }
    }
}