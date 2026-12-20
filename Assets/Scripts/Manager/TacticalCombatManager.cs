using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TacticalCombatSlot : MonoBehaviour
{
    public int gridX;
    public int gridY;
    public MapUnit occupant;
    public Image backgroundImage;
    public Image unitIconImage;
    public TMP_Text hpText;
    public Button slotButton;

    public void Refresh(MapUnit selectedUnit, bool isHighlighted, bool hasAlreadyActed)
    {
        if (backgroundImage != null)
        {
            if (occupant != null && occupant == selectedUnit)
                backgroundImage.color = new Color(0.25f, 0.7f, 1f, 0.95f);       // Aktive Einheit (Hellblau)
            else if (isHighlighted)
                backgroundImage.color = new Color(0.35f, 0.85f, 0.45f, 0.85f);   // Bewegbar / Angreifbar (Grün)
            else if (occupant != null && occupant.isEnemy)
                backgroundImage.color = new Color(0.85f, 0.25f, 0.25f, 0.85f);   // Gegner (Rot)
            else if (occupant != null && hasAlreadyActed)
                backgroundImage.color = new Color(0.25f, 0.32f, 0.48f, 0.75f);   // Verbündeter fertig (Abgedunkelt)
            else if (occupant != null)
                backgroundImage.color = new Color(0.2f, 0.45f, 0.9f, 0.9f);      // Verbündeter bereit (Blau)
            else
                backgroundImage.color = new Color(0.18f, 0.18f, 0.22f, 0.75f);   // Leeres Feld
        }

        if (occupant != null && occupant.currentHealth > 0)
        {
            if (unitIconImage != null)
            {
                unitIconImage.enabled = occupant.unitIcon != null;
                unitIconImage.sprite = occupant.unitIcon;
            }
            if (hpText != null)
            {
                string statusTag = (!occupant.isEnemy && hasAlreadyActed) ? " [Fertig]" : "";
                hpText.text = $"{occupant.unitName}{statusTag}\n{occupant.currentHealth} HP";
            }
        }
        else
        {
            occupant = null;
            if (unitIconImage != null) unitIconImage.enabled = false;
            if (hpText != null) hpText.text = "";
        }
    }
}

public class TacticalCombatManager : MonoBehaviour
{
    public static TacticalCombatManager Instance { get; private set; }

    [Header("Overlay UI")]
    public GameObject combatOverlayPanel;
    public Transform gridContainer;
    public GameObject gridSlotPrefab;
    public Transform skillButtonContainer;
    public GameObject skillButtonPrefab;
    public TMP_Text combatLogText;

    [Header("Gitter-Größe")]
    public int columns = 6;
    public int rows = 4;

    private List<TacticalCombatSlot> allSlots = new List<TacticalCombatSlot>();
    private List<MapUnit> battleAllies = new List<MapUnit>();
    private List<MapUnit> battleEnemies = new List<MapUnit>();
    private HashSet<MapUnit> unitsActedThisTurn = new HashSet<MapUnit>();

    private MapUnit selectedUnit;
    private CombatSkill selectedSkill;
    private float towerAttackBonus = 0f;

    private void Awake()
    {
        Instance = this;
        if (combatOverlayPanel != null) combatOverlayPanel.SetActive(false);
    }

    public bool StartTacticalBattle(
        List<MapUnit> allies,
        List<MapUnit> enemies,
        float attackBonusPercent,
        List<string> unlockedTowerAbilities)
    {
        if (combatOverlayPanel == null || gridContainer == null || gridSlotPrefab == null)
        {
            Debug.LogError("TacticalCombatManager: UI-Referenzen im Inspector fehlen!");
            return false;
        }

        battleAllies = allies;
        battleEnemies = enemies;
        towerAttackBonus = attackBonusPercent;
        unitsActedThisTurn.Clear();

        PrepareUnitsForBattle(battleAllies, unlockedTowerAbilities);
        PrepareUnitsForBattle(battleEnemies, null);

        combatOverlayPanel.SetActive(true);

        BuildGrid();
        PlaceUnitsOnGrid();
        SelectNextAvailableAlly();

        UpdateLog($"Kampf gestartet! (Turm-Bonus: +{Mathf.RoundToInt(towerAttackBonus * 100)}% ATK). Jede Einheit hat 1 Aktion (Bewegen ODER Angreifen).");
        return true;
    }

