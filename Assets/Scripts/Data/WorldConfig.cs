using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct OverworldSceneEntry
{
    public string sceneName;
    public Bounds worldBounds;
    public string[] neighborScenes;
}

[System.Serializable]
public struct ShaftConnectionEntry
{
    public string shaftIdA;
    public int depthA;
    public string shaftIdB;
    public int depthB;
}

[CreateAssetMenu(fileName = "WorldConfig", menuName = "Devolve/World Config")]
public class WorldConfig : ScriptableObject
{
    public List<ShaftConfig> shafts = new List<ShaftConfig>();
    public List<OverworldSceneEntry> overworldScenes = new List<OverworldSceneEntry>();
    public List<ShaftConnectionEntry> connections = new List<ShaftConnectionEntry>();

    public ShaftConfig GetShaft(string shaftId)
    {
        for (int i = 0; i < shafts.Count; i++)
        {
            if (shafts[i].shaftId == shaftId)
                return shafts[i];
        }
        return null;
    }
}
