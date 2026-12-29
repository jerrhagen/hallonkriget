using System;
using System.Buffers.Binary;

namespace Hallonkriget.Game.Net;

/// <summary>
/// Det första paketet i ENets sätt att ansluta (CONNECT), och svaret på det (VERIFY_CONNECT), byte för byte. Godot kan inte ropa till
/// alla i hemnätet med ENet: det skickar ropet, men känner inte igen svaret, som kommer från en annan adress. Därför gör HomeSearch det
/// själv. Klarar sig utan Godot. Formatet är ENets protokoll 1.3 (protocol.h) och har inte ändrats sedan 2010.
/// </summary>
public static class EnetCall
{
    private const int Length = 52, AnswerLength = 44;
    private const byte Connect = 2, VerifyConnect = 3, WantsReceipt = 0x80;
    private const ushort HasTime = 0x8000, NoPeerYet = 0x0FFF;

    /// <summary>number skiljer det här ropet från andras, och kommer tillbaka i svaret.</summary>
    public static byte[] Write(uint number)
    {
        var data = new byte[Length];
        int at = 0;
        void Put8(byte v) => data[at++] = v;
        void Put16(ushort v) { BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(at), v); at += 2; }
        void Put32(uint v) { BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(at), v); at += 4; }
        Put16(NoPeerYet | HasTime);
        Put16(0);                 // klockan när det skickades
        Put8(Connect | WantsReceipt);
        Put8(0xFF);               // kanalen för sådant här
        Put16(1);                 // det första paketet
        Put16(0);                 // vårt nummer på värden
        Put8(0xFF);               // två nummer för samtalet, som värden väljer
        Put8(0xFF);
        Put32(1392);              // så stort får ett paket vara
        Put32(65536);             // fönstret
        Put32(2);                 // kanaler, som i EnetTransport
        Put32(0);                 // bandbredd, in och ut: ingen gräns
        Put32(0);
        Put32(5000);              // strypningen: ENets egna tal
        Put32(2);
        Put32(2);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(at), number);
        return data;
    }

    /// <summary>Är det här en värds svar på just det ropet?</summary>
    public static bool IsAnswer(ReadOnlySpan<byte> data, ReadOnlySpan<byte> call)
    {
        if (data.Length < 2) return false;
        int start = (BinaryPrimitives.ReadUInt16BigEndian(data) & HasTime) != 0 ? 4 : 2;
        if (data.Length < start + AnswerLength || (data[start] & 0x0F) != VerifyConnect) return false;
        return data.Slice(start + AnswerLength - 4, 4).SequenceEqual(call.Slice(Length - 8, 4));
    }
}
