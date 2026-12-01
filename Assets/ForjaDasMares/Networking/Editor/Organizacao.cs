using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // House-keeping, decided with Fabricio (28/11/2026). Runs once by itself; by hand in Forja/Projeto.
    //  1. Organizar: the downloaded hero files (Jogos/Modelos 3D/Personagens) get one folder per hero with clear names:
    //       Heroi/Masculino/  corpo T-Pose, textura, Animacoes sem arma/ (Parado, Parado_Olhando, Andar, Correr, Trote)
    //       Heroi/Feminino/   the same
    //       Heroi/Animacoes dos dois/  the shared Mixamo moves (atacar, pular, rolar...) with the game's names
    //     Files that the game no longer uses go to Personagens/_Para apagar (nothing is deleted here).
    //     Log: Logs/organizacao.txt.
    //  2. Auditoria: report of everything in the project that the game does not use or that weighs more than needed.
    //     Nothing is changed. Log: Logs/auditoria.txt.
    [InitializeOnLoad]
    public static class Organizacao
    {
        const int Version = 4; // 2: last live files of the old bodies moved to their proper folders · 3: Modelos 3D/Armas · 4: cajado and arco
        const int AuditoriaVersion = 1;
        static Organizacao() { EditorApplication.update += Tentar; }
        static void Tentar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Tentar;
            // A fresh audit by itself when asked (30/11: the big clean-up of everything old), without redoing the rest.
            if (EditorPrefs.GetInt("Forja.Auditoria.Versao", 0) < AuditoriaVersion) { EditorPrefs.SetInt("Forja.Auditoria.Versao", AuditoriaVersion); Auditoria(); }
            if (EditorPrefs.GetInt("Forja.Organizacao.Versao", 0) >= Version) return;
            EditorPrefs.SetInt("Forja.Organizacao.Versao", Version);
            Organizar();
            OrganizarArmas();
            MoverNoProjeto();
            Auditoria();
        }

        static string Modelos => Path.Combine(Directory.GetParent(Application.dataPath).Parent.FullName, "Modelos 3D");
        static string Personagens => Path.Combine(Modelos, "Personagens");

        // Modelos 3D/Armas (29/11): one folder per weapon; the Meshy original next to the version used by the game.
        // Paths relative to Modelos 3D; a folder moves whole.
        static readonly (string de, string para)[] MovimentosArmas =
        {
            ("Personagens/_Para apagar", "_Para apagar/Personagens"), // one single place to delete by hand: Modelos 3D/_Para apagar
            ("Armas/bumerangV1.zip", "Armas/Bumerangue/Bumerangue_Nv1 (original Meshy).zip"),
            ("Armas/bumerangV2.zip", "Armas/Bumerangue/Bumerangue_Nv2 (original Meshy).zip"),
            ("Armas/bumerangV3.zip", "Armas/Bumerangue/Bumerangue_Nv3 (original Meshy).zip"),
            ("Armas/Meshy_AI_V-Shaped Wooden Boomerang Level 1.png", "Armas/Bumerangue/Bumerangue_Nv1 - previa.png"),
            ("Armas/Meshy_AI_Crescent Weapon Silver and Bronze bumerang lvl 2.png", "Armas/Bumerangue/Bumerangue_Nv2 - previa.png"),
            ("Armas/Meshy_AI_Magical Crescent Weapon Level 3.png", "Armas/Bumerangue/Bumerangue_Nv3 - previa.png"),
            ("Armas/Machado Lendário.zip", "Armas/Perdicao de Netuno (machado lendario)/Perdicao de Netuno (original Meshy).zip"),
            ("Armas/Great Sword Pack.zip", "Personagens/Animacoes/Pacotes Mixamo/Great Sword Pack.zip"), // animations, not a weapon
            ("Armas/EspadaInicial/Espada_Inicial_Nv1.fbx", "Armas/Espada Inicial/Espada_Inicial_Nv1 (reduzida, a do jogo).fbx"),
            ("Armas/EspadaInicial/Meshy_AI_Stylized_hand_painted_fantasy_one_handed_20261129_texture_fbx", "Armas/Espada Inicial/Original Meshy (169 mil faces)"),
            ("Armas/EspadaInicial.zip", "_Para apagar/EspadaInicial.zip (ja extraido em Armas/Espada Inicial)"),
            ("Armas/Galho do Aprendiz.zip", "Armas/Cajado Inicial/Galho do Aprendiz_Nv1 (original Meshy, 4 mil faces).zip"),
            ("Armas/Arco do Explorador.zip", "Armas/Arco Inicial/Arco do Explorador_Nv1 (original Meshy, 4 mil faces).zip"),
        };

        // From -> to, relative to Modelos 3D/Personagens. "_Para apagar/..." = not used by the game any more.
        static readonly (string de, string para)[] Movimentos =
        {
            ("Heroi/Para o Mixamo/Masculino@T-Pose.fbx", "Heroi/Masculino/Masculino - corpo T-Pose.fbx"),
            ("Heroi/Para o Mixamo/Masculino.png", "Heroi/Masculino/Masculino - textura.png"),
            ("Heroi/Para o Mixamo/feminino melhorado@T-Pose.fbx", "Heroi/Feminino/Feminino - corpo T-Pose.fbx"),
            ("Heroi/Para o Mixamo/feminino melhorado.png", "Heroi/Feminino/Feminino - textura.png"),

            ("Heroi/Animaçoes masculinas sem arma na mao/masculino Idle.fbx", "Heroi/Masculino/Animacoes sem arma/Parado.fbx"),
            ("Heroi/Animaçoes masculinas sem arma na mao/Parado_Olhando.fbx", "Heroi/Masculino/Animacoes sem arma/Parado_Olhando.fbx"),
            ("Heroi/Animaçoes masculinas sem arma na mao/Andar.fbx", "Heroi/Masculino/Animacoes sem arma/Andar.fbx"),
            ("Heroi/Animaçoes masculinas sem arma na mao/Jog_Forward.fbx", "Heroi/Masculino/Animacoes sem arma/Trote.fbx"),
            ("Heroi/Animaçoes masculinas sem arma na mao/Correr.fbx", "_Para apagar/Heroi masculino - Correr (Running, trocada).fbx"),
            // Fabricio saved the male "Run Forward" in the female folder; it is the male run now.
            ("Heroi/Animaçoes femininas sem arma na mao/feminino melhorado@Run Forward (1).fbx", "Heroi/Masculino/Animacoes sem arma/Correr.fbx"),

            ("Heroi/Animaçoes femininas sem arma na mao/feminino melhorado@Idle.fbx", "Heroi/Feminino/Animacoes sem arma/Parado.fbx"),
            ("Heroi/Animaçoes femininas sem arma na mao/Parado_Olhando.fbx", "Heroi/Feminino/Animacoes sem arma/Parado_Olhando.fbx"),
            ("Heroi/Animaçoes femininas sem arma na mao/Andar.fbx", "Heroi/Feminino/Animacoes sem arma/Andar.fbx"),
            ("Heroi/Animaçoes femininas sem arma na mao/feminino melhorado@Run Forward.fbx", "Heroi/Feminino/Animacoes sem arma/Correr.fbx"),
            ("Heroi/Animaçoes femininas sem arma na mao/Correr.fbx", "_Para apagar/Heroi feminino - Correr (Running, trocada).fbx"),

            // Shared moves (original Mixamo character "Ch17"), named as in the game.
            ("Animacoes/Ch17_nonPBR@Casting Spell.fbx", "Heroi/Animacoes dos dois/Conjurar.fbx"),
            ("Animacoes/Ch17_nonPBR@Frisbee Throw.fbx", "Heroi/Animacoes dos dois/Arremessar.fbx"),
            ("Animacoes/Ch17_nonPBR@Jumping.fbx", "Heroi/Animacoes dos dois/Pular.fbx"),
            ("Animacoes/Ch17_nonPBR@Pick Fruit.fbx", "Heroi/Animacoes dos dois/Coletar.fbx"),
            ("Animacoes/Ch17_nonPBR@Reaction.fbx", "Heroi/Animacoes dos dois/Dano.fbx"),
            ("Animacoes/Ch17_nonPBR@Sitting Idle.fbx", "Heroi/Animacoes dos dois/Sentado.fbx"),
            ("Animacoes/Ch17_nonPBR@Sprinting Forward Roll.fbx", "Heroi/Animacoes dos dois/Rolar.fbx"),
            ("Animacoes/Ch17_nonPBR@Victory Idle.fbx", "Heroi/Animacoes dos dois/Vitoria.fbx"),
            ("Animacoes/Ch17_nonPBR@Walking To Dying.fbx", "Heroi/Animacoes dos dois/Morrer.fbx"),
            ("Animacoes/Ch17_nonPBR@Waving.fbx", "Heroi/Animacoes dos dois/Acenar.fbx"),
            ("Animacoes/Ch17_nonPBR@Breathing Idle.fbx", "Inimigos/Capitao Afogado - Parado (animacao).fbx"), // only the captain uses it now
            ("Animacoes/Ch17_nonPBR@Idle.fbx", "_Para apagar/Parado_Olhando antigo.fbx"),
            ("Animacoes/Ch17_nonPBR@Running.fbx", "_Para apagar/Correr antigo.fbx"),
            ("Animacoes/Ch17_nonPBR@Running muito rapido.fbx", "_Para apagar/Correr_Rapido antigo.fbx"),
            ("Animacoes/Ch17_nonPBR@Walking.fbx", "_Para apagar/Andar antigo.fbx"),
            ("Animacoes/Ch17_nonPBR@Iv Pole Walking.fbx", "_Para apagar/Iv Pole Walking (nunca usada).fbx"),
            ("Animacoes/Ch17_nonPBR@Walking Left Turn.fbx", "_Para apagar/Walking Left Turn (nunca usada).fbx"),

            // All Mixamo packs together.
            ("Animacoes/Pro Longbow Pack.zip", "Animacoes/Pacotes Mixamo/Pro Longbow Pack.zip"),
            ("Animacoes/Pro Sword and Shield Pack.zip", "Animacoes/Pacotes Mixamo/Pro Sword and Shield Pack.zip"),
        };

        [MenuItem("Forja/Projeto/Organizar arquivos dos personagens")]
        public static void Organizar()
        {
            var log = new StringBuilder("Organização " + DateTime.Now + "\nPasta: " + Personagens + "\n");
            try
            {
                foreach (var (de, para) in Movimentos)
                {
                    string from = Path.Combine(Personagens, de), to = Path.Combine(Personagens, para);
                    if (!File.Exists(from)) { log.AppendLine("já organizado / não existe: " + de); continue; }
                    if (File.Exists(to)) { log.AppendLine("NÃO movido (já existe um arquivo com esse nome): " + para); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    File.Move(from, to);
                    log.AppendLine(de + "  ->  " + para);
                }
                // Folders left empty by the moves.
                foreach (var dir in new[] { "Heroi/Para o Mixamo", "Heroi/Animaçoes masculinas sem arma na mao", "Heroi/Animaçoes femininas sem arma na mao" })
                {
                    string path = Path.Combine(Personagens, dir);
                    if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any()) { Directory.Delete(path); log.AppendLine("pasta vazia removida: " + dir); }
                    else if (Directory.Exists(path)) log.AppendLine("pasta ainda tem arquivos: " + dir + " -> " + string.Join(", ", Directory.GetFiles(path).Select(Path.GetFileName)));
                }
            }
            catch (Exception e) { log.AppendLine("ERRO " + e); Debug.LogException(e); }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/organizacao.txt", log.ToString());
        }

        // Files still used by the game that were left inside the old bodies' folder (Art/Characters): the magic sounds and
        // the magic hit feel. They move to their proper folders with clear names (links follow them; nothing breaks),
        // and the empty old folder goes to the Recycle Bin.
        static readonly (string de, string para)[] NoProjeto =
        {
            ("Assets/ForjaDasMares/Art/Characters/Prisma/Audio/Prisma_Cast.wav", "Assets/ForjaDasMares/Audio/Combate/Magia_Conjurar.wav"),
            ("Assets/ForjaDasMares/Art/Characters/Prisma/Audio/Prisma_Heavy.wav", "Assets/ForjaDasMares/Audio/Combate/Magia_Forte.wav"),
            ("Assets/ForjaDasMares/Art/Characters/Prisma/Audio/Prisma_Impact.wav", "Assets/ForjaDasMares/Audio/Combate/Magia_Impacto.wav"),
            ("Assets/ForjaDasMares/Art/Characters/Prisma/PrismaFeel.asset", "Assets/ForjaDasMares/Data/Campaign/Forge/SensacaoDaMagia.asset"),
        };
        [MenuItem("Forja/Projeto/Arrumar pastas do projeto")]
        public static void MoverNoProjeto()
        {
            var log = new StringBuilder("Pastas do projeto " + DateTime.Now + "\n");
            if (!AssetDatabase.IsValidFolder("Assets/ForjaDasMares/Audio/Combate")) AssetDatabase.CreateFolder("Assets/ForjaDasMares/Audio", "Combate");
            foreach (var (de, para) in NoProjeto)
            {
                if (AssetDatabase.LoadMainAssetAtPath(de) == null) { log.AppendLine("já arrumado: " + de); continue; }
                string erro = AssetDatabase.MoveAsset(de, para);
                log.AppendLine(string.IsNullOrEmpty(erro) ? de + "  ->  " + para : "FALHOU " + de + ": " + erro);
            }
            const string old = "Assets/ForjaDasMares/Art/Characters";
            if (AssetDatabase.IsValidFolder(old) && AssetDatabase.FindAssets("", new[] { old }).All(g => AssetDatabase.IsValidFolder(AssetDatabase.GUIDToAssetPath(g))))
            { AssetDatabase.MoveAssetToTrash(old); log.AppendLine("lixeira: " + old + " (vazia)"); }
            else if (AssetDatabase.IsValidFolder(old)) log.AppendLine("ainda tem arquivos: " + old);
            AssetDatabase.SaveAssets();
            File.AppendAllText("Logs/organizacao.txt", log.ToString());
        }

        public static void OrganizarArmas()
        {
            var log = new StringBuilder("Armas " + DateTime.Now + "\n");
            try
            {
                foreach (var (de, para) in MovimentosArmas)
                {
                    string from = Path.Combine(Modelos, de), to = Path.Combine(Modelos, para);
                    bool dir = Directory.Exists(from);
                    if (!dir && !File.Exists(from)) { log.AppendLine("já organizado / não existe: " + de); continue; }
                    if (File.Exists(to) || Directory.Exists(to)) { log.AppendLine("NÃO movido (já existe): " + para); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    if (dir) Directory.Move(from, to); else File.Move(from, to);
                    log.AppendLine(de + "  ->  " + para);
                }
                string empty = Path.Combine(Modelos, "Armas/EspadaInicial");
                if (Directory.Exists(empty) && !Directory.EnumerateFileSystemEntries(empty).Any()) { Directory.Delete(empty); log.AppendLine("pasta vazia removida: Armas/EspadaInicial"); }
            }
            catch (Exception e) { log.AppendLine("ERRO " + e); Debug.LogException(e); }
            File.AppendAllText("Logs/organizacao.txt", log.ToString());
        }

        [MenuItem("Forja/Projeto/Auditoria (relatório)")]
        public static void Auditoria()
        {
            var log = new StringBuilder("Auditoria " + DateTime.Now + "\n");
            try
            {
                var all = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p)).ToArray();
                long Size(string p) { try { return new FileInfo(p).Length; } catch { return 0; } }
                string Mb(long b) => (b / 1048576f).ToString("0.0") + " MB";

                // What the finished game really carries: the scenes of the build, everything in a Resources folder,
                // and the settings assets (render pipeline, input...). Everything those point at, directly or not.
                var build = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToList();
                var roots = new List<string>(build);
                roots.AddRange(all.Where(p => p.Contains("/Resources/")));
                if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline != null) roots.Add(AssetDatabase.GetAssetPath(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline));
                for (int i = 0; i < QualitySettings.names.Length; i++) { var rp = QualitySettings.GetRenderPipelineAssetAt(i); if (rp != null) roots.Add(AssetDatabase.GetAssetPath(rp)); }
                roots.AddRange(PlayerSettings.GetPreloadedAssets().Where(a => a != null).Select(AssetDatabase.GetAssetPath));
                var used = new HashSet<string>(AssetDatabase.GetDependencies(roots.Where(r => !string.IsNullOrEmpty(r)).Distinct().ToArray(), true));

                log.AppendLine("\n== 1. Cenas do projeto fora do jogo (não estão no Build) ==");
                foreach (var s in all.Where(p => p.EndsWith(".unity") && !build.Contains(p))) log.AppendLine("  " + s + "  (" + Mb(Size(s)) + ")");

                log.AppendLine("\n== 2. Arquivos que o jogo NÃO usa (por pasta) ==");
                log.AppendLine("   (código de editor, pacotes e documentos não contam; scripts .cs ficam na seção 3)");
                var unused = all.Where(p => !used.Contains(p) && !p.EndsWith(".cs") && !p.EndsWith(".asmdef") && !p.Contains("/Editor/")
                                            && !p.EndsWith(".md") && !p.EndsWith(".txt") && !p.EndsWith(".json")).ToList();
                foreach (var group in unused.GroupBy(p => string.Join("/", p.Split('/').Take(4))).OrderByDescending(g => g.Sum(Size)))
                    log.AppendLine("  " + Mb(group.Sum(Size)).PadLeft(9) + "  " + group.Count().ToString().PadLeft(4) + " arquivos  " + group.Key);
                log.AppendLine("  TOTAL sem uso: " + Mb(unused.Sum(Size)) + " em " + unused.Count + " arquivos");
                log.AppendLine("\n  Lista completa (maiores primeiro):");
                foreach (var p in unused.OrderByDescending(Size)) log.AppendLine("  " + Mb(Size(p)).PadLeft(9) + "  " + p);

                log.AppendLine("\n== 3. Scripts do jogo que nenhuma cena/prefab/asset usa (conferir se o código chama por nome) ==");
                foreach (var p in all.Where(p => p.EndsWith(".cs") && !p.Contains("/Editor/") && p.StartsWith("Assets/ForjaDasMares/") && !used.Contains(p)))
                    log.AppendLine("  " + p);

                log.AppendLine("\n== 4. Coisas usadas que pesam mais que o necessário ==");
                foreach (var p in all.Where(used.Contains))
                {
                    var importer = AssetImporter.GetAtPath(p);
                    if (importer is TextureImporter t)
                    {
                        var android = t.GetPlatformTextureSettings("Android");
                        int max = android.overridden ? android.maxTextureSize : t.maxTextureSize;
                        if (max > 2048) log.AppendLine("  textura grande (" + max + "px no celular): " + p);
                        if (t.isReadable) log.AppendLine("  textura com Read/Write ligado (dobra a memória): " + p);
                        if (t.textureCompression == TextureImporterCompression.Uncompressed && !android.overridden) log.AppendLine("  textura sem compressão: " + p);
                    }
                    else if (importer is AudioImporter a)
                    {
                        var s = a.defaultSampleSettings;
                        if (Size(p) > 1048576 && s.loadType == AudioClipLoadType.DecompressOnLoad) log.AppendLine("  som grande carregado inteiro na memória (" + Mb(Size(p)) + "): " + p);
                    }
                    else if (importer is ModelImporter m)
                    {
                        if (m.isReadable) log.AppendLine("  modelo com Read/Write ligado: " + p);
                        if (m.importCameras || m.importLights) log.AppendLine("  modelo importando câmera/luz à toa: " + p);
                    }
                }
                log.AppendLine("\n== 5. Tamanho por pasta (tudo) ==");
                foreach (var group in all.GroupBy(p => string.Join("/", p.Split('/').Take(3))).OrderByDescending(g => g.Sum(Size)))
                    log.AppendLine("  " + Mb(group.Sum(Size)).PadLeft(9) + "  " + group.Key);
            }
            catch (Exception e) { log.AppendLine("ERRO " + e); Debug.LogException(e); }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/auditoria.txt", log.ToString());
            Debug.Log("AUDITORIA pronta: Logs/auditoria.txt");
        }
    }
}
