using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;

public class ARPongGame : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerPaddle;
    [SerializeField] private Transform aiPaddle;
    [SerializeField] private Transform ball;

    [Header("Arena Bounds (Local Space)")]
    [SerializeField] private float halfWidth = 0.36f;   // Distance from center to side walls
    [SerializeField] private float paddleHalfWidth = 0.09f;
    [SerializeField] private float playerZ = -0.52f;
    [SerializeField] private float aiZ = 0.52f;
    [SerializeField] private float goalZ = 0.60f;
    [SerializeField] private float ballRadius = 0.025f;

    [Header("Gameplay Parameters")]
    [SerializeField] private float ballSpeed = 0.55f;
    [SerializeField] private float speedIncreasePerHit = 0.03f;
    [SerializeField] private float maxBallSpeed = 1.2f;
    [SerializeField] private float paddleSpeed = 0.8f;
    [SerializeField] private float aiSpeed = 0.42f;
    [SerializeField] private int startingLives = 3;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip wallBounceClip;
    [SerializeField] private AudioClip paddleHitClip;
    [SerializeField] private AudioClip goalClip;

    // Kept private since PongSetupController injects these when the prefab spawns
    private TextMeshProUGUI livesText;
    private GameObject gameOverPanel;
    private TextMeshProUGUI resultText;

    private Vector3 ballDir;
    private float currentBallSpeed;
    private int playerLives;
    private int aiLives;
    private bool isPlaying;
    private float moveInput; // -1 left, 1 right

    // Cached limits so we don't recalculate the same subtraction every frame
    private float paddleMaxX;
    private float ballMaxX;

    private void Awake()
    {
        paddleMaxX = halfWidth - paddleHalfWidth;
        ballMaxX = halfWidth - ballRadius;
    }

    private void Start()
    {
        playerLives = startingLives;
        aiLives = startingLives;
        isPlaying = false; // Stay paused until Start button is clicked
        ball.localPosition = new Vector3(0f, 0.05f, 0f);
        UpdateUI();
    }

    public void StartNewGame()
    {
        playerLives = startingLives;
        aiLives = startingLives;
        isPlaying = true;

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        UpdateUI();
        ResetBall(Random.value > 0.5f ? 1f : -1f);
    }

    private void ResetBall(float directionZ)
    {
        ball.localPosition = new Vector3(0f, 0.05f, 0f);
        currentBallSpeed = ballSpeed;
        float randomX = Random.Range(-0.6f, 0.6f);
        ballDir = new Vector3(randomX, 0f, directionZ).normalized;
    }

    private void Update()
    {
        if (!isPlaying) return;

        float dt = Time.deltaTime;
        MovePlayer(dt);
        MoveAI(dt);
        MoveBall(dt);
    }

    private void MovePlayer(float dt)
    {
        float input = moveInput;

        // Keyboard controls for testing in Editor using New Input System
        if (Mathf.Approximately(input, 0f) && Keyboard.current != null)
        {
            if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed) input = -1f;
            else if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed) input = 1f;
        }

        Vector3 pos = playerPaddle.localPosition;
        pos.x = Mathf.Clamp(pos.x + input * paddleSpeed * dt, -paddleMaxX, paddleMaxX);
        playerPaddle.localPosition = pos;
    }

    private void MoveAI(float dt)
    {
        // Simple tracking AI that chases the ball's X position
        Vector3 pos = aiPaddle.localPosition;
        pos.x = Mathf.MoveTowards(pos.x, ball.localPosition.x, aiSpeed * dt);
        pos.x = Mathf.Clamp(pos.x, -paddleMaxX, paddleMaxX);
        aiPaddle.localPosition = pos;
    }

    private void MoveBall(float dt)
    {
        Vector3 pos = ball.localPosition + ballDir * (currentBallSpeed * dt);

        // Bounce off left and right walls
        if (pos.x <= -ballMaxX)
        {
            pos.x = -ballMaxX;
            ballDir.x = Mathf.Abs(ballDir.x);
            PlaySound(wallBounceClip);
        }
        else if (pos.x >= ballMaxX)
        {
            pos.x = ballMaxX;
            ballDir.x = -Mathf.Abs(ballDir.x);
            PlaySound(wallBounceClip);
        }

        // Check paddle bounces using helper so player and AI share the same math
        if (ballDir.z < 0f && pos.z - ballRadius <= playerZ + 0.015f && pos.z >= playerZ - 0.04f)
        {
            TryBouncePaddle(ref pos, playerPaddle.localPosition.x, playerZ + 0.015f + ballRadius, 1f);
        }
        else if (ballDir.z > 0f && pos.z + ballRadius >= aiZ - 0.015f && pos.z <= aiZ + 0.04f)
        {
            TryBouncePaddle(ref pos, aiPaddle.localPosition.x, aiZ - 0.015f - ballRadius, -1f);
        }

        // Goal checks
        if (pos.z < -goalZ)
        {
            playerLives--;
            HandleGoal(1f);
            return;
        }
        if (pos.z > goalZ)
        {
            aiLives--;
            HandleGoal(-1f);
            return;
        }

        ball.localPosition = pos;
    }

    private void TryBouncePaddle(ref Vector3 pos, float paddleX, float snapZ, float newDirZ)
    {
        if (Mathf.Abs(pos.x - paddleX) > paddleHalfWidth + ballRadius) return;

        // Angle the bounce based on where the ball hits the paddle
        float hitOffset = (pos.x - paddleX) / paddleHalfWidth;
        ballDir = new Vector3(hitOffset * 0.85f, 0f, newDirZ).normalized;
        currentBallSpeed = Mathf.Min(currentBallSpeed + speedIncreasePerHit, maxBallSpeed);
        pos.z = snapZ;
        PlaySound(paddleHitClip);
    }

    private void HandleGoal(float serveDirection)
    {
        UpdateUI();
        PlaySound(goalClip);

        if (playerLives <= 0)
            EndGame("YOU LOSE");
        else if (aiLives <= 0)
            EndGame("YOU WIN!");
        else
            ResetBall(serveDirection);
    }

    private void EndGame(string message)
    {
        isPlaying = false;
        if (resultText != null) resultText.text = message;
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
    }

    private void UpdateUI()
    {
        if (livesText != null)
            livesText.text = $"YOU: {playerLives}   |   AI: {aiLives}";
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    public void SetMoveInput(float value) => moveInput = value;

    public void SetScale(float scaleValue) => transform.localScale = Vector3.one * scaleValue;

    public void SetupUI(TextMeshProUGUI lives, GameObject gameOver, TextMeshProUGUI result)
    {
        livesText = lives;
        gameOverPanel = gameOver;
        resultText = result;
        UpdateUI();
    }
}