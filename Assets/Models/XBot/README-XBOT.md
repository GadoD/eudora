# X Bot (Mixamo) — base de rig dos personagens (v25)

Arquivo: `X_Bot.fbx` (enviado pelo Jealiton em 2026-12-18).
Personagem do Mixamo com rig humanoide `mixamorig` e skinning de verdade
(malhas Beta_Surface / Beta_Joints, animacao Take 001 embutida).

## Como e usado
- Menu **Destino Cruzado > Montar Tudo** (Play desligado) chama
  `XBotBuilderEditor`: importador em **Humanoid** com avatar do proprio
  modelo, sem materiais importados (tinta por personagem, sem magenta).
- Gera os 6 prefabs em `Assets/Resources/Prefabs/Heroes/<id>.prefab`,
  cada um com cor principal/secundaria, acessorio proprio e a arma
  SEPARADA no socket da mao/costas (Arma_D, Arma_E, Arma_Costas,
  Arma_Livro) — a arma nunca entra na malha do corpo.
- Animacao atual: por codigo (`HumanoidAnimator`: idle, andar/correr,
  pular, atacar, conjurar levantando o braco do cajado).
- Sem este FBX, o Montar Tudo volta pro rig limpo da v22 sozinho.

## Animacoes Mixamo futuras
Como o avatar e Humanoid, clips do Mixamo (Idle, Walking, Running,
Jump, Attack, Spell Cast...) funcionam direto:
1. Baixe o clip em FBX for Unity, 30 fps, sem skin (so animacao).
2. Coloque em `Assets/Animations/` e confira Animation Type = Humanoid.
3. Crie um Animator Controller com os estados e ligue no Animator do
   prefab (hoje ele fica sem controller de proposito, pra animacao por
   codigo nao ser sobrescrita). Ao ligar clips, desative o
   HumanoidAnimator do prefab pra nao brigar com os clips.
