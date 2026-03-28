namespace BattleshipGame.Domain.Enums;

public enum GameStatus
{
    Waiting = 0,
    Setup = 1,
    InProgress = 2,
    Finished = 3,
    Abandoned = 4
}

public enum CellState
{
    Empty = 0,
    Ship = 1,
    Hit = 2,
    Miss = 3,
    Sunk = 4
}

public enum ShipType
{
    Carrier = 5,
    Battleship = 4,
    Cruiser = 3,
    Submarine = 3,
    Destroyer = 2
}

public enum ShipOrientation
{
    Horizontal = 0,
    Vertical = 1
}

public enum PlayerStatus
{
    Active = 0,
    Banned = 1,
    Inactive = 2
}

public enum UserRole
{
    Player = 0,
    Admin = 1,
    SuperAdmin = 2
}

public enum GameResult
{
    Win = 0,
    Loss = 1,
    Draw = 2,
    Abandoned = 3
}

public enum TurnResult
{
    Miss = 0,
    Hit = 1,
    Sunk = 2,
    Win = 3
}
