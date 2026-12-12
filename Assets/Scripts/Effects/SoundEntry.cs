using System;
using System.Collections.Generic;
using UnityEngine;

// Звук і його варіанти: щоразу грає випадковий
[Serializable]
public class SoundEntry
{
    [SerializeField] private SoundId _id;
    [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();

    public SoundId Id => _id;
    public IReadOnlyList<AudioClip> Clips => _clips;
}
