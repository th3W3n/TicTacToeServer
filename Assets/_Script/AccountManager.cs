using System;
using System.Collections.Generic;
using System.IO;

public class AccountManager
{
    //<name, pass>: names are case=insensitive
    private readonly Dictionary<string, string> accounts =
    new(StringComparer.OrdinalIgnoreCase);
    private readonly string filePath;

    public AccountManager(string _filePath)
    {
        filePath = _filePath;
        LoadAccounts();
    }

    public bool TrySignUp(string _name, string _pass, out string _failReason)
    {
        if (!NetworkProtocol.IsValidField(_name) || !NetworkProtocol.IsValidField(_pass))
        {
            _failReason
                = "Name and password cannot be empty or contain '"
                + NetworkProtocol.Separator
                + "'";
            return false;
        }
        //only add key if the key does not exist in the dictionary
        if (!accounts.TryAdd(_name, _pass))
        {
            _failReason = "Name already taken";
            return false;
        }

        File.AppendAllText
        (filePath, _name + NetworkProtocol.Separator + _pass + Environment.NewLine);
        _failReason = null;
        return true;
    }
    public bool TrySignIn(string _name, string _pass, out string _failReason)
    {
        if (!accounts.TryGetValue(_name, out string storedPassword))
        {
            _failReason = "Account not found";
            return false;
        }
        if (storedPassword != _pass)
        {
            _failReason = "Wrong password";
            return false;
        }

        _failReason = null;
        return true;
    }

    //---------------------------------------------------------------------

    private void LoadAccounts()
    {
        if (!File.Exists(filePath)) return;

        foreach (string line in File.ReadAllLines(filePath))
        {
            string[] parts = line.Split(NetworkProtocol.Separator);  //["wen", "123"]
            if (parts.Length == 2)
                accounts[parts[0]] = parts[1]; //accounts["wen"] = "123"
        }
    }
}