using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ShiftPuzzleGame : MonoBehaviour
{
    [Header("Objects")]
    [SerializeField] private Transform hero;
    [SerializeField] private Sprite[] pointFrames;
    [SerializeField] private Sprite[] scarfFrames;
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Transform door;
    [SerializeField] private Transform star;
    [SerializeField] private RouteRenderer routeRenderer;
    [SerializeField] private Sprite swipeArrow;
    [SerializeField] private BookPageTransitionTest testPageTransition;
    [SerializeField] private GameAudio gameAudio;

    [Header("Board")]
    [SerializeField] private int columns = 6;
    [SerializeField] private int rows = 6;
    [SerializeField] private float heroStepDuration = 0.13f;

    private bool CanAct => isActiveAndEnabled && board != null && !running && !completed && !paused && !changingPage;
    public bool CanAcceptInput => CanAct && !Defeated;
    public bool CanUndo => CanAct && Moves > 0 && UndoCharges > 0;
    public bool Defeated { get; private set; }
    public int UndoCharges { get; private set; }
    public int MovesLeft => Par == 0 ? 0 : Mathf.Max(0, Par + ExtraMoves - Moves);
    public int Score => score;
    public int BestScore => bestScore;
    public int CurrentSheet => sheet + 1;
    public bool IsTutorial { get; private set; }
    internal static bool HasSavedRun => PlayerPrefs.HasKey(RoutesKey) || PlayerPrefs.HasKey(BestScoreKey);
    public int CompletedRoutes => completedRoutes;
    public int CollectedStars => collectedStars;
    public int Moves => board == null ? 0 : board.Moves;
    public int Par => board == null ? 0 : board.Par;

    private const string ScoreKey = "draft-shift-score";
    private const string BestScoreKey = "draft-shift-best";
    private const string RoutesKey = "draft-shift-routes";
    private const string StarsKey = "draft-shift-stars";
    private const string UndoKey = "draft-shift-undos";
    private const int StartingUndos = 3;
    private const int ExtraMoves = 3;
    private static bool tutorialRequested;

    private ShiftPuzzleBoard board;
    private Camera mainCamera;
    private ShiftHintRenderer hintRenderer;
    private SpriteRenderer heroRenderer;
    private Coroutine intro;
    private Coroutine preparingLayouts;
    private static readonly float[] PointTiming = { .45f, .22f, .35f, .45f, .22f, .50f, .40f, .22f };
    [SerializeField, Min(0.1f)] private float FarewellDuration = 0.55f;
    private float farewell = -1f;
    public float FarewellProgress => paused ? -1f : farewell;
    public Vector3 HeroScreenCenter => mainCamera.WorldToScreenPoint(heroRenderer.bounds.center);
    public float HeroScreenRadius => Vector2.Distance(HeroScreenCenter, mainCamera.WorldToScreenPoint(heroRenderer.bounds.max));

    public string LessonHint
    {
        get
        {
            if (!CanAcceptInput || board.Moves != 0) return "";
            switch (board.OpeningSheet)
            {
                case 1: return "Сдвинь строку вправо";
                case 2: return "Сдвинь точку вниз";
                case 4: return "Сдвинь строку с кляксой вправо";
                default: return "";
            }
        }
    }

    private int sheet;
    private int score;
    private int bestScore;
    private int completedRoutes;
    private int collectedStars;

    private bool running;
    private bool completed;
    private bool paused;
    private bool changingPage;

    public void SetPaused(bool value)
    {
        paused = value;
        if (gameAudio != null)
            gameAudio.SetPaused(value);
    }

    private void Awake()
    {
        IsTutorial = tutorialRequested;
        tutorialRequested = false;
        mainCamera = Camera.main;
        if (!IsConfigured())
        {
            enabled = false;
            return;
        }

        heroRenderer = hero.GetComponent<SpriteRenderer>();
        board = new ShiftPuzzleBoard(columns, rows);
        hintRenderer = gameObject.AddComponent<ShiftHintRenderer>();

        bestScore = PlayerPrefs.GetInt(BestScoreKey);
        UndoCharges = StartingUndos;
        if (!IsTutorial)
        {
            score = PlayerPrefs.GetInt(ScoreKey);
            completedRoutes = PlayerPrefs.GetInt(RoutesKey);
            sheet = completedRoutes;
            collectedStars = PlayerPrefs.GetInt(StarsKey);
            UndoCharges = PlayerPrefs.GetInt(UndoKey, StartingUndos);
        }

        if (NeedsLateLayouts)
            StartCoroutine(PrepareLateSheets(false));
        else
            GeneratePuzzle();
    }

    public void UndoShift()
    {
        if (!CanUndo)
            return;

        board.Undo();
        UndoCharges--;
        Defeated = false;
        SaveStats();
        routeRenderer.Redraw(board);
        hintRenderer.ShowLesson(board, routeRenderer, swipeArrow);
    }

    public void ResetPuzzle()
    {
        if (!CanAct)
            return;

        board.Reset();
        Defeated = false;
        routeRenderer.Redraw(board);
        hintRenderer.ShowLesson(board, routeRenderer, swipeArrow);
    }

    public void NextPuzzle()
    {
        if (!completed || changingPage)
            return;

        if (IsTutorial && completedRoutes >= ShiftPuzzleBoard.TutorialLength)
        {
            changingPage = true;
            SceneManager.LoadScene("StartScene");
            return;
        }
        if (NeedsLateLayouts)
        {
            StartCoroutine(PrepareLateSheets(true));
            return;
        }
        if (testPageTransition != null && testPageTransition.IsConfigured)
            StartCoroutine(ChangePage());
        else
            GeneratePuzzle();
    }

    private bool NeedsLateLayouts => sheet >= 20 && columns == 6 && rows == 6 && !board.LateLayoutsReady;

    private IEnumerator PrepareLateSheets(bool turnPage)
    {
        changingPage = true;
        if (preparingLayouts == null)
            preparingLayouts = StartCoroutine(board.PrepareLateLayouts().GetEnumerator());
        yield return preparingLayouts;
        preparingLayouts = null;
        changingPage = false;
        if (turnPage)
            NextPuzzle();
        else
            GeneratePuzzle();
    }

    private IEnumerator ChangePage()
    {
        changingPage = true;
        yield return testPageTransition.Play(() =>
        {
            routeRenderer.gameObject.SetActive(false);
            GeneratePuzzle(false);
        }, () => { if (gameAudio != null) gameAudio.PlayPaperTurn(); });
        routeRenderer.gameObject.SetActive(true);
        routeRenderer.Redraw(board, true);
        changingPage = false;
    }

    public void StartNewGame()
    {
        if (!isActiveAndEnabled || board == null)
            return;

        StopAllCoroutines();
        preparingLayouts = null;
        if (gameAudio != null)
            gameAudio.StopAll();
        if (testPageTransition != null)
            testPageTransition.Cancel();
        routeRenderer.gameObject.SetActive(true);
        changingPage = false;
        score = 0;
        completedRoutes = 0;
        collectedStars = 0;
        UndoCharges = StartingUndos;
        sheet = 0;

        SaveStats();
        GeneratePuzzle();
    }

    public void TryShiftFromSwipe(Vector2 startScreen, Vector2 endScreen)
    {
        if (!CanAcceptInput)
            return;

        if (!TryGetCell(startScreen, out int column, out int row))
            return;

        Vector2 swipe = endScreen - startScreen;
        bool shiftRow = Mathf.Abs(swipe.x) > Mathf.Abs(swipe.y);
        int lineIndex = shiftRow ? row : column;
        int direction = shiftRow
            ? (swipe.x > 0f ? 1 : -1)
            : (swipe.y > 0f ? 1 : -1);

        var destinations = new Dictionary<int, int>();
        if (!board.TryShift(shiftRow, lineIndex, direction, destinations))
            return;

        if (board.OpeningSheet != 0)
            hintRenderer.ClearSelection();
        if (gameAudio != null)
            gameAudio.PlayPaperMove();
        running = true;
        StartCoroutine(FinishShift(destinations, shiftRow, direction));
    }

    private IEnumerator FinishShift(Dictionary<int, int> destinations, bool shiftRow, int direction)
    {
        yield return routeRenderer.AnimateShift(board, destinations, shiftRow, direction);
        List<int> path = board.FindPath();
        if (path != null)
            yield return RunHero(path);
        else
        {
            Defeated = MovesLeft == 0;
            running = false;
        }
    }

    public void SelectCell(Vector2 screenPosition)
    {
        if (CanAcceptInput && LessonHint.Length == 0 && TryGetCell(screenPosition, out int column, out int row))
            hintRenderer.Show(routeRenderer.GridBounds, columns, rows, column, row);
    }

    private bool TryGetCell(Vector2 screenPosition, out int column, out int row)
    {
        column = 0;
        row = 0;

        Vector3 worldPosition = mainCamera.ScreenToWorldPoint(
            new Vector3(
                screenPosition.x,
                screenPosition.y,
                Mathf.Abs(
                    routeRenderer.GridBounds.center.z -
                    mainCamera.transform.position.z
                )
            )
        );

        Bounds bounds = routeRenderer.GridBounds;

        if (worldPosition.x < bounds.min.x || worldPosition.x > bounds.max.x ||
            worldPosition.y < bounds.min.y || worldPosition.y > bounds.max.y)
        {
            return false;
        }

        column = Mathf.Clamp(
            Mathf.FloorToInt(
                (worldPosition.x - bounds.min.x) /
                bounds.size.x *
                columns
            ),
            0,
            columns - 1
        );

        row = Mathf.Clamp(
            Mathf.FloorToInt(
                (worldPosition.y - bounds.min.y) /
                bounds.size.y *
                rows
            ),
            0,
            rows - 1
        );

        return !board.IsInkCell(board.Cell(column, row));
    }

    private void GeneratePuzzle(bool animateRoute = true)
    {
        running = false;
        completed = false;
        Defeated = false;
        farewell = -1f;

        board.Generate(sheet, IsTutorial);
        if (sheet == 19 && columns == 6 && rows == 6 && !board.LateLayoutsReady)
            preparingLayouts = StartCoroutine(board.PrepareLateLayouts().GetEnumerator());
        hintRenderer.ClearInk();
        hintRenderer.ShowLesson(board, routeRenderer, swipeArrow);

        Place(hero, board.PlayerCell);
        Place(door, board.DoorCell);
        Place(star, board.StarCell);

        star.gameObject.SetActive(true);

        routeRenderer.Redraw(board, animateRoute);
        heroRenderer.flipX = false;
        intro = StartCoroutine(PlayIntro());
    }

    private IEnumerator PlayIntro()
    {
        heroRenderer.sprite = pointFrames[0];
        while (changingPage)
            yield return null;

        hintRenderer.ShowInk(board, routeRenderer);
        yield return PlayGesture(pointFrames, PointTiming);
        intro = null;
    }

    private IEnumerator PlayGesture(Sprite[] frames, float[] timing)
    {
        for (int i = 0; i < frames.Length; i++)
        {
            heroRenderer.sprite = frames[i];
            yield return new WaitForSeconds(timing[i]);
        }
    }

    private IEnumerator RunHero(List<int> path)
    {
        running = true;
        bool gotStar = false;
        if (intro != null)
        {
            StopCoroutine(intro);
            intro = null;
        }

        if (gameAudio != null)
            gameAudio.StartSteps();

        float walkTime = 0f;
        for (int i = 1; i < path.Count; i++)
        {
            int cell = path[i];
            Vector3 start = hero.position;
            Vector3 target = routeRenderer.CellToWorld(board, cell);
            target.z = hero.position.z;
            if (!Mathf.Approximately(start.x, target.x))
                heroRenderer.flipX = target.x < start.x;

            float time = 0f;

            while (time < heroStepDuration)
            {
                time += Time.deltaTime;
                heroRenderer.sprite = walkFrames[(int)(walkTime * 20f) % walkFrames.Length];
                walkTime += Time.deltaTime;

                hero.position = Vector3.Lerp(
                    start,
                    target,
                    time / heroStepDuration
                );

                yield return null;
            }

            hero.position = target;

            if (cell == board.StarCell)
            {
                gotStar = true;
                star.gameObject.SetActive(false);
                if (gameAudio != null)
                    gameAudio.PlayStar();
            }
        }

        if (gameAudio != null)
        {
            gameAudio.StopSteps();
            gameAudio.PlayDoor();
        }

        for (float elapsed = 0f; elapsed < FarewellDuration; elapsed += Time.deltaTime)
        {
            farewell = elapsed / FarewellDuration;
            heroRenderer.sprite = scarfFrames[Mathf.Min((int)(farewell * scarfFrames.Length), scarfFrames.Length - 1)];
            yield return null;
        }
        farewell = 1f;
        heroRenderer.sprite = scarfFrames[scarfFrames.Length - 1];

        int reward = Mathf.Max(
            20,
            160 - 10 * Mathf.Max(0, board.Moves - board.Par)
        );

        if (gotStar)
        {
            reward += 60;
            collectedStars++;
            UndoCharges++;
        }

        score += reward;
        completedRoutes++;
        if (!IsTutorial)
            bestScore = Mathf.Max(bestScore, score);

        sheet++;
        completed = true;
        running = false;

        SaveStats();

        NextPuzzle();
    }

    private void Place(Transform target, int cell)
    {
        Vector3 position = routeRenderer.CellToWorld(board, cell);
        position.z = target.position.z;
        target.position = position;
    }

    private bool IsConfigured()
    {
        bool configured =
            mainCamera != null &&
            hero != null &&
            hero.GetComponent<SpriteRenderer>() != null &&
            HasFrames(pointFrames, PointTiming.Length) &&
            HasFrames(scarfFrames, 8) &&
            HasFrames(walkFrames, 8) &&
            door != null &&
            star != null &&
            routeRenderer != null &&
            routeRenderer.IsConfigured &&
            columns >= 3 &&
            rows >= 3;

        if (!configured)
            Debug.LogError("ShiftPuzzleGame: проверь ссылки в Inspector и наличие камеры с тегом MainCamera.", this);

        return configured;
    }

    private static bool HasFrames(Sprite[] frames, int count)
    {
        return frames != null && frames.Length == count && System.Array.TrueForAll(frames, frame => frame != null);
    }

    internal static void LaunchTutorial()
    {
        tutorialRequested = true;
        SceneManager.LoadScene("GameScene");
    }

    internal static void ClearSavedRun()
    {
        PlayerPrefs.DeleteKey(ScoreKey);
        PlayerPrefs.DeleteKey(RoutesKey);
        PlayerPrefs.DeleteKey(StarsKey);
        PlayerPrefs.DeleteKey(UndoKey);
        PlayerPrefs.Save();
    }

    private void SaveStats()
    {
        if (IsTutorial)
            return;
        PlayerPrefs.SetInt(ScoreKey, score);
        PlayerPrefs.SetInt(BestScoreKey, bestScore);
        PlayerPrefs.SetInt(RoutesKey, completedRoutes);
        PlayerPrefs.SetInt(StarsKey, collectedStars);
        PlayerPrefs.SetInt(UndoKey, UndoCharges);
        PlayerPrefs.Save();
    }
}
