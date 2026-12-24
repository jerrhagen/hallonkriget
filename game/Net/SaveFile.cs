using System;
using System.IO;
using System.IO.Compression;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game.Net;

/// <summary>
/// En sparfil: matchens repris, och efter den en ögonblicksbild av hur det stod till när den sparades.
///
/// Reprisen är sanningen. Den går att läsa så länge reglerna är desamma, men att spela upp en timslång match tar sekunder.
/// Bilden (sim/Replay/Snapshot.cs) laddas på en bråkdel, men bara av samma bygge av spelet. Saknas den, är den trasig eller
/// kommer den från ett annat bygge spelas reprisen upp. Den som bara läser repriser ser inte bilden: den ligger efter slutet.
///
/// Utan Godot, så att den provas av sim.tests och mäts av sim.cli.
/// </summary>
public static class SaveFile
{
    /// <summary>Det som följer med i bilden: matchen, och de två som har följt den från början.</summary>
    public sealed record Moment(GameState State, MatchMemory Memory, Advisor Advisor);

    private static readonly byte[] Magic = "HKBILD01"u8.ToArray();

    /// <summary>Reprisen, och bilden om det finns en. Går bilden inte att skriva sparas matchen ändå.</summary>
    public static byte[] Write(SimReplay replay, Moment? moment) => Take(replay, moment)();

    /// <summary>
    /// Skriver av matchen som den är nu, och svarar med det som är kvar att göra: att packa ihop bilden. Det tar längre tid än
    /// att skriva av den, men rör inte matchen, så det går att göra på en annan tråd medan den fortsätter.
    /// </summary>
    public static Func<byte[]> Take(SimReplay replay, Moment? moment)
    {
        byte[] whole = replay.ToBytes();
        if (moment is null) return () => whole;
        byte[] picture;
        ulong build, hash = moment.State.Hash();
        int tick = moment.State.TickCount;
        try
        {
            picture = Snapshot.Write(moment, moment.State.Data);
            build = Snapshot.Build(typeof(Moment), moment.State.Data);
        }
        catch (Exception e) when (e is NotSupportedException or InvalidOperationException or ArgumentException)
        {
            return () => whole;
        }
        return () =>
        {
            using var packed = new MemoryStream();
            using (var zip = new BrotliStream(packed, CompressionLevel.Fastest, leaveOpen: true)) zip.Write(picture);
            byte[] bytes = packed.ToArray();
            using var file = new MemoryStream();
            using var writer = new BinaryWriter(file);
            writer.Write(whole);
            writer.Write(Magic);
            writer.Write(build);
            writer.Write(tick);
            writer.Write(hash);
            writer.Write(Snapshot.Checksum(bytes));
            writer.Write(bytes.Length);
            writer.Write(bytes);
            writer.Flush();
            return file.ToArray();
        };
    }

    /// <summary>
    /// Läser filen. Moment är null när matchen måste spelas upp i stället. En trasig repris ger samma fel som i Replay.Read.
    /// </summary>
    public static (SimReplay Replay, Moment? Moment) Read(byte[] bytes, GameData data)
    {
        using var file = new MemoryStream(bytes, writable: false);
        var replay = SimReplay.Read(file);
        if (!replay.Fits(data)) return (replay, null);
        try
        {
            return (replay, ReadMoment(file, replay, data));
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Vad som än är fel på bilden går matchen att spela upp.
            return (replay, null);
        }
    }

    private static Moment? ReadMoment(Stream file, SimReplay replay, GameData data)
    {
        using var reader = new BinaryReader(file, System.Text.Encoding.UTF8, leaveOpen: true);
        if (!reader.ReadBytes(Magic.Length).AsSpan().SequenceEqual(Magic)) return null;
        if (reader.ReadUInt64() != Snapshot.Build(typeof(Moment), data) || reader.ReadInt32() != replay.EndTick) return null;
        ulong hash = reader.ReadUInt64(), checksum = reader.ReadUInt64();
        int length = reader.ReadInt32();
        // En längd som inte ryms i filen är en trasig bild. Utan frågan bad ReadBytes om så mycket minne som längden sade.
        if (length < 0 || length > file.Length - file.Position) return null;
        byte[] bytes = reader.ReadBytes(length);
        if (bytes.Length != length || Snapshot.Checksum(bytes) != checksum) return null;
        using var unpacked = new MemoryStream();
        using (var zip = new BrotliStream(new MemoryStream(bytes), CompressionMode.Decompress)) zip.CopyTo(unpacked);
        var moment = Snapshot.Read<Moment>(unpacked.ToArray(), data);
        return moment.State.TickCount == replay.EndTick && moment.State.Hash() == hash ? moment : null;
    }
}
