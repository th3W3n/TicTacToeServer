using UnityEngine;

//routes network events: parses client messages and calls GameLogic
//knows nothing about sockets (NetworkServer) or game rules (GameLogic)
static public class NetworkServerProcessing
{
    #region Setup

    static NetworkServer networkServer;
    static GameLogic gameLogic;

    static public void SetNetworkServer(NetworkServer _server)
    {
        networkServer = _server;
    }
    static public NetworkServer GetNetworkServer()
    {
        return networkServer;
    }
    static public void SetGameLogic(GameLogic _logic)
    {
        gameLogic = _logic;
    }

    #endregion


    #region Send and Receive Data Functions

    static public void ReceiveFromClient
    (string msg, int clientConnectionID, TransportPipeline pipeline)
    {
        Debug.Log("Network msg received =  " + msg + ", from connection id = " + clientConnectionID + ", from pipeline = " + pipeline);

        string[] csv = msg.Split(NetworkProtocol.Separator);
        if (!int.TryParse(csv[0], out int signifierValue))
        {
            Debug.LogWarning("Message without a valid signifier from client " + clientConnectionID + ": " + msg);
            return;
        }
        if (gameLogic == null)
        {
            Debug.LogWarning("No GameLogic registered");
            return;
        }

        switch ((ClientToServerSignifier)signifierValue)
        {
            case ClientToServerSignifier.SignUp:
                //expects exactly "1,name,pass"
                //more parts means name or pass contained a separator
                if (csv.Length != 3)
                {
                    SendToClient(ServerToClientSignifier.SignUpFailed, clientConnectionID, ServerText.InvalidAccount);
                    break;
                }
                gameLogic.SignUp(clientConnectionID, csv[1], csv[2]);
                break;
            case ClientToServerSignifier.SignIn:
                if (csv.Length != 3)
                {
                    SendToClient(
                        ServerToClientSignifier.SignInFailed,
                        clientConnectionID,
                        ServerText.InvalidAccount);
                    break;
                }
                gameLogic.SignIn(clientConnectionID, csv[1], csv[2]);
                break;
            case ClientToServerSignifier.CreateOrJoinRoom:
                if (csv.Length != 2)
                {
                    SendToClient(ServerToClientSignifier.CreateOrJoinRoomFailed, clientConnectionID, ServerText.InvalidRoomName);
                    break;
                }
                gameLogic.CreateOrJoinRoom(clientConnectionID, csv[1]);
                break;
            case ClientToServerSignifier.LeaveRoom:
                gameLogic.LeaveRoom(clientConnectionID);
                break;
            case ClientToServerSignifier.SignOut:
                gameLogic.SignOut(clientConnectionID);
                break;
            case ClientToServerSignifier.SendChat:
                if (csv.Length == 2)
                    gameLogic.SendChat(clientConnectionID, csv[1]);
                break;
            case ClientToServerSignifier.MakeMove:
                if (csv.Length == 2 && int.TryParse(csv[1], out int cell))
                    gameLogic.MakeMove(clientConnectionID, cell);
                break;
            default:
                Debug.LogWarning("Unknown signifier " + signifierValue + " from client " + clientConnectionID);
                break;
        }
    }

    static public void SendToClient(
        ServerToClientSignifier signifier,
        int clientConnectionID,
        string data = null,
        TransportPipeline pipeline = TransportPipeline.ReliableAndInOrder)
    {
        if (networkServer == null)
        {
            Debug.LogWarning("SendMessageToClient: no NetworkServer registered");
            return;
        }
        string msg = ((int)signifier).ToString();
        if (data != null)
            msg += NetworkProtocol.Separator + data;
        networkServer.SendMessageToClient(msg, clientConnectionID, pipeline);
    }

    #endregion


    #region Connection Events

    static public void ConnectionEvent(int clientConnectionID)
    {
        Debug.Log("Client connection, ID == " + clientConnectionID);
    }
    static public void DisconnectionEvent(int clientConnectionID)
    {
        Debug.Log("Client disconnection, ID == " + clientConnectionID);
        if (gameLogic != null)
            gameLogic.OnClientDisconnected(clientConnectionID);
    }

    #endregion
}