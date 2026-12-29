using System;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Sight;

namespace Hallonkriget.Game.View;

/// <summary>Bygget steg för steg, i samma ordning som skedena i tidkartan (art/kit/liv.py).</summary>
public enum BuildStep { Ground, Frame, Rafters, Walls, Roof, Chimney, Openings, Paint }

/// <summary>
/// Vad som är gjort på ett bygge. Simuleringen räknar bara arbete och levererat material. Här fördelas arbetet på
/// skedena efter vad det var för material: sten går till grunden och skorstenen (och en stenvägg), brädor till resten.
/// Saknas stenen till skorstenen byggs det andra klart, och skorstenen väntar.
/// </summary>
public sealed class BuildProgress
{
    public const int Steps = 8;

    /// <summary>Hur mycket arbete varje skede är, mot de andra som görs av samma material.</summary>
    private static readonly float[] Weight = { 0.62f, 0.17f, 0.15f, 0.22f, 0.20f, 0.38f, 0.08f, 0.23f };

    private readonly Building _building;

    /// <summary>Bygget som det såg ut när någon såg det sist, eller null när det syns nu (Eyesight).</summary>
    public HouseMemory? Remembered { get; set; }
    private readonly int _stone, _wood, _units;
    private readonly bool[] _ofStone = new bool[Steps];
    private readonly float[] _size = new float[Steps];
    private readonly float[] _spent = new float[Steps];
    private float _seen;

    public BuildProgress(Building building, GameData data, bool chimney, bool stoneWalls)
    {
        _building = building;
        _stone = _wood = -1;
        int stones = 0;
        foreach (var c in building.Def.Cost)
        {
            _units += c.Count;
            if (data.Goods[c.Good].Id == "sten") (_stone, stones) = (c.Good, c.Count);
            else _wood = c.Good;
        }
        _units = Math.Max(1, _units);
        _ofStone[0] = _ofStone[5] = stones > 0;
        _ofStone[3] = stones > 1 && stoneWalls;
        float woodWeight = 0, stoneWeight = 0;
        for (int i = 0; i < Steps; i++)
        {
            if (i == 5 && !chimney) continue;
            if (_ofStone[i]) stoneWeight += Weight[i];
            else woodWeight += Weight[i];
        }
        float share = stones / (float)_units;
        for (int i = 0; i < Steps; i++)
            _size[i] = i == 5 && !chimney ? 0 : _ofStone[i] ? share * Weight[i] / stoneWeight : (1 - share) * Weight[i] / woodWeight;
    }

    /// <summary>Hur långt skedet har kommit, 0 till 1. Ett skede som huset inte har är klart från början.</summary>
    public float this[int step] => _size[step] <= 0 ? 1 : Math.Min(1, _spent[step] / _size[step]);

    /// <summary>Så många sekunder tar skedet när två hjälps åt.</summary>
    public float Seconds(BuildStep step) => _size[(int)step] * _building.Def.BuildTicks / (2f * Hallonkriget.Sim.GameState.TicksPerSecond);

    /// <summary>Skedet som senast fick arbete.</summary>
    public BuildStep Now { get; private set; }

    /// <summary>Hela husets andel, 0 till 1.</summary>
    public float Done => _seen;

    /// <summary>Läser av bygget och lägger det nya arbetet på det första skedet som har material.</summary>
    public void Update()
    {
        float done = _building.Def.BuildTicks == 0 ? 1 : (Remembered?.WorkDone ?? _building.WorkDone) / (float)_building.Def.BuildTicks;
        if ((Remembered?.Stage ?? _building.Stage) == BuildingStage.Demolishing || done < _seen)
        {
            Backwards(done);
            return;
        }
        float left = done - _seen;
        _seen = done;
        while (left > 1e-5f)
        {
            int step = Next(out float room);
            if (step < 0) break;
            float used = Math.Min(left, room);
            _spent[step] += used;
            left -= used;
            Now = (BuildStep)step;
        }
    }

    /// <summary>Det första skedet som inte är klart och vars material har kommit, och hur mycket som går att göra av det nu.</summary>
    private int Next(out float room)
    {
        int first = -1;
        for (int i = 0; i < Steps; i++)
        {
            float left = _size[i] - _spent[i];
            if (left <= 1e-5f) continue;
            if (first < 0) first = i;
            room = Math.Min(left, Delivered(_ofStone[i]) - Spent(_ofStone[i]));
            if (room > 1e-5f) return i;
        }
        // Avrundning: arbetet är gjort, så det måste synas någonstans.
        room = first < 0 ? 0 : _size[first] - _spent[first];
        return first;
    }

    private float Delivered(bool stone)
    {
        int good = stone ? _stone : _wood;
        if (good < 0) return stone ? 0 : 1;
        foreach (var c in _building.Def.Cost)
            if (c.Good == good) return (c.Count - _building.MaterialNeeded(good)) / (float)_units;
        return 0;
    }

    private float Spent(bool stone)
    {
        float sum = 0;
        for (int i = 0; i < Steps; i++) if (_ofStone[i] == stone) sum += _spent[i];
        return sum;
    }

    /// <summary>
    /// Ett bygge som rivs innan det är klart, från där det står: det sista först. Ett skede som väntar på material är kvar som det var, i
    /// stället för att fyllas på som av Backwards.
    /// </summary>
    public void TakeDown(float done)
    {
        float off = _seen - done;
        _seen = done;
        for (int i = Steps - 1; i >= 0; i--)
        {
            float loose = Math.Clamp(off, 0, _spent[i]);
            _spent[i] -= loose;
            off -= loose;
            if (_spent[i] > 0)
            {
                Now = (BuildStep)i;
                break;
            }
        }
    }

    /// <summary>Ett hus som rivs är ett bygge baklänges, det sista först.</summary>
    public void Backwards(float done)
    {
        _seen = done;
        float left = done;
        for (int i = 0; i < Steps; i++)
        {
            _spent[i] = Math.Min(left, _size[i]);
            left -= _spent[i];
            if (_spent[i] > 0) Now = (BuildStep)i;
        }
    }
}
