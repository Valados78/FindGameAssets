using System;
using UnityEngine;

public enum SpawnPointFlag
{
    [InspectorName("far_obj")] far_obj = 0,
    [InspectorName("close_obj")] close_obj = 1
}

[Serializable]
public struct SpawnPoint
{
    // Keep x/y at this level so old Vector2 entries deserialize without losing coordinates.
    [Range(0,1)] public float x;
    [Range(0,1)] public float y;
    [Tooltip("far_obj — обычный размер; close_obj — размер вдвое больше.")]
    public SpawnPointFlag flag;
    public Vector2 Position => new Vector2(x,y);
    public float SizeMultiplier => flag == SpawnPointFlag.close_obj ? 2f : 1f;

    public SpawnPoint(float x,float y,SpawnPointFlag flag = SpawnPointFlag.far_obj)
    {
        this.x = x; this.y = y; this.flag = flag;
    }
}
