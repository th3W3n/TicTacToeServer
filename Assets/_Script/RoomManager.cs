using System;
using System.Collections.Generic;

public class GameRoom
{
    public readonly string Name;
    public readonly List<int> Players = new();
    public readonly List<int> Observers = new();

    public GameRoom(string _name) => Name = _name;

    public bool IsFull => Players.Count == 2; //2 players, but unlimited observers

    public List<int> Members() //everyone in the room
    {
        List<int> members = new(Players);
        members.AddRange(Observers);
        return members;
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