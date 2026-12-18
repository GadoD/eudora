# Cena — como montar no Unity

Não dá para importar a cena do HTML direto: o jogo atual é Three.js/JavaScript
e a Unity usa C#. Estes arquivos são o ponto de partida para reconstruir a
mesma cena na Unity.

## Jeito rápido (recomendado)

Depois de copiar o pacote para o projeto, no menu de cima clique em
**Destino Cruzado > Montar Tudo (Personagens + Monstros + Mapa)**. O script
`MapBuilderEditor.cs` monta a cena inteira sozinho e salva em
`Assets/Scenes/VilaDoPaulo.unity` — é só dar 2 cliques nela para abrir o
mapa e apertar **Play**. No Play aparece o card inicial "Vila do Paulo":
clique em **Jogar** para começar (o cursor é travado no jogo).

O Montar Tudo faz, nesta ordem:

1. `RigBuilderEditor.BuildAll()` — monta os 6 personagens (rig).
2. `MonsterBuilderEditor.BuildAll()` — monta os 15 monstros.
3. `MapBuilderEditor.BuildMap()` — monta o mapa e os sistemas (abaixo).

Também dá para rodar só o mapa: **Destino Cruzado > Montar Mapa
(Cena VilaDoPaulo)**.

## O que o Montar Mapa cria

1. Cena `VilaDoPaulo`: chão de 240 x 240, verde.
2. Vila no centro (0, 0), raio seguro 38. Praça circular, fonte no centro.
3. Taverna em (-13, 25). É onde os 6 personagens começam reunidos e onde
   fica a Loja (tecla L, raio 10).
4. Casas ao redor da praça e caminhos para norte, sul, leste e oeste.
5. Castelo do Timóteo ao norte, pátio em (0, -62), Baú do Castelo em (0, -58).
6. Montanhas em anel, raio 108 a 122, fora do limite do mundo (76).
7. Boss Colosso das Montanhas no canto noroeste (-68, -68), perto das montanhas.
8. Marcadores dos 16 pontos fixos de monstros e dos 5 cavaleiros do castelo.
9. Objeto `GameManager` com os 8 sistemas: GameManager, LevelSystem,
   DifficultySystem, ShopSystem, AdminCommands, BuildSystem, SpawnSystem,
   BossManager e CombatSystem (o `GameManager.Awake` também resolve ou
   adiciona cada um deles em runtime, como rede de segurança).
10. `Main Camera` em (0, 26, 46) olhando para a vila. O PlayerController
    assume a câmera em runtime (CameraPivot) — não há câmera parenteada a
    personagem nenhum na cena.
11. Luz do sol (Directional Light) com sombras suaves.
12. Canvas `HUD` com o `UIManager` — a UI inteira (status, grupo, poderes,
    minimapa, barra do Boss, loja, build, dificuldade, admin, pausa e fim
    de jogo) é construída em runtime pelo `UIManager.Awake`, sem prefabs.

## Importante: personagens não vão na cena

O GameManager cria o party em runtime (PlayerController + PlayerStats com
os dados de `characters.json`). **Não** adicione PlayerController ou
PlayerStats a nenhum objeto na cena no editor: o fix de 07/12 mostrou que
isso quebrava o jogo (PlayerStats.Data nulo e câmera sem pivot).

## Controles no Play

- WASD mover · Shift correr · Espaço pular · Mouse gira a câmera
- 1–6 ou Tab troca de personagem · Q / E / R / F usam os poderes
  (ou clique no slot)
- V primeira pessoa · P pausa · R reinicia (na pausa ou no fim de jogo)
- L abre a Loja da Taverna (perto da taverna) · B abre a Build ·
  F9 abre o Admin · botão 🖱 Mouse libera o cursor · Esc fecha painéis
- Aliado caído? Clique nele na lista do grupo dentro da Vila (150 ouro).

## Passo a passo manual (só se quiser montar na mão)

1. Crie um projeto novo no Unity Hub com o template **Universal 3D (URP)**.
   Na Unity 6.5 o Built-In Render Pipeline está depreciado — use URP.
2. Copie a pasta do pacote para o projeto (Assets, ProjectVersion.txt).
3. Rode **Destino Cruzado > Montar Tudo** e abra
   `Assets/Scenes/VilaDoPaulo.unity`.
4. Aperte Play e clique em Jogar.

Multiplayer: para jogar junto, o passo seguinte é o Netcode for GameObjects
(pacote oficial da Unity) ou Photon. O jogo atual é só para 1 jogador — o
multiplayer precisa de um servidor e não vem nestes arquivos.
