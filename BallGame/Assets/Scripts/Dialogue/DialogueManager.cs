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

        // 캐릭터 초상화 변경
        if (portraitImage != null)
        {
            portraitImage.sprite = line.portrait;

            portraitImage.enabled =
                line.portrait != null;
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

        typingCoroutine = StartCoroutine(
            TypeDialogue(characterCount)
        );
    }

    // 한 글자씩 출력
    private IEnumerator TypeDialogue(int characterCount)
    {
        for (int i = 1;
             i <= characterCount;
             i++)
        {
            yield return new WaitForSecondsRealtime(
                typingSpeed
            );

            dialogueText.maxVisibleCharacters = i;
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