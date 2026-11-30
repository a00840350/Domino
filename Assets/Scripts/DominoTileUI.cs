using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DominoTileUI : MonoBehaviour
{
    [Header("Extremo A")]
    [SerializeField] private Button endAButton;
    [SerializeField] private TMP_Text wordAText;
    [SerializeField] private TMP_Text langAText;

    [Header("Extremo B")]
    [SerializeField] private Button endBButton;
    [SerializeField] private TMP_Text wordBText;
    [SerializeField] private TMP_Text langBText;

    private DominoTile _tileData;
    private System.Action<int, bool> _onEndSelectedCallback; // tileId, useEndA

    public void Setup(DominoTile data, bool isInteractable, System.Action<int, bool> onEndSelected = null)
    {
        _tileData = data;
        _onEndSelectedCallback = onEndSelected;

        wordAText.text = data.endA.word;
        langAText.text = data.endA.language.ToString();

        wordBText.text = data.endB.word;
        langBText.text = data.endB.language.ToString();

        endAButton.interactable = isInteractable;
        endBButton.interactable = isInteractable;

        endAButton.onClick.RemoveAllListeners();
        endBButton.onClick.RemoveAllListeners();

        if (isInteractable)
        {
            endAButton.onClick.AddListener(() => _onEndSelectedCallback?.Invoke(_tileData.tileId, true));
            endBButton.onClick.AddListener(() => _onEndSelectedCallback?.Invoke(_tileData.tileId, false));
        }
    }
}