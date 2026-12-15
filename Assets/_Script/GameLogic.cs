using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;

public class GameLogic : MonoBehaviour
{
    private AccountManager accountManager;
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

    #endregion


    #region Connection

    public void OnClientDisconnected(int clientID)
    {
        if (signedInNames.Remove(clientID, out string name))
            Debug.Log(name + " signed out (client " + clientID + " disconnected)");
    }

    #endregion
}