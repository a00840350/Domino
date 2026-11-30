using System.Collections.Generic;
using UnityEngine;

public static class TileDatabase
{
    private static Dictionary<int, DominoTile> _tilesById;

    // Definición de los 7 conceptos base (0 = Comodín, 1..6 = Vocabulario)
    private static readonly (string es, string en)[] Concepts = new[]
    {
        ("[Comodín]", "[Wildcard]"), // C0
        ("Agua",      "Water"),      // C1
        ("Fuego",     "Fire"),       // C2
        ("Libro",     "Book"),       // C3
        ("Tiempo",    "Time"),       // C4
        ("Llave",     "Key"),        // C5
        ("Puente",    "Bridge")      // C6
    };

    public static void Initialize()
    {
        if (_tilesById != null) return;

        _tilesById = new Dictionary<int, DominoTile>();
        int idCounter = 0;

        for (int i = 0; i < Concepts.Length; i++)
        {
            for (int j = i; j < Concepts.Length; j++)
            {
                // Alternamos la asignación de idiomas para que cada concepto 
                // aparezca exactamente 4 veces en ES y 4 veces en EN.
                bool swapLanguages = (i + j) % 2 == 1;

                TileEnd endA = swapLanguages
                    ? new TileEnd(i, Concepts[i].en, Language.EN)
                    : new TileEnd(i, Concepts[i].es, Language.ES);

                TileEnd endB = swapLanguages
                    ? new TileEnd(j, Concepts[j].es, Language.ES)
                    : new TileEnd(j, Concepts[j].en, Language.EN);

                _tilesById.Add(idCounter, new DominoTile(idCounter, endA, endB));
                idCounter++;
            }
        }
    }

    public static DominoTile GetTileById(int id)
    {
        Initialize();
        return _tilesById.TryGetValue(id, out var tile) ? tile : null;
    }

    public static List<int> GetAllTileIds()
    {
        Initialize();
        return new List<int>(_tilesById.Keys);
    }
}