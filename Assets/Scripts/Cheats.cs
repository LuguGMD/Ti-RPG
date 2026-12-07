using Lugu.Singleton;
using RPG.Combat;
using RPG.Level;
using System.Collections.Generic;
using UnityEngine;
using CharacterController = RPG.Combat.CharacterController;

namespace RPG
{
    public class Cheats : SingletonMonoPersistent<Cheats>
    {
        // Update is called once per frame
        void Update()
        {
            if(UnityEngine.Input.GetKeyDown(KeyCode.F1))
            {
                if (CombatManager.Instance == null) return;
                if(CombatManager.CharacterPlacementUIPreview.gameObject.activeSelf) return;

                List<CharacterController> characters = CombatManager.RemainingCharacters;
                foreach (CharacterController character in characters)
                {
                    character.Heal(10);
                }

                CombatManager.Apresentador.Heal(10);
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.F2))
            {
                if (CombatManager.Instance == null) return;
                if (CombatManager.CharacterPlacementUIPreview.gameObject.activeSelf) return;

                CharacterController[] characters = new CharacterController[CombatManager.RemainingCharacters.Count];
                CombatManager.RemainingCharacters.CopyTo(characters);
                foreach (CharacterController character in characters)
                {
                    character.TakeDamage(10);
                }
                
                CombatManager.Apresentador.TakeDamage(10);
            }
            if(UnityEngine.Input.GetKeyDown(KeyCode.F3))
            {
                WorldNavigationManager levelManager = GameObject.FindAnyObjectByType<WorldNavigationManager>();
                if (levelManager != null)
                {
                    levelManager.UnlockAllLevels();
                }
                else
                {
                    ActionsManager.Instance.OnError?.Invoke();
                }
            }

            if(UnityEngine.Input.GetKeyDown(KeyCode.F4))
            {
                GameManager.Instance.AddCoins(1);
            }

            if(UnityEngine.Input.GetKeyDown(KeyCode.F5))
            {
                if(CombatManager.Instance != null && !CombatManager.IsActionInProgress)
                    StartCoroutine(CombatManager.Instance.WinCombat());
                else
                {
                    ActionsManager.Instance.OnError?.Invoke();
                }
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.F6))
            {
                if (CombatManager.Instance != null)
                {
                    Debug.Log(CombatManager.RemainingEnemies.Count);
                    EnemyController[] enemies = new EnemyController[CombatManager.RemainingEnemies.Count];
                    CombatManager.RemainingEnemies.CopyTo(enemies);
                    for(int i = 0; i < enemies.Length; i++)
                    {
                        if(enemies[i] != null && !(enemies[i] is BossController))
                            enemies[i].TakeDamage(2);
                    }
                }
                else
                {
                    ActionsManager.Instance.OnError?.Invoke();
                }
            }
        }
    }
}
