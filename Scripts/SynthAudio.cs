using Godot;
using System;
using System.Collections.Generic;

namespace Moewenhappen;

// Original, synthesized little wooden clicks and soft bell tones; no external audio assets.
public partial class SynthAudio : Node
{
    public bool Muted { get; set; }
    public float Volume { get; set; } = .7f;
    private readonly Dictionary<string, AudioStreamWav> _sounds = [];
    private readonly AudioStreamPlayer[] _voices = new AudioStreamPlayer[6];
    private int _voice;
    public override void _Ready()
    {
        for (int i = 0; i < _voices.Length; i++) { _voices[i] = new AudioStreamPlayer { VolumeDb = -18 }; AddChild(_voices[i]); }
        _sounds["paper"] = Material(0); _sounds["metal"] = Material(1); _sounds["glass"] = Material(2); _sounds["wood"] = Material(3); _sounds["plastic"] = Material(4);
        _sounds["pick"] = Material(0);
        _sounds["place"] = Tone(560, .14);
        _sounds["click"] = Tone(330, .055);
        _sounds["return"] = Tone(240, .12);
        _sounds["reward"] = Tone(880, .24);
        _sounds["achievement"] = Tone(660, .55, true);
    }
    public void Play(string name)
    {
        if (Muted || !_sounds.TryGetValue(name, out var sound)) return;
        var voice = _voices[_voice++ % _voices.Length]; voice.VolumeDb = Mathf.LinearToDb(Mathf.Max(.001f, Volume)) - 18; voice.Stream = sound; voice.Play();
    }
    public override void _ExitTree()
    {
        foreach (var voice in _voices) voice.Stream = null;
        foreach (var sound in _sounds.Values) sound.Dispose();
        _sounds.Clear();
    }
    private static AudioStreamWav Material(int kind)
    {
        const int rate=22050;double length=kind==0?.19:kind==2?.28:.16;byte[] data=new byte[(int)(rate*length)*2];var random=new Random(180+kind);double filtered=0;
        for(int i=0;i<data.Length/2;i++){double t=i/(double)rate;double noise=random.NextDouble()*2-1;filtered=filtered*.60+noise*.40;double f=kind switch{1=>1240,2=>1760,3=>290,_=>620};double env=Math.Min(1,t/.003)*Math.Exp(-t*(kind==2?20:35));double value=kind==0?filtered*Math.Pow(1-t/length,2)*.52:env*(Math.Sin(t*f*Math.PI*2)*.42+Math.Sin(t*f*2.71*Math.PI*2)*.14+filtered*.25);short s=(short)(value*short.MaxValue*.55);data[i*2]=(byte)(s&255);data[i*2+1]=(byte)(s>>8);}
        return new AudioStreamWav{Data=data,Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=rate};
    }
    private static AudioStreamWav Tone(double frequency, double length, bool chord = false)
    {
        const int rate = 22050;
        byte[] data = new byte[(int)(rate * length) * 2];
        for (int i = 0; i < data.Length / 2; i++)
        {
            double t = i / (double)rate;
            double envelope = Math.Min(1, t / .009) * Math.Pow(1 - t / length, 2.6);
            double sample = Math.Sin(2 * Math.PI * frequency * t) * .65 + Math.Sin(2 * Math.PI * frequency * 2 * t) * .12;
            if (chord) sample = (sample + .35 * Math.Sin(2 * Math.PI * frequency * 1.25 * t) + .3 * Math.Sin(2 * Math.PI * frequency * 1.5 * t)) / 1.65;
            short pcm = (short)(sample * envelope * short.MaxValue * .55);
            data[i * 2] = (byte)(pcm & 255); data[i * 2 + 1] = (byte)(pcm >> 8);
        }
        return new AudioStreamWav { Data = data, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Stereo = false };
    }
}
