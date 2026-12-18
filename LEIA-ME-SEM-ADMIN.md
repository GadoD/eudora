# Vila do Paulo — scripts organizados, SEM comandos de admin

Versão simplificada para o jogo compilar e funcionar sem o sistema de
administrador:

- Não existe `AdminCommands.cs` dentro de `Assets`.
- O `GameManager` não cria nem referencia comandos de admin.
- O `UIManager` não tem painel Admin, botão Admin nem tecla F9.
- Personagens e habilidades não usam god mode, mana infinita,
  multiplicadores de admin nem cooldown de admin.
- O código antigo de admin ficou guardado fora de `Assets`, em
  `OPCIONAL_Admin_NAO_COPIAR_PARA_ASSETS/AdminCommands.cs.txt`.
  **Não copie essa pasta para dentro de `Assets`.** Para reativar o
  admin no futuro é preciso reintegrar as referências no GameManager,
  UIManager, PlayerStats e CombatSystem — não basta copiar o arquivo.

## Estrutura

```text
Assets/Scripts/
  00_Core/          GameManager.cs, GameData.cs
  01_Personagens/   PlayerStats.cs, PlayerController.cs,
                    SimpleCharacterAnimator.cs, LevelSystem.cs
  02_Inimigos/      EnemyAI.cs, SpawnSystem.cs, BossManager.cs
  03_Habilidades/   CombatSystem.cs, BuildSystem.cs
  04_Sistemas/      DifficultySystem.cs, ShopSystem.cs, Pickup.cs
  05_Interface/     UIManager.cs, UiBridge.cs
  Editor/           MapBuilderEditor.cs, MonsterBuilderEditor.cs,
                    RigBuilderEditor.cs
```

## Instalação limpa (obrigatória)

Copiar por cima não apaga cópias antigas duplicadas. O erro CS0101 /
CS0111 (`already contains a definition` / `already defines a member`)
significa que existem duas cópias da mesma classe dentro de `Assets`.

1. **Feche o Unity.**
2. Faça backup da pasta antiga `Assets/Scripts` **fora** da pasta
   `Assets` (backup dentro de `Assets` continua compilando).
3. Apague a pasta antiga **`Assets/Scripts`** inteira. Isso remove
   também `EnemySpawner.cs` e `AdminCommands.cs` antigos.
4. Procure em `Assets` por cópias soltas de `GameManager.cs`,
   `UIManager.cs`, `EnemyAI.cs`, `EnemySpawner.cs` e
   `AdminCommands.cs` fora da nova estrutura e apague/mova para fora
   de `Assets`. Deve sobrar um único arquivo de cada classe — e nenhum
   `AdminCommands.cs` dentro de `Assets`.
5. Extraia este ZIP em Downloads e copie a pasta `Assets` dele para a
   raiz do projeto Unity (onde já existem `Assets`, `Packages` e
   `ProjectSettings`). Não extraia dentro de `Assets`.
6. Abra o Unity e espere compilar.
7. Rode **Destino Cruzado > Montar Tudo (Personagens + Monstros +
   Mapa)**, abra `Assets/Scenes/VilaDoPaulo.unity` e aperte Play.
   Isso reconstrói prefabs/cena, porque apagar os scripts antigos muda
   os GUIDs e a cena antiga pode mostrar "Missing Script".
