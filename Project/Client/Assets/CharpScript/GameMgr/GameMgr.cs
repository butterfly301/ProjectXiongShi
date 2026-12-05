public class GameMgr : BaseInstance<GameMgr>
{
    public static void StartRun(Player player, IPlayerMovementPath track, FollowCamera camera, GameUI gameUI)
    {
        player.Init(track);
        camera.Init(player.transform);
        GameState.Instance.StartRun(player);
        CampusArchitecture.Interface.SendCommand<UnityEngine.GameObject>(new OpenUICommand(gameUI.gameObject));
    }
}
