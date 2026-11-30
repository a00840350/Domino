using System.Collections.Generic;
using UnityEngine;

public class BoardManager : MonoBehaviour
{
    private readonly LinkedList<DominoTile> _playedChain = new LinkedList<DominoTile>();

    public TileEnd LeftOpenEnd { get; private set; }
    public TileEnd RightOpenEnd { get; private set; }
    public bool IsEmpty => _playedChain.Count == 0;
    public int PlayedCount => _playedChain.Count;

    public void ResetBoard()
    {
        _playedChain.Clear();
    }

    /// <summary>
    /// Coloca una ficha en el tablero y actualiza el extremo abierto correspondiente.
    /// </summary>
    /// <param name="tile">Ficha jugada</param>
    /// <param name="placeOnLeft">True = extremo izquierdo, False = extremo derecho</param>
    /// <param name="connectedWithEndA">True = el extremo A de la ficha hizo match con el tablero</param>
    /// <param name="declaredWildcardEnd">Si el extremo libre resultante es comodín, qué valor eligió el jugador</param>
    public void AddTile(DominoTile tile, bool placeOnLeft, bool connectedWithEndA, TileEnd? declaredWildcardEnd = null)
    {
        if (IsEmpty)
        {
            _playedChain.AddFirst(tile);
            LeftOpenEnd = tile.endA;
            RightOpenEnd = tile.endB;
            return;
        }

        // El extremo que queda libre hacia afuera es el opuesto al que conectó
        TileEnd newOpenEnd = connectedWithEndA ? tile.endB : tile.endA;

        // Si el extremo que queda libre es un comodín (ID 0), aplicamos el valor declarado por el jugador
        if (newOpenEnd.conceptId == 0 && declaredWildcardEnd.HasValue)
        {
            newOpenEnd = declaredWildcardEnd.Value;
        }

        if (placeOnLeft)
        {
            _playedChain.AddFirst(tile);
            LeftOpenEnd = newOpenEnd;
        }
        else
        {
            _playedChain.AddLast(tile);
            RightOpenEnd = newOpenEnd;
        }
    }

    public void RemoveLastTile(bool fromLeft)
    {
        if (IsEmpty) return;

        if (fromLeft) _playedChain.RemoveFirst();
        else _playedChain.RemoveLast();

        // Recalcular extremos si aún quedan fichas (útil para Undo local)
        if (!IsEmpty)
        {
            LeftOpenEnd = _playedChain.First.Value.endA;
            RightOpenEnd = _playedChain.Last.Value.endB;
        }
    }
}