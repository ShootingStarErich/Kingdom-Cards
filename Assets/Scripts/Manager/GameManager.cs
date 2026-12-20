using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum GamePhase
{
    PeaceTime,
    FightTime,
    TacticalCombat
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Spielfeld & Hauptgebäude")]
    public HexGridGenerator gridGenerator;
    public EconomyCards MainBuildingBlueprint;
    public float buildingHeightOffset = 0.1f;
    public float unitHeightOffset = 0.5f;

    [Header("Deck & Handkarten UI (Unten Links)")]
    public Transform handCardContainer;
    public HandCardUI handCardPrefab;
    public int cardsDrawnPerTurn = 4;
    public TMP_Text deckCountText;

    [Header("Phasen & Gegnerwellen")]
    public GamePhase currentPhase = GamePhase.PeaceTime;
    public int turnsBetweenWaves = 9;
    public List<MapUnit> enemyWavePrefabs = new List<MapUnit>();
    public int enemiesPerWave = 2;
    public TMP_Text phaseAndWaveText;

    [Header("Kamera-Steuerung")]
    public Transform cameraTransform;
    public float moveSpeed = 12f;
    public float fastMoveMultiplier = 2f;
    public float dragSpeed = 20f;
    public float rotationSpeed = 90f;
    public float zoomSpeed = 8f;
    public float minHeight = 3f;
    public float maxHeight = 25f;
    public Vector2 mapBoundsX = new Vector2(-20f, 20f);
    public Vector2 mapBoundsZ = new Vector2(-20f, 20f);

    private List<CardBlueprint> drawPile = new List<CardBlueprint>();
    private List<CardBlueprint> handCards = new List<CardBlueprint>();
    private List<HandCardUI> spawnedHandUIs = new List<HandCardUI>();
    private HandCardUI selectedHandCardUI;

    private List<PlacedBuilding> activeBuildings = new List<PlacedBuilding>();
    private List<MapUnit> allMapUnits = new List<MapUnit>();
    private MapUnit selectedMapUnit;

    private Dictionary<CardPoints, int> runEarnedCardPoints = new Dictionary<CardPoints, int>();
    private List<string> runResearchedCardIds = new List<string>();

    private int turnsUntilNextWave;
    private bool isGameOver = false;
    private Vector3 lastMousePosition;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        StartNewRun();
    }

    private void Update()
    {
        if (currentPhase == GamePhase.TacticalCombat) return;

        HandleCameraMovement();
        HandleMouseClickOnMap();
    }

    // ==========================================
    // 1. RUN START & DECK / HAND SYSTEM
    // ==========================================

    private void StartNewRun()
    {
        isGameOver = false;
        currentPhase = GamePhase.PeaceTime;
        turnsUntilNextWave = turnsBetweenWaves;

        if (Manager.Instance != null)
        {
            Manager.Instance.SetStartingResources();
            drawPile = new List<CardBlueprint>(Manager.Instance.Deck);
        }

        if (gridGenerator != null)
        {
            gridGenerator.GenerateGrid();
        }

        SpawnMainBuilding();
        ShuffleDrawPile();
        DrawNewHand();
        UpdateStatusUI();
    }

    private void ShuffleDrawPile()
    {
        for (int i = 0; i < drawPile.Count; i++)
        {
            CardBlueprint temp = drawPile[i];
            int randomIndex = Random.Range(i, drawPile.Count);
            drawPile[i] = drawPile[randomIndex];
            drawPile[randomIndex] = temp;
        }
    }

    private void ReturnHandToDeckAndShuffle()
    {
        drawPile.AddRange(handCards);
        handCards.Clear();
        selectedHandCardUI = null;
        ShuffleDrawPile();
    }

    private void DrawNewHand()
    {
        if (handCardContainer != null)
        {
            foreach (Transform child in handCardContainer) Destroy(child.gameObject);
        }
        spawnedHandUIs.Clear();
        handCards.Clear();

        if (currentPhase != GamePhase.PeaceTime)
        {
            UpdateDeckUI();
            return;
        }

        int drawAmount = Mathf.Min(cardsDrawnPerTurn, drawPile.Count);
        for (int i = 0; i < drawAmount; i++)
        {
            CardBlueprint card = drawPile[0];
            drawPile.RemoveAt(0);
            handCards.Add(card);

            if (handCardPrefab != null && handCardContainer != null)
            {
                HandCardUI ui = Instantiate(handCardPrefab, handCardContainer);
                ui.Setup(card);
                spawnedHandUIs.Add(ui);
            }
        }

        UpdateDeckUI();
    }

    public void SelectHandCard(HandCardUI cardUI)
    {
        if (currentPhase != GamePhase.PeaceTime) return;

        if (BuildingActionUI.Instance != null)
            BuildingActionUI.Instance.ClosePanel();

        selectedHandCardUI = (selectedHandCardUI == cardUI) ? null : cardUI;

        foreach (var ui in spawnedHandUIs)
        {
            ui.SetSelected(ui == selectedHandCardUI);
        }
    }

    public void RegisterUnit(MapUnit unit)
    {
        if (unit != null && !allMapUnits.Contains(unit))
        {
            allMapUnits.Add(unit);
        }
    }

    public bool IsTileOccupiedByUnit(HexTile tile)
    {
        allMapUnits.RemoveAll(u => u == null);
        return allMapUnits.Exists(u => u.currentTile == tile);
    }

    // ==========================================
    // 2. KLICKS AUF DIE SECHSECK-KARTE (BAUEN, GEBÄUDE & BEWEGEN)
    // ==========================================

    private void HandleMouseClickOnMap()
    {
        bool leftClicked = false;
        Vector2 mousePos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            leftClicked = true;
            mousePos = Mouse.current.position.ReadValue();
        }
