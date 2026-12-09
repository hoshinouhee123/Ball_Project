using System;
using UnityEngine;

[Serializable]
public class DialogueLine
{
    [Header("캐릭터 정보")]
    public string speakerName;

    public Sprite portrait;

    [Header("오른쪽 스탠딩 일러스트")]
    public Sprite rightIllustration;

    [Header("화자별 타이핑 효과음")]
    public AudioClip typingSound;

    [Header("대사")]
    [TextArea(3, 8)]
    public string dialogue;


}

[CreateAssetMenu(
    fileName = "NewDialogue",
    menuName = "Dialogue/Dialogue Data"
)]
public class DialogueData : ScriptableObject
{
    public DialogueLine[] lines =
        new DialogueLine[0];
}