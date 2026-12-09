using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    [Header("다이얼로그 UI")]
    [SerializeField] private GameObject dialoguePanel;

    [SerializeField] private Image portraitImage;

    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text dialogueText;

    [SerializeField] private GameObject continueIndicator;

    [Header("타이핑 설정")]
    [SerializeField, Min(0f)]
    private float typingSpeed = 0.025f;

    [Header("타이핑 효과음")]
    [SerializeField] private AudioClip defaultTypingSound;

    [SerializeField, Min(0.01f)]
    private float typingSoundInterval = 0.055f;

    [Header("스탠딩 일러스트")]
    [SerializeField] private Image rightIllustrationImage;

    private DialogueData currentDialogue;

    private int currentIndex;
    private Coroutine typingCoroutine;

    private bool isTyping;

    private int lastAdvanceFrame = -1;
    private int lastClosedFrame = -1;

    public bool IsPlaying { get; private set; }

    // 대화 종료 프레임까지 조작 차단
    public bool BlocksGameplay =>
        IsPlaying ||
        lastClosedFrame == Time.frameCount;

    private void Awake()
    {
        if (rightIllustrationImage != null)
        {
            rightIllustrationImage.gameObject.SetActive(false);
        }

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsPlaying)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.spaceKey.wasPressedThisFrame ||
            keyboard.enterKey.wasPressedThisFrame)
        {
            Advance();
        }
    }

    // 새로운 대화 시작
    public bool Play(DialogueData data)
    {
        if (IsPlaying ||
            !isActiveAndEnabled ||
            data == null ||
            data.lines == null ||
            data.lines.Length == 0)
        {
            return false;
        }

        if (dialoguePanel == null ||
            dialogueText == null ||
            speakerNameText == null)
        {
            Debug.LogError(
                "DialogueManager UI 연결을 확인하세요."
            );

            return false;
        }

        currentDialogue = data;
        currentIndex = -1;

        IsPlaying = true;

        lastAdvanceFrame = Time.frameCount;

        dialoguePanel.SetActive(true);

        return ShowNextLine();
    }

    // 다음 대사 출력
    private bool ShowNextLine()
    {
        StopTyping();

        currentIndex++;

        // 비어 있는 대사는 건너뛰기
        while (currentIndex < currentDialogue.lines.Length)
        {
            DialogueLine line =
                currentDialogue.lines[currentIndex];

            if (line != null &&
                !string.IsNullOrWhiteSpace(line.dialogue))
            {
                DisplayLine(line);

                return true;
            }

            currentIndex++;
        }

        // 모든 대사 출력 완료
        EndDialogue();

        return false;
    }

    // 현재 대사 표시
    private void DisplayLine(DialogueLine line)
    {
        speakerNameText.text =
            line.speakerName;

        // 일반 초상화 표시
        if (portraitImage != null)
        {
            portraitImage.sprite = line.portrait;
            portraitImage.enabled = line.portrait != null;

            portraitImage.gameObject.SetActive(
                line.portrait != null
            );
        }

        // 오른쪽 보스 일러스트 표시
        if (rightIllustrationImage != null)
        {
            rightIllustrationImage.sprite = line.rightIllustration;
            rightIllustrationImage.enabled = line.rightIllustration != null;

            rightIllustrationImage.gameObject.SetActive(
                line.rightIllustration != null
            );
        }

        // 대사 초기화
        dialogueText.text = line.dialogue;

        dialogueText.maxVisibleCharacters = 0;

        dialogueText.ForceMeshUpdate();

        int characterCount =
            dialogueText.textInfo.characterCount;

        if (continueIndicator != null)
        {
            continueIndicator.SetActive(false);
        }

        if (typingSpeed <= 0f ||
            characterCount == 0)
        {
            CompleteTyping();
            return;
        }

        isTyping = true;

        AudioClip clip = line.typingSound != null
    ? line.typingSound
    : defaultTypingSound;

        typingCoroutine = StartCoroutine(
            TypeDialogue(characterCount, clip)
        );
    }

    // 한 글자씩 출력
    private IEnumerator TypeDialogue(
    int characterCount,
    AudioClip clip
)
    {
        int shown = 0;

        float elapsed = 0f;
        float interval = Mathf.Max(0.001f, typingSpeed);
        float lastSoundTime = -100f;

        while (shown < characterCount)
        {
            yield return null;

            elapsed += Time.unscaledDeltaTime;

            // 프레임 속도가 느려져도 타이핑 속도 유지
            int revealCount = Mathf.FloorToInt(
                elapsed / interval
            );

            if (revealCount <= 0)
                continue;

            elapsed -= revealCount * interval;

            int nextCount = Mathf.Min(
                shown + revealCount,
                characterCount
            );

            bool shouldPlaySound = false;

            // 공백에는 타이핑 효과음을 재생하지 않음
            for (int i = shown; i < nextCount; i++)
            {
                char character =
                    dialogueText.textInfo
                    .characterInfo[i].character;

                if (!char.IsWhiteSpace(character))
                {
                    shouldPlaySound = true;
                }
            }

            shown = nextCount;

            dialogueText.maxVisibleCharacters = shown;

            // 효과음이 지나치게 겹치는 것 방지
            if (shouldPlaySound &&
                clip != null &&
                Time.unscaledTime - lastSoundTime
                    >= typingSoundInterval)
            {
                AudioManager.Instance?.PlaySfx(clip);

                lastSoundTime = Time.unscaledTime;
            }
        }

        typingCoroutine = null;

        CompleteTyping();
    }

    // Space, Enter, 버튼 클릭 시 호출
    public void Advance()
    {
        if (!IsPlaying)
            return;

        // 같은 프레임에 중복 입력되는 것 방지
        if (lastAdvanceFrame == Time.frameCount)
            return;

        lastAdvanceFrame = Time.frameCount;

        // 타이핑 중이라면 현재 대사를 즉시 완성
        if (isTyping)
        {
            StopTyping();
            CompleteTyping();

            return;
        }

        // 이미 모든 글자가 표시됐다면 다음 대사
        ShowNextLine();
    }

    private void CompleteTyping()
    {
        isTyping = false;

        dialogueText.maxVisibleCharacters =
            int.MaxValue;

        if (continueIndicator != null)
        {
            continueIndicator.SetActive(true);
        }
    }

    private void StopTyping()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);

            typingCoroutine = null;
        }

        isTyping = false;
    }

    // 모든 대화 종료
    private void EndDialogue()
    {
        StopTyping();

        IsPlaying = false;
        currentDialogue = null;

        lastClosedFrame = Time.frameCount;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        Debug.Log("대화 종료");
    }

    private void OnDisable()
    {
        if (IsPlaying)
        {
            EndDialogue();
        }
        else
        {
            StopTyping();
        }
    }
}