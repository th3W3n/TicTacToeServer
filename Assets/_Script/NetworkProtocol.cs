public enum ClientToServerSignifier
{
    SignUp = 1, //"1,name,password"
    SignIn = 2, //"2,name,password"

    CreateOrJoinRoom = 3, //"3,roomName"
    LeaveRoom = 4, //"4"
    SendChat = 5, //"5,text"
    MakeMove = 6, //"6,cellIndex" (cellIndex = 0-8)
}
public enum ServerToClientSignifier
{
    SignUpSucceeded = 1, //"1"
    SignUpFailed = 2, //"2,reason"
    SignInSucceeded = 3, //"3"
    SignInFailed = 4, //"4,reason"

    CreateOrJoinRoomFailed = 5, //"5,reason"
    WaitingForOpponent = 6, //"6,roomName"
    GameStarted = 7, //"7,opponentName,mySymbol" (X always moves first)
    ObserverStarted = 8, //"8,playerX,playerO"
    ChatReceived = 9, //"9,senderName,text"
    RoomClosed = 10, //"10,reason"
    //board e.g.: X-O------, turn = X or O, lastCell = cellIndex or -1 (begin)
    //lastCell is recorded for future (e.g. animations on the cell etc.)
    BoardUpdated = 11, //"11,board,turn,lastCell"
    GameOver = 12, //"12,result" (X / O / Draw)
}

public static class NetworkProtocol
{
    public const char Separator = ',';

    //tic-tac-toe symbols
    public const char X = 'X';
    public const char O = 'O';
    public const char Empty = '-';
    public const string Draw = "Draw";

    public static bool IsValidField(string _s)
    {
        return !string.IsNullOrWhiteSpace(_s)
            && _s.IndexOfAny(new[] { Separator, '*', '\n', '\r' }) < 0;
    }
}