using UnityEngine;

public class MapButton : MonoBehaviour
{
    public DungeonManager.BiomeEnum Biome;
    public int Tier;

    SimpleButton _simpleButton;

    private void OnValidate()
    {
        this.gameObject.name = $"MapBtn_{Biome}_{Tier}";
    }

    private void Awake()
    {
        _simpleButton = GetComponent<SimpleButton>();
        _simpleButton.OnSubmit += () =>
        {
            DungeonManager.I.MainDungeonData.Biome = Biome;
            DungeonManager.I.MainDungeonData.RunTier = Tier;
            DungeonManager.I.StartGame();
        };
    }
}
