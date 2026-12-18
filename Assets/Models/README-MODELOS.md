# Modelos — Vila do Paulo v22 (malha limpa, arma separada)

## Pastas
- `Rig/<personagem>/<Osso>.obj` — peças do corpo SEM arma, origem no pivô
  do osso (Quadril, Tronco, Cabeca, Braco_E/D, Antebraco_E/D, Mao_E/D,
  Coxa_E/D, Canela_E/D, Pe_E/D, Capa, Robe). É isto que o Montar Tudo usa.
- `Armas/*.obj` — armas separadas, origem no cabo/empunhadura:
  francisco_espada, francisco_escudo, thiago_espadao, paulo_violao,
  francisca_cajado, timoteo_cajado, timoteo_livro, base_espada.
  (O Herói Base não tinha escudo na malha original — só espada.)
- `Limpos/<personagem>_Tpose_limpo.obj` — corpo inteiro em T-pose sem arma,
  1,80 m, origem nos pés, +Z frente, grupos por parte do corpo.
- `characters.mtl` — todos os materiais (a cor está no nome mat_RRGGBB).
- `preview_malhas_limpas.png` — os 6 limpos + as 8 armas.

## Editar no Blender
1. Importe o T-pose limpo (File > Import > Wavefront OBJ). Eixos: Y para
   cima no arquivo; no Blender marque Forward = -Z / Up = Y se quiser o
   padrão dele, ou trabalhe como está e exporte de volta igual.
2. Os grupos (Quadril, Tronco, Braco_E...) já vêm separados por parte —
   selecione por objeto/grupo para editar sem mexer no resto.
3. A arma é outro arquivo: importe separado, edite, exporte separado.
   Nunca junte (Ctrl+J) a arma no corpo.
4. Para riggar: ossos com os mesmos nomes dos grupos, origem nos pés,
   altura 1,80 m. Exporte FBX com animação Generic para a Unity.
5. Se editar uma peça de `Rig/`, mantenha a origem no pivô do osso
   (não aplique "origin to geometry"), senão a junta gira no lugar errado.

## Esqueleto no jogo
Montar Tudo cria: Quadril > Tronco > Pescoco > Cabeca;
Braco > Antebraco > Mao > socket Arma_E/D; Coxa > Canela > Pe; Capa; Robe.
Rotações de repouso = identidade, escala 1. A animação é por código
(SimpleCharacterAnimator): andar, pular, atacar e conjurar levantando o braço.
