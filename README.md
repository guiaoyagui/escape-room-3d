# Escape Room 3D — Checkpoint 1

UNITRI | Computação Gráfica — Guilherme Aoyagui Ide e Pedro Tanure

## Versão e projeto
- **Unity 6000.6.3f1** (a versão que o projeto já usava), URP 17.6 e Input System 1.20 (só o sistema novo de input).
- Todo o jogo fica em `Assets/EscapeRoom/`. O trabalho de Composição Visual (`Assets/ComposicaoVisual/`) não foi alterado. O piso e as paredes reaproveitam cópias dos materiais dele.

## Como abrir e jogar
1. Abra o projeto **JogoFaculdade** no Unity Hub.
2. Abra a cena **`Assets/EscapeRoom/Scenes/EscapeRoom.unity`** (ou pelo menu **Escape Room > Abrir cena do Escape Room**).
3. Aperte **Play**. Para o jogo caber inteiro na tela, deixe o *Scale* da aba Game em **1x** ou ative *Maximize on Play*.

Se a cena sumir ou estragar, use **Escape Room > Montar cena do Escape Room** para recriá-la do zero (só arquivos dentro de `Assets/EscapeRoom` são recriados).
A cena já é a primeira da lista do Build Profile, então **File > Build Profiles > Windows > Build** gera o executável.

## Controles
| Tecla | Ação |
|---|---|
| W A S D / setas | Andar |
| Shift | Correr |
| Mouse | Olhar |
| E | Interagir, pegar item, pegar/soltar objeto, fechar bilhete |
| Esc ou P | Pausar / continuar |

## Testes automáticos
**Window > General > Test Runner > PlayMode > Run All** (5 testes, cerca de 5 s):
fluxo completo com tentativas erradas e fora de ordem até a vitória, porta fechada bloqueia a saída, derrota quando o tempo acaba, pausa congela o cronômetro, e reiniciar/menu restauram o estado da sala.
Opcional por linha de comando (com o Editor fechado): `Tools\ValidarEscapeRoom.bat` (monta a cena, roda os testes e gera `Builds\EscapeRoom3D\EscapeRoom3D.exe`; ainda não foi executado).

## Roteiro de demonstração (cerca de 3 min)
1. **Menu principal**: mostrar Iniciar / Reiniciar / Sair e a linha de controles. Clicar em **Iniciar**.
2. **HUD**: cronômetro de 5:00 no topo, objetivo com checklist à esquerda, inventário embaixo e mira no centro.
3. **Colisão e feedback**: andar até a porta e apertar E ("Trancada eletronicamente…"). Usar o leitor ("O leitor está apagado…").
4. **Pista**: ler o bilhete na mesa (fecha com E).
5. **Puzzles na ordem** (ver soluções abaixo); a checklist vai ficando verde.
6. **Energia**: ao instalar o fusível, as luzes vermelhas de emergência dão lugar às luzes do teto e o LED do leitor fica amarelo.
7. **Saída**: passar o cartão (LED verde), a porta abre, sair pelo corredor → **"VOCÊ ESCAPOU!"**.
8. **Pausa e reinício**: Esc → Reiniciar (a sala volta ao estado inicial).
9. **Derrota (opcional)**: no Inspector do `GerenciadorJogo`, baixar *Tempo Limite Segundos* para 15, dar Play e esperar → **"TEMPO ESGOTADO"**.

## Decisões tomadas (o relatório não especifica)
- O relatório não descreve puzzles específicos. Foram criados 4 desafios curtos que cobrem "movimentar objetos", "materiais escondidos" e "reunir objetos para sair".
- Tempo limite: 5 minutos (ajustável no Inspector do `GerenciadorJogo`).
- Uma única cena: o menu principal é um painel por cima da sala. **Reiniciar** recarrega a cena e começa direto; **Menu principal** recarrega e mostra o menu.
- Visual com primitivas e cores fortes: itens escondidos têm brilho (chave dourada, fusível ciano, cartão magenta). As luzes não projetam sombras, pensando em vídeo integrado.
- A entrada `Assets/Scenes/SampleScene.unity` foi mantida na lista de build. Entradas cujo arquivo não existe seriam descartadas pelo montador.

---

## Soluções dos puzzles (spoiler — para ensaiar)
1. **Chave do armário**: está **embaixo do caixote** no canto noroeste (à esquerda de quem olha para a porta). Olhe para o caixote, aperte **E** para pegar, afaste-se, aperte **E** para soltar e pegue a chave dourada no chão.
2. **Fusível**: o **armário azul** na parede leste (direita) abre com a chave. O fusível ciano está na prateleira.
3. **Energia**: o **quadro "ENERGIA"** na parede oeste (esquerda) recebe o fusível. As luzes acendem.
4. **Cartão de acesso**: está **atrás do quadro pendurado** na parede sul (atrás de você no início). Pegue o quadro com **E**, solte e pegue o cartão magenta.
5. **Saída**: use o **leitor "CARTÃO"** à direita da porta (precisa de energia + cartão). A porta abre; entre no corredor.

Ordem mínima: caixote → chave → armário → fusível → quadro de energia → quadro da parede → cartão → leitor → corredor. (Cartão e energia podem ser feitos em qualquer ordem.)
A caixa de papelão na mesa também pode ser movida, mas não esconde nada.