    private void PrepareUnitsForBattle(List<MapUnit> units, List<string> bonusAbilities)
    {
        foreach (MapUnit unit in units)
        {
            if (unit == null) continue;

            if (unit.maxHealth <= 0) unit.maxHealth = 50;
            if (unit.currentHealth <= 0) unit.currentHealth = unit.maxHealth;

            if (unit.skills == null) unit.skills = new List<CombatSkill>();
            if (unit.skills.Count == 0)
            {
                unit.skills.Add(new CombatSkill
                {
                    skillName = "Standardangriff",
                    damage = unit.baseAttack > 0 ? unit.baseAttack : 15,
                    range = 2,
                    hitsAllEnemies = false
                });
            }

            if (bonusAbilities != null)
            {
                foreach (string abilityId in bonusAbilities)
                {
                    if (!string.IsNullOrEmpty(abilityId) && !unit.skills.Exists(s => s.skillName == abilityId))
                    {
                        unit.skills.Add(new CombatSkill
                        {
                            skillName = abilityId,
                            damage = 20,
                            range = 6,
                            hitsAllEnemies = true
                        });
                    }
                }
            }
        }
    }

    private void BuildGrid()
    {
        allSlots.Clear();
        foreach (Transform child in gridContainer) Destroy(child.gameObject);

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                GameObject obj = Instantiate(gridSlotPrefab, gridContainer);
                TacticalCombatSlot slot = obj.GetComponent<TacticalCombatSlot>();
                if (slot == null) slot = obj.AddComponent<TacticalCombatSlot>();

                slot.gridX = x;
                slot.gridY = y;
                slot.slotButton = obj.GetComponent<Button>() ?? obj.AddComponent<Button>();
                slot.backgroundImage = obj.GetComponent<Image>();
                slot.hpText = obj.GetComponentInChildren<TMP_Text>();

                int capturedX = x;
                int capturedY = y;
                slot.slotButton.onClick.RemoveAllListeners();
                slot.slotButton.onClick.AddListener(() => OnSlotClicked(capturedX, capturedY));

                allSlots.Add(slot);
            }
        }
    }

    private void PlaceUnitsOnGrid()
    {
        for (int i = 0; i < battleAllies.Count; i++)
        {
            int x = Mathf.Clamp(i / rows, 0, columns - 1);
            int y = i % rows;
            TacticalCombatSlot slot = GetSlot(x, y);
            if (slot != null) slot.occupant = battleAllies[i];
        }

        for (int i = 0; i < battleEnemies.Count; i++)
        {
            int x = Mathf.Clamp((columns - 1) - (i / rows), 0, columns - 1);
            int y = i % rows;
            TacticalCombatSlot slot = GetSlot(x, y);
            if (slot != null) slot.occupant = battleEnemies[i];
        }
    }

    private void OnSlotClicked(int x, int y)
    {
        TacticalCombatSlot clickedSlot = GetSlot(x, y);
        if (clickedSlot == null) return;

        // 1. Eigene Einheit auswählen (nur wenn sie noch eine Aktion übrig hat)
        if (clickedSlot.occupant != null && !clickedSlot.occupant.isEnemy)
        {
            if (unitsActedThisTurn.Contains(clickedSlot.occupant))
            {
                UpdateLog($"{clickedSlot.occupant.unitName} hat ihre Aktion in diesem Zug bereits verbraucht.");
                return;
            }

            selectedUnit = clickedSlot.occupant;
            ShowSkillsForUnit(selectedUnit);
            RefreshAllSlots();
            UpdateLog($"{selectedUnit.unitName} gewählt (1 Aktion verfügbar).");
            return;
        }

        if (selectedUnit == null || unitsActedThisTurn.Contains(selectedUnit)) return;

        TacticalCombatSlot currentSlot = allSlots.Find(s => s.occupant == selectedUnit);
        if (currentSlot == null) return;

        int distance = Mathf.Abs(currentSlot.gridX - x) + Mathf.Abs(currentSlot.gridY - y);

        // 2. Aktion = Bewegen (1 Nachbarfeld)
        if (clickedSlot.occupant == null && distance == 1)
        {
            currentSlot.occupant = null;
            clickedSlot.occupant = selectedUnit;
            UpdateLog($"{selectedUnit.unitName} bewegt sich (Aktion verbraucht).");
            FinishUnitAction(selectedUnit);
            return;
        }

        // 3. Aktion = Gegner angreifen
        if (selectedSkill != null && clickedSlot.occupant != null && clickedSlot.occupant.isEnemy)
        {
            int skillRange = Mathf.Max(1, selectedSkill.range);
            if (distance > skillRange && !selectedSkill.hitsAllEnemies)
            {
                UpdateLog($"Zu weit entfernt! Reichweite von {selectedSkill.skillName}: {skillRange} Felder (Abstand: {distance}).");
                return;
            }

            ExecutePlayerSkill(clickedSlot);
        }
    }

    private void ExecutePlayerSkill(TacticalCombatSlot targetSlot)
    {
        int finalDamage = Mathf.RoundToInt(selectedSkill.damage * (1f + towerAttackBonus));

        if (selectedSkill.hitsAllEnemies)
        {
            foreach (MapUnit enemy in battleEnemies)
            {
                if (enemy != null && enemy.currentHealth > 0)
                    enemy.currentHealth -= finalDamage;
            }
            UpdateLog($"{selectedUnit.unitName} nutzt {selectedSkill.skillName} für {finalDamage} Flächenschaden!");
        }
        else
        {
            targetSlot.occupant.currentHealth -= finalDamage;
            UpdateLog($"{selectedUnit.unitName} trifft {targetSlot.occupant.unitName} für {finalDamage} Schaden!");
        }

        RefreshAllSlots();
        if (CheckBattleEnd()) return;

        FinishUnitAction(selectedUnit);
    }

    private void FinishUnitAction(MapUnit unit)
    {
        unitsActedThisTurn.Add(unit);

        // Prüfen, ob noch eine eigene lebende Einheit übrig ist, die noch nicht dran war
        if (SelectNextAvailableAlly())
        {
            RefreshAllSlots();
        }
        else
        {
            // Alle eigenen Einheiten haben ihre Aktion verbraucht -> Jetzt ist der Gegner dran!
            selectedUnit = null;
            RefreshAllSlots();
            ExecuteEnemyTurn();
        }
    }

    private bool SelectNextAvailableAlly()
    {
        MapUnit nextAlly = battleAllies.Find(a => a != null && a.currentHealth > 0 && !unitsActedThisTurn.Contains(a));
        selectedUnit = nextAlly;
        ShowSkillsForUnit(selectedUnit);
        RefreshAllSlots();
        return nextAlly != null;
    }

    // Optional für einen "Zug beenden"-Button im CombatOverlayPanel
    public void EndPlayerCombatTurn()
    {
        if (CheckBattleEnd()) return;
        selectedUnit = null;
        RefreshAllSlots();
        ExecuteEnemyTurn();
    }

    private void ShowSkillsForUnit(MapUnit unit)
    {
        if (skillButtonContainer == null || skillButtonPrefab == null) return;
        foreach (Transform child in skillButtonContainer) Destroy(child.gameObject);
        if (unit == null)
        {
            selectedSkill = null;
            return;
        }

        selectedSkill = unit.skills.Count > 0 ? unit.skills[0] : null;

        foreach (CombatSkill skill in unit.skills)
        {
            GameObject btnObj = Instantiate(skillButtonPrefab, skillButtonContainer);
            TMP_Text txt = btnObj.GetComponentInChildren<TMP_Text>();
            if (txt != null) txt.text = $"{skill.skillName}\n({skill.damage} DMG | R:{Mathf.Max(1, skill.range)})";

            CombatSkill capturedSkill = skill;
            Button btn = btnObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(() =>
                {
                    selectedSkill = capturedSkill;
                    RefreshAllSlots();
                    UpdateLog($"Fähigkeit gewählt: {capturedSkill.skillName} (Reichweite: {Mathf.Max(1, capturedSkill.range)})");
                });
            }
        }
    }

