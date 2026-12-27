using System.Text.Json;

namespace Hallonkriget.Sim.Data;

/// <summary>
/// Vad en enhet heter och hur den ser ut på en av gårdarna: "camps" i units.json. Reglerna läser det aldrig, och det ingår
/// inte i GameData.Fingerprint, så att namn och figurer kan ändras utan att en gammal match spelas annorlunda.
/// </summary>
/// <param name="Name">Namnet i bestämd form, med stor bokstav: "Krattkompaniet".</param>
/// <param name="Figure">Klippdockans namn i art/people/folk.py eller art/animals/djur.py. Ikonen är samma figur.</param>
/// <param name="Looks">Så många utseenden finns: Figure, Figure_2, Figure_3 och så vidare.</param>
/// <param name="Line">Vad enheten är bra på och vad den ska akta sig för, i rutan vid musen.</param>
/// <param name="Story">Vilka de är. Till handboken, och till den som ska rita dem.</param>
/// <param name="Proper">Ett egennamn, som Rosa och Grållen: stor bokstav också mitt i en mening.</param>
public sealed record UnitLook(string Name, string Figure, int Looks = 1, string Line = "", string Story = "", bool Proper = false)
{
    /// <summary>Utseendet för den som har numret, 0 och uppåt.</summary>
    public string FigureOf(int look) => look % Looks == 0 ? Figure : $"{Figure}_{look % Looks + 1}";

    /// <summary>
    /// Enhetens utseende i lägret, ur "camps". Det som inte står där är som i enheten själv, och figuren heter då som
    /// enheten, för maskiner och det som sitter i ett hus.
    /// </summary>
    internal static UnitLook Read(JsonElement root, string camp, string id, string name)
    {
        if (!root.TryGetProperty("camps", out var camps) || !camps.TryGetProperty(camp, out var units) || !units.TryGetProperty(id, out var u)) return new UnitLook(name, id);
        string Text(string property, string fallback) => u.TryGetProperty(property, out var v) ? v.GetString() ?? fallback : fallback;
        int looks = u.TryGetProperty("looks", out var n) ? n.GetInt32() : 1;
        if (looks < 1) throw new GameDataException($"units.json, {camp}: {id} måste ha minst ett utseende");
        return new UnitLook(Text("name", name), Text("figure", (camp == "torpet" ? "t_" : "s_") + id), looks, Text("line", ""), Text("story", ""),
            u.TryGetProperty("proper", out var proper) && proper.GetBoolean());
    }

    /// <summary>En felstavad enhet i "camps" skulle annars bara tyst få fel namn.</summary>
    internal static void Check(JsonElement root)
    {
        if (!root.TryGetProperty("camps", out var camps)) return;
        foreach (var camp in camps.EnumerateObject())
        {
            if (camp.Name is not ("torpet" or "storgarden")) throw new GameDataException($"units.json, camps: okänt läger {camp.Name}");
            foreach (var look in camp.Value.EnumerateObject())
            {
                bool known = false;
                foreach (var u in root.GetProperty("units").EnumerateArray()) known |= u.GetProperty("id").GetString() == look.Name;
                if (!known) throw new GameDataException($"units.json, camps: okänd enhet {look.Name}");
            }
        }
    }
}
