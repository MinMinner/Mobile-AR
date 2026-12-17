using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class ARPongGame : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerPaddle;
    [SerializeField] private Transform aiPaddle;
    [SerializeField] private Transform ball;

    [Header("Arena Bounds (Local Space)")]
    [SerializeField] private float halfWidth = 0.36f;   // inner wall distance from center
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

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI livesText;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TextMeshProUGUI resultText;

    private Vector3 ballDir;
    private float currentBallSpeed;
    private int playerLives;
    private int aiLives;
    private bool isPlaying;
    private float moveInput; // -1 left, 1 right

    private void Start()
    {
        StartNewGame();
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

        MovePlayer();
        MoveAI();
        MoveBall();
    }

    private void MovePlayer()
    {
        float input = moveInput;

        // Keyboard fallback using the New Input System
        if (Mathf.Approximately(input, 0f) && Keyboard.current != null)
        {
            if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed) input = -1f;
            else if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed) input = 1f;
        }

        Vector3 pos = playerPaddle.localPosition;
        pos.x = Mathf.Clamp(pos.x + input * paddleSpeed * Time.deltaTime,
                            -(halfWidth - paddleHalfWidth), halfWidth - paddleHalfWidth);
        playerPaddle.localPosition = pos;
    }

    private void MoveAI()
    {
        Vector3 pos = aiPaddle.localPosition;
        float targetX = ball.localPosition.x;
        pos.x = Mathf.MoveTowards(pos.x, targetX, aiSpeed * Time.deltaTime);
        pos.x = Mathf.Clamp(pos.x, -(halfWidth - paddleHalfWidth), halfWidth - paddleHalfWidth);
        aiPaddle.localPosition = pos;
    }

    private void MoveBall()
    {
        Vector3 pos = ball.localPosition + ballDir * (currentBallSpeed * Time.deltaTime);

        // Side wall bounce
        if (pos.x <= -(halfWidth - ballRadius))
        {
            pos.x = -(halfWidth - ballRadius);
            ballDir.x = Mathf.Abs(ballDir.x);
        }
        else if (pos.x >= (halfWidth - ballRadius))
        {
            pos.x = halfWidth - ballRadius;
            ballDir.x = -Mathf.Abs(ballDir.x);
        }

        // Player paddle bounce
        if (ballDir.z < 0f && pos.z - ballRadius <= playerZ + 0.015f && pos.z >= playerZ - 0.04f)
        {
            if (Mathf.Abs(pos.x - playerPaddle.localPosition.x) <= paddleHalfWidth + ballRadius)
            {
                float hitOffset = (pos.x - playerPaddle.localPosition.x) / paddleHalfWidth;
                ballDir = new Vector3(hitOffset * 0.85f, 0f, 1f).normalized;
                currentBallSpeed = Mathf.Min(currentBallSpeed + speedIncreasePerHit, maxBallSpeed);
                pos.z = playerZ + 0.015f + ballRadius;
            }
        }

        // AI paddle bounce
        if (ballDir.z > 0f && pos.z + ballRadius >= aiZ - 0.015f && pos.z <= aiZ + 0.04f)
        {
            if (Mathf.Abs(pos.x - aiPaddle.localPosition.x) <= paddleHalfWidth + ballRadius)
            {
                float hitOffset = (pos.x - aiPaddle.localPosition.x) / paddleHalfWidth;
                ballDir = new Vector3(hitOffset * 0.85f, 0f, -1f).normalized;
                currentBallSpeed = Mathf.Min(currentBallSpeed + speedIncreasePerHit, maxBallSpeed);
                pos.z = aiZ - 0.015f - ballRadius;
            }
        }

        // Goal checks
        if (pos.z < -goalZ)
        {
            playerLives--;
            HandleGoal(1f);
            return;
        }
        else if (pos.z > goalZ)
        {
            aiLives--;
            HandleGoal(-1f);
            return;
        }

        ball.localPosition = pos;
    }

    private void HandleGoal(float serveDirection)
    {
        UpdateUI();
        if (playerLives <= 0)
        {
            EndGame("YOU LOSE");
        }
        else if (aiLives <= 0)
        {
            EndGame("YOU WIN!");
        }
        else
        {
            ResetBall(serveDirection);
        }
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

    // Hook these up to UI Left/Right buttons (EventTrigger PointerDown / PointerUp)
    public void SetMoveInput(float value)
    {
        moveInput = value;
    }
}
