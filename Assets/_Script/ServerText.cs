public static class ServerText
{
    //accounts
    public const string InvalidAccount = "Name and password " + NetworkProtocol.FieldRule;
    public const string NameTaken = "Name already taken";
    public const string AccountNotFound = "Account not found";
    public const string WrongPassword = "Wrong password";
    public const string AlreadySignedIn = "Account already signed in";

    //rooms
    public const string NotSignedIn = "Please sign in first";
    public const string InvalidRoomName = "Room name " + NetworkProtocol.FieldRule;
    public const string AlreadyInRoom = "Already in a room";
    public static string LeftGame(string name) => name + " left the game";
}