#else
        if (Input.GetMouseButtonDown(0))
        {
            leftClicked = true;
            mousePos = Input.mousePosition;
        }
#endif

        if (!leftClicked) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Ray ray = Camera.main.ScreenPointToRay(mousePos);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            HexTile clickedTile = hit.collider.GetComponentInParent<HexTile>();
            PlacedBuilding clickedBuilding = hit.collider.GetComponentInParent<PlacedBuilding>();
            MapUnit clickedUnit = hit.collider.GetComponentInParent<MapUnit>();

            if (clickedTile == null && clickedBuilding != null)
            {
                clickedTile = clickedBuilding.occupiedTile;
            }

            if (currentPhase == GamePhase.PeaceTime)
            {
                if (selectedHandCardUI != null && clickedTile != null)
                {
                    TryPlaceCardOnTile(selectedHandCardUI, clickedTile);
                }
                else if (selectedHandCardUI == null && clickedBuilding != null && BuildingActionUI.Instance != null)
                {
                    BuildingActionUI.Instance.OpenForBuilding(clickedBuilding);
                }
            }
            else if (currentPhase == GamePhase.FightTime)
            {
                if (clickedTile == null && clickedUnit != null)
                    clickedTile = clickedUnit.currentTile;

                HandleFightPhaseClick(clickedTile, clickedUnit);
            }
        }
    }

    private void TryPlaceCardOnTile(HandCardUI handUI, HexTile tile)
    {
        CardBlueprint card = handUI.CardData;
        if (!tile.CanPlaceCard(card)) return;
        if (!card.PayCost()) return;

        if (card is UpgradeCards upgCard && tile.currentBuilding != null)
        {
            tile.currentBuilding.appliedUpgrade = upgCard;
        }
        else if (card is PreUpgradeCards preCard)
        {
            if (tile.currentBuilding != null)
                tile.currentBuilding.AddPreUpgrade(preCard);
            else
                tile.waitingPreUpgrades.Add(new AppliedPreUpgradeState(preCard));
        }
        else if (card.ThreeDimensionalForm != null)
        {
            Vector3 spawnPos = tile.transform.position + Vector3.up * buildingHeightOffset;
            GameObject obj = Instantiate(card.ThreeDimensionalForm, spawnPos, Quaternion.identity);
            PlacedBuilding placed = obj.GetComponent<PlacedBuilding>();
            if (placed == null) placed = obj.AddComponent<PlacedBuilding>();

            placed.Initialize(card, new List<AppliedPreUpgradeState>(tile.waitingPreUpgrades), false);
            placed.occupiedTile = tile;
            tile.waitingPreUpgrades.Clear();
            tile.currentBuilding = placed;
            activeBuildings.Add(placed);
        }

        handCards.Remove(card);
        spawnedHandUIs.Remove(handUI);
        Destroy(handUI.gameObject);
        selectedHandCardUI = null;
        UpdateDeckUI();
    }

    // ==========================================
    // 3. RUNDENENDE (TURN OVER) & PHASENWECHSEL
    // ==========================================

    public void TurnOver()
    {
        if (currentPhase == GamePhase.TacticalCombat) return;

        if (BuildingActionUI.Instance != null)
            BuildingActionUI.Instance.ClosePanel();

        if (currentPhase == GamePhase.PeaceTime)
        {
            activeBuildings.RemoveAll(b => b == null);
            foreach (PlacedBuilding building in activeBuildings)
            {
                building.OnTurnOver();
                if (ResearchManager.Instance != null)
                ResearchManager.Instance.OnTurnOver();
            }

            ReturnHandToDeckAndShuffle();

            turnsUntilNextWave--;
            if (turnsUntilNextWave <= 0)
            {
                EnterFightPhase();
            }
            else
            {
                DrawNewHand();
            }
        }
        else if (currentPhase == GamePhase.FightTime)
        {
            MoveEnemiesTowardsVillage();

            allMapUnits.RemoveAll(u => u == null);
            foreach (MapUnit unit in allMapUnits)
            {
                unit.ResetTurn();
            }
        }

        UpdateStatusUI();
    }

    public void SkipTurnToFight()
    {
        while (currentPhase == GamePhase.PeaceTime && !isGameOver)
        {
            TurnOver();
        }
    }

    // ==========================================
    // 4. KAMPFPHASE (GEGNER-BEWEGUNG, FELD-SCHADEN & KAMPF)
    // ==========================================

    private void EnterFightPhase()
    {
        currentPhase = GamePhase.FightTime;
        DrawNewHand();

        if (gridGenerator != null && enemyWavePrefabs.Count > 0)
        {
            List<HexTile> edgeTiles = gridGenerator.allTiles.FindAll(t =>
                t != null && !t.IsOccupied && t.neighbors.Count < 6 && !IsTileOccupiedByUnit(t));

            for (int i = 0; i < enemiesPerWave && edgeTiles.Count > 0; i++)
            {
                HexTile spawnTile = edgeTiles[Random.Range(0, edgeTiles.Count)];
                edgeTiles.Remove(spawnTile);

                MapUnit prefab = enemyWavePrefabs[Random.Range(0, enemyWavePrefabs.Count)];
                MapUnit enemy = Instantiate(prefab, spawnTile.transform.position + Vector3.up * unitHeightOffset, Quaternion.identity);
                enemy.isEnemy = true;
                enemy.currentTile = spawnTile;
                allMapUnits.Add(enemy);
            }
        }

        UpdateStatusUI();
    }

    private void HandleFightPhaseClick(HexTile clickedTile, MapUnit clickedUnit)
    {
        if (clickedUnit != null && !clickedUnit.isEnemy)
        {
            selectedMapUnit = clickedUnit;
            UpdateStatusUI();
            return;
        }

        if (selectedMapUnit != null && !selectedMapUnit.hasMovedThisTurn && clickedTile != null)
        {
            if (selectedMapUnit.currentTile != null && selectedMapUnit.currentTile.neighbors.Contains(clickedTile))
            {
                selectedMapUnit.transform.position = clickedTile.transform.position + Vector3.up * unitHeightOffset;
                selectedMapUnit.currentTile = clickedTile;
                selectedMapUnit.hasMovedThisTurn = true;
                selectedMapUnit = null;

                CheckForEncounter(clickedTile);
                UpdateStatusUI();
            }
        }
    }

    private void MoveEnemiesTowardsVillage()
    {
        if (gridGenerator == null || gridGenerator.CenterTile == null) return;

        List<MapUnit> enemies = allMapUnits.FindAll(u => u != null && u.isEnemy);
        foreach (MapUnit enemy in enemies)
        {
            if (enemy == null || enemy.currentTile == null) continue;

            if (enemy.currentTile.currentBuilding != null)
            {
                enemy.currentTile.currentBuilding.TakeDamage(enemy.baseAttack);
                if (isGameOver) return;
                continue;
            }

            HexTile bestStep = null;
            float bestDist = float.MaxValue;

            foreach (HexTile neighbor in enemy.currentTile.neighbors)
            {
                float d = Vector3.Distance(neighbor.transform.position, gridGenerator.CenterTile.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestStep = neighbor;
                }
            }

            if (bestStep != null)
            {
                enemy.transform.position = bestStep.transform.position + Vector3.up * unitHeightOffset;
                enemy.currentTile = bestStep;

                if (bestStep.currentBuilding != null)
                {
                    bestStep.currentBuilding.TakeDamage(enemy.baseAttack);
                    if (isGameOver) return;
                }

                if (CheckForEncounter(bestStep)) return;
            }
        }
    }

    private bool CheckForEncounter(HexTile centerTile)
    {
        allMapUnits.RemoveAll(u => u == null);

        List<MapUnit> nearbyAllies = new List<MapUnit>();
        List<MapUnit> nearbyEnemies = new List<MapUnit>();

        foreach (MapUnit unit in allMapUnits)
        {
            float dist = Vector3.Distance(unit.transform.position, centerTile.transform.position);
            if (dist <= 3.5f)
            {
                if (unit.isEnemy) nearbyEnemies.Add(unit);
                else nearbyAllies.Add(unit);
            }
        }

        if (nearbyAllies.Count > 0 && nearbyEnemies.Count > 0)
        {
            float totalAttackBonus = 0f;
            List<string> towerAbilities = new List<string>();

            foreach (PlacedBuilding building in activeBuildings)
            {
                if (building != null && building.blueprint is MilitaryCards milCard && milCard.BuildingType == MilitaryBuildingType.SupportTower)
                {
                    float dist = Vector3.Distance(building.transform.position, centerTile.transform.position);
                    float maxRange = (milCard.WaveDetectionRange + (building.appliedUpgrade != null ? building.appliedUpgrade.BonusWaveDetectionRange : 0)) * 2f;

                    if (dist <= maxRange)
                    {
                        totalAttackBonus += milCard.CombatAttackBonusPercent;
                        if (building.appliedUpgrade != null)
                        {
                            totalAttackBonus += building.appliedUpgrade.BonusCombatAttackPercent;
                            if (!string.IsNullOrEmpty(building.appliedUpgrade.UnlockedCombatAbilityId))
                                towerAbilities.Add(building.appliedUpgrade.UnlockedCombatAbilityId);
                        }
                        if (!string.IsNullOrEmpty(milCard.UnlockedCombatAbilityId))
                            towerAbilities.Add(milCard.UnlockedCombatAbilityId);
                    }
                }
            }

            TacticalCombatManager combatMgr = TacticalCombatManager.Instance;
            if (combatMgr == null)
                combatMgr = FindFirstObjectByType<TacticalCombatManager>(FindObjectsInactive.Include);

            if (combatMgr != null && combatMgr.StartTacticalBattle(nearbyAllies, nearbyEnemies, totalAttackBonus, towerAbilities))
            {
                currentPhase = GamePhase.TacticalCombat;
                return true;
            }
        }

        return false;
    }

    public void OnTacticalBattleFinished(bool playerWon)
    {
        allMapUnits.RemoveAll(u => u == null || !u.gameObject.activeInHierarchy || u.currentHealth <= 0);

        bool anyEnemiesLeftOnMap = allMapUnits.Exists(u => u != null && u.gameObject.activeInHierarchy && u.currentHealth > 0 && u.isEnemy);
        if (!anyEnemiesLeftOnMap)
        {
            currentPhase = GamePhase.PeaceTime;
            turnsUntilNextWave = turnsBetweenWaves;
            selectedMapUnit = null;
            DrawNewHand();
        }
        else
        {
            currentPhase = GamePhase.FightTime;
        }

        UpdateStatusUI();
    }

    // ==========================================
    // 5. HAUPTGEBÄUDE, UI & GAMEOVER
    // ==========================================

    private void SpawnMainBuilding()
    {
        if (MainBuildingBlueprint == null || MainBuildingBlueprint.ThreeDimensionalForm == null) return;

        HexTile center = gridGenerator != null ? gridGenerator.CenterTile : null;
        Vector3 spawnPos = center != null
            ? center.transform.position + Vector3.up * buildingHeightOffset
            : new Vector3(0f, buildingHeightOffset, 0f);

        GameObject mainObj = Instantiate(MainBuildingBlueprint.ThreeDimensionalForm, spawnPos, Quaternion.identity);
        PlacedBuilding placed = mainObj.GetComponent<PlacedBuilding>();
        if (placed == null) placed = mainObj.AddComponent<PlacedBuilding>();

        placed.Initialize(MainBuildingBlueprint, null, true);
        placed.occupiedTile = center;
        activeBuildings.Add(placed);

        if (center != null) center.currentBuilding = placed;
    }

    private void UpdateDeckUI()
    {
        if (deckCountText != null)
        {
            deckCountText.text = $"{drawPile.Count}";
            if (deckCountText.transform.parent != null)
                deckCountText.transform.parent.gameObject.SetActive(drawPile.Count > 0);
        }
    }

    private void UpdateStatusUI()
    {
        if (phaseAndWaveText == null) return;

        if (currentPhase == GamePhase.PeaceTime)
        {
            phaseAndWaveText.text = $"Bauphase (Welle in {turnsUntilNextWave} Runden)";
        }
        else
        {
            phaseAndWaveText.text = selectedMapUnit != null
                ? $"Kampfphase: {selectedMapUnit.unitName} gewählt -> Nachbarfeld anklicken"
                : "Kampfphase! Einheit anklicken zum Bewegen";
        }
    }

    public void EarnCardPointsInRun(CardPoints type, int amount)
    {
        if (!runEarnedCardPoints.ContainsKey(type)) runEarnedCardPoints[type] = 0;
        runEarnedCardPoints[type] += amount;
    }

    public void UnlockResearchInRun(string cardId)
    {
        if (!runResearchedCardIds.Contains(cardId)) runResearchedCardIds.Add(cardId);
    }

    public void GameOver()
    {
        if (isGameOver) return;
        isGameOver = true;

        if (Manager.Instance != null)
        {
            foreach (var entry in runEarnedCardPoints)
                Manager.Instance.AddCardPoints(entry.Key, entry.Value);

            foreach (string cardId in runResearchedCardIds)
                Manager.Instance.UnlockCard(cardId);

            SaveSystem.SaveGame();
        }

        SceneManager.LoadScene("CardCreator");
    }

    // ==========================================
    // 6. KAMERA-STEUERUNG
    // ==========================================

    private void HandleCameraMovement()
    {
        if (cameraTransform == null) return;

        Vector3 pos = cameraTransform.position;
        float inputX = 0f, inputZ = 0f, rotateInput = 0f, scroll = 0f;
        bool isFast = false, middleDown = false, middleHeld = false;
        Vector3 currentMousePos = Vector3.zero;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) inputX -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) inputX += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) inputZ -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) inputZ += 1f;
            if (kb.qKey.isPressed) rotateInput -= 1f;
            if (kb.eKey.isPressed) rotateInput += 1f;
            isFast = kb.leftShiftKey.isPressed;
        }
        if (mouse != null)
        {
            scroll = mouse.scroll.ReadValue().y * 0.01f;
            middleDown = mouse.middleButton.wasPressedThisFrame;
            middleHeld = mouse.middleButton.isPressed;
            currentMousePos = mouse.position.ReadValue();
        }
