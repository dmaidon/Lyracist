// Edited on Dec 15, 2026 @ 07:08:25 -> Add XML summary element to MoveOpeningItem documentation comment
using System.Collections.Generic;
using Lyracist.Models;

namespace Lyracist.Core.Interfaces;

public interface IPlaylistService
{
    List<PlaylistTrack> GetOpeningPlaylist();
    List<PlaylistTrack> GetFillInPlaylist();
    List<PlaylistTrack> GetEndRotationPlaylist();

    void AddSongToOpening(int songId);
    void AddSongToFillIn(int songId);
    void AddSongToEndRotation(int songId);

    void RemoveFromOpening(int itemId);
    void RemoveFromFillIn(int itemId);
    void RemoveFromEndRotation(int itemId);

    /// <summary>Moves an item up or down within the Opening playlist.</summary>
    /// <param name="itemId">Playlist item identifier.</param>
    /// <param name="direction">-1 to move up, +1 to move down.</param>
    void MoveOpeningItem(int itemId, int direction);
    void MoveFillInItem(int itemId, int direction);
    void MoveEndRotationItem(int itemId, int direction);
}
