namespace GameGui;

public class GameSettings
{
    public int Difficulty { get; set; } = 1;       // сложнсти, легкая, нормальная, хардкор
    public int ResolutionIndex { get; set; } = 0;  // разрешения 0 = 960x540 1 = 1280x720, 2 = фулл экран
}
