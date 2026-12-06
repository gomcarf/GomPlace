using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct HitboxData
{
    public Sprite sprite;
    public Vector2 offset;
    public Vector2 size;
}

public class ColliderData : ScriptableObject
{
    [SerializeField]
    private List<HitboxData> hitboxes = new List<HitboxData>();

    public void AddHitBox(HitboxData hitbox)
    {
        hitboxes.Add(hitbox);
    }

    public int Count => hitboxes.Count;

    public HitboxData this[int index] => hitboxes[index];
}
