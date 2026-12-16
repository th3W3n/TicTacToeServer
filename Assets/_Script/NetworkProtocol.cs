public enum ClientToServerSignifier
{
    SignUp = 1, //"1,name,password"
    SignIn = 2, //"2,name,password"
    SignOut = 3, //"3"

    CreateOrJoinRoom = 4, //"4,roomName"
    LeaveRoom = 5, //"5"
    SendChat = 6, //"6,text"
    MakeMove = 7, //"7,cellIndex" (cellIndex = 0-8)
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

    //a name/password/room name may not contain these
    static readonly char[] ForbiddenChars = { Separator, '*', '\n', '\r' };
    public const string FieldRule = "cannot be empty or contain ',' or '*'";

    //tic-tac-toe symbols
    public const char X = 'X';
    public const char O = 'O';
    public const char Empty = '-';
    public const string Draw = "Draw";

    public static bool IsValidField(string _s) =>
        !string.IsNullOrWhiteSpace(_s) && _s.IndexOfAny(ForbiddenChars) < 0;
}