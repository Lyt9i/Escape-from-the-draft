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
    }

    private void BuildMoveControls()
    {
        Transform canvas = scoreText.canvas.rootCanvas.transform;
        RectTransform bar = Box("Move controls", canvas, 0, 48, 310, 64);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0);
        bar.SetSiblingIndex(1);
        movesText = Label(bar, "", -76, 0, 154, 44, 20);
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
            sheetText.text = $"Лист {displayedSheet}";
        }
    }
}
