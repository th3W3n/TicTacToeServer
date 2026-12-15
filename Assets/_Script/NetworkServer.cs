using UnityEngine;
using Unity.Collections;
using System.Collections.Generic;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Error; //for DisconnectReason
using System.Text; //for encoding

public enum TransportPipeline
{
    NotIdentified,
    ReliableAndInOrder,
    FireAndForget
}

//networking only: owns the socket and connections
//forwards everything else to NetworkServerProcessing
public class NetworkServer : MonoBehaviour
{
    //NetworkDriver = wrapper class (with extra features) of a socket
    //owns the socket, sends and receives packets, and keeps track of connections
    private NetworkDriver networkDriver;
    //each NetworkConnection is a lightweight handle (id + version) to a connection
    //stored inside networkDriver; one connection = the link to one remote client
    private NativeList<NetworkConnection> networkConnections;
    private NetworkPipeline reliableAndInOrderPipeline;
    private NetworkPipeline nonReliableNotInOrderedPipeline;

    private readonly Dictionary<int, NetworkConnection> idToConnectionLookup = new();
    private readonly Dictionary<NetworkConnection, int> connectionToIDLookup = new();

    const ushort NetworkPort = 9001;
    const int MaxNumClientConnections = 1000; //initial capacity, not hard limit


    void Start()
    {
        //singleton: only one server may exist
        if (NetworkServerProcessing.GetNetworkServer() != null)
        {
            Debug.LogError("Another NetworkServer existed already");
            Destroy(gameObject);
            return;
        }
        NetworkServerProcessing.SetNetworkServer(this);
        DontDestroyOnLoad(gameObject);

        //Allocator.Persistent = needs manual disposal in memory
        networkConnections = new(MaxNumClientConnections, Allocator.Persistent);
        networkDriver = NetworkDriver.Create();
        reliableAndInOrderPipeline = networkDriver.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage));
        nonReliableNotInOrderedPipeline = networkDriver.CreatePipeline(typeof(FragmentationPipelineStage));

        //NetworkEndpoint = a network target address and port pair
        //AnyIpv4 = any IPv4 address on this machine (0.0.0.0)
        NetworkEndpoint endpoint = NetworkEndpoint.AnyIpv4;
        endpoint.Port = NetworkPort;
        int error = networkDriver.Bind(endpoint);
        if (error != 0)
            Debug.LogError("Failed to bind to port " + NetworkPort);
        else
            networkDriver.Listen();
    }

    void OnDestroy()
    {
        //only the real server clears the registration
        if (NetworkServerProcessing.GetNetworkServer() == this)
            NetworkServerProcessing.SetNetworkServer(null);

        if (networkDriver.IsCreated)
        {
            if (networkConnections.IsCreated)
                for (int i = 0; i < networkConnections.Length; i++)
                    if (networkConnections[i].IsCreated)
                        networkConnections[i].Disconnect(networkDriver);
            networkDriver.ScheduleUpdate().Complete();
            networkDriver.Dispose();
        }
        if (networkConnections.IsCreated) networkConnections.Dispose();
    }

    void Update()
    {
        if (!networkDriver.IsCreated) return;

        //runs at the top of Update so the rest of the frame works with fresh driver state
        networkDriver.ScheduleUpdate().Complete();

        #region Remove Unused Connections

        //length (actually added) not capacity (MaxNumClientConnections)
        for (int i = 0; i < networkConnections.Length; i++)
        {
            if (!networkConnections[i].IsCreated)
            {
                //RemoveAtSwapBack(i) deletes item i quickly
                //by moving the last item into its place
                //instead of shifting everything down
                networkConnections.RemoveAtSwapBack(i);
                i--;
            }
        }

        #endregion

        #region Accept New Connections

        while (AcceptIncomingConnection()) { }

        #endregion

        #region Manage Network Events

        for (int i = 0; i < networkConnections.Length; i++)
        {
            if (!networkConnections[i].IsCreated)
                continue;

            int clientID = connectionToIDLookup[networkConnections[i]];

            while (PopNetworkEventAndCheckForData(
                networkConnections[i],
                out var networkEventType,
                out var streamReader,
                out var pipelineUsedToSendEvent))
            {
                TransportPipeline pipelineUsed = TransportPipeline.NotIdentified;
                if (pipelineUsedToSendEvent == reliableAndInOrderPipeline)
                    pipelineUsed = TransportPipeline.ReliableAndInOrder;
                else if (pipelineUsedToSendEvent == nonReliableNotInOrderedPipeline)
                    pipelineUsed = TransportPipeline.FireAndForget;

                switch (networkEventType)
                {
                    case NetworkEvent.Type.Data:
                        int sizeOfDataBuffer = streamReader.ReadInt();
                        //sizeOfDataBuffer < 0 || sizeOfDataBuffer > remaining
                        //and 0 < sizeOfDataBuffer < remaining is just fine
                        if (sizeOfDataBuffer < 0 || sizeOfDataBuffer > streamReader.Length - streamReader.GetBytesRead())
                        {
                            Debug.LogWarning("Bad message size");
                            break;
                        }
                        byte[] byteBuffer = new byte[sizeOfDataBuffer];
                        streamReader.ReadBytes(byteBuffer);
                        string msg = Encoding.Unicode.GetString(byteBuffer);
                        NetworkServerProcessing.ReceiveMessageFromClient(msg, clientID, pipelineUsed);
                        break;
                    case NetworkEvent.Type.Disconnect:
                        DisconnectReason reason = (DisconnectReason)streamReader.ReadByte();
                        Debug.Log("Client " + clientID + " disconnected: " + reason);
                        NetworkServerProcessing.DisconnectionEvent(clientID);
                        idToConnectionLookup.Remove(clientID);
                        connectionToIDLookup.Remove(networkConnections[i]);
                        networkConnections[i] = default;
                        break;
                }
            }
        }

        #endregion
    }

    private bool AcceptIncomingConnection()
    {
        //returns the next client waiting to connect
        NetworkConnection connection = networkDriver.Accept();
        if (connection == default) return false; //if nobody is waiting

        networkConnections.Add(connection);

        //lowest free id, so ids of disconnected clients get reused
        int id = 0;
        while (idToConnectionLookup.ContainsKey(id)) id++;
        idToConnectionLookup.Add(id, connection);
        connectionToIDLookup.Add(connection, id);

        NetworkServerProcessing.ConnectionEvent(id);
        return true;
    }

    private bool PopNetworkEventAndCheckForData(
        NetworkConnection networkConnection,
        out NetworkEvent.Type networkEventType,
        out DataStreamReader streamReader,
        out NetworkPipeline pipelineUsedToSendEvent)
    {
        networkEventType = networkConnection.PopEvent(networkDriver, out streamReader, out pipelineUsedToSendEvent);

        if (networkEventType == NetworkEvent.Type.Empty)
            return false;
        return true;
    }

    public void SendMessageToClient(
        string msg,
        int connectionID,
        TransportPipeline pipeline)
    {
        if (!idToConnectionLookup.TryGetValue(connectionID, out NetworkConnection connection))
        {
            Debug.LogWarning("SendMessageToClient: no client with id " + connectionID);
            return;
        }

        NetworkPipeline networkPipeline = pipeline == TransportPipeline.FireAndForget
            ? nonReliableNotInOrderedPipeline
            : reliableAndInOrderPipeline;

        int status = networkDriver.BeginSend(networkPipeline, connection, out var streamWriter);
        if (status != 0)
        {
            Debug.LogWarning("BeginSend failed: " + status);
            return;
        }

        byte[] msgAsByteArray = Encoding.Unicode.GetBytes(msg);
        streamWriter.WriteInt(msgAsByteArray.Length);
        streamWriter.WriteBytes(msgAsByteArray);
        int sent = networkDriver.EndSend(streamWriter);
        if (sent < 0)
            Debug.LogWarning("EndSend failed: " + sent);
    }
}