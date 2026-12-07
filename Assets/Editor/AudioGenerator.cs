// AudioGenerator.cs
// GAME2014 Assignment 2 - editor script
// all our sound effects and songs are made here with simple synth code (square, saw, noise waves)
// and saved as .wav files in Assets/Audio

using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class AudioGenerator
{
    public const string AudioDir = "Assets/Audio";
    private const int Rate = 22050;

    public static void GenerateAll()
    {
        Directory.CreateDirectory(AudioDir + "/SFX");
        Directory.CreateDirectory(AudioDir + "/Music");
        Sfx();
        Music();
    }

    // ---------------- waves ----------------
    private static float Square(float phase, float duty = 0.5f) { return (phase % 1f) < duty ? 1f : -1f; }
    private static float Saw(float phase) { return 2f * (phase % 1f) - 1f; }
    private static float Tri(float phase) { float p = phase % 1f; return p < 0.5f ? 4f * p - 1f : 3f - 4f * p; }

    private static float NoteFreq(int midi) { return 440f * Mathf.Pow(2f, (midi - 69) / 12f); }

    // one sweep from startFreq to endFreq
    private static void Sweep(float[] buf, int start, float time, float f0, float f1, int wave, float vol, float duty = 0.5f)
    {
        int n = (int)(time * Rate);
        float phase = 0f;
        for (int i = 0; i < n && start + i < buf.Length; i++)
        {
            float t = i / (float)n;
            float f = Mathf.Lerp(f0, f1, t);
            phase += f / Rate;
            float s = wave == 0 ? Square(phase, duty) : wave == 1 ? Saw(phase) : wave == 2 ? Tri(phase) : Mathf.Sin(phase * 2f * Mathf.PI);
            float env = Mathf.Min(1f, i / (Rate * 0.004f)) * (1f - t);   // quick attack, fade out
            buf[start + i] += s * vol * env;
        }
    }

    private static void Noise(float[] buf, int start, float time, float vol, int hold, System.Random rng)
    {
        int n = (int)(time * Rate);
        float value = 0f;
        for (int i = 0; i < n && start + i < buf.Length; i++)
        {
            // sample and hold = lower, rumbly noise
            if (i % hold == 0) value = (float)rng.NextDouble() * 2f - 1f;
            float t = i / (float)n;
            buf[start + i] += value * vol * (1f - t) * (1f - t);
        }
    }

    private static float[] Buffer(float seconds) { return new float[(int)(seconds * Rate)]; }

    private static int At(float seconds) { return (int)(seconds * Rate); }

    // ---------------- sound effects ----------------
    private static void Sfx()
    {
        var rng = new System.Random(7);
        float[] b;

        b = Buffer(0.08f); Sweep(b, 0, 0.07f, 900, 1300, 0, 0.5f, 0.25f); Save(b, "SFX/sfx_click");
        b = Buffer(0.1f); Sweep(b, 0, 0.09f, 700, 380, 0, 0.5f, 0.25f); Save(b, "SFX/sfx_back");
        b = Buffer(0.18f); Sweep(b, 0, 0.17f, 280, 720, 0, 0.45f, 0.5f); Save(b, "SFX/sfx_jump");
        b = Buffer(0.14f); Sweep(b, 0, 0.13f, 1400, 300, 0, 0.4f, 0.25f); Save(b, "SFX/sfx_shoot");
        b = Buffer(0.18f); Sweep(b, 0, 0.17f, 650, 140, 1, 0.4f); Save(b, "SFX/sfx_enemy_shoot");

        b = Buffer(0.3f); Sweep(b, 0, 0.28f, 220, 70, 0, 0.45f); Noise(b, 0, 0.2f, 0.35f, 6, rng); Save(b, "SFX/sfx_player_hit");
        b = Buffer(0.08f); Sweep(b, 0, 0.07f, 520, 300, 0, 0.4f, 0.25f); Save(b, "SFX/sfx_enemy_hit");
        b = Buffer(0.7f); Noise(b, 0, 0.65f, 0.8f, 14, rng); Sweep(b, 0, 0.4f, 120, 30, 3, 0.6f); Save(b, "SFX/sfx_explosion");

        b = Buffer(0.2f); Sweep(b, 0, 0.06f, 988, 988, 0, 0.35f, 0.25f); Sweep(b, At(0.06f), 0.13f, 1319, 1319, 0, 0.35f, 0.25f); Save(b, "SFX/sfx_chip");
        b = Buffer(0.45f); Arp(b, new[] { 60, 64, 67, 72, 76 }, 0.07f, 0, 0.35f); Save(b, "SFX/sfx_powerup");
        b = Buffer(0.45f); Arp(b, new[] { 67, 72, 76, 79 }, 0.09f, 2, 0.5f); Save(b, "SFX/sfx_heal");
        b = Buffer(0.25f); Sweep(b, 0, 0.24f, 180, 950, 3, 0.6f); Save(b, "SFX/sfx_bounce");
        b = Buffer(0.4f); Noise(b, 0, 0.38f, 0.5f, 30, rng); Noise(b, At(0.1f), 0.2f, 0.3f, 10, rng); Save(b, "SFX/sfx_crumble");
        b = Buffer(0.35f); Arp(b, new[] { 72, 79, 84 }, 0.1f, 3, 0.5f); Save(b, "SFX/sfx_checkpoint");
        b = Buffer(1.3f); Arp(b, new[] { 60, 64, 67, 72, 67, 72, 76, 79, 84 }, 0.12f, 0, 0.3f); Save(b, "SFX/sfx_level_complete");
        b = Buffer(1.4f); Arp(b, new[] { 67, 63, 60, 55, 48 }, 0.24f, 1, 0.3f); Save(b, "SFX/sfx_game_over");
        b = Buffer(0.3f); Sweep(b, 0, 0.28f, 1600, 1500, 1, 0.18f); Sweep(b, 0, 0.28f, 800, 760, 0, 0.12f); Save(b, "SFX/sfx_laser");
    }

    private static void Arp(float[] buf, int[] notes, float step, int wave, float vol)
    {
        for (int i = 0; i < notes.Length; i++)
        {
            float f = NoteFreq(notes[i]);
            float len = i == notes.Length - 1 ? step * 2.5f : step * 1.2f;
            Sweep(buf, At(i * step), len, f, f, wave, vol, 0.25f);
        }
    }

    // ---------------- music ----------------
    // a song = chord progression + bass + arpeggio + melody + drums
    private class Song
    {
        public string name;
        public float bpm;
        public int root;          // midi note of the key
        public bool minor;
        public int[] chords;      // scale degrees (0 = I, 3 = IV, 4 = V, 5 = vi ...)
        public int seed;
        public bool drums = true;
        public float leadDuty = 0.25f;
        public int bars = 16;
        public float volume = 1f;
    }

    private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
    private static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };

    private static void Music()
    {
        var songs = new List<Song>
        {
            // menu: calm space theme
            new Song { name = "music_menu", bpm = 100, root = 57, minor = true, chords = new[] { 0, 5, 2, 6 }, seed = 1, leadDuty = 0.5f },
            // instructions: slow and soft, no drums
            new Song { name = "music_instructions", bpm = 84, root = 60, minor = false, chords = new[] { 0, 3, 5, 4 }, seed = 2, drums = false, bars = 8 },
            // level select: upbeat
            new Song { name = "music_level_select", bpm = 112, root = 62, minor = false, chords = new[] { 0, 4, 5, 3 }, seed = 3 },
            // level 1 hangar: driving
            new Song { name = "music_level1", bpm = 128, root = 57, minor = true, chords = new[] { 0, 6, 5, 6 }, seed = 4 },
            // level 2 reactor: fast and tense
            new Song { name = "music_level2", bpm = 144, root = 52, minor = true, chords = new[] { 0, 0, 5, 4 }, seed = 5, leadDuty = 0.125f },
            // level 3 outer hull: floaty
            new Song { name = "music_level3", bpm = 118, root = 55, minor = false, chords = new[] { 0, 5, 3, 4 }, seed = 6, leadDuty = 0.5f },
            // game over lose: slow minor
            new Song { name = "music_gameover", bpm = 76, root = 53, minor = true, chords = new[] { 0, 5, 3, 4 }, seed = 7, drums = false, bars = 8 },
            // game over win: happy
            new Song { name = "music_victory", bpm = 120, root = 60, minor = false, chords = new[] { 0, 3, 4, 0 }, seed = 8, bars = 8 },
        };

        foreach (Song song in songs) Save(MakeSong(song), "Music/" + song.name);
    }

    private static float[] MakeSong(Song s)
    {
        var rng = new System.Random(s.seed);
        int[] scale = s.minor ? Minor : Major;
        float beat = 60f / s.bpm;
        float bar = beat * 4f;
        float[] buf = Buffer(bar * s.bars);

        // melody: random walk on the chord notes, made once and repeated so it sounds like a tune
        int stepsPerBar = 8;
        int[] melody = new int[stepsPerBar * 4];
        int degree = 4;
        for (int i = 0; i < melody.Length; i++)
        {
            if (rng.NextDouble() < 0.25) { melody[i] = -1; continue; }   // rest
            degree += rng.Next(-2, 3);
            degree = Mathf.Clamp(degree, 0, 11);
            melody[i] = degree;
        }

        for (int b = 0; b < s.bars; b++)
        {
            int chord = s.chords[b % s.chords.Length];
            float barStart = b * bar;
            int chordRoot = s.root + Degree(scale, chord);

            // bass: 8th notes on the chord root
            for (int e = 0; e < 8; e++)
            {
                int note = chordRoot - 12 + (e % 4 == 3 ? 7 : 0);
                float f = NoteFreq(note);
                Sweep(buf, At(barStart + e * beat / 2f), beat / 2f * 0.9f, f, f, 2, 0.32f);
            }

            // arpeggio: chord notes in 16ths, quiet
            int[] chordNotes = { Degree(scale, chord), Degree(scale, chord + 2), Degree(scale, chord + 4) };
            for (int x = 0; x < 16; x++)
            {
                int note = s.root + 12 + chordNotes[x % 3];
                float f = NoteFreq(note);
                Sweep(buf, At(barStart + x * beat / 4f), beat / 4f * 0.8f, f, f, 0, 0.06f, 0.5f);
            }

            // lead melody, starts after the first 4 bars
            if (b >= 4 || s.bars <= 8)
            {
                for (int m = 0; m < stepsPerBar; m++)
                {
                    int d = melody[(b % 4) * stepsPerBar + m];
                    if (d < 0) continue;
                    int note = s.root + 12 + Degree(scale, d);
                    float f = NoteFreq(note);
                    Sweep(buf, At(barStart + m * beat / 2f), beat / 2f * 0.95f, f, f, 0, 0.13f, s.leadDuty);
                }
            }

            // drums: kick on 1 and 3, snare on 2 and 4, hats on 8ths
            if (s.drums)
            {
                for (int q = 0; q < 4; q++)
                {
                    float t = barStart + q * beat;
                    if (q % 2 == 0) Sweep(buf, At(t), 0.12f, 150, 40, 3, 0.55f);
                    else Noise(buf, At(t), 0.12f, 0.25f, 2, rng);
                    Noise(buf, At(t + beat / 2f), 0.03f, 0.1f, 1, rng);
                }
            }
        }

        Normalize(buf, 0.8f * s.volume);
        return buf;
    }

    private static int Degree(int[] scale, int degree)
    {
        int octave = degree / 7;
        return scale[degree % 7] + octave * 12;
    }

    private static void Normalize(float[] buf, float peak)
    {
        float max = 0.0001f;
        foreach (float v in buf) max = Mathf.Max(max, Mathf.Abs(v));
        float gain = peak / max;
        for (int i = 0; i < buf.Length; i++) buf[i] *= gain;
    }

    // ---------------- wav file ----------------
    private static void Save(float[] samples, string name)
    {
        // short sounds: keep them a bit quieter than full volume
        if (name.StartsWith("SFX")) Normalize(samples, 0.7f);

        string path = AudioDir + "/" + name + ".wav";
        using (var stream = new FileStream(path, FileMode.Create))
        using (var w = new BinaryWriter(stream))
        {
            int dataSize = samples.Length * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataSize);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            w.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1);       // pcm
            w.Write((short)1);       // mono
            w.Write(Rate);
            w.Write(Rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(dataSize);
            foreach (float s in samples)
            {
                w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767f));
            }
        }
    }
}
