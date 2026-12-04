using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

// Only the original numerical synthesizers run on the worker. AudioClip and AudioSource stay on the main thread.
public static class FieldScore
{
    static Task<float[][]> samples;
    static readonly string[] names={"Zombie Engineer - original industrial night drive","music_calm","music_combat"};
    static readonly AudioClip[] clips=new AudioClip[3];

    static void Begin()
    {
        if(samples==null) samples=Task.Run(()=>new[]{GameMusic.MenuSamples(),GameMusic.CalmSamples(),GameMusic.CombatSamples()});
    }

    public static AudioClip Clip(int index)
    {
        if(clips[index]) return clips[index];
        Begin();
        var data=samples.GetAwaiter().GetResult();
        clips[index]=GameMusic.ToClip(data[index],names[index]);
        data[index]=null;
        return clips[index];
    }

    public static bool MenuReady(EngineerMenuMusic music)
    {
        Begin();
        if(samples.IsCompleted) return true;
        music.StartCoroutine(Wait(music,null));
        return false;
    }

    public static bool GameReady(GameMusic music)
    {
        Begin();
        if(samples.IsCompleted) return true;
        music.StartCoroutine(Wait(null,music));
        return false;
    }

    static IEnumerator Wait(EngineerMenuMusic menu,GameMusic game)
    {
        while(!samples.IsCompleted) yield return null;
        if(menu) menu.Awake();
        if(game) game.Start();
    }
}
