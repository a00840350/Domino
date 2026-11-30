using System;

public enum Language { ES, EN }

[Serializable]
public struct TileEnd
{
    public int conceptId; // 0 = Comodín, 1..6 = Conceptos
    public string word;
    public Language language;

    public TileEnd(int conceptId, string word, Language language)
    {
        this.conceptId = conceptId;
        this.word = word;
        this.language = language;
    }
}

[Serializable]
public class DominoTile
{
    public int tileId;
    public TileEnd endA;
    public TileEnd endB;

    public DominoTile(int id, TileEnd a, TileEnd b)
    {
        tileId = id;
        endA = a;
        endB = b;
    }
}