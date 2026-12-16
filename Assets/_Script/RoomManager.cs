using System;
using System.Collections.Generic;

public class GameRoom
{
    public readonly string Name;
    public readonly List<int> Players = new(); //[0] = X (creator), [1] = O
    public readonly List<int> Observers = new();

    public readonly char[] Board = new char[9];
    public char Turn { get; private set; } = NetworkProtocol.X;
    public int LastCell { get; private set; } = -1;
    public string Result { get; private set; }

    //all winning lines listed
    static readonly int[][] WinLines =
    {
        new[] {0,1,2}, new[] {3,4,5}, new[] {6,7,8}, //rows
        new[] {0,3,6}, new[] {1,4,7}, new[] {2,5,8}, //columns
        new[] {0,4,8}, new[] {2,4,6}, //diagonals
    };

    public GameRoom(string _name)
    {
        Name = _name;
        Array.Fill(Board, NetworkProtocol.Empty);
    }

    public bool IsFull => Players.Count == 2; //2 players, but unlimited observers
    public bool IsGameOver => Result != null;

    public List<int> Members() //everyone in the room
    {
        List<int> members = new(Players);
        members.AddRange(Observers);
        return members;
    }

    public bool TryMove(int _clientID, int _cell)
    {
        if (!IsFull || IsGameOver) return false;
        int currentPlayer = Turn == NetworkProtocol.X ? Players[0] : Players[1];
        if (_clientID != currentPlayer) return false;
        if (_cell < 0 || _cell >= Board.Length || Board[_cell] != NetworkProtocol.Empty)
            return false;

        Board[_cell] = Turn;
        LastCell = _cell;
        Turn = Turn == NetworkProtocol.X ? NetworkProtocol.O : NetworkProtocol.X;
        Result = CheckResult();
        return true;
    }
    private string CheckResult()
    {
        foreach (int[] line in WinLines)
        {
            char c = Board[line[0]];
            if (c != NetworkProtocol.Empty && c == Board[line[1]] && c == Board[line[2]])
                return c.ToString(); //win
        }
        return Array.IndexOf(Board, NetworkProtocol.Empty) < 0 ? //-1 = nothing found
            NetworkProtocol.Draw : null;
    }
}

public class RoomManager
{
    private readonly Dictionary<string, GameRoom> rooms = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, GameRoom> clientToRoomLookup = new();

    public GameRoom GetRoomOfClient(int _clientID)
    {
        clientToRoomLookup.TryGetValue(_clientID, out GameRoom room);
        return room;
    }

    public GameRoom CreateOrJoinRoom(int _clientID, string _roomName)
    {
        if (!rooms.TryGetValue(_roomName, out GameRoom room))
        {
            room = new GameRoom(_roomName);
            rooms.Add(_roomName, room);
        }
        if (room.IsFull)
            room.Observers.Add(_clientID);
        else
            room.Players.Add(_clientID);
        clientToRoomLookup.Add(_clientID, room);
        return room;
    }
    public void LeaveRoom(int _clientID)
    {
        GameRoom room = GetRoomOfClient(_clientID);
        if (room == null) return;
        room.Players.Remove(_clientID);
        room.Observers.Remove(_clientID);
        clientToRoomLookup.Remove(_clientID);
        if (room.Players.Count == 0)
            CloseRoom(room);
    }
    public void CloseRoom(GameRoom _room)
    {
        foreach (int member in _room.Members())
            clientToRoomLookup.Remove(member);
        rooms.Remove(_room.Name);
    }
}