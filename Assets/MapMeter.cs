using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MapMeter : MonoBehaviour
{
    [SerializeField] Transform _roomGridHolder;
    List<Image> _roomPipList = new();
    float _lerpSpeed = 12f;

    Color currentFloorColor => Color.white;
    Color completedFloorColor => Color.HSVToRGB(0f, 0f, 0.8f).Alpha(0.8f);
    Color incompleteFloorColor => Color.HSVToRGB(0f, 0f, 0.5f).Alpha(0.5f);

    private void Start()
    {
        for(int i = 0; i < _roomGridHolder.childCount; i++)
        {
            _roomPipList.Add(_roomGridHolder.GetChild(i).GetComponent<Image>());
        }

        DungeonManager.I.OnDungeonDataChanged += () =>
        {
            RectTransform rectTransform = GetComponent<RectTransform>();
            float height = 5f * 16f * DungeonManager.I.MainDungeonData.RunTier;
            rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        };
    }

    Color _targetColor;

    private void Update()
    {
        // Get Info
        int floorsPerLoop = DungeonManager.I.GetLoopRoomCount();
        int currentRoomNum = 1 + ((DungeonManager.I.MainDungeonData.Coordinate.y - 1) % floorsPerLoop);

        for(int i = 0; i < _roomPipList.Count; i++)
        {
            // Init
            var roomPip = _roomPipList[i];
            int pipRoomNum = i + 1;

            // Active
            roomPip.gameObject.SetActive(i < floorsPerLoop);

            // Boss highlights
            if (pipRoomNum % 5 == 0) roomPip.transform.localScale = new Vector3(1.5f, 1f, 1f);
            if (pipRoomNum % floorsPerLoop == 0) roomPip.transform.localScale = new Vector3(2f, 1f, 1f);

            // Color
            _targetColor = pipRoomNum < currentRoomNum ? completedFloorColor : incompleteFloorColor;
            if (pipRoomNum == currentRoomNum) _targetColor = currentFloorColor;
            roomPip.color = roomPip.color.Lerp(_targetColor, _lerpSpeed * Time.deltaTime);
        }
    }
}
