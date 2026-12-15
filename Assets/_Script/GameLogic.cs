using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;

public class GameLogic : MonoBehaviour
{
    private AccountManager accountManager;
    private readonly RoomManager roomManager = new();
    private readonly Dictionary<int, string> signedInNames = new();

    private void Start()
    {
        NetworkServerProcessing.SetGameLogic(this);

        string projectFolder = Directory.GetParent(Application.dataPath).FullName;
        string filePath = Path.Combine(projectFolder, "Accounts.txt");
        accountManager = new(filePath);
    }
    private void OnDestroy()
    {
        NetworkServerProcessing.SetGameLogic(null);
    }


    #region Accounts

    public void SignUp(int clientID, string name, string pass)
    {
        if (accountManager.TrySignUp(name, pass, out string failReason))
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.SignUpSucceeded, clientID);
        else
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.SignUpFailed, clientID, failReason);
    }
    public void SignIn(int clientID, string name, string pass)
    {
        if (!accountManager.TrySignIn(name, pass, out string failReason))
        {
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.SignInFailed, clientID, failReason);
            return;
        }
        if (IsAccountInUse(name))
        {
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.SignInFailed, clientID, "Account already signed in");
            return;
        }

        signedInNames[clientID] = name;
        Debug.Log("Client " + clientID + " signed in as " + name);
        NetworkServerProcessing.SendToClient(ServerToClientSignifier.SignInSucceeded, clientID);
    }

    //names are case-insensitive, like in AccountManager
    private bool IsAccountInUse(string name)
    {
        foreach (string signedInName in signedInNames.Values)
            if (string.Equals(signedInName, name, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
    private string NameOf(int clientID) =>
        signedInNames.TryGetValue(clientID, out string name) ? name : "Unknown";

    #endregion


    #region Game Rooms

    public void CreateOrJoinRoom(int clientID, string roomName)
    {
        string failReason = null;
        if (!signedInNames.ContainsKey(clientID)) failReason = "Please sign in first";
        else if (!NetworkProtocol.IsValidField(roomName)) failReason = "Room name cannot be empty or contain ',' or '*'";
        else if (roomManager.GetRoomOfClient(clientID) != null) failReason = "Already in a room";
        if (failReason != null)
        {
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.CreateOrJoinRoomFailed, clientID, failReason);
            return;
        }

        GameRoom room = roomManager.CreateOrJoinRoom(clientID, roomName);
        Debug.Log(NameOf(clientID) + " joined room " + room.Name);

        if (room.Observers.Contains(clientID)) //game already started, joined as observer
        {
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.ObserverStarted, clientID,
                NameOf(room.Players[0]) + NetworkProtocol.Separator + NameOf(room.Players[1]));
        }
        else if (!room.IsFull) //room created
        {
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.WaitingForOpponent, clientID, room.Name);
        }
        else //game started
        {
            int playerX = room.Players[0];
            int playerO = room.Players[1];
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.GameStarted, playerX,
                NameOf(playerO) + NetworkProtocol.Separator + NetworkProtocol.X);
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.GameStarted, playerO,
                NameOf(playerX) + NetworkProtocol.Separator + NetworkProtocol.O);
        }
    }
    public void LeaveRoom(int clientID)
    {
        GameRoom room = roomManager.GetRoomOfClient(clientID);
        if (room == null) return;
        Debug.Log(NameOf(clientID) + " left room " + room.Name);

        if (room.IsFull && room.Players.Contains(clientID))
        {
            SendToRoom(room, ServerToClientSignifier.RoomClosed, NameOf(clientID) + " left the game", clientID);
            //player leaving room after 2 players are filled closes the room directly
            roomManager.CloseRoom(room);
        }
        else
            //observer quitely leaves, or a waiting player leaving closes the room as well
            roomManager.LeaveRoom(clientID);
    }
    private void SendToRoom(GameRoom room, ServerToClientSignifier signifier, string data, int exceptClientID = -1)
    {
        foreach (int member in room.Members())
            if (member != exceptClientID)
                NetworkServerProcessing.SendToClient(signifier, member, data);
    }

    #endregion


    #region Connection

    public void OnClientDisconnected(int clientID)
    {
        LeaveRoom(clientID);
        if (signedInNames.Remove(clientID, out string name))
            Debug.Log(name + " signed out (client " + clientID + " disconnected)");
    }

    #endregion
}