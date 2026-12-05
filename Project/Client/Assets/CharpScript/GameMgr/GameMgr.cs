public class GameMgr : BaseInstance<GameMgr>
{
    public static void StartRun(Player player, IPlayerMovementPath track, FollowCamera camera, GameUI gameUI)
    {
        player.Init(track);
        camera.Init(player.transform);
        player.Hold();
        CampusArchitecture.Interface.SendCommand<UnityEngine.GameObject>(new OpenUICommand(gameUI.gameObject));
    }

    public static void StartRunning(Player player)
    {
        GameState.Instance.StartRun(player);
        player.Release();
    }

    public static void Restart(Player player)
    {
        GameState.Instance.StartRun(player);
        player.Release();
    }
}
