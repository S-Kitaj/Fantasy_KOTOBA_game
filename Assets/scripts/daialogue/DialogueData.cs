using UnityEngine;

public enum Speaker
{
    None,
    Mizuki,
    Kai,
    Mob
}

[System.Serializable]
public class DialogueLine
{
    [Header("話者")]
    public Speaker speaker;

    [Header("セリフ")]
    [TextArea(2, 5)]
    public string text;

    [Header("カットイン")]
    public Sprite cutInSprite;
}

[CreateAssetMenu(
    fileName = "NewDialogue",
    menuName = "Dialogue/Dialogue Data"
)]
public class DialogueData : ScriptableObject
{
    public DialogueLine[] lines;
}