private void ExecuteEnemyTurn()
    {
        foreach (MapUnit enemy in battleEnemies)
        {
            if (enemy == null || enemy.currentHealth <= 0) continue;

            TacticalCombatSlot enemySlot = allSlots.Find(s => s.occupant == enemy);
            TacticalCombatSlot targetSlot = FindNearestAllySlot(enemySlot);
            if (enemySlot == null || targetSlot == null) break;

            CombatSkill enemySkill = enemy.skills[Random.Range(0, enemy.skills.Count)];
            int skillRange = Mathf.Max(1, enemySkill.range);
            int dist = Mathf.Abs(enemySlot.gridX - targetSlot.gridX) + Mathf.Abs(enemySlot.gridY - targetSlot.gridY);

            // 1. Nächster Verbündeter ist in Reichweite -> Sofort angreifen
            if (dist <= skillRange)
            {
                targetSlot.occupant.currentHealth -= enemySkill.damage;
                UpdateLog($"{enemy.unitName} greift {targetSlot.occupant.unitName} mit {enemySkill.skillName} an (-{enemySkill.damage} HP)!");
            }
            // 2. Außer Reichweite -> Bestes freies Nachbarfeld Richtung nächstem Verbündeten suchen
            else
            {
                TacticalCombatSlot bestMoveSlot = null;
                int bestNewDist = dist;

                Vector2Int[] dirs = new Vector2Int[]
                {
                    new Vector2Int(-1, 0),
                    new Vector2Int(1, 0),
                    new Vector2Int(0, -1),
                    new Vector2Int(0, 1)
                };

                foreach (Vector2Int dir in dirs)
                {
                    TacticalCombatSlot candidate = GetSlot(enemySlot.gridX + dir.x, enemySlot.gridY + dir.y);
                    if (candidate != null && candidate.occupant == null)
                    {
                        int newDist = Mathf.Abs(candidate.gridX - targetSlot.gridX) + Mathf.Abs(candidate.gridY - targetSlot.gridY);
                        if (newDist < bestNewDist)
                        {
                            bestNewDist = newDist;
                            bestMoveSlot = candidate;
                        }
                    }
                }

                if (bestMoveSlot != null)
                {
                    enemySlot.occupant = null;
                    bestMoveSlot.occupant = enemy;
                    UpdateLog($"{enemy.unitName} rückt auf {targetSlot.occupant.unitName} vor.");
                }
            }

            if (CheckBattleEnd()) return;
        }

        // Neue Spieler-Runde im Kampf starten
        unitsActedThisTurn.Clear();
        SelectNextAvailableAlly();
    }

    private TacticalCombatSlot FindNearestAllySlot(TacticalCombatSlot fromSlot)
    {
        if (fromSlot == null) return null;

        TacticalCombatSlot nearest = null;
        int shortestDist = int.MaxValue;

        foreach (TacticalCombatSlot slot in allSlots)
        {
            if (slot.occupant != null && !slot.occupant.isEnemy && slot.occupant.currentHealth > 0)
            {
                int d = Mathf.Abs(fromSlot.gridX - slot.gridX) + Mathf.Abs(fromSlot.gridY - slot.gridY);
                if (d < shortestDist)
                {
                    shortestDist = d;
                    nearest = slot;
                }
            }
        }

        return nearest;
    }

    private bool CheckBattleEnd()
    {
        bool anyEnemyAlive = battleEnemies.Exists(e => e != null && e.currentHealth > 0);
        bool anyAllyAlive = battleAllies.Exists(a => a != null && a.currentHealth > 0);

        if (!anyEnemyAlive || !anyAllyAlive)
        {
            foreach (MapUnit u in battleEnemies)
            {
                if (u != null && u.currentHealth <= 0)
                {
                    u.gameObject.SetActive(false); // Sofort deaktivieren, damit GameManager sie im selben Frame nicht mehr zählt
                    Destroy(u.gameObject);
                }
            }
            foreach (MapUnit u in battleAllies)
            {
                if (u != null && u.currentHealth <= 0)
                {
                    u.gameObject.SetActive(false);
                    Destroy(u.gameObject);
                }
            }

            if (combatOverlayPanel != null) combatOverlayPanel.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnTacticalBattleFinished(!anyEnemyAlive);
            }
            return true;
        }
        return false;
    }

    private TacticalCombatSlot GetSlot(int x, int y) => allSlots.Find(s => s.gridX == x && s.gridY == y);

    private void RefreshAllSlots()
    {
        TacticalCombatSlot selSlot = (selectedUnit != null && !unitsActedThisTurn.Contains(selectedUnit))
            ? allSlots.Find(s => s.occupant == selectedUnit)
            : null;
        int skillRange = selectedSkill != null ? Mathf.Max(1, selectedSkill.range) : 1;

        foreach (TacticalCombatSlot s in allSlots)
        {
            bool highlight = false;
            if (selSlot != null)
            {
                int dist = Mathf.Abs(selSlot.gridX - s.gridX) + Mathf.Abs(selSlot.gridY - s.gridY);
                if (s.occupant == null && dist == 1)
                    highlight = true; // Bewegbares Nachbarfeld (kostet die Aktion)
                else if (s.occupant != null && s.occupant.isEnemy && (dist <= skillRange || (selectedSkill != null && selectedSkill.hitsAllEnemies)))
                    highlight = true; // Angreifbarer Gegner (kostet die Aktion)
            }

            bool alreadyActed = s.occupant != null && !s.occupant.isEnemy && unitsActedThisTurn.Contains(s.occupant);
            s.Refresh(selectedUnit, highlight, alreadyActed);
        }
    }

    private void UpdateLog(string msg) { if (combatLogText != null) combatLogText.text = msg; }
}