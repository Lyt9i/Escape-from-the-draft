using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameStatsUI : MonoBehaviour
{
    [SerializeField] private ShiftPuzzleGame game;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text bestScoreText;
    [SerializeField] private TMP_Text sheetText;
    [SerializeField] private Button menuButtonPrefab;
    [SerializeField] private GameObject defeatPanel;
    [SerializeField] private Button defeatUndoButton;

    private int displayedScore = int.MinValue;
    private int displayedBestScore = int.MinValue;
    private int displayedSheet = int.MinValue;
    private int displayedMoves = -1;
    private int displayedUndos = -1;
    private TMP_Text movesText, undoText, defeatUndoText;
    private string defeatUndoCaption;
    private Button undoButton;
    private TMP_Text lessonText;
    private RawImage iris;
    private Texture2D irisTexture;
    private static readonly Color Ink = new Color32(47, 54, 68, 255);

    private void Start()
    {
        if (game == null || scoreText == null || bestScoreText == null || menuButtonPrefab == null ||
            defeatPanel == null || defeatUndoButton == null)
        {
            Debug.LogError("GameStatsUI: проверь ссылки на игру, счётчики, префаб кнопки и окно поражения.", this);
            enabled = false;
            return;
        }
        defeatUndoText = defeatUndoButton.GetComponentInChildren<TMP_Text>(true);
        defeatUndoCaption = defeatUndoText.text;
        defeatPanel.SetActive(false);
        BuildMoveControls();
        BuildInkIris();
    }

    private void BuildMoveControls()
    {
        Transform canvas = scoreText.canvas.rootCanvas.transform;
        RectTransform bar = Box("Move controls", canvas, 0, 48, 310, 64);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0);
        bar.SetSiblingIndex(1);
        movesText = Label(bar, "", -76, 0, 154, 44, 20);
        lessonText = Label(bar, "", 0, 47, 320, 36, 21);
        undoButton = Instantiate(menuButtonPrefab, bar, false);
        var rect = (RectTransform)undoButton.transform;
        rect.anchoredPosition = new Vector2(76, 0);
        rect.localScale = Vector3.one * 0.8f;
        undoButton.onClick = new Button.ButtonClickedEvent();
        undoButton.onClick.AddListener(game.UndoShift);
        undoText = undoButton.GetComponentInChildren<TMP_Text>();
        undoText.fontSizeMax = undoText.fontSize;
        undoText.enableAutoSizing = true;
    }

    private void BuildInkIris()
    {
        const int size = 192;
        irisTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        irisTexture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 point = new Vector2(x + .5f, y + .5f) / size - Vector2.one * .5f;
            float angle = Mathf.Atan2(point.y, point.x);
            float edge = .40f + .012f * Mathf.Sin(angle * 5) + .008f * Mathf.Cos(angle * 9);
            float alpha = Mathf.Clamp01((point.magnitude - edge) * size + .5f);
            pixels[y * size + x] = new Color32(24, 23, 36, (byte)(255 * alpha));
        }
        irisTexture.SetPixels32(pixels);
        irisTexture.Apply(false, true);
        RectTransform rect = Box("Victory Ink", scoreText.canvas.rootCanvas.transform, 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        iris = rect.gameObject.AddComponent<RawImage>();
        iris.texture = irisTexture;
        iris.raycastTarget = false;
        iris.enabled = false;
    }

    private void LateUpdate()
    {
        float progress = game.FarewellProgress;
        iris.enabled = progress >= 0;
        if (!iris.enabled)
            return;
        Vector2 center = game.HeroScreenCenter;
        float wide = Mathf.Sqrt((float)Screen.width * Screen.width + (float)Screen.height * Screen.height);
        float close = Mathf.Max(1f, game.HeroScreenRadius * 1.35f);
        float radius = Mathf.Lerp(wide * 1.1f, close, Mathf.SmoothStep(0, 1, progress / .82f));
        float scale = .40f / radius;
        iris.uvRect = new Rect(.5f - center.x * scale, .5f - center.y * scale,
            Screen.width * scale, Screen.height * scale);
    }

    private void OnDestroy()
    {
        if (irisTexture != null)
            Destroy(irisTexture);
    }

    private static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private TMP_Text Label(Transform parent, string value, float x, float y, float w, float h, int size)
    {
        var label = Box("Label", parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = sheetText != null ? sheetText.font : scoreText.font;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Ink;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    private void Update()
    {
        lessonText.text = game.LessonHint;
        if (displayedMoves != game.MovesLeft)
        {
            displayedMoves = game.MovesLeft;
            movesText.text = game.Par == 0 ? "Готовим лист…" : $"Ходов: {displayedMoves}";
        }
        if (displayedUndos != game.UndoCharges)
        {
            displayedUndos = game.UndoCharges;
            undoText.text = $"Отменить ход ({displayedUndos})";
            defeatUndoText.text = $"{defeatUndoCaption} ({displayedUndos})";
        }
        undoButton.interactable = game.CanUndo && !game.Defeated;
        defeatUndoButton.interactable = game.CanUndo;
        if (defeatPanel.activeSelf != game.Defeated)
            defeatPanel.SetActive(game.Defeated);
        if (displayedScore != game.Score)
        {
            displayedScore = game.Score;
            scoreText.text = displayedScore.ToString();
        }

        if (displayedBestScore != game.BestScore)
        {
            displayedBestScore = game.BestScore;
            bestScoreText.text = displayedBestScore.ToString();
        }

        if (sheetText != null && displayedSheet != game.CurrentSheet)
        {
            displayedSheet = game.CurrentSheet;
            sheetText.text = game.IsTutorial
                ? $"Урок {Mathf.Min(displayedSheet, ShiftPuzzleBoard.TutorialLength)}/{ShiftPuzzleBoard.TutorialLength}"
                : $"Лист {displayedSheet}";
        }
    }
}
