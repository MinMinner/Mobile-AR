using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit.Samples.ARStarterAssets;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

public class PongSetupController : MonoBehaviour
{
    [Header("AR Spawner References")]
    [SerializeField] private ObjectSpawner objectSpawner;
    [SerializeField] private ARInteractorSpawnTrigger spawnTrigger;

    [Header("UI Panels")]
    [SerializeField] private GameObject setupPanel;     // Scale slider + start button
    [SerializeField] private GameObject gameplayPanel;  // Lives text + left/right touch buttons
    [SerializeField] private GameObject gameOverPanel;  // Win/lose text + restart/move buttons

    [Header("UI Text References")]
    [SerializeField] private TextMeshProUGUI livesText;
    [SerializeField] private TextMeshProUGUI resultText;

    [Header("Controls")]
    [SerializeField] private Slider scaleSlider;

    private ARPongGame currentArena;

    private void Awake()
    {
        // Hide all panels when the scene loads so only AR scanning shows first
        SetPanels(false, false, false);

        // Hook up slider listener once here instead of clearing/re-adding every spawn
        if (scaleSlider != null)
            scaleSlider.onValueChanged.AddListener(OnScaleChanged);
    }

    private void OnEnable()
    {
        if (objectSpawner != null)
            objectSpawner.objectSpawned += OnArenaSpawned;
    }

    private void OnDisable()
    {
        if (objectSpawner != null)
            objectSpawner.objectSpawned -= OnArenaSpawned;
    }

    private void OnDestroy()
    {
        if (scaleSlider != null)
            scaleSlider.onValueChanged.RemoveListener(OnScaleChanged);
    }

    private void OnArenaSpawned(GameObject spawnedObject)
    {
        // Turn off spawn trigger so player cant spam multiple arenas
        if (spawnTrigger != null)
            spawnTrigger.enabled = false;

        // Flip 180 on Y because ObjectSpawner faces +Z towards camera and our player side is on -Z
        spawnedObject.transform.Rotate(0f, 180f, 0f);

        currentArena = spawnedObject.GetComponent<ARPongGame>();
        if (currentArena != null)
        {
            currentArena.SetupUI(livesText, gameOverPanel, resultText);

            if (scaleSlider != null)
                currentArena.SetScale(scaleSlider.value);
        }

        SetPanels(true, false, false);
    }

    public void OnScaleChanged(float value)
    {
        if (currentArena != null)
            currentArena.SetScale(value);
    }

    public void OnStartButtonPressed()
    {
        if (currentArena == null) return;

        SetPanels(false, true, false);
        currentArena.StartNewGame();
    }

    public void OnRestartButtonPressed()
    {
        if (currentArena == null) return;

        SetPanels(false, true, false);
        currentArena.StartNewGame();
    }

    public void OnRepositionButtonPressed()
    {
        // Destroy old arena and turn spawner back on so we can place it somewhere else
        if (currentArena != null)
        {
            Destroy(currentArena.gameObject);
            currentArena = null;
        }

        SetPanels(false, false, false);

        if (spawnTrigger != null)
            spawnTrigger.enabled = true;
    }

    // Called by EventTrigger (PointerDown / PointerUp) on mobile Left and Right buttons
    public void SetPaddleInput(float value)
    {
        if (currentArena != null)
            currentArena.SetMoveInput(value);
    }

    // Helper so we don't repeat three null-checks everywhere
    private void SetPanels(bool setup, bool gameplay, bool gameOver)
    {
        if (setupPanel != null) setupPanel.SetActive(setup);
        if (gameplayPanel != null) gameplayPanel.SetActive(gameplay);
        if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
    }
}