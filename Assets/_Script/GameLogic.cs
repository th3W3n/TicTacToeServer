using UnityEngine;
using System.IO;

public class GameLogic : MonoBehaviour
{
    private AccountManager accountManager;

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

    public void SignUp(int clientID, string name, string pass)
    {
        if (accountManager.TrySignUp(name, pass, out string failReason))
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.SignUpSucceeded, clientID);
        else
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.SignUpFailed, clientID, failReason);
    }

    public void SignIn(int clientID, string name, string pass)
    {
        if (accountManager.TrySignIn(name, pass, out string failReason))
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.SignInSucceeded, clientID);
        else
            NetworkServerProcessing.SendToClient(ServerToClientSignifier.SignInFailed, clientID, failReason);
    }
}