#else
        inputX = Input.GetAxisRaw("Horizontal");
        inputZ = Input.GetAxisRaw("Vertical");
        if (Input.GetKey(KeyCode.Q)) rotateInput -= 1f;
        if (Input.GetKey(KeyCode.E)) rotateInput += 1f;
        isFast = Input.GetKey(KeyCode.LeftShift);
        scroll = Input.GetAxis("Mouse ScrollWheel");
        middleDown = Input.GetMouseButtonDown(2);
        middleHeld = Input.GetMouseButton(2);
        currentMousePos = Input.mousePosition;
#endif

        Vector3 forward = cameraTransform.forward; forward.y = 0f; forward.Normalize();
        Vector3 right = cameraTransform.right; right.y = 0f; right.Normalize();

        float currentSpeed = isFast ? moveSpeed * fastMoveMultiplier : moveSpeed;
        pos += (forward * inputZ + right * inputX).normalized * currentSpeed * Time.deltaTime;

        if (middleDown) lastMousePosition = currentMousePos;
        else if (middleHeld)
        {
            Vector3 delta = currentMousePos - lastMousePosition;
            pos -= (right * delta.x + forward * delta.y) * (dragSpeed * 0.01f) * Time.deltaTime;
            lastMousePosition = currentMousePos;
        }

        if (Mathf.Abs(scroll) > 0.001f) pos.y -= scroll * zoomSpeed;

        if (rotateInput != 0f)
            cameraTransform.Rotate(Vector3.up, rotateInput * rotationSpeed * Time.deltaTime, Space.World);

        pos.y = Mathf.Clamp(pos.y, minHeight, maxHeight);
        pos.x = Mathf.Clamp(pos.x, mapBoundsX.x, mapBoundsX.y);
        pos.z = Mathf.Clamp(pos.z, mapBoundsZ.x, mapBoundsZ.y);
        cameraTransform.position = pos;
    }
}