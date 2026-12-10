using UnityEngine;
using TMPro;

public class DungeonHUD : MonoBehaviour
{
    public Generator generator;
    public TextMeshProUGUI roomLabel;

    private string lastDisplayedText = "";

    private void Update()
    {
        if (generator == null || roomLabel == null) return;

        string locationName = generator.GetPlayerLocation(out FloorLayoutBuilder.RuntimeRoom room);
        string header = string.IsNullOrEmpty(locationName)
            ? $"Floor {generator.currentFloorIndex}"
            : $"Floor {generator.currentFloorIndex}  |  {locationName}";

        if (header != lastDisplayedText)
        {
            roomLabel.text = header;
            lastDisplayedText = header;
            // roomLabel.color = room != null ? room.debugColor : Color.white;
        }
    }
}
